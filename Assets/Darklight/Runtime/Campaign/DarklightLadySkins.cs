using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Which authored body the archer ally wears. A skin is cosmetic only: it changes sprite
    /// sources and muzzle calibration, never reach, damage, cadence, tactics or collider size.
    /// </summary>
    public static class DarklightLadySkins
    {
        public const int Requiem = 0;
        public const int Sylvie = 1;
        public const int Count = 2;
        public const string PreferenceKey = "Darklight.LadySkin";
        const string CastActions = "Darklight/OfficialCast/CastActions/";

        static readonly string[] Directions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };

        public static string SupportRoot(int skin) => skin == Sylvie
            ? "Darklight/OfficialCast/SylvieSupport"
            : "Darklight/OfficialCast/LadySupport";

        public static string MasterPath(int skin) => skin == Sylvie
            ? "Darklight/OfficialCast/Sylvie"
            : "Darklight/OfficialCast/Lady";

        public static string Prefix(int skin) => skin == Sylvie ? "Sylvie" : "Lady";

        public static string DisplayName(int skin) => skin == Sylvie ? "SYLVIE SUPREMA" : "LADY";

        /// <summary>
        /// A skin becomes selectable only when its whole body exists: master sheet, 80 support
        /// frames and 40 fall frames. Partial art is not a skin.
        /// </summary>
        public static bool Ready(int skin) => Missing(skin) == 0;

        /// <summary>Sprites the skin still needs. Zero means the body is complete and integrable.</summary>
        public static int Missing(int skin)
        {
            if (skin != Sylvie) return 0;
            int missing = Resources.Load<Sprite>(MasterPath(skin)) == null ? 1 : 0;
            var named = new System.Collections.Generic.Dictionary<string, Sprite>(System.StringComparer.Ordinal);
            foreach (var sprite in Resources.LoadAll<Sprite>(SupportRoot(skin))) named[sprite.name] = sprite;
            var authored = new System.Collections.Generic.Dictionary<string, Sprite>(System.StringComparer.Ordinal);
            foreach (var sprite in DarklightDeliveryAssets.LoadSpriteFolder(SupportRoot(skin) + "Bow8")) authored[sprite.name] = sprite;
            foreach (var clip in new[] { "Walk", "Shot" })
                foreach (var direction in Directions)
                {
                    string prefix = $"{Prefix(skin)}_{clip}_{direction}_";
                    bool complete = true;
                    for (int frame = 0; frame < 8; frame++) complete &= authored.ContainsKey(prefix + frame);
                    if (complete) continue;
                    for (int frame = 0; frame < 5; frame++)
                        if (!named.ContainsKey(prefix + frame)) missing++;
                }
            var falls = new System.Collections.Generic.Dictionary<string, Sprite>(System.StringComparer.Ordinal);
            foreach (var sheet in new[] { "S-E-N", "SW-W-NW", "SE-NE" })
                foreach (var sprite in Resources.LoadAll<Sprite>(CastActions + $"{Prefix(skin)}_Defeat_{sheet}"))
                    falls[sprite.name] = sprite;
            foreach (var direction in Directions)
                for (int frame = 0; frame < 5; frame++)
                    if (!falls.ContainsKey($"{Prefix(skin)}_Defeat_{direction}_{frame}")) missing++;
            return missing;
        }

        /// <summary>Stored preference, clamped to what the project can actually render.</summary>
        public static int ReadPreference()
        {
            int stored = PlayerPrefs.GetInt(PreferenceKey, Requiem);
            return stored == Sylvie && Ready(Sylvie) ? Sylvie : Requiem;
        }

        public static bool Persist(int skin)
        {
            if (skin < 0 || skin >= Count) return false;
            int value = skin == Sylvie && Ready(Sylvie) ? Sylvie : Requiem;
            PlayerPrefs.SetInt(PreferenceKey, value);
            PlayerPrefs.Save();
            return value == skin;
        }
    }
}
