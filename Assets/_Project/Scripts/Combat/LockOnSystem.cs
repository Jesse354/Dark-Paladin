using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Lock-on selection. Targets register themselves (OnEnable/OnDisable); no Find calls.
    /// Selection: nearest target that is in view of the camera and within range.
    /// Switch: next eligible target to the left or right of the current one.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LockOnSystem : MonoBehaviour
    {
        [SerializeField] private float maxDistance = 25f;
        [SerializeField] private float breakDistance = 30f;
        [SerializeField] private float viewHalfAngle = 60f;
        [SerializeField] private int maxCandidates = 64;

        private static readonly List<ILockOnTarget> Registered = new List<ILockOnTarget>(64);

        private ILockOnTarget[] _candidates;
        private float[] _scores;
        private float[] _signed;
        private bool[] _eligible;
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

        public static int RegisteredCount { get { return Registered.Count; } }

        private void Awake()
        {
            int cap = Mathf.Max(1, maxCandidates);
            _candidates = new ILockOnTarget[cap];
            _scores = new float[cap];
            _signed = new float[cap];
            _eligible = new bool[cap];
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

        /// <summary>Switch to the next target. direction &gt;= 0 goes right, negative goes left.</summary>
        public void SwitchTarget(int direction)
        {
            if (!IsLockedOn)
            {
                AcquireNearest();
                return;
            }

            int count = GatherCandidates();
            int currentIndex = -1;
            for (int i = 0; i < count; i++)
            {
                if (ReferenceEquals(_candidates[i], _current)) { currentIndex = i; break; }
            }

            Transform cam = ResolveCamera();
            Vector3 camPos = cam != null ? cam.position : transform.position;
            Vector3 camRight = cam != null ? cam.right : transform.right;
            Vector3 currentAim = _current.AimPoint;

            for (int i = 0; i < count; i++)
            {
                Vector3 aim = _candidates[i].AimPoint;
                float dist = Vector3.Distance(transform.position, aim);
                _eligible[i] = dist <= maxDistance;
                Vector3 delta = aim - currentAim;
                _signed[i] = Vector3.Dot(delta, camRight);
                // Use camera-space horizontal offset; fall back to world if degenerate.
                if (camPos == aim) _signed[i] = 0f;
            }

            int next = LockOnMath.SelectSwitch(_signed, _eligible, count, currentIndex, direction);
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
