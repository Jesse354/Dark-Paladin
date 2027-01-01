// Compile-only mirror of Gamma's ICombatMotor from
// /workspace/dark-paladin/combat/Scripts/Core/ICombatInput.cs
// Lives ONLY under tools/stubs. Not part of Assets. Do not ship.
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    public interface ICombatMotor
    {
        Vector3 Position { get; }
        Vector3 Forward { get; }
        void ApplyCombatMotion(Vector3 worldDelta);
        void FaceDirection(Vector3 worldDirection, float maxDegrees);
        void SetLocomotionScale(float scale);
    }
}
