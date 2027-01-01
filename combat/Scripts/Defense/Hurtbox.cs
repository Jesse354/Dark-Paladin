using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Core;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Receives hits on behalf of a character. Put it on the character's hurt collider(s), on the hurtbox layer.
    /// Resolves, in order: death, dodge i-frames, parry, block/guard break (with weakness data), weakness
    /// multipliers, poise, then routes the resolved damage to Core.IDamageable (Michael's shared Health).
    /// Combat never stores health and never sets i-frames on Health.
    /// References are cached in Awake; nothing is searched per frame. The only allocation is a one-time
    /// parent lookup in Awake.
    /// </summary>
    [DisallowMultipleComponent]
    public class Hurtbox : MonoBehaviour, IDodgeIFrameEvents
    {
        [Tooltip("Component implementing Core.IDamageable (Michael's Health). Empty = search this object and parents once in Awake.")]
        public MonoBehaviour damageableSource;
        public PoiseComponent poise;
        [Tooltip("Optional: the defender's combat controller, for parry state (paladin, or enemies that parry).")]
        public CombatController defender;
        [Tooltip("Optional component implementing IWeaknessProfile (e.g. WeaknessProfileHolder). Empty = search parents once.")]
        public MonoBehaviour weaknessSource;
        [Tooltip("Optional component implementing IDodgeIFrameEvents (adapter over Engy's dodge i-frame events). Empty = search parents once.")]
        public MonoBehaviour dodgeIFrameSource;

        [Header("Blocking (shield enemies)")]
        public bool canBlock;
        [Tooltip("Set by AI while the shield is raised.")]
        public bool isBlocking;
        [Range(0f, 360f)] public float blockArcDegrees = 120f;
        [Range(0f, 1f)] public float chipDamageFraction = 0f;
        [Tooltip("Hits coming from beyond this angle around the defender's forward count as side/back.")]
        [Range(0f, 180f)] public float frontalArcDegrees = 120f;

        [Header("Teams")]
        [Tooltip("Hits from an attacker with the same team id are ignored. 0 = player, 1 = enemies.")]
        public int teamId;

        /// <summary>Raised after any hit is resolved: (hurtbox, hit, outcome). Use for VFX/SFX/hit counters.</summary>
        public event Action<Hurtbox, HitInfo, HitOutcome> HitResolved;
        /// <summary>Global event for all hurtboxes, e.g. hit markers or encounter counters.</summary>
        public static event Action<Hurtbox, HitInfo, HitOutcome> AnyHitResolved;
        /// <summary>Forwarded dodge i-frame events (from Engy's controller).</summary>
        public event Action DodgeIFramesBegan;
        public event Action DodgeIFramesEnded;

        IDamageable _damageable;
        CombatController _localCombat;
        IWeaknessProfile _weakness;
        IDodgeIFrameEvents _dodgeSource;
        bool _dodgeIFrames;

        public IDamageable Damageable => _damageable;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Read-only snapshot of the last non-ignored hit, for the development overlay.</summary>
        public DebugHitDetails LastDebugHit { get; private set; }
        float _debugDamage, _debugPoise, _debugWeakness, _debugPoiseWeakness;

        void ApplyResolvedDamage(DamageInfo info)
        {
            _debugDamage += info.amount;
            _damageable.TakeDamage(info);
        }
#else
        void ApplyResolvedDamage(DamageInfo info) { _damageable.TakeDamage(info); }
#endif
        public int TeamId => teamId;
        public bool DodgeIFramesActive => _dodgeIFrames;

        void Awake()
        {
            GameObject owner = damageableSource != null ? damageableSource.gameObject : gameObject;
            _damageable = damageableSource as IDamageable;
            if (_damageable == null) _damageable = owner.GetComponentInParent<IDamageable>();
            if (_damageable == null) _damageable = owner.GetComponentInChildren<IDamageable>();
            if (poise == null) poise = GetComponentInParent<PoiseComponent>();
            _localCombat = defender != null ? defender : GetComponentInParent<CombatController>();
            _weakness = weaknessSource as IWeaknessProfile;
            if (_weakness == null) _weakness = GetComponentInParent<IWeaknessProfile>();
            _dodgeSource = dodgeIFrameSource as IDodgeIFrameEvents;
            if (_dodgeSource == null)
            {
                MonoBehaviour[] candidates = GetComponentsInParent<MonoBehaviour>(true);
                for (int i = 0; i < candidates.Length; i++)
                {
                    IDodgeIFrameEvents d = candidates[i] as IDodgeIFrameEvents;
                    if (candidates[i] != (MonoBehaviour)this && d != null) { _dodgeSource = d; break; }
                }
            }
            if (_damageable == null)
                Debug.LogWarning("[Combat] Hurtbox on " + name + " found no Core.IDamageable. Hits will not reduce health until Michael's Health is wired.", this);
        }

        void OnEnable()
        {
            if (_dodgeSource != null)
            {
                _dodgeSource.DodgeIFramesBegan += NotifyDodgeIFramesBegan;
                _dodgeSource.DodgeIFramesEnded += NotifyDodgeIFramesEnded;
            }
        }

        void OnDisable()
        {
            if (_dodgeSource != null)
            {
                _dodgeSource.DodgeIFramesBegan -= NotifyDodgeIFramesBegan;
                _dodgeSource.DodgeIFramesEnded -= NotifyDodgeIFramesEnded;
            }
        }

        /// <summary>Call from an adapter on Engy's dodge i-frame begin event.</summary>
        public void NotifyDodgeIFramesBegan()
        {
            if (_dodgeIFrames) return;
            _dodgeIFrames = true;
            DodgeIFramesBegan?.Invoke();
        }

        /// <summary>Call from an adapter on Engy's dodge i-frame end event.</summary>
        public void NotifyDodgeIFramesEnded()
        {
            if (!_dodgeIFrames) return;
            _dodgeIFrames = false;
            DodgeIFramesEnded?.Invoke();
        }

        /// <summary>Called by hitboxes and arrows. Returns what happened so the attacker can react.</summary>
        public HitOutcome ReceiveHit(in HitInfo hit)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            CombatState before = _localCombat != null ? _localCombat.State : CombatState.Idle;
            float beforeFrame = _localCombat != null ? _localCombat.StateFrame : 0f;
            _debugDamage = 0f;
            _debugPoise = 0f;
            _debugWeakness = _weakness != null ? _weakness.GetDamageMultiplier(hit.Weapon) : 1f;
            _debugPoiseWeakness = _weakness != null ? _weakness.GetPoiseMultiplier(hit.Weapon) : 1f;
#endif
            HitOutcome outcome = Resolve(hit);
            if (outcome != HitOutcome.Ignored)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                LastDebugHit = new DebugHitDetails
                {
                    Damage = _debugDamage,
                    PoiseDamage = _debugPoise,
                    WeaknessMultiplier = _debugWeakness,
                    PoiseWeaknessMultiplier = _debugPoiseWeakness,
                    DefenderState = before,
                    DefenderFrame = beforeFrame
                };
#endif
                HitResolved?.Invoke(this, hit, outcome);
                AnyHitResolved?.Invoke(this, hit, outcome);
            }
            return outcome;
        }

        HitOutcome Resolve(in HitInfo hit)
        {
            if (_damageable != null && _damageable.IsDead) return HitOutcome.Ignored;

            // Dodge i-frames (owned by Engy's controller + Michael's Health). Health would ignore the damage
            // anyway; skipping here also avoids parry/poise side effects during a dodge.
            if (_dodgeIFrames) return HitOutcome.Dodged;

            // Parry. Arrows can never be parried, whoever fired them; the defender must dodge.
            if (_localCombat != null && hit.Parryable && !hit.Unblockable && hit.Type != DamageType.Arrow)
            {
                bool perfect;
                if (_localCombat.TryParryIncoming(hit, out perfect))
                    return perfect ? HitOutcome.PerfectParried : HitOutcome.Parried;
            }

            float damageMul = _weakness != null ? _weakness.GetDamageMultiplier(hit.Weapon) : 1f;
            float poiseMul = _weakness != null ? _weakness.GetPoiseMultiplier(hit.Weapon) : 1f;
            bool guardBroken = false;
            float amount = hit.Amount * damageMul;
            bool frontal = IsWithinArc(hit, frontalArcDegrees);

            // Side/back attacks bypass the guard when the weakness profile allows it.
            bool sideBypass = _weakness != null && _weakness.AttacksFromSideOrBackBypassGuard && !frontal;

            if (canBlock && isBlocking && !hit.Unblockable && !sideBypass && IsWithinArc(hit, blockArcDegrees))
            {
                bool canBreak = hit.BreaksGuard &&
                    (_weakness == null || !_weakness.HasGuardBreakRestriction || _weakness.GuardBreakWeapon == hit.Weapon);
                if (canBreak)
                {
                    guardBroken = true;
                    amount *= 0.5f;
                    isBlocking = false;
                    if (poise != null) poise.BreakGuard(in hit);
                }
                else
                {
                    float chip = amount * chipDamageFraction;
                    if (chip > 0f && _damageable != null)
                    {
                        DamageInfo chipHit = hit.Damage;
                        chipHit.amount = chip;
                        ApplyResolvedDamage(chipHit);
                    }
                    return HitOutcome.Blocked;
                }
            }

            // Damage order: base damage * weapon weakness; then * 0.5 if this hit breaks a guard,
            // or * guardBrokenDamageMultiplier only for later hits during an existing guard-broken window.
            // The breaking hit itself never receives the guard-broken bonus.
            if (!guardBroken && poise != null && poise.IsGuardBroken) amount *= poise.guardBrokenDamageMultiplier;

            if (poise != null && !guardBroken)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (hit.PoiseDamage * poiseMul > 0f && !poise.IsStaggered && !poise.IsGuardBroken)
                    _debugPoise = hit.PoiseDamage * poiseMul;
#endif
                poise.ApplyPoiseDamage(hit.PoiseDamage * poiseMul, in hit);
            }

            if (_damageable == null) return guardBroken ? HitOutcome.GuardBroken : HitOutcome.Damaged;

            DamageInfo applied = hit.Damage;
            applied.amount = amount;
            ApplyResolvedDamage(applied);
            if (_damageable.IsDead) return HitOutcome.Killed;
            return guardBroken ? HitOutcome.GuardBroken : HitOutcome.Damaged;
        }

        bool IsWithinArc(in HitInfo hit, float arcDegrees)
        {
            // Hit direction points from attacker to victim; a frontal hit comes against the defender's forward.
            Vector3 toAttacker = -hit.Direction;
            toAttacker.y = 0f;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (toAttacker.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(fwd, toAttacker) <= arcDegrees * 0.5f;
        }
    }
}

#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace ClankerStudios.DarkPaladin.Combat
{
    public struct DebugHitDetails
    {
        /// <summary>Resolved damage sent to Health. Health may still ignore it, e.g. during invulnerability.</summary>
        public float Damage;
        public float PoiseDamage;
        public float WeaknessMultiplier;
        public float PoiseWeaknessMultiplier;
        public CombatState DefenderState;
        public float DefenderFrame;
    }
}
#endif
