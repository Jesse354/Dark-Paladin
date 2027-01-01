using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Enemy weakness data read by the Hurtbox when resolving hits. Proposal values until Jesse sends his enemy list.
    /// Implement on a component, or assign a WeaknessProfile asset through WeaknessProfileHolder.
    /// </summary>
    public interface IWeaknessProfile
    {
        float GetDamageMultiplier(WeaponKind weapon);
        float GetPoiseMultiplier(WeaponKind weapon);
        /// <summary>If true, only the weapon in GuardBreakWeapon can break this guard.</summary>
        bool HasGuardBreakRestriction { get; }
        WeaponKind GuardBreakWeapon { get; }
        /// <summary>Hits from the side or back ignore the frontal block.</summary>
        bool AttacksFromSideOrBackBypassGuard { get; }
        /// <summary>Any hit interrupts this enemy's bow draw (read by AI).</summary>
        bool InterruptDrawOnHit { get; }
    }

    /// <summary>ScriptableObject weakness data. Create via Assets > Create > Dark Paladin > Combat > Weakness Profile.</summary>
    [CreateAssetMenu(menuName = "Dark Paladin/Combat/Weakness Profile", fileName = "Weakness_New")]
    public class WeaknessProfile : ScriptableObject, IWeaknessProfile
    {
        [Header("Damage multipliers per weapon")]
        public float swordDamageMultiplier = 1f;
        public float axeDamageMultiplier = 1f;
        public float bowDamageMultiplier = 1f;

        [Header("Poise multipliers per weapon")]
        public float swordPoiseMultiplier = 1f;
        public float axePoiseMultiplier = 1f;
        public float bowPoiseMultiplier = 1f;

        [Header("Guard")]
        public bool restrictGuardBreak;
        [Tooltip("Only this weapon can break the guard when restrictGuardBreak is on (proposal: Axe for shield cultists).")]
        public WeaponKind guardBreakOnlyBy = WeaponKind.Axe;
        public bool attacksFromSideOrBackBypassGuard = true;

        [Header("Behaviour flags (read by AI)")]
        public bool interruptDrawOnHit = true;

        public float GetDamageMultiplier(WeaponKind weapon)
        {
            switch (weapon)
            {
                case WeaponKind.Axe: return axeDamageMultiplier;
                case WeaponKind.Bow: return bowDamageMultiplier;
                case WeaponKind.EnemyMelee:
                case WeaponKind.EnemyRanged:
                case WeaponKind.EnemyMagic: return 1f;
                default: return swordDamageMultiplier;
            }
        }

        public float GetPoiseMultiplier(WeaponKind weapon)
        {
            switch (weapon)
            {
                case WeaponKind.Axe: return axePoiseMultiplier;
                case WeaponKind.Bow: return bowPoiseMultiplier;
                case WeaponKind.EnemyMelee:
                case WeaponKind.EnemyRanged:
                case WeaponKind.EnemyMagic: return 1f;
                default: return swordPoiseMultiplier;
            }
        }

        public bool HasGuardBreakRestriction => restrictGuardBreak;
        public WeaponKind GuardBreakWeapon => guardBreakOnlyBy;
        public bool AttacksFromSideOrBackBypassGuard => attacksFromSideOrBackBypassGuard;
        public bool InterruptDrawOnHit => interruptDrawOnHit;
    }

    /// <summary>Optional component that points an enemy at a WeaknessProfile asset.</summary>
    [DisallowMultipleComponent]
    public class WeaknessProfileHolder : MonoBehaviour, IWeaknessProfile
    {
        public WeaknessProfile profile;

        public float GetDamageMultiplier(WeaponKind weapon) => profile != null ? profile.GetDamageMultiplier(weapon) : 1f;
        public float GetPoiseMultiplier(WeaponKind weapon) => profile != null ? profile.GetPoiseMultiplier(weapon) : 1f;
        public bool HasGuardBreakRestriction => profile != null && profile.HasGuardBreakRestriction;
        public WeaponKind GuardBreakWeapon => profile != null ? profile.GuardBreakWeapon : WeaponKind.Axe;
        public bool AttacksFromSideOrBackBypassGuard => profile == null || profile.AttacksFromSideOrBackBypassGuard;
        public bool InterruptDrawOnHit => profile == null || profile.InterruptDrawOnHit;
    }
}
