using System.Collections.Generic;
using UnityEngine;
namespace Darklight
{
    public enum DarklightAudioCategory { Combat, Character, Interface, Enemy, Ambient }
    public sealed partial class DarklightSoundDirector : MonoBehaviour
    {
        const int VoiceLimit = 16;
        sealed class Voice { public AudioSource source; public DarklightAudioCategory category; public float gain, attenuation, began; public bool finishWhenInactive; }
        readonly Voice[] voices = new Voice[VoiceLimit];
        readonly Dictionary<string, AudioClip[]> clips = new();
        readonly Dictionary<(string,DarklightAudioCategory), int> variants = new();
        readonly Dictionary<(string,DarklightAudioCategory), float> ready = new();
        AudioClip[] allClips;
        DarklightCampaign game;
        AudioSource nature, dungeon, regional, outgoing;
        AudioReverbZone reverbZone;
        float windGain=.28f,veilGain=.025f, layerBlend = 1, duck, nextOccasion, combatBlend;
        int swingSerial = -1, region;
        public int AllocatedVoices => voices.Length;
        public int ActiveVoices { get { int n = 0; foreach (var v in voices) if (v?.source != null && v.source.isPlaying) n++; return n; } }
        public float MusicDucking => duck > 0 ? .58f : 1;
        public static int CategoryVoiceLimit(DarklightAudioCategory category) => category == DarklightAudioCategory.Enemy ? 4 : category == DarklightAudioCategory.Ambient ? 2 : VoiceLimit;
        public void Initialize(DarklightCampaign owner)
        {
            if (game != null) return;
            game = owner; allClips = Resources.LoadAll<AudioClip>("Darklight/Audio");
            for (int i = 0; i < voices.Length; i++)
            {
                var src = NewSource("AudioVoice" + i); src.priority = 128;
                voices[i] = new Voice { source = src };
            }
            nature = Loop("Exterior", Resources.Load<AudioClip>("Darklight/Audio/park_ambience_wind"));
            dungeon = Loop("Veu", Resources.Load<AudioClip>("Darklight/Audio/dungeon_ambient_1"));
            regional = Loop("Regional", null); outgoing = Loop("RegionalTransition", null);
            if (!TryGetComponent(out reverbZone)) reverbZone = gameObject.AddComponent<AudioReverbZone>();
            reverbZone.minDistance = 40f; reverbZone.maxDistance = 90f; reverbZone.reverbPreset = AudioReverbPreset.Off;
            if (nature != null) nature.reverbZoneMix = 0f;
            if (dungeon != null) dungeon.reverbZoneMix = 0f;
            if (regional != null) regional.reverbZoneMix = .2f;
            if (outgoing != null) outgoing.reverbZoneMix = .2f;
        }
        AudioSource NewSource(string name)
        {
            var src = new GameObject(name).AddComponent<AudioSource>(); src.transform.SetParent(transform, false);
            src.playOnAwake = false; src.spatialBlend = 0; src.volume = 0; return src;
        }
        AudioSource Loop(string name, AudioClip clip) { var src = NewSource(name); src.clip = clip; src.loop = true; src.priority = 180; return src; }
        // Short original non-musical cues. Generated once, routed through normal voice limits.
        AudioClip riseCue, sealCue;
        static AudioClip VeilCue(bool rise)
        {
            const int rate=22050;
            var data=new float[rise ? 14332 : 7497];
            float phase=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate, u=(float)i/data.Length;
                float envelope=Mathf.Min(1,t*180)*Mathf.Pow(1-u,2);
                float frequency=rise ? 360+810*u : 760+350*Mathf.Exp(-55*t);
                phase+=2*Mathf.PI*frequency/rate;
                float ring=Mathf.Sin(phase)+.32f*Mathf.Sin(phase*2.71f)+.13f*Mathf.Sin(phase*4.18f);
                data[i]=.38f*envelope*ring;
            }
            var clip=AudioClip.Create(rise ? "veil-rise" : "veil-seal",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
        void OnDestroy()
        {
            if(riseCue!=null)Destroy(riseCue);
            if(sealCue!=null)Destroy(sealCue);
        }
        public int SampleCount(string prefix) => Samples(prefix).Length;
        AudioClip[] Samples(string prefix)
        {
            if (clips.TryGetValue(prefix, out var list)) return list;
            if(prefix=="veil-rise")return clips[prefix]=new[]{riseCue=VeilCue(true)};
            if(prefix=="veil-seal")return clips[prefix]=new[]{sealCue=VeilCue(false)};
            var selected = new List<AudioClip>();
            if (allClips != null) foreach (var c in allClips) if (c.name.StartsWith(prefix, System.StringComparison.Ordinal)) selected.Add(c);
            selected.Sort((a, b) => string.CompareOrdinal(a.name, b.name)); return clips[prefix] = selected.ToArray();
        }
        public bool Play(string prefix, DarklightAudioCategory category, float gain = .35f, Vector2? position = null, float pitch = 1, float interval = .04f, bool finishWhenInactive = false)
        {
            if (game == null || DarklightAutomation.Silent || category != DarklightAudioCategory.Interface && !game.Active && !finishWhenInactive) return false;
            float now = Time.unscaledTime; var key = (prefix, category);
            if (ready.TryGetValue(key, out float until) && now < until) return false;
            var samples = Samples(prefix); if (samples.Length == 0) return false;
            Voice voice = null; int categoryCount = 0;
            foreach (var v in voices)
            {
                if (v.source.isPlaying && v.category == category) categoryCount++;
                if (!v.source.isPlaying && voice == null) voice = v;
            }
            if (voice == null || categoryCount >= CategoryVoiceLimit(category)) return false;
            // Inaudible cues must not steal the cooldown or advance the sample sequence.
            Vector2 offset = Vector2.zero;
            if (position.HasValue)
            {
                var player = DarklightCombatLab.Instance?.Player;
                offset = position.Value - (player == null ? Vector2.zero : (Vector2)player.transform.position);
                if (offset.sqrMagnitude > 564f) return false;
            }
            ready[key] = now + interval;
            int index = 0;
            if (samples.Length > 1)
            {
                int last = variants.TryGetValue(key, out int prev) ? prev : -1;
                index = samples.Length >= 3 ? (last + Random.Range(1, samples.Length)) % samples.Length : (last + 1) % samples.Length;
            }
            variants[key] = index;
            bool expressive = category == DarklightAudioCategory.Combat || category == DarklightAudioCategory.Character || category == DarklightAudioCategory.Enemy;
            float gainJitter = expressive ? Random.Range(.90f, 1.08f) : Random.Range(.96f, 1.03f);
            float pitchJitter = expressive ? Random.Range(-.065f, .065f) : Random.Range(-.02f, .02f);
            voice.category = category; voice.gain = Mathf.Clamp01(gain) * gainJitter; voice.attenuation = 1; voice.began = now; voice.finishWhenInactive = finishWhenInactive;
            if (position.HasValue)
            {
                voice.source.panStereo = Mathf.Clamp(offset.x / 10f, -.78f, .78f);
                voice.attenuation = 1f / (1f + offset.sqrMagnitude / 32f);
            }
            else voice.source.panStereo = 0;
            var profile = DarklightRegionSoundProfile.ForChapter(region);
            voice.source.reverbZoneMix = category == DarklightAudioCategory.Interface ? 0f : profile.ReverbMix;
            voice.source.clip = samples[index]; voice.source.pitch = Mathf.Clamp(pitch + pitchJitter, .68f, 1.38f);
            voice.source.priority = category == DarklightAudioCategory.Enemy ? 145 : category == DarklightAudioCategory.Ambient ? 185 : 85;
            voice.source.volume = Gain(voice); voice.source.Play(); return true;
        }
        float Gain(Voice voice) => Mathf.Min(.68f, voice.gain * voice.attenuation * game.CategoryVolume(voice.category));
        public void Swing(AttackDefinition attack, int serial, int weapon)
        {
            if (swingSerial == serial) return; swingSerial = serial;
            if(IsThunderHammer(attack)){ThunderCue(ThunderSwingPrefix);return;}
            string supplied = SwingDelivery(attack, weapon);
            bool heavy = attack.kind == StrikeKind.Heavy || attack.kind == StrikeKind.Charged || attack.kind == StrikeKind.Skill || attack.finisher;
            float swingPitch = (weapon == 1 ? 1.14f : .98f) * (attack.kind == StrikeKind.Light && !attack.finisher ? 1.07f : heavy ? .86f : 1f);
            float swingGain = attack.finisher ? .46f : heavy ? .42f : .29f;
            Preferred(supplied, weapon >= 2 ? "rpg-metalLatch" : weapon == 1 ? "rpg-drawKnife" : "rpg-knifeSlice", DarklightAudioCategory.Combat, swingGain, null, swingPitch);
            if (attack.kind == StrikeKind.Counter) Play("dl-power-counter", DarklightAudioCategory.Combat, .34f);
        }
        public void Contact(DarklightCombatant target, AttackDefinition attack)
        {
            var enemy = target.GetComponent<DarklightEnemy>(); bool metal = enemy != null && (enemy.kind == RequiemEnemyKind.Armored || enemy.kind == RequiemEnemyKind.Sentinel || enemy.kind == RequiemEnemyKind.Valtherion);
            string impact = attack.ruinStrike == DarklightRuinStrike.Punch || attack.ruinStrike == DarklightRuinStrike.Uppercut ? "WM04" : null;
            bool heavy = attack.kind == StrikeKind.Heavy || attack.kind == StrikeKind.Charged || attack.kind == StrikeKind.Skill || attack.finisher;
            float hitGain = IsThunderHammer(attack) ? .14f : attack.finisher ? .50f : heavy ? .46f : .35f;
            float hitPitch = attack.kind == StrikeKind.Light && !attack.finisher ? 1.06f : heavy ? .90f : 1f;
            Preferred(metal ? null : impact, metal ? heavy ? "impact-impactMetal_heavy" : "impact-impactMetal_light" : heavy ? "impact-impactPunch_heavy" : "impact-impactPunch_medium", DarklightAudioCategory.Combat, hitGain, target.transform.position, hitPitch);
            if (attack.kind == StrikeKind.Charged) Play("dl-power-critical", DarklightAudioCategory.Combat, .34f, target.transform.position, .98f, .08f);
            if (attack.finisher || target.Health.IsDead)
            {
                duck = Mathf.Max(duck, target.Health.IsDead ? .55f : .32f);
                Play("dl-power-finisher", DarklightAudioCategory.Combat, target.Health.IsDead ? .38f : .30f, target.transform.position, target.Health.IsDead ? .92f : 1.02f, .18f);
            }
            else if (metal) EnemyIdentity(enemy.kind, "block", target.transform.position);
        }
        public void Footstep(TodayFootstepSurface surface, Vector2 p)
        {
            float vol = surface == TodayFootstepSurface.Metal ? .15f : surface == TodayFootstepSurface.Water ? .14f : .18f;
            float pBase = surface == TodayFootstepSurface.Metal ? 1.04f : surface == TodayFootstepSurface.Mud ? .90f : 1f;
            Play(TodaySurfaces.Prefix(surface), DarklightAudioCategory.Character, vol, p, pBase, .13f);
        }
        public void Land(TodayFootstepSurface surface,Vector2 p)=>Play(TodaySurfaces.Prefix(surface),DarklightAudioCategory.Character,.24f,p,.82f,.18f);
        public void Footstep(bool wood, bool grass, Vector2 p) => Footstep(wood ? TodayFootstepSurface.Wood : grass ? TodayFootstepSurface.Grass : TodayFootstepSurface.Stone, p);
        public static string EnemyPrefix(RequiemEnemyKind kind) => "dl-enemy-" + kind.ToString().ToLowerInvariant();
        public void EnemyIdentity(RequiemEnemyKind kind, string cue, Vector2 p)
        {
            bool boss = (int)kind >= 5;
            if(kind==RequiemEnemyKind.Crawler && (cue=="alert" || cue=="windup"))
            { Play("dl-web-creature-alert",DarklightAudioCategory.Enemy,.14f,p,1,3.7f);return; }
            if (cue == "step")
            { Play(kind == RequiemEnemyKind.Armored || kind == RequiemEnemyKind.Sentinel ? "dl-step-metal" : kind == RequiemEnemyKind.Crawler ? "impact-footstep_grass" : "impact-footstep_concrete", DarklightAudioCategory.Enemy, boss ? .13f : .08f, p, boss ? .8f : 1.08f, .18f); return; }
            if (cue == "special")
            { Play(boss ? "dl-boss-" + kind.ToString().ToLowerInvariant() : "dl-power-shadow", DarklightAudioCategory.Enemy, boss ? .3f : .18f, p, 1, .5f); return; }
            if (cue == "block") { Play("impact-impactMetal_light", DarklightAudioCategory.Enemy, .19f, p, .85f, .12f); return; }
            if (cue == "attack" || cue == "heavy")
            { Play(cue == "heavy" ? "impact-impactPunch_heavy" : "rpg-knifeSlice", DarklightAudioCategory.Enemy, boss ? .26f : .18f, p, boss ? .8f : 1.08f, .12f); if (boss && cue == "heavy") EnemyIdentity(kind, "special", p); return; }
            float pitch = cue == "death" ? .75f : cue == "hurt" ? 1.13f : cue == "breath" ? .8f : 1;
            float gain = cue == "breath" ? .075f : cue == "death" ? .22f : .17f;
            Play(EnemyPrefix(kind), DarklightAudioCategory.Enemy, gain * (boss ? 1.2f : 1), p, pitch, cue == "breath" ? 2f : .16f);
        }
        public static string RegionLayer(int chapter) => chapter switch { 0 => "urban", 1 => "urban", 2 => "rain", 3 => "cave", 4 => "leaves", 5 => "veil", 6 => "cave", 7 => "rain", 8 => "veil", _ => "veil" };
        public void Region(int chapter)
        {
            region = chapter; swingSerial = -1; StopCombat();
            var clip = Resources.Load<AudioClip>("Darklight/Audio/Expansion/dl-ambient-" + (game.Map?.Art?.revision>=2&&chapter>=6?DarklightRegionAtmosphere.Bed(chapter):RegionLayer(chapter)));
            if (regional != null && regional.clip != clip)
            { outgoing.Stop(); var old = outgoing; outgoing = regional; regional = old; regional.clip = clip; layerBlend = 0; }
            var profile = DarklightRegionSoundProfile.ForChapter(chapter);
            if (regional != null) regional.pitch = chapter >= 6 && game.Map?.Art?.revision >= 2
                ? new[] { .92f, 1.10f, .80f, .86f }[Mathf.Clamp(chapter - 6, 0, 3)]
                : profile.PitchTilt;
            if (reverbZone != null) reverbZone.reverbPreset = profile.Reverb;
            nextOccasion = Time.unscaledTime + 4;
        }
        public void StopCombat() { foreach (var voice in voices) if (voice?.source != null && voice.category != DarklightAudioCategory.Interface) voice.source.Stop(); }
        public void Awakening() { duck = 2; Preferred("PW07", "dl-power-rupture", DarklightAudioCategory.Character, .32f, null, 1, .3f); }
        public void Transform(int form) { duck = .8f; Preferred(form == 1 ? "PW07" : form == 2 ? "PW08" : null, form == 1 ? "dl-power-rupture" : form == 2 ? "dl-power-eclipse" : "dl-power-absolute", DarklightAudioCategory.Character, .32f, null, 1, .3f); }
        public void Ability(int ability) => Preferred(AbilityDelivery(ability), ability == 0 ? "dl-power-claws" : ability == 1 ? "dl-power-shadow" : ability == 3 ? "dl-power-embrace" : ability == 5 ? "dl-power-judgment" : "dl-heartbeat", DarklightAudioCategory.Character, .25f, null, 1, .22f);
        public void EnemyWarning(bool boss, Vector2 p) => Play(boss ? "rpg-metalLatch" : "rpg-drawKnife", DarklightAudioCategory.Enemy, boss ? .3f : .19f, p, boss ? .8f : 1, .16f);
        void Update()
        {
            if (game == null) return;
            if (DarklightAutomation.Silent) { StopAll(); return; }
            foreach (var voice in voices) if (voice?.source != null && voice.source.isPlaying)
            { if (!game.Active && voice.category != DarklightAudioCategory.Interface && !voice.finishWhenInactive) voice.source.Stop(); else voice.source.volume = Gain(voice); }
            if (nature == null || dungeon == null) return;
            // Winter owns its ambience. Keep managing combat/UI voices while the
            // four original campaign beds remain paused throughout this region.
            if (game.WinterPrologueActive)
            {
                nature.Pause(); dungeon.Pause(); regional.Pause(); outgoing.Pause();
                duck = Mathf.Max(0, duck - Time.unscaledDeltaTime);
                nextOccasion = Mathf.Max(nextOccasion, Time.unscaledTime + 3f);
                return;
            }
            bool conversation = game.LuciusCinematicAudioActive;
            if (!game.Active && !conversation) { nature.Pause(); dungeon.Pause(); regional.Pause(); outgoing.Pause(); return; }
            Resume(nature); Resume(dungeon); Resume(regional); if (layerBlend < 1) Resume(outgoing);
            float dt = Time.unscaledDeltaTime; duck = Mathf.Max(0, duck - dt);
            bool inBoss = game.CurrentBoss != null;
            bool inCombat = inBoss || ActiveVoices > 0 && System.Array.Exists(voices, v => v?.source != null && v.source.isPlaying && v.category == DarklightAudioCategory.Combat);
            combatBlend = Mathf.MoveTowards(combatBlend, inBoss ? 1f : inCombat ? .55f : 0f, dt * (inBoss || inCombat ? 2.2f : .55f));
            var profile=DarklightRegionSoundProfile.ForChapter(region);
            windGain=Mathf.MoveTowards(windGain,profile.Wind,dt*.18f);veilGain=Mathf.MoveTowards(veilGain,profile.Veil,dt*.18f);
            layerBlend = Mathf.MoveTowards(layerBlend, 1, dt / 1.4f);
            float volume = game.AmbientVolume * (duck > 0 ? .5f : 1) * Mathf.Lerp(1f, .64f, combatBlend);
            if (conversation) volume *= .42f;
            nature.volume = volume * windGain; dungeon.volume = volume * veilGain;
            regional.volume = volume * profile.Regional * layerBlend; outgoing.volume = volume * profile.Regional * (1 - layerBlend);
            if (layerBlend >= 1) outgoing.Pause();
            if (!conversation && Time.unscaledTime >= nextOccasion)
            {
                nextOccasion = Time.unscaledTime + Random.Range(8f, 17f);
                string cue = region == 2 || region == 7 ? "thunder" : region == 3 || region == 6 ? "drip" : region == 4 ? "creature" : region == 8 || region == 9 ? "whisper" : "portal";
                if(region>=6&&game.Map?.Art?.revision>=2)cue=DarklightRegionAtmosphere.Cue(region);
                Vector2 p = DarklightCombatLab.Instance.Player.transform.position;
                if (game.CampaignPortalVisible && Vector2.Distance(p, game.CampaignPortalPoint) < 4) cue = "portal";
                else if (cue == "portal") cue = "whisper";
                Play("dl-ambient-" + cue, DarklightAudioCategory.Ambient, .17f, p + Random.insideUnitCircle * 7, 1, 3);
                if (region == 4) Play("dl-ambient-water", DarklightAudioCategory.Ambient, .11f, p, 1, 8);
            }
        }
        static void Resume(AudioSource src) { if (src.clip == null || src.isPlaying) return; src.UnPause(); if (!src.isPlaying) src.Play(); }
        public void StopAll()
        {
            foreach (var v in voices) if (v?.source != null) v.source.Stop();
            if (nature != null) nature.Stop(); if (dungeon != null) dungeon.Stop(); if (regional != null) regional.Stop(); if (outgoing != null) outgoing.Stop();
        }
        void OnDisable() => StopAll();
    }
}
