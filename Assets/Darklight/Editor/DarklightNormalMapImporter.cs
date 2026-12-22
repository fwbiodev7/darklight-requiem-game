#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Darklight.Editor
{
    /// <summary>
    /// Automatically imports Sprite Fusion tangent-space normal maps as crisp, linear data textures
    /// (no sRGB, no mipmaps, Point filter, uncompressed) so pixel-art URP 2D lighting stays exact.
    /// </summary>
    public sealed class DarklightNormalMapImporter : AssetPostprocessor
    {
        const string NormalMapsRoot = "Assets/Darklight/Resources/Darklight/NormalMaps/";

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
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.isReadable = false;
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
            Debug.Log($"[HD Pixel] Normal map validation complete: {ok}/{guids.Length} textures valid.");
        }
    }
}
#endif
