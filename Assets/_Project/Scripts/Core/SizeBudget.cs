using System;

namespace ClankerStudios.DarkPaladin.Core
{
    public enum BudgetStatus
    {
        Ok = 0,
        Warning = 1,
        OverLimit = 2
    }

    /// <summary>
    /// Jam size limits and the proposed per-category ZIP budget from breakdown.md.
    /// Limits are compared in decimal megabytes (1 MB = 1,000,000 bytes), the stricter reading.
    /// </summary>
    public static class SizeBudget
    {
        public const long BytesPerMB = 1000000L;
        public const long ZipLimitBytes = 512L * BytesPerMB;
        public const long UnpackedLimitBytes = 2048L * BytesPerMB;
        public const float WarningFraction = 0.90f;

        // Proposed ZIP budget (MB) from the breakdown. Proposals, to be adjusted after real builds.
        public const int EngineAndCodeMB = 120;
        public const int ModelsAndTexturesMB = 220;
        public const int LightingMB = 40;
        public const int AnimationsMB = 30;
        public const int AudioMB = 60;
        public const int ReserveMB = 30;

        public static BudgetStatus Evaluate(long bytes, long limitBytes, float warningFraction)
        {
            if (limitBytes <= 0) return BudgetStatus.OverLimit;
            if (bytes > limitBytes) return BudgetStatus.OverLimit;
            double warnAt = limitBytes * (double)Math.Max(0f, Math.Min(1f, warningFraction));
            if (bytes >= warnAt) return BudgetStatus.Warning;
            return BudgetStatus.Ok;
        }

        public static double ToMB(long bytes)
        {
            return bytes / (double)BytesPerMB;
        }

        public static double PercentOf(long bytes, long limitBytes)
        {
            if (limitBytes <= 0) return 0.0;
            return bytes * 100.0 / limitBytes;
        }

        public static int ProposedBudgetTotalMB()
        {
            return EngineAndCodeMB + ModelsAndTexturesMB + LightingMB + AnimationsMB + AudioMB + ReserveMB;
        }

        /// <summary>
        /// Rough category for a file inside a built player, by extension and path.
        /// Unity packs most content into .assets/.resS files, so this is an estimate only.
        /// </summary>
        public static string Categorize(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return "Other";
            string p = relativePath.Replace('\\', '/').ToLowerInvariant();
            string ext = Extension(p);

            if (ext == ".exe" || ext == ".dll" || ext == ".pdb" || ext == ".mdb" || p.Contains("monobleedingedge/"))
                return "Engine and code";
            if (ext == ".wav" || ext == ".ogg" || ext == ".mp3" || ext == ".bank" || ext == ".fsb")
                return "Audio";
            if (ext == ".lighting" || p.Contains("lighting") || p.Contains("lightmap"))
                return "Lighting";
            if (ext == ".anim" || p.Contains("animation"))
                return "Animations";
            if (ext == ".assets" || ext == ".ress" || ext == ".resource" || ext == ".bundle" || p.Contains("_data/"))
                return "Models, textures and packed data";
            return "Other";
        }

        private static string Extension(string path)
        {
            int slash = path.LastIndexOf('/');
            int dot = path.LastIndexOf('.');
            if (dot < 0 || dot < slash) return string.Empty;
            return path.Substring(dot);
        }
    }
}
