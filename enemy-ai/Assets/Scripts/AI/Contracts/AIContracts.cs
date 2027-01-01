using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.AI
{
    // Shared contracts owned by other team members are REFERENCED, not redefined here:
    //   ClankerStudios.DarkPaladin.Core.IDamageable / DamageInfo        (Michael, level-systems/Scripts/Core/DamageContract.cs)
    //   ClankerStudios.DarkPaladin.Level.Health                         (Michael)
    //   ClankerStudios.DarkPaladin.Level.PatrolRoute / EnemySpawnZone   (Michael)
    //   ClankerStudios.DarkPaladin.Combat.PoiseComponent events         (Gamma) via Combat/CombatEventAdapter.cs
    //   ClankerStudios.DarkPaladin.Combat.WeaknessProfile / Hurtbox / HitboxController / ArrowProjectile (Gamma)
    //   ClankerStudios.DarkPaladin.Combat.ILockOnTarget / LockOnSystem  (Engy)
    //
    // The AI performs NO weakness or damage math. Enemy hits are delivered to Gamma's Hurtbox, which applies
    // WeaknessProfile, block, parry, dodge and poise before calling Core.IDamageable.

    /// <summary>How the AI finds the paladin. Engy's controller (or a small registrar) supplies this.</summary>
    public interface ITargetProvider
    {
        Transform Target { get; }
        bool HasTarget { get; }
    }

    /// <summary>
    /// Combat reactions raised by Gamma's poise system, normalized for the brain.
    /// Implemented by CombatEventAdapter (the only file that touches Gamma's signatures).
    /// </summary>
    public interface ICombatReactionSource
    {
        event Action Staggered;
        event Action GuardBroken;
        /// <summary>Raised on this enemy when its own attack was parried.</summary>
        event Action Parried;
        event Action PoiseRecovered;
        bool IsStaggered { get; }
        bool IsGuardBroken { get; }
    }

    /// <summary>
    /// Delivers one enemy strike to a victim through Gamma's combat resolution (Hurtbox.ReceiveHit).
    /// Implemented by EnemyStrikeDelivery.
    /// </summary>
    public interface IEnemyStrikeDelivery
    {
        /// <summary>Returns true if a victim hurtbox received the strike.</summary>
        bool Deliver(EnemyBrain attacker, EnemyAttackDefinition attack, Transform target, Vector3 areaCenter);
    }
}
