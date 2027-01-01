// Stubs of contracts owned by other team members, for compile-checking only. NOT shipped.
using System;
using UnityEngine;
namespace ClankerStudios.DarkPaladin.Core
{
    public struct DamageInfo
    {
        public float amount;
        public GameObject source;
        public Vector3 hitPoint;
        public Vector3 hitDirection;
    }
    public interface IDamageable
    {
        void TakeDamage(DamageInfo info);
        bool IsDead { get; }
    }
}
namespace ClankerStudios.DarkPaladin.Combat
{
    public interface ILockOnTarget
    {
        Transform TargetTransform { get; }
        Vector3 AimPoint { get; }
        bool IsValid { get; }
    }
    public sealed class LockOnSystem : MonoBehaviour
    {
        public ILockOnTarget CurrentTarget => null;
        public bool IsLockedOn => false;
        public event Action<ILockOnTarget> TargetChanged;
    }
}
