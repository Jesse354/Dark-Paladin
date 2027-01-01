using UnityEngine;
using CoreDamageInfo = ClankerStudios.DarkPaladin.Core.DamageInfo;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Weapon type of a hit. Sword, Axe and Bow are the paladin's bound weapons (the paladin carries one at a time).
    /// Values from 10 up are enemy-only attack types and are never selectable by the paladin.
    /// </summary>
    public enum WeaponKind { Sword = 0, Axe = 1, Bow = 2, EnemyMelee = 10, EnemyRanged = 11, EnemyMagic = 12 }

    /// <summary>Teams. Same numeric values as the int teamId fields on Hurtbox, HitboxController and BowController.</summary>
    public enum CombatTeam { Player = 0, Enemy = 1 }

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

        /// <summary>
        /// Builds an enemy hit without an AttackDefinition. Send it to the target's Hurtbox.ReceiveHit.
        /// Required: source, damage, poiseDamage, hitPoint, hitDirection (normalized internally; zero stays zero).
        /// Defaults: parryable = true, guardBreak = false, weaponType = WeaponKind.EnemyMelee.
        /// Always defaulted: BreaksGuard = guardBreak, Unblockable = false, AttackId = 0.
        /// Type = Arrow for EnemyRanged/Bow, Ability for EnemyMagic, else Melee. Arrows are never parryable.
        /// For an unblockable attack, set Unblockable = true on the returned struct.
        /// </summary>
        public static HitInfo FromEnemyAttack(GameObject source, float damage, float poiseDamage, Vector3 hitPoint, Vector3 hitDirection,
            bool parryable = true, bool guardBreak = false, WeaponKind weaponType = WeaponKind.EnemyMelee)
        {
            DamageType type = DamageType.Melee;
            if (weaponType == WeaponKind.EnemyRanged || weaponType == WeaponKind.Bow) type = DamageType.Arrow;
            else if (weaponType == WeaponKind.EnemyMagic) type = DamageType.Ability;

            var hit = new HitInfo
            {
                PoiseDamage = Mathf.Max(0f, poiseDamage),
                Type = type,
                Weapon = weaponType,
                BreaksGuard = guardBreak,
                Parryable = parryable && type != DamageType.Arrow,
                Unblockable = false,
                AttackId = 0
            };
            Vector3 dir = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : Vector3.zero;
            hit.Damage = new CoreDamageInfo { amount = Mathf.Max(0f, damage), source = source, hitPoint = hitPoint, hitDirection = dir };
            return hit;
        }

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
