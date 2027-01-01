using UnityEngine;

namespace ClankerStudios.DarkPaladin.Abilities
{
    /// <summary>
    /// Slot-based ability runner. Slots start empty. No powers are implemented.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbilityController : MonoBehaviour
    {
        [SerializeField] private int slotCount = 4;
        [SerializeField] private AbilityResource resource = new AbilityResource();

        private IAbility[] _slots;
        private float[] _cooldowns;
        private bool[] _active;

        public AbilityResource Resource { get { return resource; } }
        public int SlotCount { get { return _slots != null ? _slots.Length : 0; } }

        private void Awake()
        {
            int n = Mathf.Max(1, slotCount);
            _slots = new IAbility[n];
            _cooldowns = new float[n];
            _active = new bool[n];
            if (resource == null) resource = new AbilityResource();
        }

        public bool Assign(int slot, IAbility ability)
        {
            if (!ValidSlot(slot)) return false;
            if (_active[slot] && _slots[slot] != null) _slots[slot].Cancel(this);
            _active[slot] = false;
            _slots[slot] = ability;
            _cooldowns[slot] = 0f;
            return true;
        }

        public IAbility Get(int slot)
        {
            return ValidSlot(slot) ? _slots[slot] : null;
        }

        public float CooldownRemaining(int slot)
        {
            return ValidSlot(slot) ? _cooldowns[slot] : 0f;
        }

        public bool TryActivate(int slot)
        {
            if (!ValidSlot(slot)) return false;
            IAbility ability = _slots[slot];
            if (ability == null || _active[slot] || _cooldowns[slot] > 0f) return false;
            if (resource != null && !resource.CanSpend(ability.ResourceCost)) return false;
            if (!ability.CanActivate(this)) return false;
            if (resource != null && !resource.TrySpend(ability.ResourceCost)) return false;

            ability.Activate(this);
            _active[slot] = true;
            _cooldowns[slot] = Mathf.Max(0f, ability.Cooldown);
            return true;
        }

        public void Cancel(int slot)
        {
            if (!ValidSlot(slot) || !_active[slot]) return;
            if (_slots[slot] != null) _slots[slot].Cancel(this);
            _active[slot] = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _slots == null) return;
            if (resource != null) resource.Tick(dt);

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_cooldowns[i] > 0f) _cooldowns[i] = Mathf.Max(0f, _cooldowns[i] - dt);
                if (!_active[i] || _slots[i] == null) continue;
                if (!_slots[i].Tick(this, dt)) _active[i] = false;
            }
        }

        private void OnDisable()
        {
            if (_slots == null) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_active[i] && _slots[i] != null) _slots[i].Cancel(this);
                _active[i] = false;
            }
        }

        private bool ValidSlot(int slot)
        {
            return _slots != null && slot >= 0 && slot < _slots.Length;
        }
    }
}
