using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Core;

namespace ClankerStudios.DarkPaladin.Player
{
    /// <summary>Pure helpers for the combat motor bridge and dodge gate. No allocations.</summary>
    public static class CombatMotorMath
    {
        public static float ClampLocomotionScale(float scale)
        {
            if (float.IsNaN(scale)) return 0f;
            return Mathf.Clamp01(scale);
        }

        /// <summary>
        /// Dash displacement after <paramref name="t"/> seconds. Speed eases linearly from
        /// <paramref name="startSpeed"/> to half of it over <paramref name="duration"/>, so
        /// D(t) = v0 * (t - 0.25 * t^2 / duration) and the full dash is v0 * duration * 0.75
        /// (16 m/s, 0.25 s: 16t - 16t^2, 3.0 m). Matches the curve the dash clips are planted against.
        /// </summary>
        public static float DashDistance(float t, float duration, float startSpeed)
        {
            if (duration <= 0f) return 0f;
            float tc = Mathf.Clamp(t, 0f, duration);
            return startSpeed * (tc - 0.25f * tc * tc / duration);
        }

        /// <summary>Null gate allows the dodge. Otherwise the gate decides.</summary>
        public static bool PassesDodgeGate(Func<bool> gate)
        {
            return gate == null || gate();
        }

        public static Vector3 Accumulate(Vector3 current, Vector3 delta)
        {
            if (!IsFinite(delta)) return current;
            return current + delta;
        }

        public static bool IsFinite(Vector3 v)
        {
            return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)
                || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
        }

        /// <summary>
        /// Steps current yaw toward the flattened direction by at most maxDegrees.
        /// Returns false when the direction is zero/vertical or inputs are invalid.
        /// </summary>
        public static bool TryStepYaw(float currentYaw, Vector3 worldDirection, float maxDegrees, out float newYaw)
        {
            newYaw = currentYaw;
            Vector3 flat = LocomotionMath.Flatten(worldDirection);
            if (flat.sqrMagnitude < 0.0001f) return false;
            if (float.IsNaN(maxDegrees) || float.IsInfinity(maxDegrees) || float.IsNaN(currentYaw)) return false;

            float targetYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(currentYaw, targetYaw);
            float limit = Mathf.Max(0f, maxDegrees);
            if (delta > limit) delta = limit;
            else if (delta < -limit) delta = -limit;
            newYaw = currentYaw + delta;
            return true;
        }
    }
}
