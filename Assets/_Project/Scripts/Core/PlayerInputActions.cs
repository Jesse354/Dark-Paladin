using UnityEngine;
using UnityEngine.InputSystem;

namespace ClankerStudios.DarkPaladin.Core
{
    /// <summary>
    /// Code-defined Input System actions (no .inputactions asset needed, so nothing
    /// depends on an authored asset). Owned by the player; enable/disable with it.
    /// </summary>
    public sealed class PlayerInputActions
    {
        public readonly InputAction Move;
        public readonly InputAction Look;
        public readonly InputAction Sprint;
        public readonly InputAction Jump;
        public readonly InputAction Dodge;
        public readonly InputAction LockOn;
        public readonly InputAction SwitchTarget;

        private readonly InputAction[] _all;

        public PlayerInputActions()
        {
            Move = new InputAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            Look = new InputAction("Look", InputActionType.Value);
            Look.AddBinding("<Mouse>/delta");
            Look.AddBinding("<Gamepad>/rightStick");

            Sprint = new InputAction("Sprint", InputActionType.Button);
            Sprint.AddBinding("<Keyboard>/leftShift");
            Sprint.AddBinding("<Gamepad>/leftStickPress");

            Jump = new InputAction("Jump", InputActionType.Button);
            Jump.AddBinding("<Keyboard>/space");
            Jump.AddBinding("<Gamepad>/buttonSouth");

            Dodge = new InputAction("Dodge", InputActionType.Button);
            Dodge.AddBinding("<Keyboard>/leftCtrl");
            Dodge.AddBinding("<Gamepad>/buttonEast");

            LockOn = new InputAction("LockOn", InputActionType.Button);
            LockOn.AddBinding("<Keyboard>/q");
            LockOn.AddBinding("<Mouse>/middleButton");
            LockOn.AddBinding("<Gamepad>/rightStickPress");

            SwitchTarget = new InputAction("SwitchTarget", InputActionType.Value);
            SwitchTarget.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/z")
                .With("Positive", "<Keyboard>/x");
            SwitchTarget.AddBinding("<Gamepad>/rightShoulder");

            _all = new InputAction[] { Move, Look, Sprint, Jump, Dodge, LockOn, SwitchTarget };
        }

        public void Enable()
        {
            for (int i = 0; i < _all.Length; i++) _all[i].Enable();
        }

        public void Disable()
        {
            for (int i = 0; i < _all.Length; i++) _all[i].Disable();
        }

        public void Dispose()
        {
            Disable();
            for (int i = 0; i < _all.Length; i++) _all[i].Dispose();
        }
    }
}
