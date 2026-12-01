using UnityEditor;
using UnityEngine;

namespace Darklight.Editor
{
    /// <summary>
    /// Editor validation helper for 2x anatomical Fabius skin atlases (488x488 cells, PPU 136, Point filter).
    /// </summary>
    public static class DarklightSkinAtlasPacker
    {
        [MenuItem("Darklight/Skins/Validate FabiusStories Atlas (2x)")]
        public static void ValidateFabiusStoriesAtlas()
        {
            if (!DarklightStoriesBank.Ready)
            {
                Debug.LogError("[SkinAtlas] DarklightStoriesBank failed to load. Ensure FilterMode.Point and valid FabiusStories.json.");
                return;
            }
            var preview = DarklightStoriesBank.Preview;
            Debug.Log($"[SkinAtlas] FabiusStories ready. Preview={preview?.name}, PPU={preview?.pixelsPerUnit}, Rect={preview?.rect}, Pivot={preview?.pivot}");
        }
    }
}
