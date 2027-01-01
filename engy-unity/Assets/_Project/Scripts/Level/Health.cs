using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Core;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Shared health for the paladin and every enemy. Pure HP: damage, healing,
    /// invulnerability windows (dodge / parry i-frames) and death.
    /// No armor, poise, stagger, guard or weakness math. Weakness multipliers are applied exactly
    /// once, in Gamma's Hurtbox (ClankerStudios.DarkPaladin.Combat), before IDamageable.TakeDamage
    /// is called. DamageInfo.amount is final post-weakness HP damage; Health never applies multipliers.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/Level/Health")]
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] float maxHealth = 100f;
        [SerializeField, Tooltip("Start at full health on Awake.")] bool startFull = true;
        [SerializeField, Tooltip("Only used when Start Full is off.")] float startingHealth = 100f;

        float current;
        bool dead;
        float invulnerableUntil = float.NegativeInfinity;
        int invulnerableHolds;
        bool initialized;

        /// <summary>Fired with the damage actually applied (after clamping to remaining health). Not fired for ignored hits.</summary>
        public event Action<float> Damaged;
        /// <summary>Fired with the hit that killed this actor. Fires exactly once per life.</summary>
        public event Action<DamageInfo> DiedWithHit;
        /// <summary>Fired exactly once per life, when health reaches zero.</summary>
        public event Action Died;
        /// <summary>Fired when a dead actor is brought back (checkpoint restore or Revive).</summary>
        public event Action Revived;
        /// <summary>Fired with the amount actually restored. Not fired when nothing changed.</summary>
        public event Action<float> Healed;

        public float MaxHealth { get { EnsureInit(); return maxHealth; } }
        public float Current { get { EnsureInit(); return current; } }
        public float Normalized { get { EnsureInit(); return maxHealth > 0f ? current / maxHealth : 0f; } }
        public bool IsDead { get { EnsureInit(); return dead; } }

        /// <summary>True while an open-ended i-frame hold is active or a timed window has not expired.</summary>
        public bool IsInvulnerable { get { return invulnerableHolds > 0 || Time.time < invulnerableUntil; } }
        /// <summary>Number of unmatched BeginInvulnerable() calls.</summary>
        public int InvulnerableHolds { get { return invulnerableHolds; } }
        public float InvulnerableRemaining { get { return Mathf.Max(0f, invulnerableUntil - Time.time); } }

        void Awake() { EnsureInit(); }

        void EnsureInit()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = Mathf.Max(1f, maxHealth);
            current = startFull ? maxHealth : Mathf.Clamp(startingHealth, 0f, maxHealth);
            dead = current <= 0f;
        }

        /// <summary>Configure from code (spawners, tests). Resets to full health and clears death and i-frames.</summary>
        public void Configure(float newMaxHealth)
        {
            initialized = true;
            maxHealth = Mathf.Max(1f, newMaxHealth);
            current = maxHealth;
            dead = false;
            ClearInvulnerability();
        }

        /// <summary>
        /// IDamageable. Apply damage. Ignored when dead, when amount &lt;= 0, or while invulnerable.
        /// </summary>
        public void TakeDamage(DamageInfo info)
        {
            ApplyDamage(info);
        }

        /// <summary>Same as TakeDamage, but returns the HP actually removed (0 if ignored).</summary>
        public float ApplyDamage(DamageInfo info)
        {
            EnsureInit();
            if (dead || info.amount <= 0f || IsInvulnerable) return 0f;

            float applied = Mathf.Min(info.amount, current);
            current -= applied;

            Action<float> damaged = Damaged;
            if (damaged != null) damaged(applied);

            if (current <= 0f)
            {
                current = 0f;
                dead = true;
                Action<DamageInfo> diedHit = DiedWithHit;
                if (diedHit != null) diedHit(info);
                Action died = Died;
                if (died != null) died();
            }
            return applied;
        }

        public float ApplyDamage(float amount, GameObject source = null)
        {
            return ApplyDamage(new DamageInfo(amount, source));
        }

        /// <summary>
        /// Restore health, clamped to MaxHealth. Returns the amount actually restored.
        /// Does nothing while dead (use Revive). Heal sources are stubbed until Jesse decides the paladin's powers.
        /// </summary>
        public float Heal(float amount)
        {
            EnsureInit();
            if (dead || amount <= 0f) return 0f;
            float restored = Mathf.Min(amount, maxHealth - current);
            if (restored <= 0f) return 0f;
            current += restored;
            Action<float> healed = Healed;
            if (healed != null) healed(restored);
            return restored;
        }

        /// <summary>
        /// Open-ended i-frames, for event-driven dodge windows (controller raises begin/end).
        /// Holds are counted: each BeginInvulnerable() needs one EndInvulnerable().
        /// </summary>
        public void BeginInvulnerable()
        {
            invulnerableHolds++;
        }

        /// <summary>Release one open-ended i-frame hold. Does not cut short a timed window.</summary>
        public void EndInvulnerable()
        {
            if (invulnerableHolds > 0) invulnerableHolds--;
        }

        /// <summary>
        /// Timed i-frames (e.g. parry). Extends the timed window if the new one ends later; never shortens it.
        /// </summary>
        public void BeginInvulnerable(float seconds)
        {
            if (seconds <= 0f) return;
            float until = Time.time + seconds;
            if (until > invulnerableUntil) invulnerableUntil = until;
        }

        /// <summary>Clear every i-frame: all holds and any timed window. Used on respawn/revive.</summary>
        public void ClearInvulnerability()
        {
            invulnerableHolds = 0;
            invulnerableUntil = float.NegativeInfinity;
        }

        /// <summary>
        /// Bring a dead actor back with the given health (defaults to full). Fires Revived.
        /// If the actor is already alive, just sets its health (fires Healed if it increased).
        /// </summary>
        public void Revive(float health = -1f)
        {
            EnsureInit();
            float target = health < 0f ? maxHealth : Mathf.Clamp(health, 1f, maxHealth);
            bool wasDead = dead;
            float before = current;
            current = target;
            dead = false;
            ClearInvulnerability();
            if (wasDead)
            {
                Action revived = Revived;
                if (revived != null) revived();
            }
            else if (current > before)
            {
                Action<float> healed = Healed;
                if (healed != null) healed(current - before);
            }
        }

        /// <summary>
        /// Set health directly, e.g. from a checkpoint snapshot. Handles dead/alive transitions:
        /// reaching 0 kills (Died once), going from 0 to above 0 fires Revived. No Damaged event.
        /// </summary>
        public void SetCurrent(float value)
        {
            EnsureInit();
            float target = Mathf.Clamp(value, 0f, maxHealth);
            if (target <= 0f)
            {
                current = 0f;
                if (!dead)
                {
                    dead = true;
                    Action<DamageInfo> diedHit = DiedWithHit;
                    if (diedHit != null) diedHit(new DamageInfo(0f));
                    Action died = Died;
                    if (died != null) died();
                }
                return;
            }
            bool wasDead = dead;
            current = target;
            dead = false;
            if (wasDead)
            {
                Action revived = Revived;
                if (revived != null) revived();
            }
        }

        public void SetMaxHealth(float newMax, bool keepRatio = false)
        {
            EnsureInit();
            float ratio = Normalized;
            maxHealth = Mathf.Max(1f, newMax);
            if (keepRatio) current = Mathf.Clamp(maxHealth * ratio, dead ? 0f : 1f, maxHealth);
            else current = Mathf.Min(current, maxHealth);
        }
    }
}
