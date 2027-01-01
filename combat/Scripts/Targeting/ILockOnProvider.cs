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
    }

    /// <summary>
    /// Adapts Engy's LockOnSystem (CurrentTarget, IsLockedOn, TargetChanged; targets implement ILockOnTarget
    /// with TargetTransform, AimPoint, IsValid). Assumes those names as they exist in engy-unity on Dec 31.
    /// </summary>
    [DisallowMultipleComponent]
    public class LockOnSystemAdapter : MonoBehaviour, ILockOnProvider
    {
        [Tooltip("Engy's LockOnSystem. Empty = GetComponent on this object once in Awake.")]
        public LockOnSystem lockOnSystem;

        public event Action LockOnChanged;

        void Awake()
        {
            if (lockOnSystem == null) lockOnSystem = GetComponent<LockOnSystem>();
        }

        void OnEnable()
        {
            if (lockOnSystem != null) lockOnSystem.TargetChanged += OnTargetChanged;
        }

        void OnDisable()
        {
            if (lockOnSystem != null) lockOnSystem.TargetChanged -= OnTargetChanged;
        }

        void OnTargetChanged(ILockOnTarget target) => LockOnChanged?.Invoke();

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
