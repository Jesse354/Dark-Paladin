using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Holds up to 4 ability slots, ticks cooldowns and running abilities, checks resource and combat state.
    /// Ships with no abilities assigned. Event-driven notifications for UI.
    /// </summary>
    [DisallowMultipleComponent]
    public class AbilityRunner : MonoBehaviour, IAbilityContext
    {
        public const int SlotCount = 4;

        [Tooltip("Optional. Leave empty until Jesse decides the paladin's powers.")]
        public AbilityDefinition[] slots = new AbilityDefinition[SlotCount];
        public CombatController combat;
        public WeaponLoadout loadout;
        [Tooltip("Component implementing ILockOnProvider (LockOnSystemAdapter). Optional.")]
        public MonoBehaviour lockOnProvider;
        ILockOnProvider lockOn;
        [Tooltip("Optional component implementing IAbilityResource. Empty = abilities cost nothing.")]
        public MonoBehaviour resourceProvider;
        public Animator animator;

        /// <summary>(slot, ability) when activated.</summary>
        public event Action<int, AbilityDefinition> AbilityActivated;
        /// <summary>(slot, remaining cooldown seconds) when cooldown changes; raised on activate and when it reaches 0.</summary>
        public event Action<int, float> CooldownChanged;

        readonly AbilityInstance[] _instances = new AbilityInstance[SlotCount];
        readonly float[] _cooldowns = new float[SlotCount];
        readonly bool[] _wasCooling = new bool[SlotCount];
        IAbilityResource _resource;
        float _actionLock;

        public GameObject Owner => gameObject;
        public Transform OwnerTransform => transform;
        public CombatState CurrentState => combat != null ? combat.State : CombatState.Idle;
        public Transform CurrentTarget => lockOn != null && lockOn.IsLockedOn ? lockOn.CurrentTargetTransform : null;
        public WeaponKind CurrentWeapon => loadout != null ? loadout.Current : WeaponKind.Sword;

        void Awake()
        {
            if (combat == null) combat = GetComponent<CombatController>();
            if (loadout == null) loadout = GetComponent<WeaponLoadout>();
            lockOn = lockOnProvider as ILockOnProvider;
            if (lockOn == null) lockOn = GetComponent<ILockOnProvider>();
            _resource = resourceProvider as IAbilityResource;
            for (int i = 0; i < SlotCount; i++) RebuildSlot(i);
        }

        public void SetSlot(int slot, AbilityDefinition def)
        {
            if (slot < 0 || slot >= SlotCount) return;
            if (slots == null || slots.Length < SlotCount) slots = new AbilityDefinition[SlotCount];
            slots[slot] = def;
            _cooldowns[slot] = 0f;
            RebuildSlot(slot);
        }

        void RebuildSlot(int slot)
        {
            AbilityDefinition def = slots != null && slot < slots.Length ? slots[slot] : null;
            _instances[slot] = def != null ? def.CreateInstance(this) : null;
        }

        public float GetCooldown(int slot) => slot >= 0 && slot < SlotCount ? _cooldowns[slot] : 0f;

        public bool TryActivate(int slot)
        {
            if (slot < 0 || slot >= SlotCount) return false;
            AbilityInstance inst = _instances[slot];
            AbilityDefinition def = slots != null && slot < slots.Length ? slots[slot] : null;
            if (inst == null || def == null) return false;
            if (_cooldowns[slot] > 0f) return false;
            if (combat != null && combat.State == CombatState.Disabled) return false;
            if (def.requiresIdle && CurrentState != CombatState.Idle) return false;
            if (_resource != null && !_resource.CanAfford(def.resourceCost)) return false;
            if (!inst.CanActivate()) return false;

            if (_resource != null && def.resourceCost > 0f) _resource.Spend(def.resourceCost);
            inst.Activate();
            _cooldowns[slot] = def.cooldownSeconds;
            _wasCooling[slot] = def.cooldownSeconds > 0f;
            if (animator != null && !string.IsNullOrEmpty(def.animatorTrigger)) animator.SetTrigger(def.animatorTrigger);
            AbilityActivated?.Invoke(slot, def);
            CooldownChanged?.Invoke(slot, _cooldowns[slot]);
            return true;
        }

        public bool RequestActionLock(float seconds)
        {
            if (combat == null) return false;
            if (CurrentState != CombatState.Idle) return false;
            _actionLock = Mathf.Max(_actionLock, seconds);
            combat.SetExternalActionLock(true);
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < SlotCount; i++)
            {
                if (_cooldowns[i] > 0f)
                {
                    _cooldowns[i] -= dt;
                    if (_cooldowns[i] <= 0f)
                    {
                        _cooldowns[i] = 0f;
                        if (_wasCooling[i]) { _wasCooling[i] = false; CooldownChanged?.Invoke(i, 0f); }
                    }
                }
                AbilityInstance inst = _instances[i];
                if (inst != null && inst.IsRunning) inst.Tick(dt);
            }

            if (_actionLock > 0f)
            {
                _actionLock -= dt;
                if (_actionLock <= 0f && combat != null) combat.SetExternalActionLock(false);
            }
        }

        public void CancelAll()
        {
            for (int i = 0; i < SlotCount; i++)
                if (_instances[i] != null && _instances[i].IsRunning) _instances[i].Cancel();
            if (_actionLock > 0f && combat != null) combat.SetExternalActionLock(false);
            _actionLock = 0f;
        }
    }
}
