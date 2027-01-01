using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Holds the three bound weapons and handles switching. Switching takes switchFrames:
    /// first the current weapon dismisses, then the new one is summoned. VFX subscribe to the
    /// dismiss/summon events; this component never spawns effects itself (capped effects live in VFX).
    /// </summary>
    [DisallowMultipleComponent]
    public class WeaponLoadout : MonoBehaviour
    {
        [Header("Weapons")]
        public WeaponDefinition sword;
        public WeaponDefinition axe;
        public WeaponDefinition bowWeapon;
        public BowDefinition bow;
        public WeaponKind startingWeapon = WeaponKind.Sword;

        [Header("Switch timing (frames at 60 fps)")]
        public int switchFrames = 24;
        [Tooltip("Frame within the switch at which the old weapon is gone and the new one starts forming.")]
        public int swapAtFrame = 10;

        [Header("Availability (unlock axe/bow in the Hall of worship, proposal)")]
        public bool swordUnlocked = true;
        public bool axeUnlocked = true;
        public bool bowUnlocked = true;

        /// <summary>Old weapon starts dissolving. Argument: weapon being dismissed.</summary>
        public event Action<WeaponKind> WeaponDismissed;
        /// <summary>New weapon starts forming in hand. Argument: weapon being summoned.</summary>
        public event Action<WeaponKind> WeaponSummoned;
        /// <summary>Switch completed; argument: new current weapon.</summary>
        public event Action<WeaponKind> WeaponChanged;
        /// <summary>All bound weapons fizzle out (locked ending).</summary>
        public event Action WeaponsFizzled;

        public WeaponKind Current { get; private set; }
        public WeaponKind Pending { get; private set; }
        public bool IsSwitching { get; private set; }
        public bool AllDismissed { get; private set; }
        float _switchFrame;
        bool _swapped;

        public WeaponDefinition CurrentDefinition => GetDefinition(Current);

        /// <summary>Rig socket for the weapon in hand: Hand_Prop_R for sword/axe, Hand_Prop_L for bow (from WeaponDefinition).</summary>
        public string CurrentHandSocket => CurrentDefinition != null ? CurrentDefinition.handSocket : "Hand_Prop_R";

        void Awake()
        {
            Current = startingWeapon;
            Pending = startingWeapon;
        }

        void Start()
        {
            if (!AllDismissed) WeaponSummoned?.Invoke(Current);
        }

        public WeaponDefinition GetDefinition(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Axe: return axe;
                case WeaponKind.Bow: return bowWeapon;
                default: return sword;
            }
        }

        public bool IsUnlocked(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Axe: return axeUnlocked;
                case WeaponKind.Bow: return bowUnlocked;
                default: return swordUnlocked;
            }
        }

        /// <summary>Starts a switch. Returns false if not possible.</summary>
        public bool RequestSwitch(WeaponKind kind)
        {
            if (IsSwitching || AllDismissed || kind == Current || !IsUnlocked(kind)) return false;
            if (GetDefinition(kind) == null) return false;
            Pending = kind;
            IsSwitching = true;
            _switchFrame = 0f;
            _swapped = false;
            WeaponDismissed?.Invoke(Current);
            return true;
        }

        public bool RequestCycle(int direction)
        {
            if (direction == 0) return false;
            int step = direction > 0 ? 1 : -1;
            for (int i = 1; i <= 2; i++)
            {
                WeaponKind candidate = (WeaponKind)(((int)Current + step * i + 3) % 3);
                if (IsUnlocked(candidate) && GetDefinition(candidate) != null) return RequestSwitch(candidate);
            }
            return false;
        }

        /// <summary>Advances the switch. Returns true when the switch finishes this tick.</summary>
        public bool TickSwitch(float deltaFrames)
        {
            if (!IsSwitching) return false;
            _switchFrame += deltaFrames;
            if (!_swapped && _switchFrame >= swapAtFrame)
            {
                _swapped = true;
                Current = Pending;
                WeaponSummoned?.Invoke(Current);
            }
            if (_switchFrame >= switchFrames)
            {
                IsSwitching = false;
                WeaponChanged?.Invoke(Current);
                return true;
            }
            return false;
        }

        public float SwitchProgress => IsSwitching ? Mathf.Clamp01(_switchFrame / Mathf.Max(1, switchFrames)) : 1f;

        /// <summary>Ending: the bound weapons fizzle out. Combat should be disabled by the caller.</summary>
        public void DismissAll()
        {
            if (AllDismissed) return;
            AllDismissed = true;
            IsSwitching = false;
            WeaponDismissed?.Invoke(Current);
            WeaponsFizzled?.Invoke();
        }
    }
}
