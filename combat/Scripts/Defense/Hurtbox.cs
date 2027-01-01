using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Receives hits on behalf of a character. Put it on the character's hurt collider(s), on the hurtbox layer.
    /// Resolves, in order: death, dodge i-frames, parry, block/guard break, poise, then routes damage to IDamageable
    /// (Michael's shared Health). Combat never stores health itself.
    /// References are cached in Awake; nothing is searched per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public class Hurtbox : MonoBehaviour
    {
        [Tooltip("Object that holds IDamageable (Health). Empty = search this object and parents once in Awake.")]
        public GameObject damageableOwner;
        public PoiseComponent poise;
        [Tooltip("Optional: the defender's combat controller, for parry and dodge state (paladin, or enemies that parry).")]
        public CombatController defender;

        [Header("Blocking (shield enemies)")]
        public bool canBlock;
        [Tooltip("Set by AI while the shield is raised.")]
        public bool isBlocking;
        [Range(0f, 360f)] public float blockArcDegrees = 120f;
        [Range(0f, 1f)] public float chipDamageFraction = 0f;

        [Header("Teams")]
        [Tooltip("Hits from an attacker with the same team id are ignored. 0 = player, 1 = enemies.")]
        public int teamId;

        /// <summary>Raised after any hit is resolved: (hurtbox, damage, outcome). Use for VFX/SFX/hit counters.</summary>
        public event Action<Hurtbox, DamageInfo, HitOutcome> HitResolved;
        /// <summary>Global event for all hurtboxes, e.g. hit markers or encounter counters. Subscribers must be few and cheap.</summary>
        public static event Action<Hurtbox, DamageInfo, HitOutcome> AnyHitResolved;

        IDamageable _damageable;
        CombatController _localCombat;

        public IDamageable Damageable => _damageable;
        public int TeamId => teamId;

        void Awake()
        {
            GameObject owner = damageableOwner != null ? damageableOwner : gameObject;
            _damageable = owner.GetComponentInParent<IDamageable>();
            if (_damageable == null) _damageable = owner.GetComponentInChildren<IDamageable>();
            if (poise == null) poise = GetComponentInParent<PoiseComponent>();
            _localCombat = defender != null ? defender : GetComponentInParent<CombatController>();
            if (_damageable == null)
                Debug.LogWarning($"[Combat] Hurtbox on {name} found no IDamageable. Hits will not reduce health until Michael's Health is added.", this);
        }

        /// <summary>Called by hitboxes and arrows. Returns what happened so the attacker can react.</summary>
        public HitOutcome ReceiveHit(in DamageInfo hit)
        {
            HitOutcome outcome = Resolve(hit);
            if (outcome != HitOutcome.Ignored)
            {
                HitResolved?.Invoke(this, hit, outcome);
                AnyHitResolved?.Invoke(this, hit, outcome);
            }
            return outcome;
        }

        HitOutcome Resolve(in DamageInfo hit)
        {
            if (_damageable != null && _damageable.IsDead) return HitOutcome.Ignored;

            // Dodge i-frames.
            if (_localCombat != null && _localCombat.IsInvulnerable) return HitOutcome.Dodged;

            // Parry.
            if (_localCombat != null && hit.Parryable && !hit.Unblockable)
            {
                bool perfect;
                if (_localCombat.TryParryIncoming(hit, out perfect))
                    return perfect ? HitOutcome.PerfectParried : HitOutcome.Parried;
            }

            bool guardBroken = false;
            float amount = hit.Amount;

            // Block.
            if (canBlock && isBlocking && !hit.Unblockable && IsFrontal(hit))
            {
                if (hit.BreaksGuard)
                {
                    guardBroken = true;
                    amount *= 0.5f;
                    isBlocking = false;
                    if (poise != null) poise.BreakGuard();
                }
                else
                {
                    float chip = amount * chipDamageFraction;
                    if (chip > 0f && _damageable != null)
                    {
                        DamageInfo chipHit = hit;
                        chipHit.Amount = chip;
                        _damageable.ApplyDamage(in chipHit);
                    }
                    return HitOutcome.Blocked;
                }
            }

            if (poise != null && poise.IsGuardBroken) amount *= poise.guardBrokenDamageMultiplier;

            // Poise before health so a killing blow still reports Killed.
            if (poise != null && !guardBroken) poise.ApplyPoiseDamage(hit.PoiseDamage);

            if (_damageable == null) return guardBroken ? HitOutcome.GuardBroken : HitOutcome.Damaged;

            DamageInfo applied = hit;
            applied.Amount = amount;
            HitOutcome result = _damageable.ApplyDamage(in applied);
            if (result == HitOutcome.Killed || result == HitOutcome.Ignored) return result;
            return guardBroken ? HitOutcome.GuardBroken : HitOutcome.Damaged;
        }

        bool IsFrontal(in DamageInfo hit)
        {
            // Hit direction points from attacker to victim; a frontal hit comes against the defender's forward.
            Vector3 toAttacker = -hit.Direction;
            toAttacker.y = 0f;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (toAttacker.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(fwd, toAttacker) <= blockArcDegrees * 0.5f;
        }
    }
}
