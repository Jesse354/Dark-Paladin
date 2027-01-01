using UnityEngine;

namespace ClankerStudios.DarkPaladin.Abilities
{
    /// <summary>
    /// Extension point for paladin powers. Jesse decides the actual powers later;
    /// this interface does not define any.
    /// </summary>
    public interface IAbility
    {
        string Id { get; }
        float Cooldown { get; }
        float ResourceCost { get; }
        bool CanActivate(AbilityController owner);
        void Activate(AbilityController owner);
        /// <summary>Optional per-frame tick while the ability is active. Return false to end it.</summary>
        bool Tick(AbilityController owner, float deltaTime);
        void Cancel(AbilityController owner);
    }

    /// <summary>Resource pool stub. Not tied to any designed power.</summary>
    [System.Serializable]
    public sealed class AbilityResource
    {
        [SerializeField] private float max = 100f;
        [SerializeField] private float current = 100f;
        [SerializeField] private float regenPerSecond = 5f;

        public float Max { get { return max; } }
        public float Current { get { return current; } }

        public void Configure(float maxValue, float regen)
        {
            max = Mathf.Max(0f, maxValue);
            current = Mathf.Clamp(current, 0f, max);
            regenPerSecond = Mathf.Max(0f, regen);
        }

        public bool CanSpend(float cost)
        {
            return cost <= 0f || current + 0.0001f >= cost;
        }

        public bool TrySpend(float cost)
        {
            if (!CanSpend(cost)) return false;
            if (cost > 0f) current = Mathf.Max(0f, current - cost);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || regenPerSecond <= 0f) return;
            current = Mathf.Min(max, current + regenPerSecond * deltaTime);
        }

        public void Refill() { current = max; }
    }
}
