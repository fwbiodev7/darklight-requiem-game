using UnityEditor;
using UnityEngine;

namespace Darklight.Editor
{
    // Keep atlas rectangles and pixel-space anchors exactly as authored. Restrict the
    // format override to the active Android import, never change Standalone/BC5.
    internal sealed class DarklightMobileTextureImporter : AssetPostprocessor
    {
        const string Root = "Assets/Darklight/Resources/Darklight/";
        internal static bool IsLosslessHUD(string path) => path.StartsWith(Root+"HUD4/",System.StringComparison.Ordinal) || path==Root+"HUD/SkinFaces.png" || path==Root+"Winter/SnowFootprints.png";

        static bool ConfigureLosslessHUD(TextureImporter ti)
        {
            var cfg=ti.GetPlatformTextureSettings("Android");
            bool changed=ti.filterMode!=FilterMode.Point || ti.mipmapEnabled || !cfg.overridden ||
                cfg.format!=TextureImporterFormat.RGBA32 || cfg.textureCompression!=TextureImporterCompression.Uncompressed ||
                cfg.crunchedCompression || cfg.maxTextureSize!=ti.maxTextureSize;
            ti.filterMode=FilterMode.Point;ti.mipmapEnabled=false;
            cfg.overridden=true;cfg.format=TextureImporterFormat.RGBA32;
            cfg.textureCompression=TextureImporterCompression.Uncompressed;cfg.crunchedCompression=false;
            cfg.maxTextureSize=ti.maxTextureSize;ti.SetPlatformTextureSettings(cfg);
            return changed;
        }

        // Repair already cached imports too: switching target alone need not run preprocessing.
        internal static void PrepareLosslessHUD()
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new System.InvalidOperationException("Lossless mobile HUD preparation requires Android target.");
            foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Root+"HUD4",Root+"HUD"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if(IsLosslessHUD(path) && AssetImporter.GetAtPath(path) is TextureImporter ti && ConfigureLosslessHUD(ti))
                    ti.SaveAndReimport();
            }
        }
        public override int GetPostprocessOrder() => 10000;
        void OnPreprocessTexture()
        {
            const string root = "Assets/Darklight/Resources/Darklight/";
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ||
                !assetPath.StartsWith(root,System.StringComparison.Ordinal) ||
                !assetPath.EndsWith(".png",System.StringComparison.OrdinalIgnoreCase)) return;
            var ti = (TextureImporter)assetImporter;
            if(IsLosslessHUD(assetPath)){ConfigureLosslessHUD(ti);return;}
            if (ti.isReadable || ti.textureType != TextureImporterType.Default && ti.textureType != TextureImporterType.Sprite) return;
            var key=assetPath.Substring(root.Length);
            // Keep text, high contrast runes and masks lossless.
            if(key=="HUD/SkinFaces.png"||key.StartsWith("HUD/Touch")||key=="Divine/Bolt20.png"||key.StartsWith("PixelFX/")||key.StartsWith("Menu/")||key.StartsWith("Branding/")||
                key.StartsWith("StoriesMagic/")||key.Contains("Mask")||key.Contains("Font"))return;
            var cfg=ti.GetPlatformTextureSettings("Android");
            cfg.overridden=true;
            cfg.maxTextureSize=ti.maxTextureSize;
            cfg.textureCompression=TextureImporterCompression.Compressed;
            cfg.compressionQuality=0;
            cfg.format=key.StartsWith("Divine/")||key.StartsWith("NormalMaps/") ?
                TextureImporterFormat.ASTC_5x5 : key.StartsWith("FabiusStories/") ||
                key.StartsWith("Maps/") || key.StartsWith("ApprovedMaps/") ?
                TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(cfg);
        }
    }
}
