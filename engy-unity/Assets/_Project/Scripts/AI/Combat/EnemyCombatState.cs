using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Core;
using ClankerStudios.DarkPaladin.Level;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Thin enemy combat state. It does NOT store health (Michael's Health does) and does NOT do
    /// poise, stagger, guard-break or parry math (Gamma's PoiseComponent / Hurtbox do).
    /// It tracks reactions reported through ICombatReactionSource, exposes the guard intent for
    /// Gamma's Hurtbox.isBlocking, reads death from Core.IDamageable, and raises the studio-style
    /// static Damaged/Killed events for HUD/QA by forwarding Health events.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/AI/Enemy Combat State")]
    public class EnemyCombatState : MonoBehaviour
    {
        [SerializeField] EnemyDefinition definition;
        [Tooltip("Michael's Health on this enemy. Empty = found on this object or parents once in Awake.")]
        [SerializeField] Health health;
        [SerializeField] CombatEventAdapter reactions;

        IDamageable damageable;
        bool punishWindow;
        bool guarding;
        bool dead;

        public event Action<EnemyCombatState> PunishWindowOpened;
        public event Action<EnemyCombatState> PunishWindowClosed;
        public event Action<EnemyCombatState, bool> GuardChanged;
        public event Action<EnemyCombatState> Died;
        public event Action<EnemyCombatState> Revived;

        /// <summary>Static, event-driven hooks (studio convention). (state, damage applied)</summary>
        public static event Action<EnemyCombatState, float> Damaged;
        public static event Action<EnemyCombatState> Killed;

        public EnemyDefinition Definition { get { return definition; } }
        public Health Health { get { return health; } }
        public ICombatReactionSource Reactions { get { return reactions; } }
        public bool IsAlive { get { return !dead && (damageable == null || !damageable.IsDead); } }
        /// <summary>True from Staggered/GuardBroken/Parried until PoiseRecovered.</summary>
        public bool InPunishWindow { get { return punishWindow; } }
        public bool IsGuarding { get { return guarding && !punishWindow && IsAlive; } }
        public float CurrentHealth { get { return health != null ? health.Current : 0f; } }

        void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
            damageable = health;
            if (damageable == null) damageable = GetComponentInParent<IDamageable>();
            if (reactions == null) reactions = GetComponent<CombatEventAdapter>();
            if (health != null && definition != null) health.Configure(definition.maxHealth);
        }

        void OnEnable()
        {
            if (health != null)
            {
                health.Damaged += OnHealthDamaged;
                health.Died += OnHealthDied;
                health.Revived += OnHealthRevived;
            }
        }

        void OnDisable()
        {
            if (health != null)
            {
                health.Damaged -= OnHealthDamaged;
                health.Died -= OnHealthDied;
                health.Revived -= OnHealthRevived;
            }
        }

        public void SetDefinition(EnemyDefinition def)
        {
            definition = def;
            if (health != null && def != null) health.Configure(def.maxHealth);
        }

        /// <summary>Brain raises/lowers guard. Integration copies IsGuarding into Gamma's Hurtbox.isBlocking (see GuardChanged).</summary>
        public void SetGuarding(bool value)
        {
            bool next = value && definition != null && definition.canGuard && !punishWindow && IsAlive;
            if (next == guarding) return;
            guarding = next;
            var g = GuardChanged; if (g != null) g(this, guarding);
        }

        public void OpenPunishWindow()
        {
            if (punishWindow) return;
            punishWindow = true;
            if (guarding) { guarding = false; var g = GuardChanged; if (g != null) g(this, false); }
            var p = PunishWindowOpened; if (p != null) p(this);
        }

        public void ClosePunishWindow()
        {
            if (!punishWindow) return;
            punishWindow = false;
            var p = PunishWindowClosed; if (p != null) p(this);
        }

        /// <summary>
        /// Checkpoint reset: revive Michael's Health if dead (fires Revived), otherwise refill it,
        /// and clear guard and punish-window state. Poise reset belongs to Gamma's PoiseComponent.
        /// </summary>
        public void ResetForCheckpoint()
        {
            ResetPoiseSilently();
            if (health != null)
            {
                if (health.IsDead) health.Revive();
                else health.SetCurrent(health.MaxHealth);
                health.ClearInvulnerability();
            }
            dead = health != null && health.IsDead;
            guarding = false;
            punishWindow = false;
        }

        void ResetPoiseSilently()
        {
            if (reactions == null) reactions = GetComponent<CombatEventAdapter>();
            PoiseComponent p = reactions != null ? reactions.Poise : GetComponentInParent<PoiseComponent>();
            if (p == null) p = GetComponentInChildren<PoiseComponent>();
            if (p != null) p.ResetPoise();
        }

        void OnHealthDamaged(float amount)
        {
            var d = Damaged; if (d != null) d(this, amount);
        }

        void OnHealthDied()
        {
            if (dead) return;
            dead = true;
            guarding = false;
            var d = Died; if (d != null) d(this);
            var k = Killed; if (k != null) k(this);
        }

        void OnHealthRevived()
        {
            dead = false;
            punishWindow = false;
            var r = Revived; if (r != null) r(this);
        }
    }
}
