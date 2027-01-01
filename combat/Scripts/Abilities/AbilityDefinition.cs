using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Resource an ability spends (e.g. a future meter). Implemented by whatever system owns the resource.
    /// </summary>
    public interface IAbilityResource
    {
        bool CanAfford(float cost);
        void Spend(float cost);
    }

    /// <summary>
    /// Services an ability may use. Implemented by AbilityRunner. Keeps abilities independent of concrete components.
    /// </summary>
    public interface IAbilityContext
    {
        GameObject Owner { get; }
        Transform OwnerTransform { get; }
        CombatState CurrentState { get; }
        LockOnTarget CurrentTarget { get; }
        WeaponKind CurrentWeapon { get; }
        /// <summary>Ask combat to hold the paladin in place for a duration (seconds). Returns false if not allowed now.</summary>
        bool RequestActionLock(float seconds);
    }

    /// <summary>
    /// Base class for paladin powers. NO concrete powers are defined: Jesse decides the paladin's powers later.
    /// Each future power is a subclass that overrides CreateInstance and implements its own AbilityInstance.
    /// </summary>
    public abstract class AbilityDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string abilityId = "";
        public string displayName = "";

        [Header("Cost")]
        [Min(0f)] public float cooldownSeconds = 5f;
        [Min(0f)] public float resourceCost = 0f;

        [Header("Rules")]
        [Tooltip("If true, the ability can only start from Idle (not mid-attack, dodge, stagger...).")]
        public bool requiresIdle = true;
        [Tooltip("Animator trigger to fire on activation. Empty = none.")]
        public string animatorTrigger = "";

        /// <summary>Create the per-owner runtime state. Called once per slot assignment.</summary>
        public abstract AbilityInstance CreateInstance(IAbilityContext context);
    }

    /// <summary>Runtime state of one ability on one owner.</summary>
    public abstract class AbilityInstance
    {
        protected readonly AbilityDefinition Definition;
        protected readonly IAbilityContext Context;

        protected AbilityInstance(AbilityDefinition definition, IAbilityContext context)
        {
            Definition = definition;
            Context = context;
        }

        /// <summary>Extra activation conditions beyond cooldown/resource/state.</summary>
        public virtual bool CanActivate() => true;
        /// <summary>Called when the ability is activated.</summary>
        public abstract void Activate();
        /// <summary>Called every frame while the ability is running (optional).</summary>
        public virtual void Tick(float deltaTime) { }
        /// <summary>Called when the runner cancels the ability (stagger, cutscene).</summary>
        public virtual void Cancel() { }
        public virtual bool IsRunning => false;
    }
}
