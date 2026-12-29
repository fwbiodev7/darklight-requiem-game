using UnityEditor;
using UnityEngine;

namespace Darklight.EditorTools
{
    public sealed class DarklightThunderAudio0662Importer : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if(!assetPath.StartsWith("Assets/Darklight/Resources/Darklight/Audio/Thunder0662/",System.StringComparison.Ordinal))return;
            var importer=(AudioImporter)assetImporter;
            // Source is already mono and peak-limited. Downmix normalization changes headroom.
            importer.forceToMono=false;importer.loadInBackground=false;
            var settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat=AudioCompressionFormat.PCM;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData=true;importer.defaultSampleSettings=settings;
        }
    }
}
