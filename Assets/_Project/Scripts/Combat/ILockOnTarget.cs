using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Contract for anything the player can lock onto. Implemented by enemies (Cortana)
    /// and consumed by combat (Gamma). Owned by Engy; change only by agreement.
    /// </summary>
    public interface ILockOnTarget
    {
        /// <summary>Transform of the target root. May be null if the target was destroyed.</summary>
        Transform TargetTransform { get; }

        /// <summary>World-space point the camera and attacks should aim at (usually chest/center).</summary>
        Vector3 AimPoint { get; }

        /// <summary>False when the target can no longer be locked (dead, despawned, hidden).</summary>
        bool IsValid { get; }
    }
}
