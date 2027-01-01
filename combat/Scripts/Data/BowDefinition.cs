using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Bow tuning. Kept separate from WeaponDefinition so melee weapons don't carry bow fields.
    /// Defaults: effective range 35 m, max range 60 m, full draw 48 frames (0.8 s, locked by Jesse).
    /// </summary>
    [CreateAssetMenu(menuName = "Dark Paladin/Combat/Bow", fileName = "Bow_Bound")]
    public class BowDefinition : ScriptableObject
    {
        [Header("Timing (frames at 60 fps)")]
        public int enterAimFrames = 12;
        public int nockFrames = 10;
        [Tooltip("Frames from start of draw to full draw. 48 frames = 0.8 s at 60 fps (locked). Damage and arrow speed scale linearly from minDrawToFire (14.4 f) to this.")]
        public int fullDrawFrames = 48;
        public int releaseFrames = 2;
        public int followThroughFrames = 12;
        public int exitAimFrames = 10;

        [Header("Draw")]
        [Tooltip("Minimum draw fraction (0..1) required to fire. Below this the shot is cancelled.")]
        [Range(0f, 1f)] public float minDrawToFire = 0.3f;
        [Tooltip("Damage multiplier at minimum draw; scales to 1 at full draw.")]
        [Range(0f, 1f)] public float minDrawDamageScale = 0.6f;
        [Tooltip("Seconds at full draw before aim sway starts to grow (cosmetic).")]
        public float steadyHoldSeconds = 4f;

        [Header("Arrow")]
        public float fullDrawDamage = 14f;
        public float fullDrawPoiseDamage = 10f;
        public float minArrowSpeed = 45f;
        public float maxArrowSpeed = 55f;
        public float effectiveRange = 35f;
        public float maxRange = 60f;
        [Tooltip("Downward acceleration on arrows. 0 = straight line (default for massless bound arrows). -2.45 = light ballistic arc.")]
        public float arrowGravity = 0f;
        [Tooltip("Damage beyond effective range is scaled down to this fraction at max range.")]
        [Range(0f, 1f)] public float damageAtMaxRange = 0.5f;

        [Header("Aiming")]
        [Range(0f, 1f)] public float aimMoveScale = 0.45f;
        [Tooltip("With lock-on, arrow direction blends toward the target by up to this many degrees.")]
        [Range(0f, 30f)] public float lockOnAimAssistDegrees = 6f;

        [Header("Bow model geometry (local to Hand_Prop_L / bow root, metres)")]
        [Tooltip("Resting string nock. The string is on the socket's +X side; -X points toward the target.")]
        public Vector3 stringRestLocal = new Vector3(0.17f, 0f, 0f);
        [Tooltip("Arrow rest, 3.5 cm to the archer's left of the riser.")]
        public Vector3 arrowRestLocal = new Vector3(0f, -0.035f, 0f);
        public Vector3 topTipLocal = new Vector3(0.17f, 0f, 0.72f);
        public Vector3 bottomTipLocal = new Vector3(0.17f, 0f, -0.72f);

        [Header("Draw limits")]
        [Tooltip("Maximum distance in metres from the string rest position to the drawn nock. Copied to BowStringRig on initialization and binding.")]
        [Min(0f)] public float maxDrawLength = 0.65f;
        [Tooltip("Maximum drawn nock distance in metres from the grip toward the archer.")]
        [Min(0f)] public float maxDrawFromGrip = 0.80f;

        [Header("Anchor reference: provisional — pending Jesse approval of side-on poses")]
        [Tooltip("Provisional — pending Jesse approval of side-on poses. Superseded/provisional fd7b00b anchor, retained only as a placeholder. Unity character space: +X right, +Y up, +Z forward. BowStringRig follows the live draw hand.")]
        public Vector3 referenceAnchorCharacter = new Vector3(0.235f, 1.565f, 0.11f);
        [Tooltip("Provisional — pending Jesse approval of side-on poses. Superseded/provisional fd7b00b mid-draw offset toward the character's right, in metres. Reference only.")]
        public float referenceMidDrawRightOffset = 0.035f;

        [Header("Animation clips")]
        [Tooltip("Combined reference clip. Use the separate clips in the Animator so the hold can vary.")]
        public string drawReleaseClipName = "";
        public string enterAimClipName = "";
        public string nockClipName = "";
        public string drawClipName = "";
        public string holdClipName = "";
        public string releaseClipName = "";
        public string exitAimClipName = "";

        public int AimToFullDrawFrames => enterAimFrames + nockFrames + fullDrawFrames;

        /// <summary>Damage (and poise) multiplier for a draw fraction; 0 if the draw is too short to fire.</summary>
        public float GetDrawDamageScale(float drawFraction)
        {
            if (drawFraction < minDrawToFire) return 0f;
            return Mathf.Lerp(minDrawDamageScale, 1f, Mathf.InverseLerp(minDrawToFire, 1f, drawFraction));
        }
    }
}
