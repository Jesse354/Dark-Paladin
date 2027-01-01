using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Poise and stagger, usable by enemies and the paladin. Poise is separate from health:
    /// hits drain poise; at 0 the owner staggers. Poise regenerates after a delay without hits.
    /// Event-driven: listeners subscribe to Staggered / Recovered / PoiseChanged instead of polling.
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

        public event Action<PoiseComponent> Staggered;
        public event Action<PoiseComponent> GuardBroken;
        public event Action<PoiseComponent> Recovered;
        public event Action<float, float> PoiseChanged; // current, max

        public float CurrentPoise { get; private set; }
        public bool IsStaggered { get; private set; }
        public bool IsGuardBroken { get; private set; }
        /// <summary>Set by the attack state while a hyper-armour attack is running.</summary>
        public bool HyperArmor { get; set; }

        float _sinceHit;
        float _stateTimer;     // remaining stagger / guard-broken time
        float _immunityTimer;
        bool _pendingStagger;  // poise broke during hyper armour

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
                    Recovered?.Invoke(this);
                }
                return;
            }

            if (_immunityTimer > 0f) _immunityTimer -= dt;

            if (_pendingStagger && !HyperArmor)
            {
                _pendingStagger = false;
                BeginStagger(staggerFrames);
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

        /// <summary>Applies poise damage. Returns true if this caused a stagger.</summary>
        public bool ApplyPoiseDamage(float amount)
        {
            if (amount <= 0f || IsStaggered || IsGuardBroken) return false;
            _sinceHit = 0f;
            CurrentPoise = Mathf.Max(0f, CurrentPoise - amount);
            PoiseChanged?.Invoke(CurrentPoise, maxPoise);

            if (CurrentPoise > 0f || _immunityTimer > 0f) return false;
            if (HyperArmor) { _pendingStagger = true; return false; }
            BeginStagger(staggerFrames);
            return true;
        }

        /// <summary>Forces a guard-broken state (axe guard break against a blocking enemy).</summary>
        public void BreakGuard()
        {
            IsStaggered = false;
            IsGuardBroken = true;
            _pendingStagger = false;
            _stateTimer = CombatTime.FramesToSeconds(guardBrokenFrames);
            GuardBroken?.Invoke(this);
        }

        /// <summary>Forces a stagger of a given length in frames (e.g. perfect parry punish).</summary>
        public void ForceStagger(int frames) => BeginStagger(frames);

        public void ResetPoise()
        {
            CurrentPoise = maxPoise;
            IsStaggered = false;
            IsGuardBroken = false;
            _pendingStagger = false;
            PoiseChanged?.Invoke(CurrentPoise, maxPoise);
        }

        void BeginStagger(int frames)
        {
            IsStaggered = true;
            _stateTimer = CombatTime.FramesToSeconds(frames);
            Staggered?.Invoke(this);
        }
    }
}
