using UnityEngine;
using ClankerStudios.DarkPaladin.Level;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Training dummy for the melee test arena. Placeholder visuals; uses the real combat and Health components.</summary>
    [DisallowMultipleComponent]
    public class TrainingDummy : MonoBehaviour, ILockOnTarget
    {
        public Health health;
        public Hurtbox hurtbox;
        public PoiseComponent poise;
        public WeaknessProfileHolder weakness;
        public MeleeTestArena arena;
        public float startingHealth = MeleeArenaValues.DummyHealth;

        [Header("Guard")]
        public bool guarding;
        [Tooltip("Frames between the guard dummy starting an attack and the strike landing.")]
        public int attackWindupFrames = 75;
        public int attackRecoveryFrames = 90;
        public float attackRange = 2.4f;
        public float attackDamage = 5f;
        public float attackPoiseDamage = 5f;
        public bool autoAttack = true;

        float _windup = -1f;
        float _cooldown = 60f;
        Hurtbox _target;

        public bool IsWindingUp => _windup >= 0f;
        public float WindupRemaining => _windup >= 0f ? Mathf.Max(0f, attackWindupFrames - _windup) : 0f;
        public bool IsDead => health != null && health.IsDead;

        public Transform TargetTransform => this != null ? transform : null;
        public Vector3 AimPoint => transform.position + Vector3.up * 1.2f;
        public bool IsValid => this != null && isActiveAndEnabled && !IsDead;

        void Awake()
        {
            if (health == null) health = GetComponent<Health>();
            if (hurtbox == null) hurtbox = GetComponent<Hurtbox>();
            if (poise == null) poise = GetComponent<PoiseComponent>();
            if (weakness == null) weakness = GetComponent<WeaknessProfileHolder>();
            if (health != null) health.Configure(startingHealth);
            RestoreGuard();
        }

        void OnEnable()
        {
            LockOnSystem.Register(this);
            if (hurtbox != null) hurtbox.HitResolved += OnHit;
        }

        void OnDisable()
        {
            LockOnSystem.Unregister(this);
            if (hurtbox != null) hurtbox.HitResolved -= OnHit;
            CancelAttack();
        }

        void OnHit(Hurtbox hb, HitInfo hit, HitOutcome outcome)
        {
            LockOnSystem.NotifyCombatStarted(this);
            if (!CanDefend()) CancelAttack();
            RestoreGuard();
        }

        bool CanDefend()
        {
            return !IsDead && (poise == null || (!poise.IsStaggered && !poise.IsGuardBroken));
        }

        void RestoreGuard()
        {
            if (guarding && hurtbox != null) hurtbox.isBlocking = CanDefend();
        }

        void CancelAttack()
        {
            _windup = -1f;
            _target = null;
        }

        void Update()
        {
            RestoreGuard();
            if (!guarding) return;
            if (!CanDefend())
            {
                CancelAttack();
                return;
            }

            float df = CombatTime.SecondsToFrames(Time.deltaTime);
            if (_windup >= 0f)
            {
                _windup += df;
                if (_windup >= attackWindupFrames)
                {
                    Hurtbox target = _target;
                    CancelAttack();
                    _cooldown = attackRecoveryFrames;
                    if (target != null && InRange(target)) Strike(target);
                }
                return;
            }

            if (_cooldown > 0f)
            {
                _cooldown -= df;
                return;
            }
            if (autoAttack && arena != null)
            {
                Hurtbox player = arena.PlayerHurtbox;
                if (player != null && InRange(player)) BeginAttack(player);
            }
        }

        public bool InRange(Hurtbox target)
        {
            if (target == null || !target.isActiveAndEnabled) return false;
            if (target.Damageable != null && target.Damageable.IsDead) return false;
            Vector3 to = target.transform.position - transform.position;
            if (Mathf.Abs(to.y) > 2f) return false;
            to.y = 0f;
            if (to.magnitude > attackRange) return false;
            if (to.sqrMagnitude < 0.0001f) return true;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            return Vector3.Angle(fwd, to) <= 75f;
        }

        public bool BeginAttack(Hurtbox target)
        {
            if (!guarding || !CanDefend() || IsWindingUp || !InRange(target)) return false;
            _target = target;
            _windup = 0f;
            return true;
        }

        void Strike(Hurtbox target)
        {
            Vector3 dir = target.transform.position - transform.position;
            dir.y = 0f;
            HitInfo hit = HitInfo.FromEnemyAttack(gameObject, attackDamage, attackPoiseDamage,
                target.transform.position + Vector3.up * 1.2f, dir, true);
            HitOutcome outcome = target.ReceiveHit(in hit);
            if (!CanDefend())
            {
                CancelAttack();
                RestoreGuard();
            }
            else if (outcome == HitOutcome.Blocked || outcome == HitOutcome.Parried || outcome == HitOutcome.PerfectParried)
            {
                _cooldown = attackRecoveryFrames;
            }
        }

        public void ResetDummy()
        {
            CancelAttack();
            _cooldown = 60f;
            if (health != null) health.Configure(startingHealth);
            if (poise != null) poise.ResetPoise();
            RestoreGuard();
        }
    }
}
