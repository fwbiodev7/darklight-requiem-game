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
        public static string SupportRoot(int skin) => skin == Sylvie
            ? "Darklight/OfficialCast/SylvieSupport"
            : "Darklight/OfficialCast/LadySupport";

        public static string MasterPath(int skin) => skin == Sylvie
            ? "Darklight/OfficialCast/Sylvie"
            : "Darklight/OfficialCast/Lady";

        public static string Prefix(int skin) => skin == Sylvie ? "Sylvie" : "Lady";

        public static string DisplayName(int skin) => skin == Sylvie ? "SYLVIE SUPREMA" : "LADY";

        // Flip only after the four cycles have passed review in motion.
        static readonly bool SylvieReviewed = false;
        public static bool Ready(int skin) => skin == Requiem ||
            (skin == Sylvie && SylvieReviewed && DarklightCastArtContract.Verify(DarklightCastArtContract.Skins()).complete);

        public static int ForCosmetic(int cosmetic, int preferred) =>
            cosmetic == 1 && Ready(Sylvie) ? Sylvie : preferred;

        public static int Missing(int skin) => skin == Sylvie
            ? DarklightCastArtContract.Verify(DarklightCastArtContract.Skins()).missing.Count : 0;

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
