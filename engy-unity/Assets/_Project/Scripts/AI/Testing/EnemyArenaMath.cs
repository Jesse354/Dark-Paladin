using System;
using System.Globalization;
using ClankerStudios.DarkPaladin.Level;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>Engine-free layout and readouts for the enemy test arena.</summary>
    public static class EnemyArenaMath
    {
        public const float FloorSize = 20f;
        public const float PlayerX = 0f;
        public const float PlayerZ = -9f;
        public const float ArcherX = 0f;
        public const float ArcherZ = 11f;
        public const float LedgeHeight = 3f;
        public const float LedgeFrontZ = 9f;
        public const float LedgeHalfWidth = 2.5f;
        public const float BodyRadius = 0.4f;
        public const int WaypointCount = 4;

        static readonly float[] waypointX = { -3f, 3f, 3f, -3f };
        static readonly float[] waypointZ = { 1f, 1f, 5f, 5f };

        public static float WaypointX(int i) { return waypointX[Check(i)]; }
        public static float WaypointZ(int i) { return waypointZ[Check(i)]; }
        public static string WaypointName(int i) { return "WP_0" + (Check(i) + 1).ToString(CultureInfo.InvariantCulture); }

        static int Check(int i)
        {
            if (i < 0 || i >= WaypointCount) throw new ArgumentOutOfRangeException("i");
            return i;
        }

        public static float Remaining(AttackPhase phase, float elapsed, float telegraph, float active, float recovery)
        {
            float duration;
            switch (phase)
            {
                case AttackPhase.Telegraph: duration = telegraph; break;
                case AttackPhase.Active: duration = active; break;
                case AttackPhase.Recovery: duration = recovery; break;
                default: return 0f;
            }
            return Math.Max(0f, duration - elapsed);
        }

        public static string Seconds(float value)
        {
            return Math.Max(0f, value).ToString("0.00", CultureInfo.InvariantCulture) + " s";
        }

        /// <summary>Keep a ground enemy inside the walls and out of the archer ledge (local arena coordinates).</summary>
        public static void ClampGround(ref float x, ref float z)
        {
            float limit = FloorSize * 0.5f - BodyRadius;
            x = Math.Max(-limit, Math.Min(limit, x));
            z = Math.Max(-limit, Math.Min(limit, z));

            float hw = LedgeHalfWidth + BodyRadius;
            float front = LedgeFrontZ - BodyRadius;
            if (z > front && x > -hw && x < hw)
            {
                float toFront = z - front;
                float toSide = hw - Math.Abs(x);
                if (toFront <= toSide) z = front;
                else x = x < 0f ? -hw : hw;
            }
        }

        /// <summary>An initial, uncleared snapshot for the F3 fallback, so even a cleared encounter respawns.</summary>
        public static CheckpointSnapshot InitialSnapshot(string checkpointId)
        {
            var s = new CheckpointSnapshot();
            s.CheckpointId = checkpointId ?? "";
            if (!string.IsNullOrEmpty(checkpointId)) s.CustomFlags[checkpointId + ".cleared"] = false;
            return s;
        }
    }

    /// <summary>Measures time from the start of a telegraph to the strike and to the actual hit.</summary>
    public sealed class TelegraphGapTracker
    {
        bool open;
        float start;
        public bool HasLast { get; private set; }
        public float LastGap { get; private set; }
        /// <summary>True when the last measurement ended on a hit resolved by a player hurtbox.</summary>
        public bool LastWasContact { get; private set; }

        public void Begin(float now)
        {
            start = now;
            open = true;
        }

        /// <summary>Active phase began (for an archer, the arrow was released). A later contact replaces this value.</summary>
        public void Strike(float now)
        {
            if (!open) return;
            HasLast = true;
            LastGap = Math.Max(0f, now - start);
            LastWasContact = false;
        }

        public void Contact(float now)
        {
            if (!open) return;
            HasLast = true;
            LastGap = Math.Max(0f, now - start);
            LastWasContact = true;
            open = false;
        }

        public void Cancel() { open = false; }

        public void Reset()
        {
            open = false;
            HasLast = false;
            LastGap = 0f;
            LastWasContact = false;
        }

        public string Describe()
        {
            if (!HasLast) return "--";
            return EnemyArenaMath.Seconds(LastGap) + (LastWasContact ? " (contact)" : " (strike/release)");
        }
    }
}
