using System;
using System.Globalization;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Pure formatting and bookkeeping for the development combat overlay.</summary>
    public sealed class CombatDebugLog
    {
        public string LastHit { get; private set; }
        public string LastParry { get; private set; }
        public int PerfectParries { get; private set; }
        public int NormalParries { get; private set; }
        public int MissedParries { get; private set; }

        bool _attempt;
        bool _attemptRecorded;

        public CombatDebugLog() { Clear(); }

        public void Clear()
        {
            LastHit = "Last hit: none";
            LastParry = "Parry: no attempts";
            PerfectParries = NormalParries = MissedParries = 0;
            _attempt = false;
            _attemptRecorded = false;
        }

        public static string F(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        public static bool IsParryState(CombatState s)
        {
            return s == CombatState.ParryStartup || s == CombatState.ParryActive || s == CombatState.ParryRecovery;
        }

        public void RecordHit(string target, string weapon, HitOutcome outcome, float damage, float poiseDamage,
            float weakness, float poiseWeakness)
        {
            bool avoided = outcome == HitOutcome.Dodged || outcome == HitOutcome.Parried ||
                           outcome == HitOutcome.PerfectParried || outcome == HitOutcome.Ignored;
            LastHit = "Last hit: " + target + " (" + weapon + ") - " + outcome +
                "\n  Damage " + F(damage) + " | Poise damage " + F(poiseDamage) +
                " | Weakness " + (avoided ? "n/a" : "x" + F(weakness) + " (poise x" + F(poiseWeakness) + ")");
        }

        public void OnPlayerStateChanged(CombatState previous, CombatState next)
        {
            if (next == CombatState.ParryStartup && !IsParryState(previous))
            {
                _attempt = true;
                _attemptRecorded = false;
                return;
            }
            if (_attempt && !IsParryState(next))
            {
                if (!_attemptRecorded)
                {
                    MissedParries++;
                    LastParry = previous == CombatState.ParryRecovery
                        ? "Parry: missed - no hit during the parry window"
                        : "Parry: cancelled before a successful parry";
                }
                _attempt = false;
            }
        }

        public void OnPlayerHit(HitOutcome outcome, CombatState state, float frame)
        {
            if (outcome == HitOutcome.PerfectParried)
            {
                PerfectParries++;
                LastParry = "Parry: PERFECT at frame " + F(frame);
                _attemptRecorded = true;
            }
            else if (outcome == HitOutcome.Parried)
            {
                NormalParries++;
                LastParry = "Parry: normal at frame " + F(frame);
                _attemptRecorded = true;
            }
            else if (_attempt && IsParryState(state) && outcome != HitOutcome.Dodged && outcome != HitOutcome.Ignored)
            {
                MissedParries++;
                string reason;
                if (state == CombatState.ParryStartup) reason = "too late (parry was still starting)";
                else if (state == CombatState.ParryRecovery) reason = "too early (parry window had ended)";
                else reason = "failed (attack could not be parried or came from outside the front arc)";
                LastParry = "Parry: missed - " + reason + ", frame " + F(frame);
                _attemptRecorded = true;
            }
        }

        public static string AttackText(CombatState state, float frame, AttackDefinition attack, WeaponDefinition weapon)
        {
            string head = "State: " + state + " | Frame " + F(frame);
            if (attack != null && (state == CombatState.AttackStartup || state == CombatState.AttackActive ||
                                   state == CombatState.AttackRecovery))
            {
                float local = frame;
                int length = attack.startupFrames;
                if (state == CombatState.AttackActive)
                {
                    local = frame - attack.startupFrames;
                    length = attack.activeFrames;
                }
                else if (state == CombatState.AttackRecovery)
                {
                    local = frame - attack.startupFrames - attack.activeFrames;
                    length = attack.recoveryFrames;
                }
                return head + " / " + attack.TotalFrames + " | Phase " + F(Math.Max(0f, local)) + " / " + length +
                    "\nAttack: " + attack.displayName + " (startup/active/recovery " +
                    attack.startupFrames + "/" + attack.activeFrames + "/" + attack.recoveryFrames + ")";
            }
            if (state == CombatState.WeaponSwitch) return head;
            if (IsParryState(state) && weapon != null) return head + " | " + ParryWindows(weapon);
            return head;
        }

        public static string ParryWindows(WeaponDefinition w)
        {
            if (w == null || !w.canParry) return "Parry windows: none";
            int p = w.parryStartupFrames;
            int n = p + w.perfectParryFrames;
            int end = n + w.normalParryFrames;
            return "Parry windows: perfect " + p + " to " + n + ", normal " + n + " to " + end + " frames (end exclusive)";
        }

        public static string DummyState(bool dead, bool staggered, bool guardBroken, bool guarding, bool blocking)
        {
            if (dead) return "DEAD";
            if (guardBroken) return "GUARD BROKEN";
            if (staggered) return "STAGGERED";
            if (guarding) return blocking ? "GUARDING" : "guard lowered";
            return "ready";
        }
    }
}
