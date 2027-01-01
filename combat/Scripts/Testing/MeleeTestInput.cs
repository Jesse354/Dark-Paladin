using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Development-only sword and axe controls for the first Unity session.
    /// Parry is F because Engy's controller uses Q for lock-on.
    /// </summary>
    [DisallowMultipleComponent]
    public class MeleeTestInput : MonoBehaviour, ICombatInput
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        MeleeTestButton _light, _heavy, _parry, _sword, _axe, _w, _a, _s, _d;
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.InputAction _gamepadMove;
#endif

        void OnEnable()
        {
            _light = new MeleeTestButton("TestLight", KeyCode.Mouse0, "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            _heavy = new MeleeTestButton("TestHeavy", KeyCode.Mouse1, "<Mouse>/rightButton", "<Gamepad>/buttonNorth");
            _parry = new MeleeTestButton("TestParry", KeyCode.F, "<Keyboard>/f", "<Gamepad>/leftShoulder");
            _sword = new MeleeTestButton("TestSword", KeyCode.Alpha1, "<Keyboard>/1");
            _axe = new MeleeTestButton("TestAxe", KeyCode.Alpha2, "<Keyboard>/2");
            _w = new MeleeTestButton("TestForward", KeyCode.W, "<Keyboard>/w", "<Keyboard>/upArrow");
            _a = new MeleeTestButton("TestLeft", KeyCode.A, "<Keyboard>/a", "<Keyboard>/leftArrow");
            _s = new MeleeTestButton("TestBack", KeyCode.S, "<Keyboard>/s", "<Keyboard>/downArrow");
            _d = new MeleeTestButton("TestRight", KeyCode.D, "<Keyboard>/d", "<Keyboard>/rightArrow");
#if ENABLE_INPUT_SYSTEM
            _gamepadMove = new UnityEngine.InputSystem.InputAction("TestGamepadMove", UnityEngine.InputSystem.InputActionType.Value);
            _gamepadMove.AddBinding("<Gamepad>/leftStick");
            _gamepadMove.Enable();
#endif
            CombatController c = GetComponent<CombatController>();
            if (c != null && (c.inputProvider == null || c.inputProvider == this))
            {
                c.inputProvider = this;
                c.SetInput(this);
            }
        }

        void OnDisable()
        {
            MeleeTestButton[] buttons = { _light, _heavy, _parry, _sword, _axe, _w, _a, _s, _d };
            for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) buttons[i].Dispose();
            _light = _heavy = _parry = _sword = _axe = _w = _a = _s = _d = null;
#if ENABLE_INPUT_SYSTEM
            if (_gamepadMove != null)
            {
                _gamepadMove.Disable();
                _gamepadMove.Dispose();
                _gamepadMove = null;
            }
#endif
        }

        static bool P(MeleeTestButton b) { return b != null && b.Pressed; }
        static bool H(MeleeTestButton b) { return b != null && b.Held; }

        public Vector2 Move
        {
            get
            {
                float x = (H(_d) ? 1f : 0f) - (H(_a) ? 1f : 0f);
                float y = (H(_w) ? 1f : 0f) - (H(_s) ? 1f : 0f);
#if ENABLE_INPUT_SYSTEM
                if (_gamepadMove != null && x == 0f && y == 0f)
                    return _gamepadMove.ReadValue<Vector2>();
#endif
                if (x != 0f && y != 0f) { x *= 0.70710678f; y *= 0.70710678f; }
                return new Vector2(x, y);
            }
        }

        public bool LightAttackPressed => P(_light);
        public bool HeavyAttackPressed => P(_heavy);
        public bool ParryPressed => P(_parry);
        public int WeaponSlotPressed => P(_sword) ? 0 : (P(_axe) ? 1 : -1);
#else
        public Vector2 Move => Vector2.zero;
        public bool LightAttackPressed => false;
        public bool HeavyAttackPressed => false;
        public bool ParryPressed => false;
        public int WeaponSlotPressed => -1;
#endif
        public bool AimHeld => false;
        public bool FirePressed => false;
        public bool FireReleased => false;
        public int WeaponCycle => 0;
        public bool LockOnPressed => false;
        public int LockOnSwitch => 0;
        public int AbilitySlotPressed => -1;
    }
}
