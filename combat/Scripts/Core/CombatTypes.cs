using UnityEngine;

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
    /// Everything a victim needs to know about one hit. Passed by readonly reference to avoid copies.
    /// </summary>
    public struct DamageInfo
    {
        public float Amount;
        public float PoiseDamage;
        public DamageType Type;
        public WeaponKind Weapon;
        public bool BreaksGuard;
        public bool Parryable;
        public bool Unblockable;
        public Vector3 Point;
        /// <summary>Direction the hit travelled, from attacker toward victim (normalized).</summary>
        public Vector3 Direction;
        public GameObject Attacker;
        public int AttackId;

        public static DamageInfo FromAttack(AttackDefinition attack, GameObject attacker, Vector3 point, Vector3 direction)
        {
            return new DamageInfo
            {
                Amount = attack.damage,
                PoiseDamage = attack.poiseDamage,
                Type = DamageType.Melee,
                Weapon = attack.weapon,
                BreaksGuard = attack.breaksGuard,
                Parryable = attack.parryable,
                Unblockable = attack.unblockable,
                Point = point,
                Direction = direction,
                Attacker = attacker,
                AttackId = attack.attackId
            };
        }
    }
}
