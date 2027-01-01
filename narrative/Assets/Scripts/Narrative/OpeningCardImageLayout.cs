using System;

namespace ClankerStudios.DarkPaladin.Narrative
{
    public struct OpeningCardLineRect
    {
        public float X, Y, Width, Height;
    }

    /// <summary>Pure layout math for image-mode opening card lines.</summary>
    public static class OpeningCardImageLayout
    {
        public const float DefaultWidthFraction = 0.78f;
        public const float MinWidthFraction = 0.75f;
        public const float MaxWidthFraction = 0.80f;
        public const int HighResolutionHeightThreshold = 1440;

        public static float ClampWidthFraction(float fraction)
        {
            if (float.IsNaN(fraction)) return DefaultWidthFraction;
            if (fraction < MinWidthFraction) return MinWidthFraction;
            if (fraction > MaxWidthFraction) return MaxWidthFraction;
            return fraction;
        }

        /// <summary>Use the @2x set only above 1440p, and only when both sets are available.</summary>
        public static bool UseHighResolution(int screenHeight, bool hasStandard, bool hasHighResolution)
        {
            return hasHighResolution && (!hasStandard || screenHeight > HighResolutionHeightThreshold);
        }

        /// <summary>One scale for every line, so the widest line fills the target fraction of the screen width.</summary>
        public static float ComputeScale(float[] sourceWidths, int count, float screenWidth, float widthFraction)
        {
            if (sourceWidths == null || screenWidth <= 0f) return 0f;
            float widest = 0f;
            int n = Math.Min(count, sourceWidths.Length);
            for (int i = 0; i < n; i++) if (sourceWidths[i] > widest) widest = sourceWidths[i];
            if (widest <= 0f) return 0f;
            return screenWidth * ClampWidthFraction(widthFraction) / widest;
        }

        /// <summary>
        /// Write centered, vertically stacked rectangles into result. gap is in screen pixels.
        /// Allocates nothing.
        /// </summary>
        public static float Compute(float[] sourceWidths, float[] sourceHeights, int count,
            float screenWidth, float screenHeight, float widthFraction, float gap, OpeningCardLineRect[] result)
        {
            float scale = ComputeScale(sourceWidths, count, screenWidth, widthFraction);
            if (sourceHeights == null || result == null) return scale;
            int n = Math.Min(count, result.Length);
            n = Math.Min(n, sourceHeights.Length);

            float total = 0f;
            int visible = 0;
            for (int i = 0; i < n; i++)
            {
                if (sourceWidths[i] <= 0f || sourceHeights[i] <= 0f) continue;
                if (visible > 0) total += gap;
                total += sourceHeights[i] * scale;
                visible++;
            }

            float y = (screenHeight - total) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float w = Math.Max(0f, sourceWidths[i]) * scale;
                float h = Math.Max(0f, sourceHeights[i]) * scale;
                result[i].Width = w;
                result[i].Height = h;
                result[i].X = (screenWidth - w) * 0.5f;
                result[i].Y = y;
                if (w > 0f && h > 0f) y += h + gap;
            }
            return scale;
        }
    }
}
