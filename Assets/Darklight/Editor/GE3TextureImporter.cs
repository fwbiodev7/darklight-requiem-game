// Optional: copy to an Editor folder after checking existing AssetPostprocessors.
// Only affects this package's scoped path; no scenes/prefabs or global project settings.
using UnityEditor;
using UnityEngine;
namespace Darklight.GraphicEvolution.Editor
{
    public sealed class GE3TextureImporter : AssetPostprocessor
    {
        const string Root = "Assets/Darklight/Resources/Darklight/GraphicEvolution/";
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, System.StringComparison.Ordinal) ||
                !assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) return;
            var t = (TextureImporter)assetImporter;
            bool lut = assetPath.StartsWith(Root+"LUT/", System.StringComparison.Ordinal);
            t.mipmapEnabled = false;
            t.npotScale = TextureImporterNPOTScale.None;
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.maxTextureSize = 1024;
            t.filterMode = lut ? FilterMode.Bilinear : FilterMode.Point;
            t.sRGBTexture = !lut;
            t.alphaIsTransparency = !lut;
            t.textureType = lut ? TextureImporterType.Default : TextureImporterType.Sprite;
            if (!lut)
            {
                // Single per-frame PNG is authoritative; the sheet is an optional inspection sprite.
                t.spriteImportMode = SpriteImportMode.Single;
                t.spritePixelsPerUnit = 256f; // published atmospheric atlas PPU; calibrate world size per effect
                var settings = new TextureImporterSettings();
                t.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                t.SetTextureSettings(settings);
            }
        }
    }
}
