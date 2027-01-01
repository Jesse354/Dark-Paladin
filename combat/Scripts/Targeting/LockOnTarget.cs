using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Marks an object as lock-on capable. Put it on enemies (or a child). The optional damageable
    /// is used to drop dead targets.
    /// </summary>
    public class LockOnTarget : MonoBehaviour
    {
        [Tooltip("Point the camera/aim should focus, e.g. chest. Empty = this transform + 1.2 m up.")]
        public Transform aimPoint;
        public bool lockable = true;

        IDamageable _damageable;

        public Vector3 AimPosition => aimPoint != null ? aimPoint.position : transform.position + Vector3.up * 1.2f;
        public bool IsAlive => _damageable == null || !_damageable.IsDead;

        void Awake()
        {
            _damageable = GetComponentInParent<IDamageable>();
        }
    }
}
