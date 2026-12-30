using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Darklight.Editor
{
    public static class DarklightPreOficial065Builder
    {
        public const string Version = "0.6.5-pre";
        const string Scene = "Assets/Darklight/Scenes/DarklightCampaign.unity";
        const string NormalRoot = "Assets/Darklight/Resources/Darklight/NormalMaps";
        // 3.06 GB previous player plus up to 0.8 GB incremental build intermediates.
        // The external disk monitor still owns the observed 4 GB cutoff.
        const long EstimatedGrowthBytes = 3900000000L;

        [Serializable]
        sealed class Receipt
        {
            public string version, utc, unity, output, result;
            public long estimatedPeakGrowthBytes = EstimatedGrowthBytes;
            public ulong playerBytes;
            public int errors, warnings, normalMaps;
            public double seconds;
        }

        [MenuItem("Darklight/Build/Pre-Oficial 0.6.5 Windows")]
        public static void Build()=>BuildWindows(Version);
        public static void Consolidated066()=>BuildWindows("0.6.6.6-pre");
        static void BuildWindows(string release)
        {
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string output = Environment.GetEnvironmentVariable("DARKLIGHT_065_BUILD_OUTPUT");
            if (string.IsNullOrWhiteSpace(output))
                output = Path.Combine(Directory.GetParent(project).FullName,
                    "build-0.6.5-pre-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"), "Windows");
            output = Path.GetFullPath(output);
            string normalized = output.Replace('\\', '/').TrimEnd('/') + "/";
            if (normalized.IndexOf("/build-0.6.3-pre/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                normalized.IndexOf("/build-0.6.4-pre/", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new InvalidOperationException("The reference builds are protected.");
            if (Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length != 0)
                throw new IOException("Choose an empty or new output directory: " + output);
            if (!File.Exists(Scene) || !File.Exists("Library/ArtifactDB") ||
                !File.Exists("Library/DataStore/uds.db"))
                throw new InvalidOperationException("Campaign scene and warm shared Library are required.");
            var drive = new DriveInfo(Path.GetPathRoot(output));
            if (drive.AvailableFreeSpace < EstimatedGrowthBytes + 5000000000L)
                throw new IOException("Insufficient free space for the estimated build growth and reserve.");
            int normals = ValidateNormals();
            Directory.CreateDirectory(output);
            string previousVersion = PlayerSettings.bundleVersion;
            const BuildTarget windows = BuildTarget.StandaloneWindows64;
            var automatic = PlayerSettings.GetUseDefaultGraphicsAPIs(windows);
            var previousApis = PlayerSettings.GetGraphicsAPIs(windows);
            var receipt = new Receipt { version=release, utc=DateTime.UtcNow.ToString("O"),
                unity=Application.unityVersion, output=output, normalMaps=normals, result="NotStarted" };
            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(windows, false);
                PlayerSettings.SetGraphicsAPIs(windows, new[]{UnityEngine.Rendering.GraphicsDeviceType.Direct3D11});
                PlayerSettings.bundleVersion = release;
                AssetDatabase.SaveAssets();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = new[] { Scene }, locationPathName = Path.Combine(output,"DarklightSeverance.exe"),
                    target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4HC
                });
                receipt.result = report.summary.result.ToString();
                receipt.playerBytes = report.summary.totalSize;
                receipt.errors = (int)report.summary.totalErrors;
                receipt.warnings = (int)report.summary.totalWarnings;
                receipt.seconds = report.summary.totalTime.TotalSeconds;
                Debug.Log($"[065] result={receipt.result} bytes={receipt.playerBytes} errors={receipt.errors} warnings={receipt.warnings} seconds={receipt.seconds:F1} output={output}");
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Windows build failed: " + receipt.result);
            }
            finally
            {
                PlayerSettings.SetGraphicsAPIs(windows, previousApis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(windows, automatic);
                PlayerSettings.bundleVersion = previousVersion;
                AssetDatabase.SaveAssets();
                File.WriteAllText(Path.Combine(output,"build-receipt.json"),JsonUtility.ToJson(receipt,true));
            }
        }

        // Reuse the verified Windows player data. Only these resources changed since 064.
        public static void Incremental()
        {
            DarklightDistributionAudioGuard.ValidateAssetTree();
            ValidateNormals();
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-darklightIncrementalOutput");
            if (index < 0 || index+1 >= args.Length || !args.Contains("-darklightIncrementalScriptsOnly"))
                throw new InvalidOperationException("Supply a new stage and the scripts-only compilation flag.");
            var stage = Path.GetFullPath(args[index+1]);
            if (Directory.Exists(stage)) throw new IOException("Stage must be new.");
            DarklightIncrementalTestBuild.BuildBundleAndScripts();
            const string root = "Assets/Darklight/Resources/";
            var assets = Directory.GetFiles(root+"Darklight/PixelFX","veil-*.png")
                .Select(path=>path.Replace('\\','/')).OrderBy(path=>path,StringComparer.Ordinal).ToList();
            if(assets.Count!=9) throw new InvalidOperationException("Expected nine Veil sheets.");
            var art = Directory.GetFiles(root+"Darklight/PixelFX","*065-*.png")
                .Select(path=>path.Replace('\\','/')).OrderBy(path=>path,StringComparer.Ordinal).ToArray();
            if(art.Length != 20) throw new InvalidOperationException("Expected 21 animated art sheets.");
            assets.AddRange(art);
            assets.Add(root+"Darklight/Rendering/SpriteLit.mat");
            assets.Add(root+"Darklight/StoriesMagic/StoriesRunes065.png");
            assets.Add(root+"Darklight/StoriesMagic/Arcana065Flight.png");
            var bundle = new AssetBundleBuild {
                assetBundleName="darklight-requiem-content",assetNames=assets.ToArray(),
                addressableNames=assets.Select(path=>Path.ChangeExtension(path.Substring(root.Length),null).ToLowerInvariant()).ToArray()
            };
            var manifest=BuildPipeline.BuildAssetBundles(Path.Combine(stage,"BundleStage"),new[]{bundle},
                BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
            if(manifest==null)throw new InvalidOperationException("Veil content build failed.");
            File.WriteAllLines(Path.Combine(stage,"resources.txt"),bundle.addressableNames);
        }

        // Supplemental cosmetic content; keep the verified requiem base bundle unchanged.
        public static void DivineIncremental()
        {
            DarklightDistributionAudioGuard.ValidateAssetTree();
            ValidateNormals();
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-darklightIncrementalOutput");
            if (index < 0 || index + 1 >= args.Length || !args.Contains("-darklightIncrementalScriptsOnly"))
                throw new InvalidOperationException("Supply a new stage and the scripts-only compilation flag.");
            var stage = Path.GetFullPath(args[index + 1]);
            if (Directory.Exists(stage) || File.Exists(stage)) throw new IOException("Stage must be new.");
            const string root = "Assets/Darklight/Resources/";
            var assets = Directory.GetFiles(root + "Darklight/Divine", "*.png")
                .Select(path => path.Replace('\\', '/')).OrderBy(path => path, StringComparer.Ordinal).ToList();
            if (assets.Count != 13 || new[]{"Bolt20","Swing20","Step20","StepWest20"}.Any(key=>!assets.Contains(root+"Darklight/Divine/"+key+".png")))
                throw new InvalidOperationException("Expected nine Divine sheets and four Thunder 2.0 sheets.");
            assets.Add(root + "Darklight/Divine/layout.json");
            var effects = Directory.GetFiles(root + "Darklight/PixelFX", "thunder-*.png")
                .Select(path => path.Replace('\\', '/')).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            var expectedEffects = new[] { "thunder-dodge.png", "thunder-ground.png", "thunder-strike.png", "thunder-trail.png" };
            if (!effects.Select(Path.GetFileName).SequenceEqual(expectedEffects))
                throw new InvalidOperationException("Expected the four original Thunder effect sheets.");
            assets.AddRange(effects);
            assets.Add(root+"Darklight/HUD/TouchIcons.png");
            assets.Add(root+"Darklight/HUD/SkinFaces.png");
            if (assets.Count != 20 || assets.Any(path => !File.Exists(path)))
                throw new InvalidOperationException("Incomplete Divine supplemental content (expected 20 assets).");
            var addresses = assets.Select(path => Path.ChangeExtension(path.Substring(root.Length), null).ToLowerInvariant()).ToArray();
            if (addresses.Distinct(StringComparer.Ordinal).Count() != 20)
                throw new InvalidOperationException("Divine resource addresses must be unique.");
            DarklightIncrementalTestBuild.BuildBundleAndScripts();
            var bundle = new AssetBundleBuild {
                assetBundleName = "darklight-divine", assetNames = assets.ToArray(), addressableNames = addresses
            };
            var manifest = BuildPipeline.BuildAssetBundles(Path.Combine(stage, "BundleStage"), new[] { bundle },
                BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
            if (manifest == null) throw new InvalidOperationException("Divine supplemental content build failed.");
            File.WriteAllLines(Path.Combine(stage, "resources.txt"), addresses);
            Debug.Log("[065] Divine supplemental bundle built with 20 addresses; retain darklight-requiem-content.");
        }

        internal static int ValidateNormals()
        {
            var paths = Directory.GetFiles(NormalRoot,"*.png",SearchOption.AllDirectories);
            if (paths.Length != 294 || !DarklightNormalMapImporter.UseBc5Compression)
                throw new InvalidOperationException("Expected 294 preserved normal maps and BC5 enabled.");
            foreach (var path in paths)
            {
                var importer = AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing normal importer: " + path);
                var standalone = importer.GetPlatformTextureSettings("Standalone");
                if (importer.sRGBTexture || importer.mipmapEnabled || importer.filterMode != FilterMode.Point ||
                    importer.npotScale != TextureImporterNPOTScale.None || !standalone.overridden ||
                    standalone.format != TextureImporterFormat.BC5)
                    throw new InvalidOperationException("Normal map preservation check failed: " + path);
            }
            return paths.Length;
        }
    }
}
