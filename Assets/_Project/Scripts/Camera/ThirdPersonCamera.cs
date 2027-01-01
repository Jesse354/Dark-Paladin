using UnityEngine;
using UnityEngine.InputSystem;
using ClankerStudios.DarkPaladin.Combat;
using ClankerStudios.DarkPaladin.Core;

namespace ClankerStudios.DarkPaladin.CameraSystem
{
    /// <summary>
    /// Custom third-person orbit camera. Cinemachine 3 is in the manifest for later
    /// cinematic shots, but gameplay framing, collision and lock-on are owned here so
    /// the rig does not depend on authored Cinemachine components or scene assets.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private LockOnSystem lockOn;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.55f, 0f);
        [SerializeField] private float distance = 4.2f;
        [SerializeField] private float shoulderOffset = 0.55f;
        [SerializeField] private float minDistance = 0.6f;

        [Header("Look")]
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float gamepadSensitivity = 140f;
        [SerializeField] private bool invertY = false;
        [SerializeField] private float minPitch = -35f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float lockOnPitch = 12f;
        [SerializeField] private float lockOnRotationSharpness = 10f;
        [SerializeField] private float lockOnFramingBias = 0.35f;

        [Header("Collision")]
        [SerializeField] private float collisionRadius = 0.22f;
        [SerializeField] private float collisionPadding = 0.05f;
        [SerializeField] private float pullOutSpeed = 6f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private float _yaw;
        private float _pitch = 12f;
        private float _currentDistance;
        private InputAction _look;
        private bool _ownsLook;
        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private Transform _targetRoot;

        public float Yaw { get { return _yaw; } }
        public float Pitch { get { return _pitch; } }

        private void Awake()
        {
            _currentDistance = distance;
            if (target != null)
            {
                _targetRoot = target;
                _yaw = target.eulerAngles.y;
            }
            _look = new InputAction("CameraLook", InputActionType.Value);
            _look.AddBinding("<Mouse>/delta");
            _look.AddBinding("<Gamepad>/rightStick");
            _ownsLook = true;
        }

        private void OnEnable()
        {
            if (_look != null) _look.Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            if (_look != null) _look.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            if (_ownsLook && _look != null) _look.Dispose();
        }

        public void SetTarget(Transform follow, LockOnSystem lockOnSystem)
        {
            target = follow;
            _targetRoot = follow;
            lockOn = lockOnSystem;
            if (follow != null) _yaw = follow.eulerAngles.y;
            if (lockOn != null) lockOn.SetCamera(transform);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            if (dt < 0f) dt = 0f;

            bool locked = lockOn != null && lockOn.IsLockedOn && lockOn.CurrentTarget != null && lockOn.CurrentTarget.TargetTransform != null;
            if (locked) UpdateLockOnAngles(dt);
            else UpdateFreeLook();

            _pitch = CameraMath.ClampPitch(_pitch, minPitch, maxPitch);

            Vector3 pivot = target.position + pivotOffset;
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 back = rotation * Vector3.back;
            Vector3 right = rotation * Vector3.right;
            Vector3 shoulder = right * shoulderOffset;

            Vector3 castOrigin = pivot;
            Vector3 desired = pivot + shoulder + back * distance;
            Vector3 castDir = desired - castOrigin;
            float castLen = castDir.magnitude;
            float hitDistance = distance;
            if (castLen > 0.0001f)
            {
                castDir /= castLen;
                int count = Physics.SphereCastNonAlloc(castOrigin, collisionRadius, castDir, _hits, castLen, collisionMask, QueryTriggerInteraction.Ignore);
                float nearest = float.MaxValue;
                bool hitAny = false;
                for (int i = 0; i < count; i++)
                {
                    RaycastHit h = _hits[i];
                    if (h.collider == null) continue;
                    Transform ht = h.collider.transform;
                    if (_targetRoot != null && (ht == _targetRoot || ht.IsChildOf(_targetRoot))) continue;
                    if (h.distance <= 0f && h.point == Vector3.zero) continue;
                    if (h.distance < nearest)
                    {
                        nearest = h.distance;
                        hitAny = true;
                    }
                }
                if (hitAny)
                {
                    float allowed = CameraMath.CollisionDistanceFromHit(nearest, collisionRadius, collisionPadding, minDistance);
                    // Convert cast distance into orbit distance along the back vector.
                    float ratio = distance > 0.001f ? castLen / distance : 1f;
                    hitDistance = ratio > 0.001f ? allowed / ratio : allowed;
                    if (hitDistance > distance) hitDistance = distance;
                }
            }

            _currentDistance = CameraMath.SmoothCollisionDistance(_currentDistance, distance, hitDistance, pullOutSpeed, dt);
            Vector3 position = pivot + shoulder * Mathf.Clamp01(_currentDistance / Mathf.Max(0.01f, distance)) + back * _currentDistance;
            transform.position = position;

            if (locked)
            {
                Vector3 aim = lockOn.CurrentTarget.AimPoint;
                Vector3 frame = CameraMath.FramingPoint(pivot, aim, lockOnFramingBias);
                Vector3 look = frame - transform.position;
                if (look.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                else transform.rotation = rotation;
            }
            else
            {
                transform.rotation = rotation;
            }
        }

        private void UpdateFreeLook()
        {
            if (_look == null) return;
            Vector2 delta = _look.ReadValue<Vector2>();
            bool gamepad = _look.activeControl != null && _look.activeControl.device is Gamepad;
            float sx, sy;
            if (gamepad)
            {
                sx = delta.x * gamepadSensitivity * Time.deltaTime;
                sy = delta.y * gamepadSensitivity * Time.deltaTime;
            }
            else
            {
                sx = delta.x * mouseSensitivity;
                sy = delta.y * mouseSensitivity;
            }
            _yaw = CameraMath.WrapAngle(_yaw + sx);
            _pitch += invertY ? sy : -sy;
        }

        private void UpdateLockOnAngles(float dt)
        {
            ILockOnTarget t = lockOn.CurrentTarget;
            Vector3 pivot = target.position + pivotOffset;
            Vector3 aim = t.AimPoint;
            float desiredYaw = CameraMath.LockOnYaw(pivot, aim, _yaw);
            float desiredPitch = lockOnPitch;
            // Slight pitch toward the target so tall or low targets stay framed.
            float framed = CameraMath.LockOnPitch(pivot, aim, lockOnPitch);
            desiredPitch = Mathf.Lerp(lockOnPitch, framed, 0.5f);

            float k = 1f - Mathf.Exp(-lockOnRotationSharpness * Mathf.Max(0f, dt));
            _yaw = Mathf.LerpAngle(_yaw, desiredYaw, k);
            _pitch = Mathf.Lerp(_pitch, desiredPitch, k);

            // Allow small manual orbit while locked, without breaking the lock.
            if (_look != null)
            {
                Vector2 delta = _look.ReadValue<Vector2>();
                bool gamepad = _look.activeControl != null && _look.activeControl.device is Gamepad;
                float sx = gamepad ? delta.x * gamepadSensitivity * dt * 0.15f : delta.x * mouseSensitivity * 0.15f;
                _yaw += sx;
            }
        }
    }
}
