#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Darklight.Editor
{
    /// <summary>
    /// Automatically imports Sprite Fusion tangent-space normal maps as crisp, linear data textures
    /// (no sRGB, no mipmaps, Point filter). Supports optional BC5 compression for ~74% VRAM savings
    /// on StandaloneWindows64 (shader reconstructs Z automatically when needed).
    /// </summary>
    public sealed class DarklightNormalMapImporter : AssetPostprocessor
    {
        const string NormalMapsRoot = "Assets/Darklight/Resources/Darklight/NormalMaps/";

        /// <summary>
        /// BC5 saves ~74% VRAM on 3904x1952 sheets (~29.1 MB -> ~7.6 MB each).
        /// Default false preserves exact uncompressed RGB+A during initial QA;
        /// toggle true to reimport StandaloneWindows64 normals as BC5.
        /// </summary>
        public static bool UseBc5Compression = false;

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(NormalMapsRoot)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.isReadable = false;

            if (UseBc5Compression)
            {
                var win = importer.GetPlatformTextureSettings("Standalone");
                win.overridden = true;
                win.format = TextureImporterFormat.BC5;
                win.maxTextureSize = 4096;
                importer.SetPlatformTextureSettings(win);
            }
            else
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
        }

        [MenuItem("Darklight/HD Pixel/Validate Normal Maps")]
        public static void ValidateAll()
        {
            string manifestPath = Path.Combine(NormalMapsRoot, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning("[HD Pixel] Normal map manifest not found. Run Tools/SpriteNormals/generate_darklight_normals.py");
                return;
            }
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { NormalMapsRoot.TrimEnd('/') });
            int ok = 0;
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool valid = !imp.sRGBTexture && imp.filterMode == FilterMode.Point && !imp.mipmapEnabled;
                if (valid) ok++;
                else Debug.LogWarning($"[HD Pixel] Non-linear/point import mismatch: {path}");
            }
            Debug.Log($"[HD Pixel] Normal map validation complete: {ok}/{guids.Length} textures valid (BC5={UseBc5Compression}).");
        }
    }
}
#endif
