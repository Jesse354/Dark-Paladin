using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Paladin combat state machine: idle, attack startup/active/recovery, parry, dodge, stagger,
    /// guard broken, bow aim/draw/release, weapon switch.
    ///
    /// Timing is counted in 60 fps frames accumulated from Time.deltaTime, so frame targets from the
    /// design docs hold at any render frame rate.
    /// Input comes through ICombatInput, movement through ICombatMotor (both assigned in the inspector
    /// or via SetInput/SetMotor). Health is not handled here: hits go through Hurtbox to IDamageable.
    /// No per-frame allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public class CombatController : MonoBehaviour
    {
        [Header("Wiring")]
        public WeaponLoadout loadout;
        public HitboxController hitbox;
        public BowController bow;
        [Tooltip("Component implementing ILockOnProvider (LockOnSystemAdapter over Engy's LockOnSystem). Optional.")]
        public MonoBehaviour lockOnProvider;
        public PoiseComponent poise;
        public CombatAnimatorBridge anim;
        [Tooltip("Camera used to turn movement input into world directions. Empty = world axes.")]
        public Transform cameraTransform;
        [Tooltip("Component implementing ICombatInput. Optional if SetInput is called.")]
        public MonoBehaviour inputProvider;
        [Tooltip("Component implementing ICombatMotor. Optional if SetMotor is called.")]
        public MonoBehaviour motorProvider;

        [Header("Dodge (input, movement and i-frames owned by Engy's ThirdPersonController)")]
        [Tooltip("Fallback length of the Dodge state, used only if ControllerCombatBridge is not reporting the controller's dodge state.")]
        public int dodgeFallbackFrames = 15;

        [Header("Input buffering")]
        public int bufferFrames = 12;

        [Header("Reactions")]
        [Tooltip("Extra recovery frames when a melee attack is blocked or parried.")]
        public int bounceRecoveryFrames = 10;

        [Header("Facing")]
        public float turnSpeedDegreesPerSecond = 720f;

        // Events (event-driven hooks for VFX/SFX/UI; no polling needed).
        public event Action<CombatState, CombatState> StateChanged;
        public event Action<AttackDefinition> AttackStarted;
        public event Action<Hurtbox, HitInfo, HitOutcome> HitLanded;
        public event Action<bool> ParrySucceeded;      // perfect?
        /// <summary>Raised after combat has cancelled its current action because the controller started a dodge.</summary>
        public event Action Dodged;

        ICombatInput _input;
        ILockOnProvider lockOn;
        ICombatMotor _motor;
        
        CombatState _state = CombatState.Idle;
        float _stateFrame;          // frames spent in current state
        AttackDefinition _attack;
        int _comboIndex;
        bool _attackIsHeavy;
        float _rootMotionApplied;
        bool _hitboxOn;
        float _extraRecovery;

        // Buffers store the state-frame time (global) when pressed.
        float _clock;
        float _lightBuffered = -999f, _heavyBuffered = -999f, _parryBuffered = -999f;
        bool _heavyForwardBuffered;

        // Parry
        bool _parryConnected;
        float _riposteTimer;

        // Dodge: returns true while Engy's controller is dodging. Set by ControllerCombatBridge.
        Func<bool> _controllerIsDodging;
        bool _suppressBowAimUntilRelease;

        // Switch request queued from recovery
        int _queuedSwitchSlot = -1;
        int _queuedCycle;

        bool _externalLock;
        WeaponKind _lastWeapon;

        public CombatState State => _state;
        public AttackDefinition CurrentAttack => _attack;
        /// <summary>True while in the Dodge state.</summary>
        public bool IsDodging => _state == CombatState.Dodge;
        /// <summary>True while a parry window is open (for enemy AI reads).</summary>
        public bool IsParrying => _state == CombatState.ParryActive;
        public float StateFrame => _stateFrame;
        public int ComboIndex => _comboIndex;
        public bool RiposteWindowOpen => _riposteTimer > 0f;

        public void SetInput(ICombatInput input) { _input = input; }
        public void SetMotor(ICombatMotor motor) { _motor = motor; }

        /// <summary>Used by AbilityRunner to hold the paladin during an ability's action.</summary>
        public void SetExternalActionLock(bool locked) { _externalLock = locked; }

        /// <summary>Cutscenes, scripted ending, death.</summary>
        public void SetDisabled(bool disabled)
        {
            if (disabled)
            {
                EndHitbox();
                if (bow != null) bow.SetPhase(BowPhase.Idle);
                                ChangeState(CombatState.Disabled);
            }
            else if (_state == CombatState.Disabled) ChangeState(CombatState.Idle);
        }

        void Awake()
        {
            if (loadout == null) loadout = GetComponent<WeaponLoadout>();
            if (hitbox == null) hitbox = GetComponentInChildren<HitboxController>();
            if (bow == null) bow = GetComponent<BowController>();
            lockOn = lockOnProvider as ILockOnProvider;
            if (lockOn == null) lockOn = GetComponent<ILockOnProvider>();
            if (poise == null) poise = GetComponent<PoiseComponent>();
            if (anim == null) anim = GetComponent<CombatAnimatorBridge>();
            _input = inputProvider as ICombatInput;
            _motor = motorProvider as ICombatMotor;
        }

        void OnEnable()
        {
            if (hitbox != null) hitbox.HitLanded += OnHitLanded;
            if (poise != null)
            {
                poise.Staggered += OnStaggered;
                poise.GuardBroken += OnGuardBroken;
                poise.PoiseRecovered += OnPoiseRecovered;
            }
            if (loadout != null) _lastWeapon = loadout.Current;
        }

        void OnDisable()
        {
            if (hitbox != null) hitbox.HitLanded -= OnHitLanded;
            if (poise != null)
            {
                poise.Staggered -= OnStaggered;
                poise.GuardBroken -= OnGuardBroken;
                poise.PoiseRecovered -= OnPoiseRecovered;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float df = CombatTime.SecondsToFrames(dt);
            _clock += df;
            if (_riposteTimer > 0f) _riposteTimer -= df;

            ReadInput();
            TickFacingAndLockOn(dt);

            _stateFrame += df;
            switch (_state)
            {
                case CombatState.Idle: TickIdle(); break;
                case CombatState.AttackStartup:
                case CombatState.AttackActive:
                case CombatState.AttackRecovery: TickAttack(df); break;
                case CombatState.ParryStartup:
                case CombatState.ParryActive:
                case CombatState.ParryRecovery: TickParry(); break;
                case CombatState.Dodge: TickDodge(); break;
                case CombatState.Stagger:
                case CombatState.GuardBroken:
                    // Normally ended by PoiseComponent.PoiseRecovered. ResetPoise() is silent, so leave the state here too.
                    if (poise != null && !poise.IsStaggered && !poise.IsGuardBroken)
                    {
                        if (anim != null) anim.SetGuardBroken(false);
                        if (_motor != null) _motor.SetLocomotionScale(1f);
                        ChangeState(CombatState.Idle);
                    }
                    break;
                case CombatState.BowAim:
                case CombatState.BowDraw:
                case CombatState.BowRelease: TickBow(dt); break;
                case CombatState.WeaponSwitch: TickSwitch(df); break;
                case CombatState.Disabled: break;
            }

            if (anim != null && bow != null) anim.SetBowDraw(bow.DrawFraction);
        }

        // ---------------------------------------------------------------- input

        void ReadInput()
        {
            if (_input == null || _state == CombatState.Disabled) return;
            if (_input.LightAttackPressed) _lightBuffered = _clock;
            if (_input.HeavyAttackPressed) { _heavyBuffered = _clock; _heavyForwardBuffered = _input.Move.y > 0.5f; }
            if (_input.ParryPressed) _parryBuffered = _clock;

            // Lock-on toggle/switch input is handled by Engy's LockOnSystem, not here.

            int slot = _input.WeaponSlotPressed;
            int cycle = _input.WeaponCycle;
            if (slot >= 0 || cycle != 0)
            {
                if (CanSwitchNow()) DoSwitch(slot, cycle);
                else if (CanQueueSwitch()) { _queuedSwitchSlot = slot; _queuedCycle = cycle; }
            }
        }

        bool Buffered(float stamp) => _clock - stamp <= bufferFrames;

        void TickFacingAndLockOn(float dt)
        {
            if (anim != null && lockOn != null) anim.SetLockedOn(lockOn.IsLockedOn);
            if (_motor == null || lockOn == null || !lockOn.IsLockedOn) return;
            if (_state == CombatState.Dodge || _state == CombatState.Disabled) return;
            // During active frames and recovery the body is committed; tracking happens in startup only.
            if (_state == CombatState.AttackActive || _state == CombatState.AttackRecovery) return;
            Transform lt = lockOn.CurrentTargetTransform;
            if (lt == null) return;
            Vector3 to = lt.position - transform.position;
            to.y = 0f;
            float maxDeg = turnSpeedDegreesPerSecond * dt;
            if (_state == CombatState.AttackStartup && _attack != null)
                maxDeg = Mathf.Min(maxDeg, _attack.trackingDegrees);
            _motor.FaceDirection(to, maxDeg);
        }

        // ---------------------------------------------------------------- idle

        void TickIdle()
        {
            if (_externalLock) return;
            WeaponKind weapon = loadout != null ? loadout.Current : WeaponKind.Sword;
            WeaponDefinition def = loadout != null ? loadout.CurrentDefinition : null;

            if (weapon != _lastWeapon)
            {
                _lastWeapon = weapon;
                if (anim != null) anim.SetWeapon(weapon);
            }

            if (_suppressBowAimUntilRelease && (_input == null || !_input.AimHeld))
                _suppressBowAimUntilRelease = false;

            if (weapon == WeaponKind.Bow && _input != null && _input.AimHeld && !_suppressBowAimUntilRelease)
            {
                StartBowAim();
                return;
            }

            if (weapon != WeaponKind.Bow)
            {
                if (Buffered(_parryBuffered) && def != null && def.canParry) { _parryBuffered = -999f; StartParry(def); return; }

                if (Buffered(_lightBuffered))
                {
                    _lightBuffered = -999f;
                    if (_riposteTimer > 0f && def != null && def.riposte != null) { _riposteTimer = 0f; StartAttack(def.riposte, 0, false); return; }
                    bool forward = _input != null && _input.Move.y > 0.5f;
                    AttackDefinition a = (forward && def != null && def.thrust != null) ? def.thrust : (def != null ? def.GetLight(0) : null);
                    if (a != null) { StartAttack(a, 0, false); return; }
                }
                if (Buffered(_heavyBuffered))
                {
                    _heavyBuffered = -999f;
                    if (def != null)
                    {
                        AttackDefinition a = (_heavyForwardBuffered && def.heavyForward != null) ? def.heavyForward : def.heavy;
                        if (a != null) { StartAttack(a, 0, true); return; }
                    }
                }
            }
            else
            {
                // Bow in hand but not aiming: light/heavy do nothing unless aim is held (handled above).
                _lightBuffered = Buffered(_lightBuffered) ? _lightBuffered : -999f;
            }
        }

        // ---------------------------------------------------------------- attacks

        void StartAttack(AttackDefinition a, int comboIndex, bool heavy)
        {
            _attack = a;
            _comboIndex = comboIndex;
            _attackIsHeavy = heavy;
            _rootMotionApplied = 0f;
            _extraRecovery = 0f;
            if (poise != null) poise.HyperArmor = a.hyperArmor;
            if (_motor != null) _motor.SetLocomotionScale(loadout != null && loadout.CurrentDefinition != null ? loadout.CurrentDefinition.attackLocomotionScale : 0f);
            if (anim != null) { anim.PlayAttack(a, comboIndex); anim.SetPhase(0); }
            AttackStarted?.Invoke(a);
            ChangeState(CombatState.AttackStartup);
            if (a.startupFrames <= 0) EnterActive();
        }

        void TickAttack(float df)
        {
            if (_attack == null) { ChangeState(CombatState.Idle); return; }
            int startup = _attack.startupFrames;
            int activeEnd = startup + _attack.activeFrames;

            // Root motion spread over startup + active, eased linearly.
            int motionFrames = Mathf.Max(1, activeEnd);
            if (_state != CombatState.AttackRecovery && _motor != null && _attack.rootMotionDistance > 0f)
            {
                float target = _attack.rootMotionDistance * Mathf.Clamp01((_stateFrame) / motionFrames);
                float delta = target - _rootMotionApplied;
                _rootMotionApplied = target;
                if (delta > 0f) _motor.ApplyCombatMotion(transform.forward * delta);
            }

            switch (_state)
            {
                case CombatState.AttackStartup:
                    if (_stateFrame >= startup) EnterActive();
                    break;

                case CombatState.AttackActive:
                    if (hitbox != null) hitbox.Tick();
                    if (_stateFrame >= activeEnd)
                    {
                        EndHitbox();
                        if (anim != null) anim.SetPhase(2);
                        ChangeStateKeepingClock(CombatState.AttackRecovery);
                    }
                    break;

                case CombatState.AttackRecovery:
                    TickRecovery();
                    break;
            }
        }

        void EnterActive()
        {
            _hitboxOn = true;
            if (hitbox != null) hitbox.BeginSwing(_attack, gameObject);
            if (anim != null) anim.SetPhase(1);
            ChangeStateKeepingClock(CombatState.AttackActive);
            if (hitbox != null) hitbox.Tick();
        }

        void TickRecovery()
        {
            float rec = _stateFrame - (_attack.startupFrames + _attack.activeFrames);
            WeaponDefinition def = loadout != null ? loadout.CurrentDefinition : null;

            // Queued weapon switch.
            if ((_queuedSwitchSlot >= 0 || _queuedCycle != 0) && rec >= _attack.switchCancelStart)
            {
                int s = _queuedSwitchSlot, cy = _queuedCycle;
                _queuedSwitchSlot = -1; _queuedCycle = 0;
                FinishAttack();
                DoSwitch(s, cy);
                return;
            }

            // Combo: next light in chain.
            if (Buffered(_lightBuffered) && rec >= _attack.comboWindowStart && def != null && !_attackIsHeavy
                && _comboIndex + 1 < def.LightComboLength && _attack != def.thrust)
            {
                _lightBuffered = -999f;
                AttackDefinition next = def.GetLight(_comboIndex + 1);
                int nextIndex = _comboIndex + 1;
                FinishAttack();
                if (next != null) { StartAttack(next, nextIndex, false); return; }
            }

            // Combo finisher: heavy from the combo window.
            if (Buffered(_heavyBuffered) && rec >= _attack.comboWindowStart && def != null && !_attackIsHeavy && def.heavy != null)
            {
                _heavyBuffered = -999f;
                AttackDefinition h = def.heavy;
                FinishAttack();
                StartAttack(h, 0, true);
                return;
            }

            // Parry cancel late in recovery.
            if (Buffered(_parryBuffered) && def != null && def.canParry && rec >= _attack.recoveryFrames * 0.5f)
            {
                _parryBuffered = -999f;
                FinishAttack();
                StartParry(def);
                return;
            }

            if (rec >= _attack.recoveryFrames + _extraRecovery)
            {
                // A switch pressed early in recovery runs once recovery ends.
                if (_queuedSwitchSlot >= 0 || _queuedCycle != 0)
                {
                    int qs = _queuedSwitchSlot, qc = _queuedCycle;
                    _queuedSwitchSlot = -1; _queuedCycle = 0;
                    FinishAttack();
                    DoSwitch(qs, qc);
                    if (_state == CombatState.WeaponSwitch) return;
                }
                FinishAttack();
                ChangeState(CombatState.Idle);
            }
        }

        void FinishAttack()
        {
            EndHitbox();
            if (poise != null) poise.HyperArmor = false;
            _attack = null;
            if (_motor != null) _motor.SetLocomotionScale(1f);
            if (anim != null) anim.SetPhase(0);
        }

        void EndHitbox()
        {
            if (_hitboxOn && hitbox != null) hitbox.EndSwing();
            _hitboxOn = false;
        }

        void OnHitLanded(Hurtbox hb, HitInfo info, HitOutcome outcome)
        {
            HitLanded?.Invoke(hb, info, outcome);
            // Blocked or parried: the attacker bounces and gets extra recovery.
            if (outcome == HitOutcome.Blocked || outcome == HitOutcome.Parried || outcome == HitOutcome.PerfectParried)
                _extraRecovery += bounceRecoveryFrames;
            // Our attack was parried: we may be staggered by the defender's poise damage (handled by our PoiseComponent).
        }

        // ---------------------------------------------------------------- parry

        void StartParry(WeaponDefinition def)
        {
            _parryConnected = false;
            if (_motor != null) _motor.SetLocomotionScale(0.2f);
            if (anim != null) anim.PlayParry();
            ChangeState(CombatState.ParryStartup);
        }

        void TickParry()
        {
            WeaponDefinition def = loadout != null ? loadout.CurrentDefinition : null;
            if (def == null) { ChangeState(CombatState.Idle); return; }
            int s = def.parryStartupFrames;
            int perfectEnd = s + def.perfectParryFrames;
            int activeEnd = perfectEnd + def.normalParryFrames;

            if (_state == CombatState.ParryStartup && _stateFrame >= s) ChangeStateKeepingClock(CombatState.ParryActive);
            if (_state == CombatState.ParryActive && _stateFrame >= activeEnd)
            {
                ChangeStateKeepingClock(CombatState.ParryRecovery);
            }
            if (_state == CombatState.ParryRecovery)
            {
                int recLen = _parryConnected ? def.parrySuccessRecoveryFrames : def.parryWhiffRecoveryFrames;
                if (_stateFrame >= activeEnd + recLen)
                {
                    if (_motor != null) _motor.SetLocomotionScale(1f);
                    ChangeState(CombatState.Idle);
                }
                else if (_parryConnected && Buffered(_lightBuffered) && _riposteTimer > 0f && def.riposte != null)
                {
                    _lightBuffered = -999f;
                    _riposteTimer = 0f;
                    if (_motor != null) _motor.SetLocomotionScale(1f);
                    StartAttack(def.riposte, 0, false);
                }
            }
        }

        /// <summary>Called by this character's Hurtbox when a parryable hit arrives.</summary>
        public bool TryParryIncoming(in HitInfo hit, out bool perfect)
        {
            perfect = false;
            if (_state != CombatState.ParryActive) return false;
            WeaponDefinition def = loadout != null ? loadout.CurrentDefinition : null;
            if (def == null || !def.canParry) return false;

            // Only parry hits coming from the front.
            Vector3 toAttacker = -hit.Direction; toAttacker.y = 0f;
            if (toAttacker.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward, toAttacker) > 75f) return false;

            perfect = _stateFrame < def.parryStartupFrames + def.perfectParryFrames;
            _parryConnected = true;
            if (perfect)
            {
                _riposteTimer = def.riposteWindowFrames;
                // Punish the attacker with poise damage.
                if (hit.Attacker != null)
                {
                    PoiseComponent ap = hit.Attacker.GetComponent<PoiseComponent>();
                    if (ap != null) ap.NotifyParried(in hit, 40f);
                }
            }
            else if (hit.Attacker != null)
            {
                PoiseComponent ap = hit.Attacker.GetComponent<PoiseComponent>();
                if (ap != null) ap.NotifyParried(in hit, 15f);
            }
            if (anim != null) anim.PlayParrySuccess();
            ParrySucceeded?.Invoke(perfect);

            // Jump to recovery right after the parry connects.
            int activeEnd = def.parryStartupFrames + def.perfectParryFrames + def.normalParryFrames;
            _stateFrame = activeEnd;
            ChangeStateKeepingClock(CombatState.ParryRecovery);
            return true;
        }

        // ---------------------------------------------------------------- dodge
        // Engy's ThirdPersonController reads the dodge button and owns dodge movement and i-frames.
        // Combat only gates dodges and reacts when a dodge starts (wired by ControllerCombatBridge).

        /// <summary>Assigned to ThirdPersonController.CanDodgeGate by ControllerCombatBridge.</summary>
        public bool CanDodge()
        {
            if (_externalLock) return false;
            switch (_state)
            {
                case CombatState.AttackStartup:
                case CombatState.AttackActive:
                    return false;
                case CombatState.AttackRecovery:
                    if (_attack == null) return true;
                    return _stateFrame - (_attack.startupFrames + _attack.activeFrames) >= _attack.dodgeCancelStart;
                case CombatState.ParryStartup:
                case CombatState.ParryActive:
                    return false;
                case CombatState.ParryRecovery:
                {
                    WeaponDefinition def = loadout != null ? loadout.CurrentDefinition : null;
                    if (def == null) return true;
                    int activeEnd = def.parryStartupFrames + def.perfectParryFrames + def.normalParryFrames;
                    int recLen = _parryConnected ? def.parrySuccessRecoveryFrames : def.parryWhiffRecoveryFrames;
                    return _stateFrame >= activeEnd + recLen * 0.5f;
                }
                case CombatState.Dodge:
                case CombatState.Stagger:
                case CombatState.GuardBroken:
                case CombatState.WeaponSwitch:
                case CombatState.Disabled:
                    return false;
                default:
                    return true; // Idle, bow aim/draw/release
            }
        }

        /// <summary>Sets the source used to know when the controller's dodge has finished (ControllerCombatBridge).</summary>
        public void SetDodgeStateSource(Func<bool> controllerIsDodging)
        {
            _controllerIsDodging = controllerIsDodging;
        }

        /// <summary>
        /// Called when Engy's controller raises ThirdPersonController.Dodged.
        /// Cancels the current attack or bow draw: resets the combo, disables hitboxes and releases no arrow.
        /// </summary>
        public void NotifyControllerDodged()
        {
            if (_state == CombatState.Disabled || _state == CombatState.Stagger || _state == CombatState.GuardBroken)
                return;

            EndHitbox();
            if (hitbox != null && hitbox.IsActive) hitbox.EndSwing();
            _attack = null;
            _comboIndex = 0;
            _attackIsHeavy = false;
            _rootMotionApplied = 0f;
            _extraRecovery = 0f;
            _parryConnected = false;
            if (poise != null) poise.HyperArmor = false;

            if (bow != null)
            {
                if (bow.IsAiming && bow.Phase != BowPhase.Release && bow.Phase != BowPhase.FollowThrough)
                    bow.CancelDraw();
                else
                    bow.SetPhase(BowPhase.Idle);
            }
            if (_state == CombatState.BowAim || _state == CombatState.BowDraw || _state == CombatState.BowRelease)
                _suppressBowAimUntilRelease = _input != null && _input.AimHeld;

            _lightBuffered = _heavyBuffered = _parryBuffered = -999f;
            _queuedSwitchSlot = -1;
            _queuedCycle = 0;

            // The controller drives dodge movement itself; let normal locomotion resume afterwards.
            if (_motor != null) _motor.SetLocomotionScale(1f);
            if (anim != null)
            {
                anim.SetPhase(0);
                anim.SetCombo(0);
                anim.SetAiming(false);
                anim.SetBowDraw(0f);
            }
            Dodged?.Invoke();
            ChangeState(CombatState.Dodge);
        }

        void TickDodge()
        {
            bool done = _controllerIsDodging != null
                ? !_controllerIsDodging()
                : _stateFrame >= dodgeFallbackFrames;
            if (!done) return;
            if (_motor != null) _motor.SetLocomotionScale(1f);
            ChangeState(CombatState.Idle);
        }

        // ---------------------------------------------------------------- stagger

        void OnStaggered(PoiseComponent p, HitInfo hit)
        {
            if (_state == CombatState.Disabled) return;
            InterruptAll();
            if (anim != null) anim.PlayStagger();
            ChangeState(CombatState.Stagger);
        }

        void OnGuardBroken(PoiseComponent p, HitInfo hit)
        {
            if (_state == CombatState.Disabled) return;
            InterruptAll();
            if (anim != null) { anim.PlayStagger(); anim.SetGuardBroken(true); }
            ChangeState(CombatState.GuardBroken);
        }

        void OnPoiseRecovered(PoiseComponent p)
        {
            if (_state == CombatState.Stagger || _state == CombatState.GuardBroken)
            {
                if (anim != null) anim.SetGuardBroken(false);
                ChangeState(CombatState.Idle);
            }
        }

        void InterruptAll()
        {
            EndHitbox();
            _attack = null;
            if (poise != null) poise.HyperArmor = false;
            if (bow != null && bow.IsAiming) { bow.SetPhase(BowPhase.Idle); if (anim != null) anim.SetAiming(false); }
                        if (_motor != null) _motor.SetLocomotionScale(0f);
            _lightBuffered = _heavyBuffered = _parryBuffered = -999f;
        }

        /// <summary>Small directional flinch for hits that don't stagger. Call from the paladin's Hurtbox.HitResolved if wanted.</summary>
        public void NotifyHitReaction(in HitInfo hit)
        {
            if (anim == null) return;
            Vector3 local = transform.InverseTransformDirection(-hit.Direction);
            int dir;
            if (Mathf.Abs(local.z) >= Mathf.Abs(local.x)) dir = local.z >= 0f ? 0 : 1;
            else dir = local.x < 0f ? 2 : 3;
            anim.PlayHitReaction(dir);
        }

        // ---------------------------------------------------------------- bow

        void StartBowAim()
        {
            if (bow == null || bow.definition == null) return;
            bow.SetPhase(BowPhase.EnterAim);
            if (_motor != null) _motor.SetLocomotionScale(bow.definition.aimMoveScale);
            if (anim != null) anim.SetAiming(true);
            ChangeState(CombatState.BowAim);
        }

        void TickBow(float dt)
        {
            BowDefinition d = bow != null ? bow.definition : null;
            if (d == null) { ChangeState(CombatState.Idle); return; }

            switch (_state)
            {
                case CombatState.BowAim:
                    if (_input != null && !_input.AimHeld && _stateFrame > 2f) { ExitBow(); return; }
                    if (_stateFrame >= d.enterAimFrames + d.nockFrames)
                    {
                        bow.SetPhase(BowPhase.Draw);
                        ChangeState(CombatState.BowDraw);
                    }
                    break;

                case CombatState.BowDraw:
                    bow.TickDraw(dt);
                    bool release = _input != null && (_input.FireReleased || !_input.AimHeld);
                    if (release)
                    {
                        bow.SetPhase(BowPhase.Release);
                        Vector3 aim = ComputeAimDirection(d);
                        bool fired = bow.Release(aim, gameObject);
                        if (fired && anim != null) anim.PlayBowRelease();
                        ChangeState(CombatState.BowRelease);
                    }
                    break;

                case CombatState.BowRelease:
                    if (_stateFrame >= d.releaseFrames + d.followThroughFrames)
                    {
                        if (_input != null && _input.AimHeld)
                        {
                            // Re-nock and draw again.
                            bow.SetPhase(BowPhase.Draw);
                            ChangeState(CombatState.BowDraw);
                        }
                        else ExitBow();
                    }
                    break;
            }
        }

        Vector3 ComputeAimDirection(BowDefinition d)
        {
            Vector3 dir = cameraTransform != null ? cameraTransform.forward : transform.forward;
            if (lockOn != null && lockOn.IsLockedOn)
            {
                Vector3 from = bow != null && bow.arrowSpawn != null ? bow.arrowSpawn.position : transform.position + Vector3.up * 1.4f;
                Vector3 toTarget = (lockOn.CurrentAimPoint - from).normalized;
                float angle = Vector3.Angle(dir, toTarget);
                if (angle > 0.01f)
                    dir = Vector3.Slerp(dir, toTarget, Mathf.Clamp01(d.lockOnAimAssistDegrees / angle));
            }
            return dir.normalized;
        }

        void ExitBow()
        {
            if (bow != null) bow.SetPhase(BowPhase.Idle);
            if (anim != null) anim.SetAiming(false);
            if (_motor != null) _motor.SetLocomotionScale(1f);
            ChangeState(CombatState.Idle);
        }

        // ---------------------------------------------------------------- weapon switch

        bool CanSwitchNow()
        {
            if (_externalLock) return false;
            return _state == CombatState.Idle;
        }

        bool CanQueueSwitch()
        {
            if (_state != CombatState.AttackRecovery || _attack == null) return false;
            return true;
        }

        void DoSwitch(int slot, int cycle)
        {
            if (loadout == null) return;
            bool started = slot >= 0 ? loadout.RequestSwitch((WeaponKind)Mathf.Clamp(slot, 0, 2)) : loadout.RequestCycle(cycle);
            if (!started) return;
            if (anim != null) anim.PlaySwitch();
            if (_motor != null) _motor.SetLocomotionScale(0.5f);
            ChangeState(CombatState.WeaponSwitch);
        }

        void TickSwitch(float df)
        {
            if (loadout == null) { ChangeState(CombatState.Idle); return; }
            if (loadout.TickSwitch(df))
            {
                _lastWeapon = loadout.Current;
                if (anim != null) anim.SetWeapon(loadout.Current);
                if (_motor != null) _motor.SetLocomotionScale(1f);
                ChangeState(CombatState.Idle);
            }
        }

        // ---------------------------------------------------------------- state helpers

        void ChangeState(CombatState next)
        {
            CombatState prev = _state;
            _state = next;
            _stateFrame = 0f;
            if (anim != null) anim.SetState(next);
            if (prev != next) StateChanged?.Invoke(prev, next);
        }

        /// <summary>Phase change inside one attack/parry: keeps the frame clock running from the action start.</summary>
        void ChangeStateKeepingClock(CombatState next)
        {
            CombatState prev = _state;
            _state = next;
            if (anim != null) anim.SetState(next);
            if (prev != next) StateChanged?.Invoke(prev, next);
        }
    }
}
