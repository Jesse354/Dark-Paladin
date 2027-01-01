using System;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Dodge i-frame events. Engy's controller owns dodge movement and raises i-frame begin/end,
    /// which drive Michael's Health.BeginInvulnerable()/EndInvulnerable().
    /// Combat does not set i-frames on Health. The paladin's Hurtbox subscribes to these events only to
    /// skip parry/poise resolution while dodging, and forwards them to DodgeIFramesBegan/Ended listeners.
    /// Exact event names on Engy's controller are not posted yet; a one-file adapter can subscribe to them
    /// and call NotifyDodgeIFramesBegan/Ended on the Hurtbox.
    /// </summary>
    public interface IDodgeIFrameEvents
    {
        event Action DodgeIFramesBegan;
        event Action DodgeIFramesEnded;
    }
}
