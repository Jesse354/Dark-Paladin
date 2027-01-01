using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Lock-on selection. Targets register themselves (OnEnable/OnDisable); no Find calls.
    /// Selection: nearest target that is in view of the camera and within range.
    /// Auto lock: when combat starts (an enemy calls NotifyCombatStarted), lock on if not already locked.
    /// Switch: the other target closest to where the camera is looking (smallest angle from camera forward),
    /// not simply the nearest one (Jesse, Dec 31 2026).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LockOnSystem : MonoBehaviour
    {
        [SerializeField] private float maxDistance = 25f;
        [SerializeField] private float breakDistance = 30f;
        [SerializeField] private float viewHalfAngle = 60f;
        [SerializeField] private int maxCandidates = 64;
        [Tooltip("Lock on automatically when combat starts (Jesse, Dec 31 2026).")]
        [SerializeField] private bool autoLockOnCombatStart = true;

        private static readonly List<ILockOnTarget> Registered = new List<ILockOnTarget>(64);

        private ILockOnTarget[] _candidates;
        private float[] _scores;
        private ILockOnTarget _current;
        private Transform _cameraTransform;

        /// <summary>Currently locked target, or null when not locked on.</summary>
        public ILockOnTarget CurrentTarget { get { return _current; } }

        public bool IsLockedOn { get { return IsUsable(_current); } }

        /// <summary>Raised when the locked target changes, including to null. Argument is the new target.</summary>
        public event Action<ILockOnTarget> TargetChanged;

        public static void Register(ILockOnTarget target)
        {
            if (target == null) return;
            if (!Registered.Contains(target)) Registered.Add(target);
        }

        public static void Unregister(ILockOnTarget target)
        {
            if (target == null) return;
            Registered.Remove(target);
        }

        private static event Action<ILockOnTarget> CombatStartedStatic;

        /// <summary>
        /// Call when an enemy enters combat with the player (e.g. alert to engage). Every active
        /// LockOnSystem that is not already locked acquires a target. Safe to call repeatedly.
        /// <paramref name="source"/> may be null; it is used as a fallback if nothing is in view.
        /// </summary>
        public static void NotifyCombatStarted(ILockOnTarget source)
        {
            Action<ILockOnTarget> h = CombatStartedStatic;
            if (h != null) h(source);
        }

        private void OnEnable() { CombatStartedStatic += HandleCombatStarted; }
        private void OnDisable() { CombatStartedStatic -= HandleCombatStarted; }

        private void HandleCombatStarted(ILockOnTarget source)
        {
            if (!autoLockOnCombatStart || IsLockedOn) return;
            AcquireNearest();
            if (IsLockedOn || !IsUsable(source) || source.TargetTransform == transform) return;
            if (Vector3.Distance(transform.position, source.AimPoint) <= maxDistance) SetTarget(source);
        }

        public static int RegisteredCount { get { return Registered.Count; } }

        private void Awake()
        {
            int cap = Mathf.Max(1, maxCandidates);
            _candidates = new ILockOnTarget[cap];
            _scores = new float[cap];
        }

        public void SetCamera(Transform cameraTransform)
        {
            _cameraTransform = cameraTransform;
        }

        private static bool IsUsable(ILockOnTarget t)
        {
            if (t == null) return false;
            // Destroyed Unity objects compare equal to null through the UnityEngine.Object overload,
            // but interface references do not. Check the transform instead.
            Transform tr = t.TargetTransform;
            if (tr == null) return false;
            return t.IsValid;
        }

        /// <summary>Toggle lock-on. Locks the nearest in-view target, or releases if already locked.</summary>
        public void ToggleLockOn()
        {
            if (IsLockedOn) ClearTarget();
            else AcquireNearest();
        }

        public void AcquireNearest()
        {
            int count = GatherCandidates();
            Transform cam = ResolveCamera();
            Vector3 camPos = cam != null ? cam.position : transform.position;
            Vector3 camFwd = cam != null ? cam.forward : transform.forward;

            for (int i = 0; i < count; i++)
            {
                _scores[i] = LockOnMath.Score(camPos, camFwd, _candidates[i].AimPoint, maxDistance, viewHalfAngle);
            }
            int best = LockOnMath.SelectBest(_scores, count, -1);
            SetTarget(best >= 0 ? _candidates[best] : null);
        }

        /// <summary>
        /// Switch to the other target closest to where the camera is looking. Kept with an int argument
        /// for compatibility; the direction is ignored. If nothing else qualifies, the lock stays put.
        /// </summary>
        public void SwitchTarget(int direction)
        {
            SwitchToLookTarget();
        }

        public void SwitchToLookTarget()
        {
            if (!IsLockedOn)
            {
                AcquireNearest();
                return;
            }

            int count = GatherCandidates();
            Transform cam = ResolveCamera();
            Vector3 camPos = cam != null ? cam.position : transform.position;
            Vector3 camFwd = cam != null ? cam.forward : transform.forward;
            int currentIndex = -1;

            for (int i = 0; i < count; i++)
            {
                if (ReferenceEquals(_candidates[i], _current)) currentIndex = i;
                Vector3 aim = _candidates[i].AimPoint;
                // Range is measured from the player, view from the camera.
                bool inRange = Vector3.Distance(transform.position, aim) <= maxDistance;
                _scores[i] = inRange ? LockOnMath.LookScore(camPos, camFwd, aim, float.MaxValue, viewHalfAngle) : -1f;
            }

            int next = LockOnMath.SelectBest(_scores, count, currentIndex);
            if (next >= 0) SetTarget(_candidates[next]);
        }

        public void ClearTarget()
        {
            SetTarget(null);
        }

        [SerializeField] private bool autoRetargetOnLost = true;

        /// <summary>
        /// Drops the lock if the target became invalid (dead, disabled, destroyed) or moved out of break range.
        /// When auto-retarget is on, tries the nearest remaining in-view target; otherwise clears.
        /// Call once per frame.
        /// </summary>
        public void ValidateCurrent()
        {
            if (_current == null) return;
            bool lost = !IsUsable(_current);
            if (!lost)
            {
                float dist = Vector3.Distance(transform.position, _current.AimPoint);
                lost = dist > breakDistance;
            }
            if (!lost) return;

            SetTarget(null);
            if (autoRetargetOnLost) AcquireNearest();
        }

        private void SetTarget(ILockOnTarget next)
        {
            if (ReferenceEquals(_current, next)) return;
            _current = next;
            Action<ILockOnTarget> handler = TargetChanged;
            if (handler != null) handler(_current);
        }

        private int GatherCandidates()
        {
            int count = 0;
            int cap = _candidates.Length;
            for (int i = 0; i < Registered.Count && count < cap; i++)
            {
                ILockOnTarget t = Registered[i];
                if (!IsUsable(t)) continue;
                if (t.TargetTransform == transform) continue;
                _candidates[count++] = t;
            }
            return count;
        }

        private Transform ResolveCamera()
        {
            if (_cameraTransform != null) return _cameraTransform;
            Camera main = Camera.main; // not a Find call; cached by Unity
            return main != null ? main.transform : null;
        }

        private void OnDestroy()
        {
            _current = null;
            TargetChanged = null;
        }
    }
}
