using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Pure lock-on scoring. Candidates are supplied by the caller; no scene queries.</summary>
    public static class LockOnMath
    {
        /// <summary>
        /// True if the direction from the camera to the target lies inside the view cone
        /// and within range. <paramref name="viewHalfAngle"/> is in degrees.
        /// </summary>
        public static bool IsInView(Vector3 cameraPosition, Vector3 cameraForward, Vector3 targetPosition, float maxDistance, float viewHalfAngle)
        {
            Vector3 to = targetPosition - cameraPosition;
            float dist = to.magnitude;
            if (dist > maxDistance) return false;
            if (dist < 0.0001f) return true;
            if (cameraForward.sqrMagnitude < 0.0001f) return false;
            float angle = Vector3.Angle(cameraForward, to);
            return angle <= Mathf.Clamp(viewHalfAngle, 0f, 180f);
        }

        /// <summary>
        /// Score for nearest-in-view selection. Lower is better. Distance dominates,
        /// with a small penalty for being off-center so ties prefer the centered target.
        /// Returns negative if the candidate is not eligible.
        /// </summary>
        public static float Score(Vector3 cameraPosition, Vector3 cameraForward, Vector3 targetPosition, float maxDistance, float viewHalfAngle)
        {
            if (!IsInView(cameraPosition, cameraForward, targetPosition, maxDistance, viewHalfAngle)) return -1f;
            Vector3 to = targetPosition - cameraPosition;
            float dist = to.magnitude;
            float angle = dist < 0.0001f ? 0f : Vector3.Angle(cameraForward, to);
            return dist + angle * 0.01f;
        }

        /// <summary>
        /// Picks the index of the best candidate. Scores below zero are ineligible.
        /// Returns -1 if none qualify. <paramref name="excludeIndex"/> is skipped (used when switching).
        /// </summary>
        public static int SelectBest(float[] scores, int count, int excludeIndex)
        {
            if (scores == null || count <= 0) return -1;
            if (count > scores.Length) count = scores.Length;
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (i == excludeIndex) continue;
                float s = scores[i];
                if (s < 0f) continue;
                if (s < bestScore)
                {
                    bestScore = s;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// Score for look-direction switching. Lower is better: the angle (degrees) between the camera's
        /// forward and the direction to the target. Returns negative if out of range or out of view.
        /// </summary>
        public static float LookScore(Vector3 cameraPosition, Vector3 cameraForward, Vector3 targetPosition, float maxDistance, float viewHalfAngle)
        {
            if (!IsInView(cameraPosition, cameraForward, targetPosition, maxDistance, viewHalfAngle)) return -1f;
            Vector3 to = targetPosition - cameraPosition;
            return to.sqrMagnitude < 0.00000001f ? 0f : Vector3.Angle(cameraForward, to);
        }

        /// <summary>
        /// Switch target: among eligible candidates, pick the next one to the right (positive)
        /// or left (negative) of the current target in screen-horizontal angle.
        /// If none lie in that direction, wrap to the farthest in the opposite direction.
        /// signedHorizontal[i] is the signed angle of candidate i relative to the current target.
        /// eligible[i] false skips the candidate. currentIndex is skipped.
        /// </summary>
        public static int SelectSwitch(float[] signedHorizontal, bool[] eligible, int count, int currentIndex, int direction)
        {
            if (signedHorizontal == null || eligible == null || count <= 0) return -1;
            if (count > signedHorizontal.Length) count = signedHorizontal.Length;
            if (count > eligible.Length) count = eligible.Length;
            int dir = direction >= 0 ? 1 : -1;

            int best = -1;
            float bestDelta = float.MaxValue;
            int wrap = -1;
            float wrapDelta = -1f;

            for (int i = 0; i < count; i++)
            {
                if (i == currentIndex || !eligible[i]) continue;
                float signed = signedHorizontal[i] * dir;
                if (signed > 0.001f)
                {
                    if (signed < bestDelta)
                    {
                        bestDelta = signed;
                        best = i;
                    }
                }
                else
                {
                    float mag = Mathf.Abs(signedHorizontal[i]);
                    if (mag > wrapDelta)
                    {
                        wrapDelta = mag;
                        wrap = i;
                    }
                }
            }

            return best >= 0 ? best : wrap;
        }
    }
}
