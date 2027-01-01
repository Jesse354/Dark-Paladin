namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Health contract. Combat does NOT implement health: Michael's shared Health component
    /// (level-systems/) implements this interface. Hurtboxes route every confirmed hit here.
    ///
    /// Expected behaviour of the implementer:
    /// - Apply invulnerability it owns (post-hit i-frames), and return HitOutcome.Ignored if the hit is rejected.
    /// - Subtract health, raise its own damage/death events, and return HitOutcome.Killed on death.
    /// - Otherwise return HitOutcome.Damaged.
    /// Blocking, parrying, dodging and poise are resolved by the Hurtbox BEFORE this is called,
    /// so Health only ever sees hits that should actually land.
    /// </summary>
    public interface IDamageable
    {
        bool IsDead { get; }
        HitOutcome ApplyDamage(in DamageInfo damage);
    }

    /// <summary>
    /// Optional hook for whoever owns i-frames on the victim side (e.g. Michael's Health).
    /// CombatController calls this on dodge i-frame start/end if the paladin's object implements it.
    /// If nothing implements it, the Hurtbox falls back to asking the local CombatController.
    /// </summary>
    public interface IInvulnerabilityReceiver
    {
        void SetInvulnerable(bool invulnerable, object source);
    }
}
