using UnityEngine;
namespace Darklight
{
    public readonly struct DarklightRegionSoundProfile
    {
        public readonly float Wind, Veil, Regional, PitchTilt, ReverbMix;
        public readonly AudioReverbPreset Reverb;
        public DarklightRegionSoundProfile(float wind, float veil, float regional,
            float pitchTilt = 1f, AudioReverbPreset reverb = AudioReverbPreset.Off, float reverbMix = 0f)
        {
            Wind = wind; Veil = veil; Regional = regional;
            PitchTilt = pitchTilt; Reverb = reverb; ReverbMix = reverbMix;
        }
        // Individual acoustic & ambient identity for all 10 chapters (interiors, caves, cathedrals, exteriors).
        static readonly DarklightRegionSoundProfile[] Profiles = {
            new(.28f, .03f, .20f, 1.00f, AudioReverbPreset.Alley,         .18f), // 0: Rua das Cinzas
            new(.18f, .06f, .24f, 0.96f, AudioReverbPreset.Room,          .34f), // 1: Distrito/Interior
            new(.11f, .19f, .25f, 1.03f, AudioReverbPreset.City,          .22f), // 2: Chuva externa
            new(.03f, .25f, .28f, 0.90f, AudioReverbPreset.Cave,          .62f), // 3: Cavernas
            new(.26f, .07f, .22f, 1.06f, AudioReverbPreset.Forest,        .14f), // 4: Mata / Folhas
            new(.05f, .29f, .26f, 0.94f, AudioReverbPreset.Hallway,       .45f), // 5: Ruínas / Véu
            new(.02f, .32f, .26f, 0.88f, AudioReverbPreset.Cave,          .68f), // 6: Subsolo profundo
            new(.12f, .22f, .23f, 1.04f, AudioReverbPreset.Plain,         .26f), // 7: Tempestade
            new(.02f, .35f, .29f, 0.84f, AudioReverbPreset.StoneCorridor, .55f), // 8: Catedral / Interior
            new(.01f, .38f, .31f, 0.82f, AudioReverbPreset.Concerthall,   .64f)  // 9: Coração do Eclipse
        };
        public static DarklightRegionSoundProfile ForChapter(int chapter) =>
            Profiles[Mathf.Clamp(chapter, 0, Profiles.Length - 1)];
    }
}
