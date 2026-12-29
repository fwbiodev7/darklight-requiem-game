using System;
using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightSoundDirector
    {
        public const string ThunderSwingPrefix="dl-thunder0662-swing-";
        public const string ThunderImpactPrefix="dl-thunder0662-impact-";
        public const string ThunderDodgePrefix="dl-thunder0662-dodge-";
        public const int ThunderVoiceLimit=2;
        // Capture observers receive the requested combat event even during silent capture.
        // This records synchronization, never claims an audible or successfully allocated voice.
        public static event Action<string,float,Vector2?> ThunderCueRequested;
        float nextThunderContact;
        public int ActiveThunderVoices
        {
            get
            {
                int count=0;
                foreach(var voice in voices)
                    if(voice?.source!=null&&voice.source.isPlaying&&voice.source.clip!=null&&
                        voice.source.clip.name.StartsWith("dl-thunder0662-",StringComparison.Ordinal))count++;
                return count;
            }
        }
        public static bool IsThunderHammer(AttackDefinition attack) => attack!=null && attack.animationKey=="DivineHammerHeavy";
        public bool ThunderCue(string prefix,Vector2? position=null)
        {
            bool contact=prefix==ThunderImpactPrefix;
            if(prefix!=ThunderSwingPrefix&&prefix!=ThunderDodgePrefix&&!contact)return false;
            if(game==null || !game.Active || !DarklightThunderPresentation.AudioEnabled)return false;
            float now=Time.unscaledTime;
            if(contact && now<nextThunderContact)return false;
            ThunderCueRequested?.Invoke(prefix,now,position);
            if(contact)nextThunderContact=now+.24f;
            if(ActiveThunderVoices>=ThunderVoiceLimit)return false;
            // One mixed contact clip contains crack, metallic impact and restrained thunder tail.
            // It consumes one voice and cannot stack a separate long rumble on each strike.
            return Play(prefix,DarklightAudioCategory.Combat,contact?.28f:prefix==ThunderSwingPrefix?.22f:.20f,position,1,.06f);
        }
    }
}
