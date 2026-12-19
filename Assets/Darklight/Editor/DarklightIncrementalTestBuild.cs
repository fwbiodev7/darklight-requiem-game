using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace Darklight.Editor
{
    public static class DarklightIncrementalTestBuild
    {
        public static void BuildBundleAndScripts()
        {
            DarklightDistributionAudioGuard.ValidateAssetTree();
            string[] args = Environment.GetCommandLineArgs();
            int outputArg = Array.IndexOf(args, "-darklightIncrementalOutput");
            string stage = Path.GetFullPath(outputArg >= 0 && outputArg + 1 < args.Length
                ? args[outputArg + 1]
                : Path.Combine(Application.dataPath, "../work/incremental-test-build-20261205"));
            string scriptsOut = Path.Combine(stage, "Managed");
            string bundleOut = Path.Combine(stage, "BundleStage");
            Directory.CreateDirectory(scriptsOut);
            Directory.CreateDirectory(bundleOut);

            var compile = PlayerBuildInterface.CompilePlayerScripts(
                new ScriptCompilationSettings
                {
                    group = BuildTargetGroup.Standalone,
                    target = BuildTarget.StandaloneWindows64,
                    options = ScriptCompilationOptions.None
                },
                scriptsOut);
            if (compile.assemblies == null || compile.assemblies.Count == 0)
                throw new InvalidOperationException("Player script compilation failed.");
            if (Array.IndexOf(args, "-darklightIncrementalScriptsOnly") >= 0) return;

            var assetNames = new List<string>();
            var addressableNames = new List<string>();
            bool artIntegration = Array.IndexOf(args, "-darklightIncrementalArtIntegration") >= 0;
            bool mysticAlpha = Array.IndexOf(args, "-darklightIncrementalMysticAlpha") >= 0;
            bool candidate = Array.IndexOf(args, "-darklightCandidate04") >= 0;
            string[] dirs =
            {
                "Assets/Darklight/Resources/Darklight/FabiusStories",
                "Assets/Darklight/Resources/Darklight/StoriesMagic"
            };
            foreach (string dir in dirs)
            {
                string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "..", dir));
                if (!Directory.Exists(abs)) continue;
                foreach (string file in Directory.GetFiles(abs))
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".png" && ext != ".json") continue;
                    string name = Path.GetFileName(file);
                    bool include = dir.EndsWith("StoriesMagic", StringComparison.Ordinal)
                        ? name is "StoriesUltimateAura.png" or "StoriesUltimateCut.png" or "StoriesUltimateBand.png" or "StoriesArcaneTimeline.png"
                        : name.StartsWith("FabiusStoriesV3_UltimateLoki_", StringComparison.Ordinal) ||
                          name.StartsWith("FabiusStoriesV3_RupturaArcana_", StringComparison.Ordinal) ||
                          name.StartsWith("FabiusStoriesV3_Arcane", StringComparison.Ordinal) ||
                          name.StartsWith("FabiusStoriesV3_KatanaV3_", StringComparison.Ordinal) ||
                          name.StartsWith("FabiusStoriesV3_Actions_", StringComparison.Ordinal);
                    if (candidate)
                    {
                        include = new[] { "S", "E", "N", "W" }.Any(d =>
                            name == $"FabiusStoriesV3_NormalLight_{d}.png" ||
                            name == $"FabiusStoriesV3_Actions_{d}.json");
                    }
                    if (!include) continue;
                    if (mysticAlpha && (!name.StartsWith("FabiusStoriesV3_UltimateLoki_", StringComparison.Ordinal) ||
                        !(name.Contains("_TimeSeverance_") || name.EndsWith("_Walk_E.png") || name.EndsWith("_Walk_SE.png") ||
                          name.EndsWith("_Walk_SW.png") || name.EndsWith("_Walk_W.png")))) continue;
                    if (artIntegration && (!name.StartsWith("FabiusStoriesV3_UltimateLoki_", StringComparison.Ordinal) ||
                        !(name.Contains("_Actions_") || name.Contains("_TimeSeverance_") || name.Contains("_Idle8") ||
                          name.Contains("_Dead_") || name.Contains("_Hurt_") || name.Contains("_Parry_")))) continue;
                    string assetPath = dir + "/" + name;
                    string subFolder = dir.EndsWith("StoriesMagic", StringComparison.Ordinal) ? "darklight/storiesmagic/" : "darklight/fabiusstories/";
                    assetNames.Add(assetPath);
                    addressableNames.Add((subFolder + Path.GetFileNameWithoutExtension(name)).ToLowerInvariant());
                }
            }
            if (artIntegration && !mysticAlpha)
            {
                const string resources = "Assets/Darklight/Resources/";
                string[] folders = { "LadySupportBow8", "SylvieSupportBow8" };
                foreach (string folder in folders)
                    foreach (string path in Directory.GetFiles(resources + "Darklight/OfficialCast/" + folder, "*.png"))
                    {
                        string assetPath = path.Replace('\\', '/');
                        assetNames.Add(assetPath);
                        addressableNames.Add(Path.ChangeExtension(assetPath.Substring(resources.Length), null).ToLowerInvariant());
                    }
                const string muzzle = "Darklight/OfficialCast/LadySupport/Muzzles";
                assetNames.Add(resources + muzzle + ".json");
                addressableNames.Add(muzzle.ToLowerInvariant());
            }

            if (candidate && assetNames.Count != 8)
                throw new InvalidOperationException("Incomplete 0.4 content bundle");
            if (candidate)
            {
                assetNames.Add("Assets/Darklight/Resources/Darklight/StoriesMagic/Ascension.png");
                addressableNames.Add("darklight/storiesmagic/ascension");
                assetNames.Add("Assets/Darklight/Resources/Darklight/StoriesMagic/TimeBranches.png");
                addressableNames.Add("darklight/storiesmagic/timebranches");
                assetNames.Add("Assets/Darklight/Resources/Darklight/StoriesMagic/TimeDust.png");
                addressableNames.Add("darklight/storiesmagic/timedust");
                assetNames.Add("Assets/Darklight/Resources/Darklight/StoriesMagic/TimeScatter.shader");
                addressableNames.Add("darklight/storiesmagic/timescatter");
                foreach (string direction in new[]{"S","SW","W","NW","N","NE","E","SE"})
                {
                    string key="FabiusStoriesV3_NormalLight_"+direction;
                    assetNames.Add("Assets/Darklight/Resources/Darklight/FabiusStories/Light041/"+key+".png");
                    addressableNames.Add("darklight/fabiusstories/light041/"+key.ToLowerInvariant());
                }
                assetNames.Add("Assets/Darklight/Resources/Darklight/Menu/Crimson/LegacyScene.png");
                addressableNames.Add("darklight/menu/crimson/legacyscene");
                foreach (string name in new[] { "SpriteLit", "WholeShadow" })
                {
                    assetNames.Add("Assets/Darklight/Resources/Darklight/Rendering/" + name + ".mat");
                    addressableNames.Add("darklight/rendering/" + name.ToLowerInvariant());
                }
            }
            var build = new AssetBundleBuild
            {
                assetBundleName = mysticAlpha ? "darklight-mystic-alpha" : "darklight-requiem-content",
                assetNames = assetNames.ToArray(),
                addressableNames = addressableNames.ToArray()
            };
            var manifest = BuildPipeline.BuildAssetBundles(bundleOut, new[] { build },
                BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
            if (manifest == null)
                throw new InvalidOperationException("AssetBundle build failed.");
        }
    }
}
