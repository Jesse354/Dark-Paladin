using UnityEngine;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Data for one enemy type. Behaviour, perception, movement and attacks live here.
    /// Weaknesses/resistances and guard-break rules are NOT duplicated here: they live in Gamma's
    /// WeaknessProfile asset, referenced by <see cref="weaknessProfile"/> (or by a WeaknessProfileHolder on the prefab).
    /// Poise/stagger tuning lives in Gamma's PoiseComponent. Health lives in Michael's Health.
    /// </summary>
    [CreateAssetMenu(fileName = "Enemy_", menuName = "Dark Paladin/AI/Enemy Definition", order = 0)]
    public class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string enemyId = "enemy";
        public string displayName = "Enemy";
        [Tooltip("Marks data that is only a proposal until Jesse's enemy list arrives.")]
        public bool isProposal = true;

        [Header("Stats")]
        [Tooltip("Passed to Michael's Health.Configure at spawn by the spawner/brain.")]
        [Min(1f)] public float maxHealth = 100f;
        public int threatValue = 1;

        [Header("Weakness data (Gamma)")]
        [Tooltip("Gamma's WeaknessProfile. The AI reads InterruptDrawOnHit; the Hurtbox reads the multipliers and guard rules.")]
        public WeaknessProfile weaknessProfile;

        [Header("Guard behaviour (AI intent only; block math is Gamma's Hurtbox)")]
        [Tooltip("If true, this enemy raises its guard while engaged and waiting. The brain sets Hurtbox.isBlocking through GuardChanged.")]
        public bool canGuard = false;
        [Tooltip("Fraction of decision ticks a guarding enemy keeps its guard up while engaged and not attacking.")]
        [Range(0f, 1f)] public float guardUptime = 0.6f;

        [Header("Perception")]
        [Min(0f)] public float sightRange = 18f;
        [Tooltip("Full sight cone angle in degrees.")]
        [Range(0f, 360f)] public float sightConeDegrees = 110f;
        [Tooltip("Inside this radius the enemy senses the target regardless of facing.")]
        [Min(0f)] public float proximitySenseRadius = 2.5f;
        [Min(0f)] public float hearingRange = 12f;
        [Tooltip("Seconds the enemy remembers the target after losing sight.")]
        [Min(0f)] public float memoryDuration = 5f;
        [Tooltip("Seconds of continuous sight needed to go from unaware to alert.")]
        [Min(0f)] public float alertBuildTime = 0.35f;
        public bool requiresLineOfSight = true;
        public LayerMask sightBlockers = ~0;
        [Min(0.02f)] public float perceptionInterval = 0.15f;
        [Tooltip("Eye height above the pivot for sight rays.")]
        public float eyeHeight = 1.6f;

        [Header("Alert propagation")]
        [Min(0f)] public float alertAllyRadius = 10f;
        public bool alertRequiresAllyLineOfSight = false;

        [Header("Movement (code-driven; animations are in-place)")]
        [Min(0f)] public float patrolSpeed = 1.6f;
        [Min(0f)] public float investigateSpeed = 2.6f;
        [Min(0f)] public float chaseSpeed = 3.8f;
        [Min(0f)] public float strafeSpeed = 1.8f;
        [Tooltip("Degrees per second.")]
        [Min(0f)] public float turnSpeed = 360f;
        [Min(0f)] public float acceleration = 12f;
        [Tooltip("Distance from waypoint at which it counts as reached.")]
        [Min(0.05f)] public float waypointTolerance = 0.6f;
        [Min(0f)] public float patrolWaitTime = 1.5f;

        [Header("Preferred range band (engage)")]
        [Min(0f)] public float preferredRangeMin = 2.0f;
        [Min(0f)] public float preferredRangeMax = 3.2f;
        [Tooltip("Sideways strafe while holding the band and waiting for a token.")]
        public bool strafeWhileWaiting = true;
        [Min(0.2f)] public float strafeSwitchInterval = 2.5f;
        [Tooltip("Enemies waiting for a token circle at this multiple of preferredRangeMax.")]
        [Min(1f)] public float waitingRingMultiplier = 1.6f;

        [Header("Investigation / timing")]
        [Min(0f)] public float investigateLookTime = 3f;
        [Min(0f)] public float alertDuration = 0.5f;

        [Header("Attacks")]
        public EnemyAttackDefinition[] attacks = new EnemyAttackDefinition[0];
        [Tooltip("Seconds between attack decisions by this enemy, in addition to recovery/cooldown.")]
        [Min(0f)] public float attackDecisionInterval = 0.4f;
        [Tooltip("Extra telegraph seconds added when an attack starts off-screen (softening without touching damage).")]
        [Min(0f)] public float offscreenExtraTelegraph = 0.25f;

        [Header("Death")]
        [Tooltip("Seconds the corpse stays before the brain disables itself. Despawn/pooling is external.")]
        [Min(0f)] public float deathLingerTime = 4f;

        /// <summary>Reads Gamma's interrupt flag; defaults to true when no profile is assigned.</summary>
        public bool InterruptDrawOnHit
        {
            get { return weaknessProfile == null || weaknessProfile.InterruptDrawOnHit; }
        }
    }
}
