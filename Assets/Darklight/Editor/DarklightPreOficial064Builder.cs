using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Darklight.Editor
{
    public static class DarklightPreOficial064Builder
    {
        public const string OutputDir = @"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.4-pre\Windows";

        [MenuItem("Darklight/HD Pixel/Build Pre-Oficial 0.6.4")]
        public static void Build()
        {
            DarklightNormalMapImporter.ValidateAll();

            Directory.CreateDirectory(OutputDir);
            string exe = Path.Combine(OutputDir, "DarklightRequiem.exe");
            PlayerSettings.bundleVersion = "0.6.4-pre";
            AssetDatabase.SaveAssets();

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Darklight/Scenes/DarklightCampaign.unity" },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC
            });

            Debug.Log($"[HD Pixel] Build 0.6.4-pre result={report.summary.result} size={report.summary.totalSize} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings} time={report.summary.totalTime}");
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"0.6.4-pre Windows build failed: {report.summary.result} errors={report.summary.totalErrors}");
        }
    }
}
