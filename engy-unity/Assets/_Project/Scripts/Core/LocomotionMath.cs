using UnityEngine;

namespace ClankerStudios.DarkPaladin.Core
{
    /// <summary>
    /// Pure locomotion math shared by the controller and the offline logic tests.
    /// No Unity object access, no allocations.
    /// </summary>
    public static class LocomotionMath
    {
        /// <summary>
        /// Maps stick deflection (0..1) to a target planar speed.
        /// Below <paramref name="walkThreshold"/> the speed ramps linearly from 0 to walk speed
        /// (analog walk). Above it the speed ramps linearly from walk to run. Sprint overrides
        /// to sprint speed scaled by deflection, never slower than run at full deflection.
        /// </summary>
        public static float TargetSpeed(float inputMagnitude, bool sprint, float walkSpeed, float runSpeed, float sprintSpeed, float walkThreshold)
        {
            float m = Mathf.Clamp01(inputMagnitude);
            if (m <= 0.0001f) return 0f;

            walkSpeed = Mathf.Max(0f, walkSpeed);
            runSpeed = Mathf.Max(walkSpeed, runSpeed);
            sprintSpeed = Mathf.Max(runSpeed, sprintSpeed);
            float threshold = Mathf.Clamp(walkThreshold, 0.05f, 0.95f);

            if (sprint)
            {
                // Sprint keeps analog control but starts from run speed at the walk threshold.
                if (m <= threshold) return Mathf.Lerp(0f, runSpeed, m / threshold);
                return Mathf.Lerp(runSpeed, sprintSpeed, (m - threshold) / (1f - threshold));
            }

            if (m <= threshold) return walkSpeed * (m / threshold);
            return Mathf.Lerp(walkSpeed, runSpeed, (m - threshold) / (1f - threshold));
        }

        /// <summary>Moves <paramref name="current"/> toward <paramref name="target"/> using separate accel/decel rates.</summary>
        public static float ApproachSpeed(float current, float target, float acceleration, float deceleration, float deltaTime)
        {
            if (deltaTime <= 0f) return current;
            float rate = target > current ? Mathf.Max(0f, acceleration) : Mathf.Max(0f, deceleration);
            return Mathf.MoveTowards(current, target, rate * deltaTime);
        }

        /// <summary>
        /// Projects a planar velocity onto the ground plane so movement follows slopes
        /// without gaining speed downhill. Returns the input when the normal is unusable.
        /// </summary>
        public static Vector3 ProjectOnGround(Vector3 planarVelocity, Vector3 groundNormal)
        {
            if (groundNormal.sqrMagnitude < 0.0001f) return planarVelocity;
            Vector3 n = groundNormal.normalized;
            if (n.y <= 0.01f) return planarVelocity;
            Vector3 projected = Vector3.ProjectOnPlane(planarVelocity, n);
            float planarMag = new Vector2(planarVelocity.x, planarVelocity.z).magnitude;
            if (projected.sqrMagnitude < 0.000001f) return Vector3.zero;
            return projected.normalized * planarMag;
        }

        /// <summary>Angle in degrees between the ground normal and world up.</summary>
        public static float SlopeAngle(Vector3 groundNormal)
        {
            if (groundNormal.sqrMagnitude < 0.0001f) return 0f;
            return Vector3.Angle(groundNormal.normalized, Vector3.up);
        }

        /// <summary>
        /// Smoothly rotates a yaw (degrees) toward a target yaw. Returns the new yaw.
        /// </summary>
        public static float SmoothYaw(float currentYaw, float targetYaw, float smoothTime, float deltaTime, ref float yawVelocity)
        {
            if (smoothTime <= 0f || deltaTime <= 0f)
            {
                yawVelocity = 0f;
                return targetYaw;
            }
            return Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, smoothTime, Mathf.Infinity, deltaTime);
        }

        /// <summary>Flattens a direction onto the XZ plane and normalizes it. Zero if vertical.</summary>
        public static Vector3 Flatten(Vector3 v)
        {
            v.y = 0f;
            float sq = v.sqrMagnitude;
            if (sq < 0.000001f) return Vector3.zero;
            return v / Mathf.Sqrt(sq);
        }
    }
}
