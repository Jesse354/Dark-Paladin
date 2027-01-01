using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using ClankerStudios.DarkPaladin.Core;

namespace ClankerStudios.DarkPaladin.Editor
{
    /// <summary>
    /// Windows standalone build plus jam size report.
    /// Menu: Clanker Studios/Build Windows
    /// Batch: -executeMethod ClankerStudios.DarkPaladin.Editor.BuildWindows.BuildFromCommandLine
    /// </summary>
    public static class BuildWindows
    {
        private const string OutputDir = "Builds/Windows";
        private const string ExeName = "DarkPaladin.exe";

        [MenuItem("Clanker Studios/Build Windows")]
        public static void BuildFromMenu()
        {
            Build(false);
        }

        public static void BuildFromCommandLine()
        {
            bool ok = Build(true);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Build(bool batch)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outDir = Path.Combine(projectRoot, OutputDir);
            string exePath = Path.Combine(outDir, ExeName);

            try
            {
                if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
                Directory.CreateDirectory(outDir);
            }
            catch (Exception e)
            {
                Debug.LogError("[BuildWindows] Could not prepare output folder: " + e.Message);
                return false;
            }

            string[] scenes = EnabledScenes();
            if (scenes.Length == 0)
            {
                Debug.LogWarning("[BuildWindows] No enabled scenes in Build Settings. Building the currently open scenes.");
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report == null || report.summary.result != BuildResult.Succeeded)
            {
                string result = report == null ? "no report" : report.summary.result.ToString();
                Debug.LogError("[BuildWindows] Build failed: " + result);
                return false;
            }

            string zipPath = Path.Combine(projectRoot, "Builds", "DarkPaladin_Windows.zip");
            try
            {
                if (File.Exists(zipPath)) File.Delete(zipPath);
                ZipFile.CreateFromDirectory(outDir, zipPath, System.IO.Compression.CompressionLevel.Optimal, true);
            }
            catch (Exception e)
            {
                Debug.LogError("[BuildWindows] ZIP failed: " + e.Message);
                return false;
            }

            ReportSizes(outDir, zipPath);
            if (!batch) Debug.Log("[BuildWindows] Done: " + exePath);
            return true;
        }

        private static string[] EnabledScenes()
        {
            EditorBuildSettingsScene[] all = EditorBuildSettings.scenes;
            if (all == null) return new string[0];
            List<string> list = new List<string>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].enabled && !string.IsNullOrEmpty(all[i].path)) list.Add(all[i].path);
            }
            return list.ToArray();
        }

        public static void ReportSizes(string buildDir, string zipPath)
        {
            long unpacked = DirectorySize(buildDir);
            long zip = File.Exists(zipPath) ? new FileInfo(zipPath).Length : 0L;

            BudgetStatus zipStatus = SizeBudget.Evaluate(zip, SizeBudget.ZipLimitBytes, SizeBudget.WarningFraction);
            BudgetStatus unpackedStatus = SizeBudget.Evaluate(unpacked, SizeBudget.UnpackedLimitBytes, SizeBudget.WarningFraction);

            Debug.Log("[BuildWindows] Unpacked: " + SizeBudget.ToMB(unpacked).ToString("0.00") + " MB (" +
                      SizeBudget.PercentOf(unpacked, SizeBudget.UnpackedLimitBytes).ToString("0.0") + "% of 2048 MB) " + unpackedStatus);
            Debug.Log("[BuildWindows] ZIP: " + SizeBudget.ToMB(zip).ToString("0.00") + " MB (" +
                      SizeBudget.PercentOf(zip, SizeBudget.ZipLimitBytes).ToString("0.0") + "% of 512 MB) " + zipStatus);

            Debug.Log("[BuildWindows] Proposed ZIP budget (breakdown.md): engine/code " + SizeBudget.EngineAndCodeMB +
                      " MB, models/textures " + SizeBudget.ModelsAndTexturesMB +
                      " MB, lighting " + SizeBudget.LightingMB +
                      " MB, animations " + SizeBudget.AnimationsMB +
                      " MB, audio " + SizeBudget.AudioMB +
                      " MB, reserve " + SizeBudget.ReserveMB +
                      " MB, total " + SizeBudget.ProposedBudgetTotalMB() + " MB.");

            ReportCategories(buildDir);

            if (zipStatus != BudgetStatus.Ok) Debug.LogWarning("[BuildWindows] ZIP size is " + zipStatus + ".");
            if (unpackedStatus != BudgetStatus.Ok) Debug.LogWarning("[BuildWindows] Unpacked size is " + unpackedStatus + ".");
        }

        private static void ReportCategories(string buildDir)
        {
            Dictionary<string, long> totals = new Dictionary<string, long>();
            if (!Directory.Exists(buildDir)) return;
            string[] files = Directory.GetFiles(buildDir, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                string rel = files[i].Substring(buildDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string cat = SizeBudget.Categorize(rel);
                long len = new FileInfo(files[i]).Length;
                long prev;
                totals.TryGetValue(cat, out prev);
                totals[cat] = prev + len;
            }
            foreach (KeyValuePair<string, long> kv in totals)
            {
                Debug.Log("[BuildWindows] Category (unpacked, estimated): " + kv.Key + " = " + SizeBudget.ToMB(kv.Value).ToString("0.00") + " MB");
            }
        }

        private static long DirectorySize(string dir)
        {
            if (!Directory.Exists(dir)) return 0L;
            long total = 0L;
            string[] files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++) total += new FileInfo(files[i]).Length;
            return total;
        }
    }
}
