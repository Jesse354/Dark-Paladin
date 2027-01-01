using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Input abstraction. Engy's controller (or an input adapter component) implements this,
    /// so combat never depends on a specific input system (legacy Input, Input System package, AI).
    /// "Pressed" means went down this frame; "Held" means currently down; "Released" means went up this frame.
    /// Poll once per frame from CombatController; implementations should not allocate.
    /// </summary>
    public interface ICombatInput
    {
        /// <summary>Movement stick/keys in camera space, x = right, y = forward. Magnitude 0..1.</summary>
        Vector2 Move { get; }

        bool LightAttackPressed { get; }
        bool HeavyAttackPressed { get; }
        bool ParryPressed { get; }
        // No dodge input here: Engy's ThirdPersonController reads the dodge button.

        bool AimHeld { get; }
        bool FirePressed { get; }
        bool FireReleased { get; }

        /// <summary>-1, 0 or +1: cycle weapon. Or use WeaponSlotPressed.</summary>
        int WeaponCycle { get; }
        /// <summary>Direct weapon select: 0 sword, 1 axe, 2 bow, -1 none.</summary>
        int WeaponSlotPressed { get; }

        bool LockOnPressed { get; }
        /// <summary>-1, 0 or +1: switch locked target left/right.</summary>
        int LockOnSwitch { get; }

        /// <summary>Ability slot pressed this frame (0..3), or -1. Reserved for Jesse's future powers.</summary>
        int AbilitySlotPressed { get; }
    }

    /// <summary>
    /// Movement/facing bridge to Engy's third-person controller. Combat never moves the Transform directly
    /// when a motor is assigned; it asks the motor, which stays in charge of collision and gravity.
    /// All methods are optional in effect: a missing motor simply means no root motion or facing is applied.
    /// </summary>
    public interface ICombatMotor
    {
        Vector3 Position { get; }
        Vector3 Forward { get; }

        /// <summary>Move by a world-space delta this frame (attack root motion, dodge travel).</summary>
        void ApplyCombatMotion(Vector3 worldDelta);

        /// <summary>Turn toward a world direction, limited by maxDegrees.</summary>
        void FaceDirection(Vector3 worldDirection, float maxDegrees);

        /// <summary>Scales normal locomotion input (0 = locked, 1 = free). Used during attacks, aim and stagger.</summary>
        void SetLocomotionScale(float scale);
    }
}
