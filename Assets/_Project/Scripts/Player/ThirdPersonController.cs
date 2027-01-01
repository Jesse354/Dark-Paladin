using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Core;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.Player
{
    /// <summary>
    /// Third-person CharacterController motor.
    /// Camera-relative movement, walk/run/sprint ramp, smooth turning, gravity,
    /// coyote time and jump buffer (jump can be disabled), slope handling,
    /// dash dodge with i-frame events, lock-on strafing, null-safe animator output.
    /// Does not own health. Dodge i-frames are exposed for Michael's Health via
    /// <see cref="IsInvulnerable"/>, <see cref="DodgeIFramesBegan"/> and <see cref="DodgeIFramesEnded"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour, ICombatMotor
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Animator animator;
        [SerializeField] private LockOnSystem lockOn;

        [Header("Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 1.8f;
        [SerializeField] private float runSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 6.5f;
        [SerializeField] private float lockOnSpeedScale = 0.75f;
        [SerializeField, Range(0.05f, 0.95f)] private float walkThreshold = 0.5f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float deceleration = 24f;
        [SerializeField] private float turnSmoothTime = 0.08f;
        [SerializeField] private float lockOnTurnSmoothTime = 0.06f;

        [Header("Jump and gravity")]
        [SerializeField] private bool jumpEnabled = false;
        [SerializeField] private float jumpHeight = 1.1f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private float groundedStickVelocity = -2f;
        [SerializeField] private float terminalVelocity = -40f;

        [Header("Slopes")]
        [SerializeField] private float slopeLimit = 45f;
        [SerializeField] private float slideSpeed = 6f;
        [SerializeField] private float groundProbeDistance = 0.4f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Dodge (dash)")]
        // Jesse, Dec 31 2026: no roll. A quick, short, inhumanly fast dash in the direction of movement.
        // Distance = speed * duration * 0.75 (speed eases 100% -> 50%): 16 * 0.25 * 0.75 = 3.0 m.
        [SerializeField] private bool dodgeEnabled = true;
        [SerializeField] private float dodgeDuration = 0.25f;
        [SerializeField] private float dodgeSpeed = 16f;
        [SerializeField] private float dodgeCooldown = 0.35f;
        [SerializeField] private float iFrameStart = 0.03f;   // ~9 frames of i-frames; last 0.07 s of the dash is punishable (Gamma/Michael, Dec 31)
        [SerializeField] private float iFrameEnd = 0.18f;

        private CharacterController _cc;
        private PlayerInputActions _input;
        private JumpTiming _jumpTiming;
        private readonly RaycastHit[] _groundHits = new RaycastHit[8];

        private float _planarSpeed;
        private Vector3 _planarDirection;
        private float _verticalVelocity;
        private float _yawVelocity;
        private Vector3 _groundNormal = Vector3.up;
        private bool _grounded;
        private bool _onSteepSlope;

        private bool _dodging;
        private float _dodgeTimer;
        private float _dodgeStep;          // metres to move this frame (exact curve delta, frame-rate independent)
        private bool _dodgeMoveThisFrame;  // also true on the frame the dash ends, so the last step is not lost
        private float _dodgeCooldownTimer;
        private Vector3 _dodgeDirection;
        private bool _iFramesActive;

        private bool _hasSpeed, _hasMoveX, _hasMoveY, _hasGrounded, _hasVertical, _hasJump, _hasDash, _hasDashX, _hasDashY, _hasLockedOn, _hasSprint;
        private int _speedHash, _moveXHash, _moveYHash, _groundedHash, _verticalHash, _jumpHash, _dashHash, _dashXHash, _dashYHash, _lockedOnHash, _sprintHash;
        private Animator _cachedAnimatorForParams;

        public bool IsGrounded { get { return _grounded; } }
        public bool IsDodging { get { return _dodging; } }
        /// <summary>True while the dodge i-frame window is open.</summary>
        public bool InDodgeIFrames { get { return _iFramesActive; } }

        /// <summary>
        /// Optional gate checked when a dodge is requested. Null means dodging is allowed.
        /// When set, the dodge starts only if it returns true. Gamma's combat uses this to
        /// block dodges during attack commitment.
        /// </summary>
        public Func<bool> CanDodgeGate { get; set; }
        public bool IsInvulnerable { get { return _iFramesActive; } }
        public bool JumpEnabled { get { return jumpEnabled; } set { jumpEnabled = value; } }
        public float PlanarSpeed { get { return _planarSpeed; } }
        public LockOnSystem LockOn { get { return lockOn; } }
        public PlayerInputActions Input { get { return _input; } }

        /// <summary>Raised when dodge i-frames start. Health should begin invulnerability.</summary>
        public event Action DodgeIFramesBegan;
        /// <summary>Raised when dodge i-frames end, including when the dodge is cut short or this component is disabled.</summary>
        public event Action DodgeIFramesEnded;
        public event Action Dodged;
        public event Action Jumped;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (lockOn == null) lockOn = GetComponent<LockOnSystem>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _input = new PlayerInputActions();
            _jumpTiming.Reset();
            CacheAnimatorParameters();
            if (_cc != null) _cc.slopeLimit = Mathf.Clamp(slopeLimit, 0f, 89f);
        }

        private void OnEnable()
        {
            if (_input != null) _input.Enable();
        }

        private void OnDisable()
        {
            if (_input != null) _input.Disable();
            CancelDodge();
            _combatMotion = Vector3.zero;
            _combatMotionPending = false;
            _combatFacingPending = false;
        }

        private void OnDestroy()
        {
            CancelDodge();
            if (_input != null) _input.Dispose();
            DodgeIFramesBegan = null;
            DodgeIFramesEnded = null;
            Dodged = null;
            Jumped = null;
        }

        private float _locomotionScale = 1f;
        private Vector3 _combatMotion;
        private bool _combatMotionPending;
        private bool _combatFacingPending;
        private Vector3 _combatFacingDirection;
        private float _combatFacingMaxDegrees;

        public float LocomotionScale { get { return _locomotionScale; } }

        // ICombatMotor -----------------------------------------------------
        public Vector3 Position { get { return transform.position; } }
        public Vector3 Forward { get { return transform.forward; } }

        /// <summary>
        /// Queues a world-space combat delta (attack root motion, dodge travel).
        /// Deltas accumulate and are applied once, through CharacterController.Move,
        /// in LateUpdate so they respect collisions, slopes and steps regardless of
        /// whether combat runs before or after this controller's Update.
        /// </summary>
        public void ApplyCombatMotion(Vector3 worldDelta)
        {
            _combatMotion = CombatMotorMath.Accumulate(_combatMotion, worldDelta);
            _combatMotionPending = true;
        }

        /// <summary>
        /// Rate-limited yaw toward a world direction. Applied in LateUpdate so it wins
        /// over locomotion facing for that frame. Zero or vertical directions are ignored.
        /// </summary>
        public void FaceDirection(Vector3 worldDirection, float maxDegrees)
        {
            Vector3 flat = LocomotionMath.Flatten(worldDirection);
            if (flat.sqrMagnitude < 0.0001f) return;
            if (float.IsNaN(maxDegrees) || float.IsInfinity(maxDegrees)) return;
            _combatFacingDirection = flat;
            _combatFacingMaxDegrees = Mathf.Max(0f, maxDegrees);
            _combatFacingPending = true;
        }

        /// <summary>Scales normal locomotion input. Clamped to 0..1. NaN becomes 0.</summary>
        public void SetLocomotionScale(float scale)
        {
            _locomotionScale = CombatMotorMath.ClampLocomotionScale(scale);
        }

        private void LateUpdate()
        {
            if (_cc == null) return;
            if (_combatMotionPending)
            {
                Vector3 delta = _combatMotion;
                _combatMotion = Vector3.zero;
                _combatMotionPending = false;
                if (delta.sqrMagnitude > 0.0000001f) _cc.Move(delta);
            }
            if (_combatFacingPending)
            {
                _combatFacingPending = false;
                float yaw;
                if (CombatMotorMath.TryStepYaw(transform.eulerAngles.y, _combatFacingDirection, _combatFacingMaxDegrees, out yaw))
                {
                    transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    _yawVelocity = 0f;
                }
            }
        }

        public void SetCamera(Transform cam) { cameraTransform = cam; }

        public void SetLockOn(LockOnSystem system) { lockOn = system; }

        /// <summary>Assign the Animator that lives on the shared humanoid rig once it is parented under the player.</summary>
        public void SetAnimator(Animator value)
        {
            animator = value;
            CacheAnimatorParameters();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _cc == null || _input == null) return;

            if (lockOn != null) lockOn.ValidateCurrent();

            Vector2 moveInput = _input.Move.ReadValue<Vector2>();
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();
            moveInput = moveInput * _locomotionScale;
            bool sprint = _input.Sprint.IsPressed();
            bool jumpPressed = _input.Jump.WasPressedThisFrame();
            bool dodgePressed = _input.Dodge.WasPressedThisFrame();

            if (_input.LockOn.WasPressedThisFrame() && lockOn != null) lockOn.ToggleLockOn();
            if (lockOn != null && lockOn.IsLockedOn && _input.SwitchTarget.WasPressedThisFrame())
                lockOn.SwitchToLookTarget();

            ProbeGround();
            UpdateDodge(dodgePressed, moveInput, dt);
            UpdateLocomotion(moveInput, sprint, jumpPressed, dt);
            UpdateAnimator(moveInput, sprint);
        }

        private void ProbeGround()
        {
            _grounded = _cc.isGrounded;
            _groundNormal = Vector3.up;
            _onSteepSlope = false;

            Vector3 origin = transform.position + Vector3.up * (_cc.radius + 0.05f);
            float distance = _cc.radius + groundProbeDistance;
            int hits = Physics.SphereCastNonAlloc(origin, Mathf.Max(0.05f, _cc.radius * 0.9f), Vector3.down, _groundHits, distance, groundMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit h = _groundHits[i];
                if (h.collider == null) continue;
                if (h.collider.transform == transform || h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < best && h.normal.sqrMagnitude > 0.01f)
                {
                    best = h.distance;
                    _groundNormal = h.normal;
                }
            }

            if (_grounded && LocomotionMath.SlopeAngle(_groundNormal) > slopeLimit + 0.5f)
                _onSteepSlope = true;
        }

        private void UpdateDodge(bool dodgePressed, Vector2 moveInput, float dt)
        {
            if (_dodgeCooldownTimer > 0f) _dodgeCooldownTimer -= dt;

            if (_dodging)
            {
                AdvanceDodge(dt);
                return;
            }

            if (!dodgeEnabled || !dodgePressed || !_grounded || _onSteepSlope || _dodgeCooldownTimer > 0f) return;
            if (!CombatMotorMath.PassesDodgeGate(CanDodgeGate)) return;

            // Dash the same way the player is moving: lock-on-relative while locked, camera-relative otherwise.
            bool lockedNow = lockOn != null && lockOn.IsLockedOn;
            Vector3 dir = lockedNow ? LockOnRelative(moveInput) : CameraRelative(moveInput);
            if (dir.sqrMagnitude < 0.0001f)
            {
                // No stick input (not yet decided by Jesse): back-step while locked, forward otherwise.
                Vector3 fwd = LocomotionMath.Flatten(transform.forward);
                dir = lockedNow ? -fwd : fwd;
            }
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;

            _dodgeDirection = dir.normalized;
            _dodging = true;
            _dodgeTimer = 0f;
            _planarSpeed = 0f;
            Action dodged = Dodged;
            if (dodged != null) dodged();
            // The press frame covers the first interval (clip frame 0 -> 1), so 15 frames at 60 fps
            // finish exactly on clip frame 15.
            AdvanceDodge(dt);
            if (animator != null && AnimatorReady())
            {
                // Direction relative to the paladin's facing: x = right, y = forward.
                Vector3 local = transform.InverseTransformDirection(_dodgeDirection);
                if (_hasDashX) animator.SetFloat(_dashXHash, local.x);
                if (_hasDashY) animator.SetFloat(_dashYHash, local.z);
                if (_hasDash) animator.SetTrigger(_dashHash);
            }
        }

        /// <summary>
        /// Advances the dash clock by dt and queues the exact displacement for this frame from the
        /// analytic curve, so total distance is 3.0 m at any frame rate and matches the clips' foot plants.
        /// </summary>
        private void AdvanceDodge(float dt)
        {
            float prev = _dodgeTimer;
            _dodgeTimer += dt;
            _dodgeStep = CombatMotorMath.DashDistance(_dodgeTimer, dodgeDuration, dodgeSpeed)
                       - CombatMotorMath.DashDistance(prev, dodgeDuration, dodgeSpeed);
            _dodgeMoveThisFrame = true;

            bool inWindow = _dodgeTimer >= iFrameStart && _dodgeTimer <= iFrameEnd;
            if (inWindow && !_iFramesActive) BeginIFrames();
            if (!inWindow && _iFramesActive) EndIFrames();

            if (_dodgeTimer >= dodgeDuration)
            {
                _dodging = false;
                _dodgeCooldownTimer = dodgeCooldown;
                if (_iFramesActive) EndIFrames();
            }
        }

        /// <summary>Ends a dodge early and guarantees the i-frame end event fires if i-frames were active.</summary>
        public void CancelDodge()
        {
            _dodging = false;
            _dodgeTimer = 0f;
            _dodgeStep = 0f;
            _dodgeMoveThisFrame = false;
            if (_iFramesActive) EndIFrames();
        }

        private void BeginIFrames()
        {
            _iFramesActive = true;
            Action h = DodgeIFramesBegan;
            if (h != null) h();
        }

        private void EndIFrames()
        {
            if (!_iFramesActive) return;
            _iFramesActive = false;
            Action h = DodgeIFramesEnded;
            if (h != null) h();
        }

        private void UpdateLocomotion(Vector2 moveInput, bool sprint, bool jumpPressed, float dt)
        {
            bool locked = lockOn != null && lockOn.IsLockedOn;
            Vector3 desiredDir = locked ? LockOnRelative(moveInput) : CameraRelative(moveInput);
            float magnitude = Mathf.Clamp01(moveInput.magnitude);

            if (_dodgeMoveThisFrame)
            {
                _dodgeMoveThisFrame = false;
                ApplyGravity(false, dt);
                _cc.Move(_dodgeDirection * _dodgeStep + Vector3.up * (_verticalVelocity * dt));
                // While locked, keep facing the target so a side or back dash reads as a step, not a turn.
                Vector3 face = _dodgeDirection;
                if (locked && lockOn.CurrentTarget != null && lockOn.CurrentTarget.TargetTransform != null)
                {
                    Vector3 toTarget = LocomotionMath.Flatten(lockOn.CurrentTarget.AimPoint - transform.position);
                    if (toTarget.sqrMagnitude > 0.0001f) face = toTarget.normalized;
                }
                FaceDirection(face, turnSmoothTime, dt);
                return;
            }

            float targetSpeed = LocomotionMath.TargetSpeed(magnitude, sprint && !locked, walkSpeed, runSpeed, sprintSpeed, walkThreshold);
            if (locked) targetSpeed *= lockOnSpeedScale;
            if (_onSteepSlope) targetSpeed = 0f;

            _planarSpeed = LocomotionMath.ApproachSpeed(_planarSpeed, targetSpeed, acceleration, deceleration, dt);
            if (desiredDir.sqrMagnitude > 0.0001f) _planarDirection = desiredDir;
            else if (_planarSpeed <= 0.01f) _planarDirection = Vector3.zero;

            Vector3 planar = _planarDirection * _planarSpeed;
            if (_grounded && !_onSteepSlope) planar = LocomotionMath.ProjectOnGround(planar, _groundNormal);

            if (_onSteepSlope)
            {
                Vector3 slide = LocomotionMath.Flatten(_groundNormal);
                planar += slide * slideSpeed;
            }

            _jumpTiming.Tick(_grounded, jumpPressed, coyoteTime, jumpBufferTime, dt);
            bool jumped = false;
            if (_jumpTiming.TryConsumeJump(_grounded, jumpEnabled))
            {
                _verticalVelocity = Mathf.Sqrt(Mathf.Max(0f, jumpHeight) * -2f * gravity);
                _jumpTiming.NotifyJumped();
                _grounded = false;
                jumped = true;
                Action j = Jumped;
                if (j != null) j();
                if (animator != null && _hasJump && AnimatorReady()) animator.SetTrigger(_jumpHash);
            }

            ApplyGravity(jumped, dt);

            _cc.Move((planar + Vector3.up * _verticalVelocity) * dt);

            if (locked)
            {
                ILockOnTarget target = lockOn.CurrentTarget;
                if (target != null && target.TargetTransform != null)
                {
                    Vector3 to = LocomotionMath.Flatten(target.AimPoint - transform.position);
                    FaceDirection(to, lockOnTurnSmoothTime, dt);
                }
            }
            else if (desiredDir.sqrMagnitude > 0.0001f)
            {
                FaceDirection(desiredDir, turnSmoothTime, dt);
            }
        }

        private void ApplyGravity(bool jumpedThisFrame, float dt)
        {
            if (_grounded && !jumpedThisFrame && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickVelocity;
                return;
            }
            _verticalVelocity += gravity * dt;
            if (_verticalVelocity < terminalVelocity) _verticalVelocity = terminalVelocity;
        }

        private Vector3 CameraRelative(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;
            Transform cam = cameraTransform;
            Vector3 forward = cam != null ? LocomotionMath.Flatten(cam.forward) : Vector3.forward;
            Vector3 right = cam != null ? LocomotionMath.Flatten(cam.right) : Vector3.right;
            if (forward.sqrMagnitude < 0.0001f) forward = cam != null ? LocomotionMath.Flatten(cam.up) : Vector3.forward;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            if (right.sqrMagnitude < 0.0001f) right = Vector3.Cross(Vector3.up, forward);
            Vector3 dir = forward * input.y + right * input.x;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero;
        }

        /// <summary>Strafe basis while locked on: forward is toward the target, right is perpendicular.</summary>
        private Vector3 LockOnRelative(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;
            ILockOnTarget target = lockOn.CurrentTarget;
            Vector3 forward = transform.forward;
            if (target != null && target.TargetTransform != null)
            {
                Vector3 to = LocomotionMath.Flatten(target.AimPoint - transform.position);
                if (to.sqrMagnitude > 0.0001f) forward = to;
            }
            forward = LocomotionMath.Flatten(forward);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 dir = forward * input.y + right * input.x;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero;
        }

        private void FaceDirection(Vector3 direction, float smoothTime, float dt)
        {
            direction = LocomotionMath.Flatten(direction);
            if (direction.sqrMagnitude < 0.0001f) return;
            float targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float yaw = LocomotionMath.SmoothYaw(transform.eulerAngles.y, targetYaw, smoothTime, dt, ref _yawVelocity);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private bool AnimatorReady()
        {
            return animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;
        }

        private void CacheAnimatorParameters()
        {
            _hasSpeed = _hasMoveX = _hasMoveY = _hasGrounded = _hasVertical = _hasJump = _hasDash = _hasDashX = _hasDashY = _hasLockedOn = _hasSprint = false;
            _cachedAnimatorForParams = animator;
            if (animator == null || animator.runtimeAnimatorController == null) return;

            _speedHash = Animator.StringToHash("Speed");
            _moveXHash = Animator.StringToHash("MoveX");
            _moveYHash = Animator.StringToHash("MoveY");
            _groundedHash = Animator.StringToHash("Grounded");
            _verticalHash = Animator.StringToHash("VerticalSpeed");
            _jumpHash = Animator.StringToHash("Jump");
            // One animator name set, shared with Gamma's docs and Epsilon's clips: Dash trigger + DashX/DashY (local direction).
            _dashHash = Animator.StringToHash("Dash");
            _dashXHash = Animator.StringToHash("DashX");
            _dashYHash = Animator.StringToHash("DashY");
            _lockedOnHash = Animator.StringToHash("IsLockedOn");
            _sprintHash = Animator.StringToHash("Sprinting");

            AnimatorControllerParameter[] ps = animator.parameters;
            if (ps == null) return;
            for (int i = 0; i < ps.Length; i++)
            {
                int h = ps[i].nameHash;
                if (h == _speedHash) _hasSpeed = true;
                else if (h == _moveXHash) _hasMoveX = true;
                else if (h == _moveYHash) _hasMoveY = true;
                else if (h == _groundedHash) _hasGrounded = true;
                else if (h == _verticalHash) _hasVertical = true;
                else if (h == _jumpHash) _hasJump = true;
                else if (h == _dashHash) _hasDash = true;
                else if (h == _dashXHash) _hasDashX = true;
                else if (h == _dashYHash) _hasDashY = true;
                else if (h == _lockedOnHash) _hasLockedOn = true;
                else if (h == _sprintHash) _hasSprint = true;
            }
        }

        private void UpdateAnimator(Vector2 moveInput, bool sprint)
        {
            if (animator != _cachedAnimatorForParams) CacheAnimatorParameters();
            if (!AnimatorReady()) return;

            float normalized = sprintSpeed > 0.01f ? Mathf.Clamp01(_planarSpeed / sprintSpeed) : 0f;
            if (_hasSpeed) animator.SetFloat(_speedHash, normalized, 0.1f, Time.deltaTime);
            if (_hasMoveX) animator.SetFloat(_moveXHash, moveInput.x, 0.1f, Time.deltaTime);
            if (_hasMoveY) animator.SetFloat(_moveYHash, moveInput.y, 0.1f, Time.deltaTime);
            if (_hasGrounded) animator.SetBool(_groundedHash, _grounded);
            if (_hasVertical) animator.SetFloat(_verticalHash, _verticalVelocity);
            if (_hasLockedOn) animator.SetBool(_lockedOnHash, lockOn != null && lockOn.IsLockedOn);
            if (_hasSprint) animator.SetBool(_sprintHash, sprint && _planarSpeed > runSpeed * 0.9f);
        }
    }
}
