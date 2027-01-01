using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Poise and stagger, usable by enemies and the paladin. Poise is separate from health:
    /// hits drain poise; at 0 the owner staggers. Poise regenerates after a delay without hits.
    ///
    /// Contract with enemy AI (Cortana): the AI only subscribes to these events:
    ///   Staggered(PoiseComponent self, HitInfo hit)
    ///   GuardBroken(PoiseComponent self, HitInfo hit)
    ///   Parried(PoiseComponent attacker, HitInfo hit)   -- fired on the ATTACKER when its attack is parried
    ///   PoiseRecovered(PoiseComponent self)
    /// </summary>
    [DisallowMultipleComponent]
    public class PoiseComponent : MonoBehaviour
    {
        [Header("Poise")]
        [Min(1f)] public float maxPoise = 40f;
        [Tooltip("Seconds without being hit before poise starts regenerating.")]
        public float regenDelay = 2f;
        public float regenPerSecond = 15f;

        [Header("Stagger (frames at 60 fps)")]
        public int staggerFrames = 45;
        [Tooltip("After a stagger ends, further poise breaks are ignored for this long.")]
        public int staggerImmunityFrames = 30;

        [Header("Guard break (frames at 60 fps)")]
        public int guardBrokenFrames = 90;
        [Tooltip("Damage multiplier while guard broken.")]
        public float guardBrokenDamageMultiplier = 1.25f;

        public event Action<PoiseComponent, HitInfo> Staggered;
        public event Action<PoiseComponent, HitInfo> GuardBroken;
        /// <summary>Fired on this component when this character's attack was parried by the defender.</summary>
        public event Action<PoiseComponent, HitInfo> Parried;
        public event Action<PoiseComponent> PoiseRecovered;
        public event Action<float, float> PoiseChanged; // current, max

        public float CurrentPoise { get; private set; }
        public bool IsStaggered { get; private set; }
        public bool IsGuardBroken { get; private set; }
        /// <summary>Set by the attack state while a hyper-armour attack is running.</summary>
        public bool HyperArmor { get; set; }

        /// <summary>Remaining stagger or guard-break time in 60 fps frames, for debugging.</summary>
        public float RemainingStateFrames => (IsStaggered || IsGuardBroken) ? Mathf.Max(0f, CombatTime.SecondsToFrames(_stateTimer)) : 0f;

        float _sinceHit;
        float _stateTimer;     // remaining stagger / guard-broken time
        float _immunityTimer;
        bool _pendingStagger;  // poise broke during hyper armour
        HitInfo _pendingHit;

        void Awake() { CurrentPoise = maxPoise; }

        void Update()
        {
            float dt = Time.deltaTime;

            if (IsStaggered || IsGuardBroken)
            {
                _stateTimer -= dt;
                if (_stateTimer <= 0f)
                {
                    IsStaggered = false;
                    IsGuardBroken = false;
                    CurrentPoise = maxPoise;
                    _immunityTimer = CombatTime.FramesToSeconds(staggerImmunityFrames);
                    PoiseChanged?.Invoke(CurrentPoise, maxPoise);
                    PoiseRecovered?.Invoke(this);
                }
                return;
            }

            if (_immunityTimer > 0f) _immunityTimer -= dt;

            if (_pendingStagger && !HyperArmor)
            {
                _pendingStagger = false;
                BeginStagger(staggerFrames, _pendingHit);
                return;
            }

            if (CurrentPoise < maxPoise)
            {
                _sinceHit += dt;
                if (_sinceHit >= regenDelay)
                {
                    CurrentPoise = Mathf.Min(maxPoise, CurrentPoise + regenPerSecond * dt);
                    PoiseChanged?.Invoke(CurrentPoise, maxPoise);
                }
            }
        }

        /// <summary>Applies poise damage from a hit. Returns true if this caused a stagger.</summary>
        public bool ApplyPoiseDamage(float amount, in HitInfo hit)
        {
            if (amount <= 0f || IsStaggered || IsGuardBroken) return false;
            _sinceHit = 0f;
            CurrentPoise = Mathf.Max(0f, CurrentPoise - amount);
            PoiseChanged?.Invoke(CurrentPoise, maxPoise);

            if (CurrentPoise > 0f || _immunityTimer > 0f) return false;
            if (HyperArmor) { _pendingStagger = true; _pendingHit = hit; return false; }
            BeginStagger(staggerFrames, hit);
            return true;
        }

        /// <summary>Forces a guard-broken state (axe guard break against a blocking enemy).</summary>
        public void BreakGuard(in HitInfo hit)
        {
            IsStaggered = false;
            IsGuardBroken = true;
            _pendingStagger = false;
            _stateTimer = CombatTime.FramesToSeconds(guardBrokenFrames);
            GuardBroken?.Invoke(this, hit);
        }

        /// <summary>Forces a stagger of a given length in frames (e.g. perfect parry punish).</summary>
        public void ForceStagger(int frames, in HitInfo hit) => BeginStagger(frames, hit);

        /// <summary>Called on the attacker's poise component when its attack was parried.</summary>
        public void NotifyParried(in HitInfo hit, float poiseDamage)
        {
            Parried?.Invoke(this, hit);
            if (poiseDamage > 0f) ApplyPoiseDamage(poiseDamage, in hit);
        }

        /// <summary>
        /// Full reset for checkpoint restore or respawn: full poise, no stagger, no guard break,
        /// all timers and pending stagger cleared, hyper armour off.
        /// Fires no events, so AI and UI do not react as if the character had just recovered.
        /// Safe to call repeatedly and before or after Awake. Subscribers should re-read the state if needed.
        /// </summary>
        public void ResetPoise()
        {
            CurrentPoise = maxPoise;
            IsStaggered = false;
            IsGuardBroken = false;
            HyperArmor = false;
            _pendingStagger = false;
            _pendingHit = default(HitInfo);
            _sinceHit = 0f;
            _stateTimer = 0f;
            _immunityTimer = 0f;
        }

        void BeginStagger(int frames, in HitInfo hit)
        {
            IsStaggered = true;
            _stateTimer = CombatTime.FramesToSeconds(frames);
            Staggered?.Invoke(this, hit);
        }
    }
}
