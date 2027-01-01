using UnityEngine;
using CoreDamageInfo = ClankerStudios.DarkPaladin.Core.DamageInfo;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>The three bound weapons. The paladin carries one at a time.</summary>
    public enum WeaponKind { Sword = 0, Axe = 1, Bow = 2 }

    public enum AttackStrength { Light, Heavy }

    /// <summary>High-level combat states. Attack phases are separate states so animation and cancels can key off them.</summary>
    public enum CombatState
    {
        Idle,
        AttackStartup,
        AttackActive,
        AttackRecovery,
        ParryStartup,
        ParryActive,
        ParryRecovery,
        Dodge,
        Stagger,
        GuardBroken,
        BowAim,      // entering aim and nocking
        BowDraw,     // drawing and holding
        BowRelease,  // release and follow-through
        WeaponSwitch,
        Disabled     // cutscenes, scripted ending, death
    }

    public enum HitboxShape { Box, Sphere, Capsule }

    public enum DamageType { Melee, Arrow, Ability, Environment }

    /// <summary>Result a victim reports back to the attacker, so the attacker can bounce off a block or parry.</summary>
    public enum HitOutcome { Ignored, Damaged, Blocked, GuardBroken, Parried, PerfectParried, Dodged, Killed }

    /// <summary>Which guard a weapon rests in. Used to pick animation start poses so cuts flow from the previous end guard.</summary>
    public enum GuardPose { None, VomTag, Ochs, Pflug, Alber, AxeShoulder, BowReady }

    /// <summary>Converts between 60 fps design frames and seconds.</summary>
    public static class CombatTime
    {
        public const float FramesPerSecond = 60f;
        public static float FramesToSeconds(float frames) => frames / FramesPerSecond;
        public static float SecondsToFrames(float seconds) => seconds * FramesPerSecond;
    }

    /// <summary>
    /// Combat's own hit record. Wraps Michael's shared Core.DamageInfo (amount, source, hit point, hit direction)
    /// and adds the combat-only data: poise damage, weapon, guard-break and parry flags.
    /// Health only ever receives the wrapped Core.DamageInfo, with Amount already resolved
    /// (weakness multipliers, block, guard-break scaling applied).
    /// Passed by readonly reference to avoid copies.
    /// </summary>
    public struct HitInfo
    {
        /// <summary>The shared damage payload. Amount is the raw damage until the Hurtbox resolves it.</summary>
        public CoreDamageInfo Damage;
        public float PoiseDamage;
        public DamageType Type;
        public WeaponKind Weapon;
        public bool BreaksGuard;
        public bool Parryable;
        public bool Unblockable;
        public int AttackId;

        public float Amount { get => Damage.amount; set => Damage.amount = value; }
        public Vector3 Point { get => Damage.hitPoint; set => Damage.hitPoint = value; }
        /// <summary>Direction the hit travelled, from attacker toward victim (normalized).</summary>
        public Vector3 Direction { get => Damage.hitDirection; set => Damage.hitDirection = value; }
        public GameObject Attacker { get => Damage.source; set => Damage.source = value; }

        public static HitInfo FromAttack(AttackDefinition attack, GameObject attacker, Vector3 point, Vector3 direction)
        {
            var hit = new HitInfo
            {
                PoiseDamage = attack.poiseDamage,
                Type = DamageType.Melee,
                Weapon = attack.weapon,
                BreaksGuard = attack.breaksGuard,
                Parryable = attack.parryable,
                Unblockable = attack.unblockable,
                AttackId = attack.attackId
            };
            hit.Damage = new CoreDamageInfo { amount = attack.damage, source = attacker, hitPoint = point, hitDirection = direction };
            return hit;
        }
    }
}
