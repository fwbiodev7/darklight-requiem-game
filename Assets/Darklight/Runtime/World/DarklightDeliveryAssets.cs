using System;
using System.IO;
using UnityEngine;

namespace Darklight
{
    internal static class DarklightDeliveryAssets
    {
        const string ContentFile = "darklight-requiem-content";
        static AssetBundle content;
        static AssetBundle mysticAlpha, surfacePack, divine;
        static bool lookedUp;

        static AssetBundle Content()
        {
            if (!lookedUp)
            {
                lookedUp = true;
                var surfaces = Path.Combine(Application.streamingAssetsPath, "darklight-surfaces");
                if (File.Exists(surfaces)) surfacePack = AssetBundle.LoadFromFile(surfaces);
                var file = Path.Combine(Application.streamingAssetsPath, ContentFile);
                if (File.Exists(file)) content = AssetBundle.LoadFromFile(file);
                var divineFile = Path.Combine(Application.streamingAssetsPath, "darklight-divine");
                if (File.Exists(divineFile)) divine = AssetBundle.LoadFromFile(divineFile);
                var correction = Path.Combine(Application.streamingAssetsPath, "darklight-mystic-alpha");
                if (File.Exists(correction)) mysticAlpha = AssetBundle.LoadFromFile(correction);
            }
            return content;
        }

        static AssetBundle BundleForAddress(string address)
            => divine != null && divine.Contains(address) ? divine
                : mysticAlpha != null && mysticAlpha.Contains(address) ? mysticAlpha : content;

        internal static Sprite[] LoadSpriteFolder(string key)
        {
            Content();
            string prefix = key.ToLowerInvariant().TrimEnd('/') + "/";
            var sprites = new System.Collections.Generic.List<Sprite>();
            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var bundle in new[] { divine, mysticAlpha, content })
            {
                if (bundle == null) continue;
                foreach (string address in bundle.GetAllAssetNames())
                    if (address.StartsWith(prefix, StringComparison.Ordinal) && seen.Add(address))
                        sprites.AddRange(bundle.LoadAssetWithSubAssets<Sprite>(address));
            }
            return sprites.Count == 0 ? Resources.LoadAll<Sprite>(key) : sprites.ToArray();
        }

        internal static AsyncOperation PreloadTexture(string key)
        {
            Content();
            string address = key.ToLowerInvariant();
            var bundle = BundleForAddress(address);
            if (bundle != null && bundle.Contains(address))
                return bundle.LoadAssetAsync<Texture2D>(address);
            return Resources.LoadAsync<Texture2D>(key);
        }

        internal static T Load<T>(string key) where T : UnityEngine.Object
        {
            Content();
            if (surfacePack != null && key.StartsWith("Darklight/Rendering/", StringComparison.Ordinal)
                && surfacePack.Contains(key.ToLowerInvariant()))
                return surfacePack.LoadAsset<T>(key.ToLowerInvariant());
            string address = key.ToLowerInvariant();
            var bundle = BundleForAddress(address);
            if (bundle != null && bundle.Contains(address))
            {
                var asset = bundle.LoadAsset<T>(address);
                if (asset != null) return asset;
                var items = bundle.LoadAssetWithSubAssets<T>(address);
                if (items.Length > 0) return items[0];
            }
            return Resources.Load<T>(key);
        }
    }

    internal static class DarklightManualProfile
    {
        internal static readonly string DirectoryPath = ReadDirectory();

        static string ReadDirectory()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--darklight-manual-save-dir");
            if (index < 0 || index + 1 >= args.Length) return null;
            var path = Path.GetFullPath(args[index+1]);
            var usual = Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar);
            if (path.Equals(usual, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(usual + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("O perfil de validação precisa usar uma pasta distinta dos saves do jogo.");
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
