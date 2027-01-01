#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>One development-only button, supporting the Input System and the legacy input manager.</summary>
    public sealed class MeleeTestButton : IDisposable
    {
#if ENABLE_INPUT_SYSTEM
        InputAction _action;

        public MeleeTestButton(string name, KeyCode legacy, params string[] bindings)
        {
            _action = new InputAction(name, InputActionType.Button);
            for (int i = 0; i < bindings.Length; i++) _action.AddBinding(bindings[i]);
            _action.Enable();
            _legacy = legacy;
        }
#else
        public MeleeTestButton(string name, KeyCode legacy, params string[] bindings) { _legacy = legacy; }
#endif
#pragma warning disable 0414, 0169
        KeyCode _legacy;
#pragma warning restore 0414, 0169

        public bool Pressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _action != null && _action.WasPressedThisFrame();
#elif ENABLE_LEGACY_INPUT_MANAGER
                return _legacy != KeyCode.None && Input.GetKeyDown(_legacy);
#else
                return false;
#endif
            }
        }

        public bool Held
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _action != null && _action.IsPressed();
#elif ENABLE_LEGACY_INPUT_MANAGER
                return _legacy != KeyCode.None && Input.GetKey(_legacy);
#else
                return false;
#endif
            }
        }

        public void Dispose()
        {
#if ENABLE_INPUT_SYSTEM
            if (_action != null)
            {
                _action.Disable();
                _action.Dispose();
                _action = null;
            }
#endif
        }
    }
}
#endif
