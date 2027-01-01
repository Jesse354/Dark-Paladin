using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Writes combat state to the Animator using the documented parameter names (see README, "Animator parameters").
    /// Placeholder and final animation controllers must use the same names, so animation can be swapped without code changes.
    /// Parameter hashes are cached; missing parameters are simply not required by code, but Unity logs a warning if a
    /// controller lacks one, so placeholder controllers should include them all.
    /// </summary>
    [DisallowMultipleComponent]
    public class CombatAnimatorBridge : MonoBehaviour
    {
        public Animator animator;

        public static readonly int StateHash = Animator.StringToHash("CombatState");
        public static readonly int WeaponHash = Animator.StringToHash("Weapon");
        public static readonly int AttackIndexHash = Animator.StringToHash("AttackIndex");
        public static readonly int AttackTriggerHash = Animator.StringToHash("AttackTrigger");
        public static readonly int ComboIndexHash = Animator.StringToHash("ComboIndex");
        public static readonly int PhaseHash = Animator.StringToHash("AttackPhase");
        public static readonly int ParryTriggerHash = Animator.StringToHash("ParryTrigger");
        public static readonly int ParrySuccessTriggerHash = Animator.StringToHash("ParrySuccessTrigger");
        public static readonly int DodgeTriggerHash = Animator.StringToHash("DodgeTrigger");
        public static readonly int DodgeXHash = Animator.StringToHash("DodgeX");
        public static readonly int DodgeYHash = Animator.StringToHash("DodgeY");
        public static readonly int StaggerTriggerHash = Animator.StringToHash("StaggerTrigger");
        public static readonly int GuardBrokenHash = Animator.StringToHash("GuardBroken");
        public static readonly int HitTriggerHash = Animator.StringToHash("HitTrigger");
        public static readonly int HitDirectionHash = Animator.StringToHash("HitDirection");
        public static readonly int AimingHash = Animator.StringToHash("IsAiming");
        public static readonly int BowDrawHash = Animator.StringToHash("BowDraw");
        public static readonly int BowReleaseTriggerHash = Animator.StringToHash("BowReleaseTrigger");
        public static readonly int SwitchTriggerHash = Animator.StringToHash("WeaponSwitchTrigger");
        public static readonly int LockedOnHash = Animator.StringToHash("IsLockedOn");

        void Awake() { if (animator == null) animator = GetComponentInChildren<Animator>(); }

        public void SetState(CombatState s) { if (animator) animator.SetInteger(StateHash, (int)s); }
        public void SetWeapon(WeaponKind w) { if (animator) animator.SetInteger(WeaponHash, (int)w); }
        public void SetPhase(int phase) { if (animator) animator.SetInteger(PhaseHash, phase); }
        public void SetCombo(int i) { if (animator) animator.SetInteger(ComboIndexHash, i); }
        public void SetLockedOn(bool v) { if (animator) animator.SetBool(LockedOnHash, v); }
        public void SetGuardBroken(bool v) { if (animator) animator.SetBool(GuardBrokenHash, v); }

        public void PlayAttack(AttackDefinition a, int comboIndex)
        {
            if (!animator || a == null) return;
            animator.SetInteger(AttackIndexHash, a.animationIndex);
            animator.SetInteger(ComboIndexHash, comboIndex);
            animator.SetTrigger(AttackTriggerHash);
        }

        public void PlayParry() { if (animator) animator.SetTrigger(ParryTriggerHash); }
        public void PlayParrySuccess() { if (animator) animator.SetTrigger(ParrySuccessTriggerHash); }

        public void PlayDodge(Vector2 localDir)
        {
            if (!animator) return;
            animator.SetFloat(DodgeXHash, localDir.x);
            animator.SetFloat(DodgeYHash, localDir.y);
            animator.SetTrigger(DodgeTriggerHash);
        }

        public void PlayStagger() { if (animator) animator.SetTrigger(StaggerTriggerHash); }

        /// <summary>direction: 0 front, 1 back, 2 left, 3 right.</summary>
        public void PlayHitReaction(int direction)
        {
            if (!animator) return;
            animator.SetInteger(HitDirectionHash, direction);
            animator.SetTrigger(HitTriggerHash);
        }

        public void SetAiming(bool v) { if (animator) animator.SetBool(AimingHash, v); }
        public void SetBowDraw(float v) { if (animator) animator.SetFloat(BowDrawHash, v); }
        public void PlayBowRelease() { if (animator) animator.SetTrigger(BowReleaseTriggerHash); }
        public void PlaySwitch() { if (animator) animator.SetTrigger(SwitchTriggerHash); }
    }
}
