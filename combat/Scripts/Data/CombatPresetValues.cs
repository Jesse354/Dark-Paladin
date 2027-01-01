namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Exact values for the Jan 4 pipeline test: combat/docs/pipeline-test-animation-spec.md and the
    /// move tables in combat/docs/combat-design.md. Frames are at 60 fps; distances are metres.
    /// Clip names are the FBX names delivered by Epsilon in art/anim/.
    /// </summary>
    public static class CombatPresetValues
    {
        public const int FramesPerSecond = 60;

        public const string RightHandSocket = "Hand_Prop_R";
        public const string LeftHandSocket = "Hand_Prop_L";
        public const string BackSocket = "Spine_Back_Prop";

        // All weapon models attach to their hand socket with identity local transform.
        // The backwards-bow fix was in the left-hand animation; do not add a 180 degree rotation.
        public const float SocketLocalEulerX = 0f;
        public const float SocketLocalEulerY = 0f;
        public const float SocketLocalEulerZ = 0f;

        public static class SwordLight1
        {
            public const int AttackId = 100;
            public const int AnimationIndex = 0;
            public const string ClipName = "Paladin_Sword_Light1";
            public const int Startup = 10;
            public const int Active = 4;
            public const int Recovery = 16;
            public const int Total = Startup + Active + Recovery;
            public const int HitStart = Startup;
            public const int HitEnd = Startup + Active;
            public const float Damage = 12f;
            public const float PoiseDamage = 10f;
            public const float StepDistance = 0.6f;
            public const float Reach = 2.2f;
            public const float TrackingDegrees = 30f;
            public const bool BreaksGuard = false;

            // Cancel offsets from the start of recovery, as stored in AttackDefinition.
            public const int ComboCancelOffset = 0;
            public const int DodgeCancelOffset = 8;
            public const int SwitchCancelOffset = 8;

            public const int ComboStart = HitEnd + ComboCancelOffset;
            public const int DodgeStart = HitEnd + DodgeCancelOffset;
            public const int SwitchStart = HitEnd + SwitchCancelOffset;
            public const int ParryStart = HitEnd + Recovery / 2;
        }

        public static class AxeHeavyOverhead
        {
            public const int AttackId = 200;
            public const int AnimationIndex = 1;
            public const string ClipName = "Paladin_Axe_HeavyOverhead";
            public const int Startup = 30;
            public const int Active = 6;
            public const int Recovery = 38;
            public const int Total = Startup + Active + Recovery;
            public const int HitStart = Startup;
            public const int HitEnd = Startup + Active;
            public const float Damage = 40f;
            public const float PoiseDamage = 60f;
            public const float StepDistance = 0.9f;
            public const float Reach = 2.7f;
            public const float TrackingDegrees = 15f;
            public const bool BreaksGuard = true;

            public const int ComboCancelOffset = 0;
            public const int DodgeCancelOffset = 19;
            public const int SwitchCancelOffset = 19;

            public const int DodgeStart = HitEnd + DodgeCancelOffset;
            public const int SwitchStart = HitEnd + SwitchCancelOffset;
            public const int ParryStart = HitEnd + Recovery / 2;
        }

        public static class Bow
        {
            public const int EnterAim = 12;
            public const int Nock = 10;
            public const int FullDraw = 48;
            public const int Release = 2;
            public const int FollowThrough = 12;
            public const int ExitAim = 10;
            public const int HoldLoop = 24;
            public const float MinDrawToFire = 0.3f;
            public const float MinDrawDamageScale = 0.6f;
            public const float SteadyHoldSeconds = 4f;
            public const float FullDrawDamage = 14f;
            public const float FullDrawPoiseDamage = 10f;
            public const float MinArrowSpeed = 45f;
            public const float MaxArrowSpeed = 55f;
            public const float EffectiveRange = 35f;
            public const float MaxRange = 60f;
            public const float ArrowGravity = 0f;
            public const float DamageAtMaxRange = 0.5f;
            public const float AimMoveScale = 0.45f;
            public const float LockOnAimAssistDegrees = 6f;

            // Hand_Prop_L / bow-root local metres: -X forward toward target, +X toward archer,
            // +Z upper limb, -Y the archer's left side of the riser.
            public const float StringRestX = 0.17f;
            public const float StringRestY = 0f;
            public const float StringRestZ = 0f;
            public const float ArrowRestX = 0f;
            public const float ArrowRestY = -0.035f;
            public const float ArrowRestZ = 0f;
            public const float TipHalfLength = 0.72f;
            public const float MaxDrawLength = 0.65f;
            public const float MaxDrawFromGrip = 0.80f;

            // Provisional — pending Jesse approval of side-on poses.
            // Superseded/provisional placeholder values from Epsilon's art fd7b00b (combat b171b9f).
            // Unity character space: +X right, +Y up, +Z forward.
            // BowStringRig solves from the live draw hand and does not drive the nock from these values.
            public const string AnchorStatus = "provisional — pending Jesse approval of side-on poses";
            public const float AnchorCharacterX = 0.235f;
            public const float AnchorCharacterY = 1.565f;
            public const float AnchorCharacterZ = 0.11f;
            public const float MidDrawRightOffset = 0.035f;

            public const string DrawIndexFinger = "Index_03_R";
            public const string DrawMiddleFinger = "Middle_03_R";

            public const string DrawReleaseClipName = "Paladin_Bow_DrawRelease";
            public const string EnterAimClipName = "Paladin_Bow_EnterAim";
            public const string NockClipName = "Paladin_Bow_Nock";
            public const string DrawClipName = "Paladin_Bow_Draw";
            public const string HoldClipName = "Paladin_Bow_Hold";
            public const string ReleaseClipName = "Paladin_Bow_Release";
            public const string ExitAimClipName = "Paladin_Bow_ExitAim";
        }

        public static class Weapons
        {
            public const float SwordLength = 1.3f;
            public const float SwordStandingReach = 2.2f;
            public const float SwordExtendedReach = 2.8f;
            public const float AxeStandingReach = 2.6f;
            public const float AxeExtendedReach = 2.7f;
            public const int RiposteWindow = 40;
        }

        /// <summary>Dash and hit-reaction clips are not stored in combat data assets; Engy owns the dash.</summary>
        public static class OtherClips
        {
            public const string DashForward = "Paladin_Dash_F";
            public const string DashBack = "Paladin_Dash_B";
            public const string DashLeft = "Paladin_Dash_L";
            public const string DashRight = "Paladin_Dash_R";
            public const int DashFrames = 15;
            public const float DashDistance = 3.0f;
            public const string HitReaction = "Paladin_HitReact_UpperBody_Additive";
            public const int HitReactionFrames = 12;
        }

        public static void ApplySwordLight1(AttackDefinition a)
        {
            a.displayName = "Sword Light 1 - Right Oberhau";
            a.attackId = SwordLight1.AttackId;
            a.weapon = WeaponKind.Sword;
            a.strength = AttackStrength.Light;
            a.animationIndex = SwordLight1.AnimationIndex;
            a.animationClipName = SwordLight1.ClipName;
            a.startupFrames = SwordLight1.Startup;
            a.activeFrames = SwordLight1.Active;
            a.recoveryFrames = SwordLight1.Recovery;
            a.damage = SwordLight1.Damage;
            a.poiseDamage = SwordLight1.PoiseDamage;
            a.breaksGuard = SwordLight1.BreaksGuard;
            a.parryable = true;
            a.unblockable = false;
            a.hyperArmor = false;
            a.rootMotionDistance = SwordLight1.StepDistance;
            a.trackingDegrees = SwordLight1.TrackingDegrees;
            a.reach = SwordLight1.Reach;
            a.comboWindowStart = SwordLight1.ComboCancelOffset;
            a.dodgeCancelStart = SwordLight1.DodgeCancelOffset;
            a.switchCancelStart = SwordLight1.SwitchCancelOffset;
            a.startGuard = GuardPose.VomTag;
            a.endGuard = GuardPose.VomTag;
        }

        public static void ApplyAxeHeavyOverhead(AttackDefinition a)
        {
            a.displayName = "Axe Heavy - Overhead Cleave";
            a.attackId = AxeHeavyOverhead.AttackId;
            a.weapon = WeaponKind.Axe;
            a.strength = AttackStrength.Heavy;
            a.animationIndex = AxeHeavyOverhead.AnimationIndex;
            a.animationClipName = AxeHeavyOverhead.ClipName;
            a.startupFrames = AxeHeavyOverhead.Startup;
            a.activeFrames = AxeHeavyOverhead.Active;
            a.recoveryFrames = AxeHeavyOverhead.Recovery;
            a.damage = AxeHeavyOverhead.Damage;
            a.poiseDamage = AxeHeavyOverhead.PoiseDamage;
            a.breaksGuard = AxeHeavyOverhead.BreaksGuard;
            a.parryable = true;
            a.unblockable = false;
            a.hyperArmor = false;
            a.rootMotionDistance = AxeHeavyOverhead.StepDistance;
            a.trackingDegrees = AxeHeavyOverhead.TrackingDegrees;
            a.reach = AxeHeavyOverhead.Reach;
            a.comboWindowStart = AxeHeavyOverhead.ComboCancelOffset;
            a.dodgeCancelStart = AxeHeavyOverhead.DodgeCancelOffset;
            a.switchCancelStart = AxeHeavyOverhead.SwitchCancelOffset;
            a.startGuard = GuardPose.AxeShoulder;
            a.endGuard = GuardPose.AxeShoulder;
        }

        public static void ApplyBow(BowDefinition b)
        {
            b.enterAimFrames = Bow.EnterAim;
            b.nockFrames = Bow.Nock;
            b.fullDrawFrames = Bow.FullDraw;
            b.releaseFrames = Bow.Release;
            b.followThroughFrames = Bow.FollowThrough;
            b.exitAimFrames = Bow.ExitAim;
            b.minDrawToFire = Bow.MinDrawToFire;
            b.minDrawDamageScale = Bow.MinDrawDamageScale;
            b.steadyHoldSeconds = Bow.SteadyHoldSeconds;
            b.fullDrawDamage = Bow.FullDrawDamage;
            b.fullDrawPoiseDamage = Bow.FullDrawPoiseDamage;
            b.minArrowSpeed = Bow.MinArrowSpeed;
            b.maxArrowSpeed = Bow.MaxArrowSpeed;
            b.effectiveRange = Bow.EffectiveRange;
            b.maxRange = Bow.MaxRange;
            b.arrowGravity = Bow.ArrowGravity;
            b.damageAtMaxRange = Bow.DamageAtMaxRange;
            b.aimMoveScale = Bow.AimMoveScale;
            b.lockOnAimAssistDegrees = Bow.LockOnAimAssistDegrees;

            b.stringRestLocal = new UnityEngine.Vector3(Bow.StringRestX, Bow.StringRestY, Bow.StringRestZ);
            b.arrowRestLocal = new UnityEngine.Vector3(Bow.ArrowRestX, Bow.ArrowRestY, Bow.ArrowRestZ);
            b.topTipLocal = new UnityEngine.Vector3(Bow.StringRestX, Bow.StringRestY, Bow.TipHalfLength);
            b.bottomTipLocal = new UnityEngine.Vector3(Bow.StringRestX, Bow.StringRestY, -Bow.TipHalfLength);
            b.referenceAnchorCharacter = new UnityEngine.Vector3(Bow.AnchorCharacterX, Bow.AnchorCharacterY, Bow.AnchorCharacterZ);
            b.referenceMidDrawRightOffset = Bow.MidDrawRightOffset;
            b.maxDrawLength = Bow.MaxDrawLength;
            b.maxDrawFromGrip = Bow.MaxDrawFromGrip;

            b.drawReleaseClipName = Bow.DrawReleaseClipName;
            b.enterAimClipName = Bow.EnterAimClipName;
            b.nockClipName = Bow.NockClipName;
            b.drawClipName = Bow.DrawClipName;
            b.holdClipName = Bow.HoldClipName;
            b.releaseClipName = Bow.ReleaseClipName;
            b.exitAimClipName = Bow.ExitAimClipName;
        }

        public static void ApplySwordWeapon(WeaponDefinition w, AttackDefinition light1)
        {
            w.displayName = "Bound Sword";
            w.kind = WeaponKind.Sword;
            w.weaponLength = Weapons.SwordLength;
            w.standingReach = Weapons.SwordStandingReach;
            w.extendedReach = Weapons.SwordExtendedReach;
            if (w.lightCombo == null || w.lightCombo.Length == 0)
                w.lightCombo = new AttackDefinition[] { light1 };
            else
            {
                // Keep any later combo attacks the team has already assigned.
                AttackDefinition[] chain = (AttackDefinition[])w.lightCombo.Clone();
                chain[0] = light1;
                w.lightCombo = chain;
            }
            w.canParry = true;
            w.parryStartupFrames = 3;
            w.perfectParryFrames = 6;
            w.normalParryFrames = 6;
            w.parryWhiffRecoveryFrames = 20;
            w.parrySuccessRecoveryFrames = 10;
            w.riposteWindowFrames = Weapons.RiposteWindow;
            w.handSocket = RightHandSocket;
            w.stowedSocket = BackSocket;
            w.attackLocomotionScale = 0f;
            ApplySocketIdentity(w);
        }

        public static void ApplyAxeWeapon(WeaponDefinition w, AttackDefinition heavy)
        {
            w.displayName = "Bound Axe";
            w.kind = WeaponKind.Axe;
            // The spec gives axe reach, not a haft length; weaponLength keeps its current/default value.
            w.standingReach = Weapons.AxeStandingReach;
            w.extendedReach = Weapons.AxeExtendedReach;
            if (w.lightCombo == null) w.lightCombo = new AttackDefinition[0];
            w.heavy = heavy;
            w.canParry = true;
            w.parryStartupFrames = 5;
            w.perfectParryFrames = 4;
            w.normalParryFrames = 4;
            w.parryWhiffRecoveryFrames = 24;
            w.parrySuccessRecoveryFrames = 12;
            w.riposteWindowFrames = Weapons.RiposteWindow;
            w.handSocket = RightHandSocket;
            w.stowedSocket = BackSocket;
            w.attackLocomotionScale = 0f;
            ApplySocketIdentity(w);
        }

        public static void ApplyBowWeapon(WeaponDefinition w, BowDefinition bow)
        {
            w.displayName = "Bound Bow";
            w.kind = WeaponKind.Bow;
            w.standingReach = Bow.EffectiveRange;
            w.extendedReach = Bow.MaxRange;
            if (w.lightCombo == null) w.lightCombo = new AttackDefinition[0];
            w.bowDefinition = bow;
            w.canParry = false;
            w.handSocket = LeftHandSocket;
            w.stowedSocket = BackSocket;
            w.attackLocomotionScale = 0f;
            ApplySocketIdentity(w);
        }

        static void ApplySocketIdentity(WeaponDefinition w)
        {
            w.handSocketLocalPosition = UnityEngine.Vector3.zero;
            w.handSocketLocalEulerAngles = new UnityEngine.Vector3(SocketLocalEulerX, SocketLocalEulerY, SocketLocalEulerZ);
        }
    }
}
