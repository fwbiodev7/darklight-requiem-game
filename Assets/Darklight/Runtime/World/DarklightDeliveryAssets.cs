using System;
using System.IO;
using UnityEngine;

namespace Darklight
{
    internal static class DarklightDeliveryAssets
    {
        const string ContentFile = "darklight-requiem-content";
        static AssetBundle content;
        static bool lookedUp;

        internal static T Load<T>(string key) where T : UnityEngine.Object
        {
            if (!lookedUp)
            {
                lookedUp = true;
                var file = Path.Combine(Application.streamingAssetsPath, ContentFile);
                if (File.Exists(file)) content = AssetBundle.LoadFromFile(file);
            }
            string address = key.ToLowerInvariant();
            if (content != null && content.Contains(address))
            {
                var asset = content.LoadAsset<T>(address);
                if (asset != null) return asset;
                var items = content.LoadAssetWithSubAssets<T>(address);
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
