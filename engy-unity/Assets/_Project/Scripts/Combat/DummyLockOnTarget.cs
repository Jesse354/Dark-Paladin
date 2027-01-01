using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Placeholder lock-on target for the gray test arena.</summary>
    [DisallowMultipleComponent]
    public sealed class DummyLockOnTarget : MonoBehaviour, ILockOnTarget
    {
        [SerializeField] private Vector3 aimOffset = new Vector3(0f, 1f, 0f);
        [SerializeField] private bool valid = true;

        public Transform TargetTransform { get { return transform; } }
        public Vector3 AimPoint { get { return transform.TransformPoint(aimOffset); } }
        public bool IsValid { get { return valid && isActiveAndEnabled; } }

        public void SetValid(bool value) { valid = value; }

        private void OnEnable() { LockOnSystem.Register(this); }
        private void OnDisable() { LockOnSystem.Unregister(this); }
    }
}
