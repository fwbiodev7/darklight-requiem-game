using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Darklight.Editor
{
    public static class DarklightPreOficial0381Builder
    {
        public static void Build()
        {
            string outputDir = @"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.3.8.1-pre-oficial-20261215\Windows";
            Directory.CreateDirectory(outputDir);
            string exe = Path.Combine(outputDir, "DarklightRequiem.exe");
            PlayerSettings.bundleVersion = "0.3.8.1-pre";
            AssetDatabase.SaveAssets();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Darklight/Scenes/DarklightCampaign.unity" },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"0.3.8.1 Windows build failed: {report.summary.result} errors={report.summary.totalErrors}");
        }
    }
}
