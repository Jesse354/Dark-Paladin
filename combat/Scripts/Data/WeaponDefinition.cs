using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Data for one bound weapon: its attack set, parry timings and reach.
    /// Defaults match the team reach numbers: sword blade ~1.3 m, reach ~2.2 m (~2.8 m lunging);
    /// axe reach ~2.6 m with a ~150° sweep.
    /// Create via Assets > Create > Dark Paladin > Combat > Weapon.
    /// </summary>
    [CreateAssetMenu(menuName = "Dark Paladin/Combat/Weapon", fileName = "Weapon_New")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Bound Sword";
        public WeaponKind kind = WeaponKind.Sword;

        [Header("Reach (metres)")]
        [Tooltip("Blade/haft length of the bound weapon. Sword ~1.3 m.")]
        public float weaponLength = 1.3f;
        [Tooltip("Effective standing reach from the paladin root.")]
        public float standingReach = 2.2f;
        [Tooltip("Effective reach with a lunge or passing step.")]
        public float extendedReach = 2.8f;

        [Header("Attacks")]
        [Tooltip("Light combo chain in order (sword/axe: 3 hits).")]
        public AttackDefinition[] lightCombo;
        [Tooltip("Heavy attack from neutral.")]
        public AttackDefinition heavy;
        [Tooltip("Optional heavy while moving forward (sword lunge thrust). Falls back to heavy.")]
        public AttackDefinition heavyForward;
        [Tooltip("Optional thrust (sword). Used by a forward light if assigned; otherwise light combo is used.")]
        public AttackDefinition thrust;
        [Tooltip("Riposte used by Light during the riposte window after a perfect parry.")]
        public AttackDefinition riposte;

        [Tooltip("Bow only: the BowDefinition asset. Also assign it to WeaponLoadout.bow and BowController.definition.")]
        public BowDefinition bowDefinition;

        [Header("Parry (frames at 60 fps)")]
        public bool canParry = true;
        public int parryStartupFrames = 3;
        [Tooltip("Length of the perfect-parry part of the active window.")]
        public int perfectParryFrames = 6;
        [Tooltip("Length of the normal-parry part after the perfect part.")]
        public int normalParryFrames = 6;
        public int parryWhiffRecoveryFrames = 20;
        public int parrySuccessRecoveryFrames = 10;
        [Tooltip("Riposte window after a perfect parry.")]
        public int riposteWindowFrames = 40;

        [Header("Rig sockets (Epsilon's shared humanoid rig)")]
        [Tooltip("Socket bone the bound weapon attaches to. Sword/axe: Hand_Prop_R. Bow: Hand_Prop_L (string hand is right).")]
        public string handSocket = "Hand_Prop_R";
        [Tooltip("Socket used while the weapon is stowed/dismissed, if shown. Spine_Back_Prop, Hip_L_Prop or Hip_R_Prop.")]
        public string stowedSocket = "Spine_Back_Prop";

        [Tooltip("Local position of the weapon model when parented directly to handSocket.")]
        public Vector3 handSocketLocalPosition = Vector3.zero;
        [Tooltip("Local Euler rotation of the weapon model when parented directly to handSocket. Identity for all pipeline-test weapons, including the bow.")]
        public Vector3 handSocketLocalEulerAngles = Vector3.zero;

        public void AttachToHandSocket(Transform weaponModel, Transform socket)
        {
            if (weaponModel == null || socket == null) return;
            weaponModel.SetParent(socket, false);
            weaponModel.localPosition = handSocketLocalPosition;
            weaponModel.localRotation = Quaternion.Euler(handSocketLocalEulerAngles);
        }

        [Header("Handling")]
        [Tooltip("Locomotion scale while attacking (startup/active).")]
        [Range(0f, 1f)] public float attackLocomotionScale = 0f;

        /// <summary>Returns the light attack for combo index, or null.</summary>
        public AttackDefinition GetLight(int comboIndex)
        {
            if (lightCombo == null || lightCombo.Length == 0) return null;
            if (comboIndex < 0) comboIndex = 0;
            if (comboIndex >= lightCombo.Length) comboIndex = lightCombo.Length - 1;
            return lightCombo[comboIndex];
        }

        public int LightComboLength => lightCombo != null ? lightCombo.Length : 0;
    }
}
