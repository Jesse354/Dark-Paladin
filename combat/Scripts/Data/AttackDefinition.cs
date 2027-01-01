using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Data for one attack (a sword cut, an axe cleave, a riposte...). Timings are in 60 fps frames.
    /// The state machine reads phases from here, so timing can be tuned without touching animation clips.
    /// Create via Assets > Create > Dark Paladin > Combat > Attack.
    /// </summary>
    [CreateAssetMenu(menuName = "Dark Paladin/Combat/Attack", fileName = "Attack_New")]
    public class AttackDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Attack";
        [Tooltip("Stable id sent with hits (useful for audio/VFX lookup and debugging).")]
        public int attackId;
        public WeaponKind weapon = WeaponKind.Sword;
        public AttackStrength strength = AttackStrength.Light;
        [Tooltip("Index sent to the animator (AttackIndex) to pick the clip.")]
        public int animationIndex;

        [Tooltip("Animation clip name, matching the FBX file name without extension. Informational reference for Animator setup.")]
        public string animationClipName = "";

        [Header("Timing (frames at 60 fps)")]
        [Min(0)] public int startupFrames = 10;
        [Min(1)] public int activeFrames = 4;
        [Min(0)] public int recoveryFrames = 16;

        [Header("Damage")]
        [Min(0)] public float damage = 12f;
        [Min(0)] public float poiseDamage = 10f;
        [Tooltip("Ignores a frontal block and guard-breaks the blocker (axe heavies).")]
        public bool breaksGuard;
        public bool parryable = true;
        [Tooltip("Cannot be parried or blocked (some boss attacks).")]
        public bool unblockable;
        [Tooltip("Poise damage taken during this attack does not stagger until it ends.")]
        public bool hyperArmor;

        [Header("Movement")]
        [Tooltip("Total forward root motion over startup + active, in metres.")]
        [Min(0)] public float rootMotionDistance = 0.5f;
        [Tooltip("How far the attacker may turn toward the lock-on target during startup, in degrees.")]
        [Range(0f, 90f)] public float trackingDegrees = 30f;
        [Tooltip("Effective reach from the character root, in metres (documentation/AI spacing; hitbox decides actual hits).")]
        public float reach = 2.2f;

        [Header("Cancels (frames counted from the start of recovery)")]
        [Tooltip("Recovery frame at which the next combo attack may start. -1 = end of active frames (0).")]
        public int comboWindowStart = 0;
        [Tooltip("Recovery frame at which dodge may cancel recovery. Default ~50% of recovery.")]
        public int dodgeCancelStart = 8;
        [Tooltip("Recovery frame at which weapon switching is allowed. Default ~50% of recovery.")]
        public int switchCancelStart = 8;

        [Header("Hitbox")]
        public HitboxShape hitboxShape = HitboxShape.Box;
        [Tooltip("Hitbox centre relative to the character root, in metres. z = forward.")]
        public Vector3 hitboxOffset = new Vector3(0f, 1.1f, 1.3f);
        [Tooltip("Box: full size. Sphere: x = diameter. Capsule: x = diameter, y = height.")]
        public Vector3 hitboxSize = new Vector3(1.6f, 1.2f, 1.4f);
        [Tooltip("Horizontal arc of the swing in degrees, for sweep attacks and debug drawing. Informational for the box hitbox.")]
        [Range(0f, 360f)] public float sweepArcDegrees = 90f;

        [Header("Guards (animation hints)")]
        public GuardPose startGuard = GuardPose.VomTag;
        public GuardPose endGuard = GuardPose.Pflug;

        public int TotalFrames => startupFrames + activeFrames + recoveryFrames;
        public float StartupSeconds => CombatTime.FramesToSeconds(startupFrames);
        public float ActiveSeconds => CombatTime.FramesToSeconds(activeFrames);
        public float RecoverySeconds => CombatTime.FramesToSeconds(recoveryFrames);
    }
}
