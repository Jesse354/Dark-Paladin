using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Lock-on targeting with fixed buffers (no per-frame allocations, no Find calls).
    /// Camera transform is assigned by Engy's camera rig; if empty, the paladin's own forward is used.
    /// </summary>
    [DisallowMultipleComponent]
    public class LockOnTargeting : MonoBehaviour
    {
        const int MaxCandidates = 32;

        public Transform cameraTransform;
        public LayerMask targetMask = ~0;
        public LayerMask occlusionMask = 0;

        [Header("Ranges (metres)")]
        public float acquireRange = 20f;
        public float loseRange = 25f;
        [Range(10f, 180f)] public float acquireConeDegrees = 70f;
        public float loseSightSeconds = 2f;
        public int switchCooldownFrames = 15;

        [Header("Default")]
        [Tooltip("Proposal: lock on automatically when an enemy is engaged. Jesse to confirm.")]
        public bool autoLockWhenEngaged = true;
        public float autoLockRange = 15f;

        public event Action<LockOnTarget> TargetChanged;

        readonly Collider[] _candidates = new Collider[MaxCandidates];
        readonly LockOnTarget[] _resolved = new LockOnTarget[MaxCandidates];

        LockOnTarget _target;
        float _outOfSight;
        float _switchCooldown;
        bool _playerDisabledAuto;

        public LockOnTarget Current => _target;
        public bool IsLockedOn => _target != null;
        public Vector3 TargetAimPosition => _target != null ? _target.AimPosition : transform.position + transform.forward * 5f;

        Vector3 ViewForward
        {
            get
            {
                Vector3 f = cameraTransform != null ? cameraTransform.forward : transform.forward;
                f.y = 0f;
                return f.sqrMagnitude > 0.0001f ? f.normalized : transform.forward;
            }
        }

        /// <summary>Called by CombatController when the lock-on button is pressed.</summary>
        public void ToggleLockOn()
        {
            if (_target != null)
            {
                _playerDisabledAuto = true;
                SetTarget(null);
            }
            else
            {
                _playerDisabledAuto = false;
                SetTarget(FindBest(acquireRange, null, 0));
            }
        }

        /// <summary>direction: -1 left, +1 right.</summary>
        public void SwitchTarget(int direction)
        {
            if (_target == null || direction == 0 || _switchCooldown > 0f) return;
            LockOnTarget next = FindBest(loseRange, _target, direction);
            if (next != null)
            {
                SetTarget(next);
                _switchCooldown = CombatTime.FramesToSeconds(switchCooldownFrames);
            }
        }

        public void Clear() => SetTarget(null);

        void Update()
        {
            float dt = Time.deltaTime;
            if (_switchCooldown > 0f) _switchCooldown -= dt;

            if (_target != null)
            {
                float dist = Vector3.Distance(transform.position, _target.transform.position);
                bool lost = !_target.lockable || !_target.IsAlive || !_target.gameObject.activeInHierarchy || dist > loseRange;
                if (!lost && occlusionMask != 0)
                {
                    Vector3 from = transform.position + Vector3.up * 1.5f;
                    Vector3 to = _target.AimPosition;
                    if (Physics.Linecast(from, to, occlusionMask, QueryTriggerInteraction.Ignore))
                    {
                        _outOfSight += dt;
                        if (_outOfSight > loseSightSeconds) lost = true;
                    }
                    else _outOfSight = 0f;
                }
                if (lost) SetTarget(null);
                return;
            }

            if (autoLockWhenEngaged && !_playerDisabledAuto)
            {
                LockOnTarget best = FindBest(autoLockRange, null, 0);
                if (best != null) SetTarget(best);
            }
        }

        /// <summary>
        /// Finds the best target. If exclude is set, only considers targets on the given screen side (direction -1/+1).
        /// </summary>
        LockOnTarget FindBest(float range, LockOnTarget exclude, int direction)
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, range, _candidates, targetMask, QueryTriggerInteraction.Collide);
            Vector3 view = ViewForward;
            Vector3 right = Vector3.Cross(Vector3.up, view);
            float currentSide = 0f;
            if (exclude != null)
            {
                Vector3 d = exclude.transform.position - transform.position;
                currentSide = Vector3.Dot(d, right);
            }

            LockOnTarget best = null;
            float bestScore = float.MaxValue;
            int resolvedCount = 0;
            for (int i = 0; i < count; i++)
            {
                Collider c = _candidates[i];
                if (c == null) continue;
                LockOnTarget t = c.GetComponent<LockOnTarget>();
                if (t == null) t = c.GetComponentInParent<LockOnTarget>();
                if (t == null || !t.lockable || !t.IsAlive || t == exclude) continue;
                if (t.transform == transform || t.transform.IsChildOf(transform)) continue;

                bool dup = false;
                for (int r = 0; r < resolvedCount; r++) if (_resolved[r] == t) { dup = true; break; }
                if (dup) continue;
                if (resolvedCount < MaxCandidates) _resolved[resolvedCount++] = t;

                Vector3 to = t.transform.position - transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist < 0.01f || dist > range) continue;
                float angle = Vector3.Angle(view, to);

                if (exclude == null)
                {
                    if (angle > acquireConeDegrees * 0.5f) continue;
                    float score = dist + angle * 0.1f;
                    if (score < bestScore) { bestScore = score; best = t; }
                }
                else
                {
                    float side = Vector3.Dot(to, right);
                    if (direction < 0 && side >= currentSide) continue;
                    if (direction > 0 && side <= currentSide) continue;
                    float score = Mathf.Abs(side - currentSide) + dist * 0.25f;
                    if (score < bestScore) { bestScore = score; best = t; }
                }
            }
            return best;
        }

        void SetTarget(LockOnTarget t)
        {
            if (_target == t) return;
            _target = t;
            _outOfSight = 0f;
            TargetChanged?.Invoke(t);
        }
    }
}
