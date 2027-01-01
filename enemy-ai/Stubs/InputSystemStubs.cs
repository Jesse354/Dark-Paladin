// LOCAL COMPILE-CHECK STUB ONLY. Minimal stand-in for the Unity Input System surface used by
// Engy's PlayerInputActions, so his controller can be compiled alongside the AI. Never copy into Assets.
namespace UnityEngine.InputSystem
{
    public enum InputActionType { Value, Button, PassThrough }

    public class InputControl { public InputDevice device { get { return null; } } }
    public class InputDevice { }
    public class Gamepad : InputDevice { public static System.Collections.Generic.IReadOnlyList<Gamepad> all { get { return new Gamepad[0]; } } public DpadStub dpad { get { return null; } } public Controls.ButtonControl buttonSouth { get { return null; } } public Controls.ButtonControl buttonNorth { get { return null; } } public Controls.ButtonControl buttonEast { get { return null; } } public Controls.ButtonControl buttonWest { get { return null; } } public Controls.ButtonControl leftShoulder { get { return null; } } public Controls.ButtonControl rightShoulder { get { return null; } } public Controls.ButtonControl startButton { get { return null; } } public Controls.ButtonControl selectButton { get { return null; } } public Controls.ButtonControl leftStickButton { get { return null; } } public Controls.ButtonControl rightStickButton { get { return null; } } }

    public class InputAction
    {
        public InputAction(string name, InputActionType type) { }
        public InputAction AddCompositeBinding(string composite) { return this; }
        public InputAction With(string name, string binding) { return this; }
        public InputAction AddBinding(string binding) { return this; }
        public void Enable() { }
        public void Disable() { }
        public T ReadValue<T>() { return default(T); }
        public bool IsPressed() { return false; }
        public bool WasPressedThisFrame() { return false; }
        public bool WasReleasedThisFrame() { return false; }
        public void Dispose() { }
        public InputControl activeControl { get { return null; } }
    }
}
