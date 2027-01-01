using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Thin read-only view of lock-on for combat. Engy owns lock-on (selection, switching, camera) in LockOnSystem.
    /// Combat only reads the current target for facing, attack tracking and bow aim assist.
    /// If Engy's signatures change, only LockOnSystemAdapter needs to change.
    /// </summary>
    public interface ILockOnProvider
    {
        bool IsLockedOn { get; }
        /// <summary>Root transform of the locked target, or null.</summary>
        Transform CurrentTargetTransform { get; }
        /// <summary>World point to aim at on the locked target.</summary>
        Vector3 CurrentAimPoint { get; }
        /// <summary>Raised when the locked target changes, including to null.</summary>
        event Action LockOnChanged;
        /// <summary>Forwards Engy's LockOnSystem.TargetChanged as-is. Argument is the new target, or null.</summary>
        event Action<ILockOnTarget> TargetChanged;
    }

    /// <summary>
    /// Adapts Engy's LockOnSystem (CurrentTarget, IsLockedOn, TargetChanged; targets implement ILockOnTarget
    /// with TargetTransform, AimPoint, IsValid). Matches Engy's LockOnSystem in engy-unity; TargetChanged is Action<ILockOnTarget> on both sides.
    /// </summary>
    [DisallowMultipleComponent]
    public class LockOnSystemAdapter : MonoBehaviour, ILockOnProvider
    {
        [Tooltip("Engy's LockOnSystem. Empty = search this object and parents once in Awake.")]
        public LockOnSystem lockOnSystem;

        public event Action LockOnChanged;
        public event Action<ILockOnTarget> TargetChanged;

        void Awake()
        {
            if (lockOnSystem == null) lockOnSystem = GetComponentInParent<LockOnSystem>();
        }

        void OnEnable()
        {
            if (lockOnSystem != null) lockOnSystem.TargetChanged += OnTargetChanged;
        }

        void OnDisable()
        {
            if (lockOnSystem != null) lockOnSystem.TargetChanged -= OnTargetChanged;
        }

        void OnTargetChanged(ILockOnTarget target)
        {
            LockOnChanged?.Invoke();
            TargetChanged?.Invoke(target);
        }

        public bool IsLockedOn => lockOnSystem != null && lockOnSystem.IsLockedOn && lockOnSystem.CurrentTarget != null
                                  && lockOnSystem.CurrentTarget.IsValid;

        public Transform CurrentTargetTransform
        {
            get
            {
                if (!IsLockedOn) return null;
                return lockOnSystem.CurrentTarget.TargetTransform;
            }
        }

        public Vector3 CurrentAimPoint
        {
            get
            {
                if (!IsLockedOn) return transform.position + transform.forward * 5f;
                return lockOnSystem.CurrentTarget.AimPoint;
            }
        }
    }
}
