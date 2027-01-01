using UnityEngine;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Sends enemy hits into Gamma's combat path so WeaknessProfile, block, parry, dodge and poise are
    /// resolved exactly once, by Gamma's Hurtbox. Hits are built with HitInfo.FromEnemyAttack.
    /// Melee uses an optional Gamma HitboxController when the attack links a Combat.AttackDefinition.
    /// Arrow attacks fire real pooled arrows through Gamma's EnemyArrowPool; arrows are dodge-only.
    /// The AI never calls Core.IDamageable.TakeDamage and never scales damage.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/AI/Enemy Strike Delivery")]
    public class EnemyStrikeDelivery : MonoBehaviour, IEnemyStrikeDelivery
    {
        [Tooltip("Optional Gamma HitboxController on this enemy's weapon.")]
        [SerializeField] HitboxController hitbox;
        [Tooltip("Team id passed to the hitbox. 1 = enemies (Gamma's convention).")]
        [SerializeField] int teamId = 1;

        [Tooltip("Hand socket the bow is attached to (Hand_Prop_L on the shared rig). Empty = chest/eye offset.")]
        [SerializeField] Transform bowOrigin;
        [SerializeField] EnemyArrowPool arrowPool;
        static EnemyArrowPool sharedArrowPool;

        /// <summary>Scene-wide pool of enemy arrows. Set by EnemyEncounterSpawner or directly.</summary>
        public static void SetSharedArrowPool(EnemyArrowPool pool) { sharedArrowPool = pool; }
        public void SetArrowPool(EnemyArrowPool pool) { arrowPool = pool; }
        public EnemyArrowPool ArrowPool { get { return arrowPool != null ? arrowPool : sharedArrowPool; } }
        bool warnedMissingPool;

        Hurtbox cachedTargetHurtbox;
        Transform cachedTarget;
        bool swingOpen;

        public HitboxController Hitbox { get { return hitbox; } }

        void Awake()
        {
            if (hitbox == null) hitbox = GetComponentInChildren<HitboxController>();
            if (hitbox != null) hitbox.teamId = teamId;
        }

        Hurtbox HurtboxOf(Transform target)
        {
            if (target == null) return null;
            if (target != cachedTarget || cachedTargetHurtbox == null)
            {
                cachedTarget = target;
                cachedTargetHurtbox = target.GetComponentInChildren<Hurtbox>();
                if (cachedTargetHurtbox == null) cachedTargetHurtbox = target.GetComponentInParent<Hurtbox>();
            }
            return cachedTargetHurtbox;
        }

        /// <summary>Open the melee hitbox at the start of the active phase. Returns true if the hitbox path is used.</summary>
        public bool BeginMeleeSwing(EnemyAttackDefinition attack)
        {
            if (hitbox == null || attack == null || attack.combatAttack == null || attack.kind != EnemyAttackKind.Melee) return false;
            hitbox.BeginSwing(attack.combatAttack, gameObject);
            swingOpen = true;
            return true;
        }

        public void TickMeleeSwing()
        {
            if (swingOpen && hitbox != null) hitbox.Tick();
        }

        public void EndMeleeSwing()
        {
            if (!swingOpen) return;
            swingOpen = false;
            if (hitbox != null) hitbox.EndSwing();
        }

        /// <summary>Fire a real pooled arrow toward the target. The arrow itself resolves the hit.</summary>
        public bool FireArrow(EnemyAttackDefinition attack, Transform target)
        {
            if (attack == null || target == null) return false;
            EnemyArrowPool pool = ArrowPool;
            if (pool == null)
            {
                if (!warnedMissingPool)
                {
                    warnedMissingPool = true;
                    Debug.LogWarning("[EnemyStrikeDelivery] " + name + " has no EnemyArrowPool; arrow not fired.", this);
                }
                return false;
            }
            Vector3 origin = bowOrigin != null ? bowOrigin.position : transform.position + Vector3.up * 1.4f;
            Vector3 dir = target.position + Vector3.up - origin;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : transform.forward;
            float damage = attack.combatAttack != null ? attack.combatAttack.damage : attack.damage;
            float poise = attack.combatAttack != null ? attack.combatAttack.poiseDamage : attack.poiseDamage;
            // The pool builds an arrow hit with Parryable = false.
            ArrowProjectile arrow = pool.Fire(origin, dir, attack.projectileSpeed, damage, poise,
                attack.projectileGravityScale, gameObject, teamId == 0 ? CombatTeam.Player : CombatTeam.Enemy);
            return arrow != null;
        }

        public bool Deliver(EnemyBrain attacker, EnemyAttackDefinition attack, Transform target, Vector3 areaCenter)
        {
            if (attack == null || attack.kind == EnemyAttackKind.Ranged) return false; // ranged attacks only use pooled arrows
            Hurtbox hb = HurtboxOf(target);
            if (hb == null) return false;

            Vector3 from = attack.kind == EnemyAttackKind.Area ? areaCenter : transform.position;
            Vector3 dir = target.position - from;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : transform.forward;

            HitInfo info = BuildHit(attack, gameObject, target.position + Vector3.up, dir);
            hb.ReceiveHit(in info);
            return true;
        }
        /// <summary>Builds Gamma's HitInfo for an enemy strike. No weakness or damage multipliers are applied here.</summary>
        public static HitInfo BuildHit(EnemyAttackDefinition attack, GameObject source, Vector3 point, Vector3 dir)
        {
            float damage = attack.damage;
            float poise = attack.poiseDamage;
            bool parryable = attack.parryable;
            bool guardBreak = attack.breaksGuard;
            bool unblockable = attack.unblockable;
            if (attack.combatAttack != null)
            {
                damage = attack.combatAttack.damage;
                poise = attack.combatAttack.poiseDamage;
                parryable = attack.combatAttack.parryable;
                guardBreak = attack.combatAttack.breaksGuard;
                unblockable = attack.combatAttack.unblockable;
            }
            WeaponKind weapon;
            if (attack.kind == EnemyAttackKind.Ranged)
            {
                weapon = WeaponKind.EnemyRanged;
                parryable = false;
            }
            else if (attack.kind == EnemyAttackKind.Area) weapon = WeaponKind.EnemyMagic;
            else weapon = WeaponKind.EnemyMelee;

            HitInfo info = HitInfo.FromEnemyAttack(source, damage, poise, point, dir, parryable, guardBreak, weapon);
            info.Unblockable = unblockable;
            return info;
        }
    }
}
