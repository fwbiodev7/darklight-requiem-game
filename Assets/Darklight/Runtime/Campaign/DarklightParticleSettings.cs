using UnityEngine;

namespace Darklight
{
    public static class DarklightParticleSettings
    {
        internal const string PreferenceKey = "Darklight.ParticleDensity";
        internal const int DefaultDensity = 3;

        internal static int? ReviewDensity;
        public static int Density
        {
            get => ReviewDensity ?? Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, DefaultDensity), 0, DefaultDensity);
            set
            {
                PlayerPrefs.SetInt(PreferenceKey, Mathf.Clamp(value, 0, DefaultDensity));
                PlayerPrefs.Save();
            }
        }
    }
}
