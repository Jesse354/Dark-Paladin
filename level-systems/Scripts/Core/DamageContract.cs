using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Core
{
    /// <summary>
    /// Shared damage contract for Dark Paladin. One hit, already fully resolved.
    /// Weakness multipliers are applied exactly once, in Gamma's Hurtbox
    /// (ClankerStudios.DarkPaladin.Combat), before calling IDamageable.TakeDamage.
    /// The Hurtbox also resolves block / parry / dodge / poise / guard first.
    /// DamageInfo.amount is the final post-weakness HP damage; Health only subtracts it
    /// and never applies multipliers.
    /// </summary>
    [Serializable]
    public struct DamageInfo
    {
        /// <summary>Final post-weakness HP damage to subtract. Zero or negative amounts are ignored.</summary>
        public float amount;
        /// <summary>Who or what dealt the hit (attacker, projectile, trap). May be null.</summary>
        public GameObject source;
        /// <summary>World-space point of impact.</summary>
        public Vector3 hitPoint;
        /// <summary>Direction the hit travelled, attacker toward victim. May be zero if unknown.</summary>
        public Vector3 hitDirection;

        public DamageInfo(float amount, GameObject source = null)
        {
            this.amount = amount;
            this.source = source;
            this.hitPoint = Vector3.zero;
            this.hitDirection = Vector3.zero;
        }

        public DamageInfo(float amount, GameObject source, Vector3 hitPoint, Vector3 hitDirection)
        {
            this.amount = amount;
            this.source = source;
            this.hitPoint = hitPoint;
            this.hitDirection = hitDirection;
        }
    }

    /// <summary>
    /// Anything with health that can be damaged. Implemented by the shared Health component
    /// (ClankerStudios.DarkPaladin.Level.Health) for the paladin and every enemy.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>Apply one resolved hit. Ignored if dead, if amount &lt;= 0, or while invulnerable.</summary>
        void TakeDamage(DamageInfo info);

        bool IsDead { get; }
    }
}
