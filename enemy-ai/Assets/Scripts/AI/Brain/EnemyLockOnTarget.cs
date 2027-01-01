using UnityEngine;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Makes an enemy lock-on capable for Engy's LockOnSystem, using Engy's real
    /// ClankerStudios.DarkPaladin.Combat.ILockOnTarget (TargetTransform, AimPoint, IsValid).
    /// Registers on enable (including spawn/reactivation after a checkpoint reset) and unregisters on disable.
    /// IsValid is false once the enemy is dead, so lock-on drops it and moves to the next target.
    /// AimPoint is a chest-height point: an assigned chest transform, or this transform + chest offset.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/AI/Enemy Lock On Target")]
    public class EnemyLockOnTarget : MonoBehaviour, ILockOnTarget
    {
        [Tooltip("Chest-height transform the camera/aim should focus. Empty = this transform + chestOffset.")]
        [SerializeField] Transform chestPoint;
        [SerializeField] Vector3 chestOffset = new Vector3(0f, 1.3f, 0f);
        [SerializeField] EnemyCombatState combat;
        [SerializeField] EnemyBrain brain;

        public Transform TargetTransform { get { return transform; } }
        public Transform ChestPoint { get { return chestPoint; } }
        public Vector3 AimPoint { get { return chestPoint != null ? chestPoint.position : transform.TransformPoint(chestOffset); } }

        public bool IsValid
        {
            get
            {
                if (!isActiveAndEnabled) return false;
                if (combat != null && !combat.IsAlive) return false;
                if (brain != null && !brain.IsAlive) return false;
                return true;
            }
        }

        void Awake()
        {
            if (combat == null) combat = GetComponentInParent<EnemyCombatState>();
            if (brain == null) brain = GetComponentInParent<EnemyBrain>();
        }

        void OnEnable() { LockOnSystem.Register(this); }
        void OnDisable() { LockOnSystem.Unregister(this); }
    }
}
