using UnityEngine;

namespace ClankerStudios.DarkPaladin.CameraSystem
{
    /// <summary>Pure camera math: pitch clamp, collision pull-in smoothing, lock-on framing.</summary>
    public static class CameraMath
    {
        public static float ClampPitch(float pitch, float minPitch, float maxPitch)
        {
            if (minPitch > maxPitch)
            {
                float t = minPitch;
                minPitch = maxPitch;
                maxPitch = t;
            }
            return Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        /// <summary>
        /// Wraps yaw into (-180, 180].
        /// </summary>
        public static float WrapAngle(float degrees)
        {
            degrees = Mathf.Repeat(degrees + 180f, 360f) - 180f;
            if (degrees <= -180f) degrees += 360f;
            return degrees;
        }

        /// <summary>
        /// Collision distance: pull in immediately to the hit distance, ease back out.
        /// <paramref name="hitDistance"/> is the unobstructed distance when nothing was hit.
        /// </summary>
        public static float SmoothCollisionDistance(float current, float desired, float hitDistance, float pullOutSpeed, float deltaTime)
        {
            float target = Mathf.Min(desired, hitDistance);
            if (target < 0f) target = 0f;
            if (target <= current) return target; // snap inward so the camera never clips for a frame
            if (deltaTime <= 0f) return current;
            return Mathf.MoveTowards(current, target, Mathf.Max(0f, pullOutSpeed) * deltaTime);
        }

        /// <summary>
        /// Desired camera distance when a spherecast hit something.
        /// </summary>
        public static float CollisionDistanceFromHit(float hitDistance, float sphereRadius, float padding, float minDistance)
        {
            float d = hitDistance - Mathf.Max(0f, sphereRadius) - Mathf.Max(0f, padding);
            return Mathf.Max(Mathf.Max(0f, minDistance), d);
        }

        /// <summary>
        /// Yaw that looks from the pivot toward a target, flattened. Falls back to current yaw if the target is overhead.
        /// </summary>
        public static float LockOnYaw(Vector3 pivot, Vector3 target, float fallbackYaw)
        {
            Vector3 to = target - pivot;
            to.y = 0f;
            if (to.sqrMagnitude < 0.0001f) return fallbackYaw;
            return Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Pitch that frames a point. Positive pitch looks down.
        /// </summary>
        public static float LockOnPitch(Vector3 pivot, Vector3 target, float fallbackPitch)
        {
            Vector3 to = target - pivot;
            float planar = new Vector2(to.x, to.z).magnitude;
            if (planar < 0.0001f && Mathf.Abs(to.y) < 0.0001f) return fallbackPitch;
            return -Mathf.Atan2(to.y, planar) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Blend a framing point between the player pivot and the target aim point.
        /// bias 0 = pivot, 1 = target.
        /// </summary>
        public static Vector3 FramingPoint(Vector3 pivot, Vector3 target, float bias)
        {
            return Vector3.Lerp(pivot, target, Mathf.Clamp01(bias));
        }
    }
}
