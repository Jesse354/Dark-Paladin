using System.Text;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Development-only IMGUI overlay. F1 toggles it; F2 resets the dummies.
    /// Release builds keep an empty component so the saved scene has no missing script.
    /// </summary>
    [DisallowMultipleComponent]
    public class CombatDebugOverlay : MonoBehaviour
    {
        public MeleeTestArena arena;
        public bool visible = true;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        readonly CombatDebugLog _log = new CombatDebugLog();
        readonly StringBuilder _text = new StringBuilder(1024);
        MeleeTestButton _toggle, _reset;
        CombatController _bound;
        GUIStyle _style;

        void OnEnable()
        {
            if (arena == null) arena = GetComponentInParent<MeleeTestArena>();
            _toggle = new MeleeTestButton("ToggleCombatOverlay", KeyCode.F1, "<Keyboard>/f1");
            _reset = new MeleeTestButton("ResetCombatDummies", KeyCode.F2, "<Keyboard>/f2");
            Hurtbox.AnyHitResolved += OnHit;
            SyncPlayer();
        }

        void OnDisable()
        {
            Hurtbox.AnyHitResolved -= OnHit;
            Bind(null);
            if (_toggle != null) _toggle.Dispose();
            if (_reset != null) _reset.Dispose();
            _toggle = _reset = null;
        }

        void Bind(CombatController c)
        {
            if (!ReferenceEquals(_bound, null)) _bound.StateChanged -= _log.OnPlayerStateChanged;
            _bound = c;
            if (c != null) c.StateChanged += _log.OnPlayerStateChanged;
        }

        void SyncPlayer()
        {
            CombatController c = arena != null ? arena.player : null;
            if (!ReferenceEquals(c, _bound)) Bind(c);
        }

        void Update()
        {
            SyncPlayer();
            if (_toggle != null && _toggle.Pressed) visible = !visible;
            if (_reset != null && _reset.Pressed && arena != null)
            {
                arena.ResetArena();
                _log.Clear();
            }
        }

        bool IsDummy(Hurtbox hb)
        {
            if (arena == null || hb == null) return false;
            for (int i = 0; i < arena.dummies.Length; i++)
                if (arena.dummies[i] != null && arena.dummies[i].hurtbox == hb) return true;
            return false;
        }

        void OnHit(Hurtbox hb, HitInfo hit, HitOutcome outcome)
        {
            if (arena == null || hb == null) return;
            SyncPlayer();
            bool isPlayer = _bound != null && hb.teamId == (int)CombatTeam.Player &&
                            hb.transform.IsChildOf(_bound.transform);
            if (!isPlayer && !IsDummy(hb)) return;

            DebugHitDetails d = hb.LastDebugHit;
            _log.RecordHit(isPlayer ? "Player" : hb.name, hit.Weapon.ToString(), outcome,
                d.Damage, d.PoiseDamage, d.WeaknessMultiplier, d.PoiseWeaknessMultiplier);
            if (isPlayer) _log.OnPlayerHit(outcome, d.DefenderState, d.DefenderFrame);
        }

        void OnGUI()
        {
            if (!visible) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label);
                _style.fontSize = 14;
                _style.wordWrap = true;
                _style.normal.textColor = Color.white;
            }

            _text.Length = 0;
            _text.AppendLine("Combat debug - F1 hide/show | F2 reset dummies");
            CombatController c = arena != null ? arena.player : null;
            WeaponDefinition weapon = null;
            if (c == null)
            {
                _text.AppendLine("No player combat found. Place and set up the paladin at the labeled spawn point.");
            }
            else
            {
                WeaponLoadout l = c.loadout;
                weapon = l != null ? l.CurrentDefinition : null;
                _text.Append("Weapon: ");
                if (l == null) _text.Append("none");
                else
                {
                    _text.Append(l.Current);
                    if (l.IsSwitching) _text.Append(" -> ").Append(l.Pending);
                    if (weapon == null) _text.Append(" (no weapon asset assigned)");
                }
                _text.AppendLine();
                _text.AppendLine(CombatDebugLog.AttackText(c.State, c.StateFrame, c.CurrentAttack, weapon));
                if (c.State == CombatState.WeaponSwitch && l != null)
                    _text.Append("Switch: ").Append(CombatDebugLog.F(c.StateFrame)).Append(" / ")
                        .Append(l.switchFrames).AppendLine(" frames");
                if (c.inputProvider == null)
                    _text.AppendLine("WARNING: CombatController has no Input Provider.");
                if (arena.PlayerHurtbox == null)
                    _text.AppendLine("WARNING: player has no team-0 Hurtbox; parry tests cannot receive hits.");
            }

            _text.AppendLine(_log.LastHit);
            _text.AppendLine(_log.LastParry);
            _text.Append("Perfect ").Append(_log.PerfectParries).Append(" | Normal ").Append(_log.NormalParries)
                .Append(" | Missed ").Append(_log.MissedParries).AppendLine();
            if (weapon != null) _text.AppendLine(CombatDebugLog.ParryWindows(weapon));
            if (c != null && c.RiposteWindowOpen) _text.AppendLine("Riposte window open");

            if (arena != null)
            {
                _text.AppendLine("Dummies:");
                for (int i = 0; i < arena.dummies.Length; i++)
                {
                    TrainingDummy d = arena.dummies[i];
                    if (d == null) continue;
                    PoiseComponent p = d.poise;
                    _text.Append("  ").Append(d.name).Append(": ");
                    if (p != null)
                        _text.Append("poise ").Append(CombatDebugLog.F(p.CurrentPoise)).Append("/")
                            .Append(CombatDebugLog.F(p.maxPoise));
                    if (d.health != null)
                        _text.Append(" | HP ").Append(CombatDebugLog.F(d.health.Current));
                    _text.Append(" | ").Append(CombatDebugLog.DummyState(d.IsDead,
                        p != null && p.IsStaggered, p != null && p.IsGuardBroken, d.guarding,
                        d.hurtbox != null && d.hurtbox.isBlocking));
                    if (p != null && (p.IsStaggered || p.IsGuardBroken))
                        _text.Append(" (").Append(CombatDebugLog.F(Mathf.CeilToInt(p.RemainingStateFrames))).Append(" f)");
                    if (d.IsWindingUp)
                        _text.Append(" | ATTACK INCOMING in ").Append(CombatDebugLog.F(Mathf.CeilToInt(d.WindupRemaining))).Append(" f");
                    _text.AppendLine();
                }
            }

            float width = Mathf.Min(760f, Screen.width - 20f);
            string text = _text.ToString();
            // Estimate wrapped lines without allocating an array of lines.
            int lines = 1, column = 0;
            int columns = (int)Mathf.Max(1f, (width - 16f) / 8f);
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n') { lines++; column = 0; }
                else if (++column >= columns) { lines++; column = 0; }
            }
            float height = Mathf.Min(Screen.height - 20f, lines * 20f + 16f);
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(10f, 10f, width, height), Texture2D.blackTexture);
            GUI.color = old;
            GUI.Label(new Rect(18f, 18f, width - 16f, height - 16f), text, _style);
        }
#endif
    }
}
