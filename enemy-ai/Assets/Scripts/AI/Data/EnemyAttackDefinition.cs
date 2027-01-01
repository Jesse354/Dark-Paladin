using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI
{
    public enum EnemyAttackKind
    {
        Melee = 0,
        Ranged = 1,
        Area = 2,
        Summon = 3,
    }

    [Flags]
    public enum TelegraphStyle
    {
        None = 0,
        /// <summary>Emissive flash on the enemy's renderers (placeholder visual).</summary>
        ColorFlash = 1 << 0,
        /// <summary>Ground decal placeholder showing the affected area (area attacks).</summary>
        GroundDecal = 1 << 1,
        /// <summary>Raise the audio cue hook event at telegraph start.</summary>
        AudioCue = 1 << 2,
    }

    /// <summary>Which token pool this attack draws from in the AttackTokenCoordinator.</summary>
    public enum TokenPool
    {
        Auto = 0,
        Melee = 1,
        Ranged = 2,
        None = 3,
    }

    /// <summary>
    /// One enemy attack: telegraph/windup, active, recovery, shape, damage, defense flags, telegraph style,
    /// cooldown and selection weight. Named EnemyAttackDefinition to avoid clashing with
    /// ClankerStudios.DarkPaladin.Combat.AttackDefinition (Gamma's player attacks).
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyAttack_", menuName = "Dark Paladin/AI/Enemy Attack Definition", order = 1)]
    public class EnemyAttackDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string attackId = "attack";
        public string displayName = "Attack";

        [Header("Timing (seconds)")]
        /// <summary>Minimum melee windup so the player can react with a dash (0.25 s at 16 m/s, i-frames 0.05-0.25 s).</summary>
        public const float MinMeleeTelegraph = 0.4f;
        [Tooltip("Windup seconds. Melee attacks should be at least 0.4 s so the player can react with a dash.")]
        [Min(0f)] public float telegraphDuration = 0.6f;

        void OnValidate()
        {
            if (kind == EnemyAttackKind.Ranged)
            {
                parryable = false;
                dodgeable = true;
            }
            if (kind == EnemyAttackKind.Melee && telegraphDuration < MinMeleeTelegraph)
                Debug.LogWarning("[EnemyAttackDefinition] " + name + ": melee telegraph is shorter than 0.4 s.", this);
        }
        [Min(0f)] public float activeDuration = 0.15f;
        [Min(0f)] public float recoveryDuration = 0.8f;
        [Min(0f)] public float cooldown = 1.5f;

        [Header("Shape")]
        public EnemyAttackKind kind = EnemyAttackKind.Melee;
        [Tooltip("Max distance from enemy to target at which the attack may start.")]
        [Min(0f)] public float range = 2.6f;
        [Tooltip("Min distance at which the attack may start.")]
        [Min(0f)] public float minRange = 0f;
        [Tooltip("Full hit arc in degrees, centred on the enemy's forward. 360 = all around.")]
        [Range(0f, 360f)] public float arcDegrees = 90f;
        [Tooltip("Radius of the affected area for Area attacks (and the decal placeholder). Size so a ~3 m dodge can escape.")]
        [Min(0f)] public float areaRadius = 3f;
        [Tooltip("If true, an Area attack is centred on the target's position at telegraph start (dodgeable zone); otherwise on the enemy.")]
        public bool areaCenteredOnTarget = true;
        [Tooltip("Hit reach used during the active phase. 0 = use range.")]
        [Min(0f)] public float hitReach = 0f;

        [Header("Damage")]
        [Min(0f)] public float damage = 10f;
        [Min(0f)] public float poiseDamage = 0f;

        [Header("Gamma combat link")]
        [Tooltip("Optional Gamma Combat.AttackDefinition that describes this enemy attack's hitbox and hit flags. When set, its damage, poise and flags are used by the hit delivery.")]
        public AttackDefinition combatAttack;
        [Tooltip("Weapon kind reported to Gamma's Hurtbox when no combatAttack is linked (used by WeaknessProfile lookups).")]
        public WeaponKind enemyWeaponKind = WeaponKind.Sword;
        [Tooltip("Whether this enemy attack breaks the paladin's guard, when no combatAttack is linked.")]
        public bool breaksGuard = false;

        [Header("Defense rules")]
        public bool parryable = true;
        public bool dodgeable = true;
        [Tooltip("Unblockable attacks use the distinct unblockable telegraph color.")]
        public bool unblockable = false;

        [Header("Telegraph")]
        public TelegraphStyle telegraphStyle = TelegraphStyle.ColorFlash | TelegraphStyle.AudioCue;
        [Tooltip("Optional id passed to audio hooks so the audio system can pick a cue.")]
        public string audioCueId = "";
        [Tooltip("Animator trigger name hook for the windup (in-place animation; movement is code-driven).")]
        public string animationTrigger = "";

        [Header("Selection")]
        [Min(0f)] public float weight = 1f;
        public TokenPool tokenPool = TokenPool.Auto;
        [Tooltip("If true, taking a hit during the telegraph cancels this attack (e.g. archer drawing, ritual cast). Also gated by WeaknessProfile.InterruptDrawOnHit when a profile is present.")]
        public bool interruptibleDuringTelegraph = false;
        [Header("Late tracking (tuning lever)")]
        [Tooltip("Keep turning toward the target during the first part of the active phase, so a panic dash that ends inside the arc can still be caught. Off by default for basic enemies. Tuning lever: depends on the final dash i-frame window.")]
        public bool lateTracking = false;
        [Tooltip("Seconds at the start of the active phase during which late tracking continues. Clamped to the active duration.")]
        [Min(0f)] public float lateTrackingDuration = 0.1f;

        [Min(0.1f)] public float projectileSpeed = 35f;
        [Tooltip("0 = straight arrow, 1 = full gravity.")]
        public float projectileGravityScale = 0f;
        [Tooltip("Summon attacks: how many to request. The spawner hook decides what to spawn.")]
        [Min(0)] public int summonCount = 0;
        [Tooltip("Telegraph length multiplier when this attack is started from off-screen (softening).")]
        [Min(1f)] public float offscreenTelegraphMultiplier = 1.35f;

        public float EffectiveHitReach { get { return hitReach > 0f ? hitReach : range; } }

        public TokenPool ResolvedTokenPool
        {
            get
            {
                if (tokenPool != TokenPool.Auto) return tokenPool;
                return (kind == EnemyAttackKind.Melee) ? TokenPool.Melee : TokenPool.Ranged;
            }
        }

        public float TotalDuration { get { return telegraphDuration + activeDuration + recoveryDuration; } }
    }
}
