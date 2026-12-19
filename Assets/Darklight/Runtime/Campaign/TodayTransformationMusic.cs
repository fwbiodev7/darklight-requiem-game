using UnityEngine;
namespace Darklight
{
    // Every form uses its own creator-supplied theme on every activation.
    // Story awakening and Dark Resonance retain priority over this looping theme.
    public sealed class TodayTransformationMusic : MonoBehaviour
    {
        DarklightCampaign game;
        AudioSource source;
        AudioClip[] themes, storiesThemes;
        float weight;
        bool storiesWasSelected;
        bool StoriesSelected => game != null && game.EquippedCosmetic == 1 && game.Form >= 1 &&
            game.Form <= 2 && storiesThemes[game.Form - 1] != null;
        AudioClip CurrentTheme => StoriesSelected ? storiesThemes[game.Form - 1] :
            game != null && themes != null && game.Form >= 1 && game.Form <= themes.Length ? themes[game.Form - 1] : null;
        public bool HasTheme => CurrentTheme != null;
        internal bool StoriesOwnsMix => StoriesSelected || storiesWasSelected && weight > .0001f;
        public static string ResourceForForm(int form)=>form==1?"FirstVampireAwakening":form==2?"VioletTransformation":form==3?"WhiteTransformation":null;
        public AudioSource Source => source;
        public float Weight => weight;
        void Awake()
        {
            game=GetComponent<DarklightCampaign>();
        }
        void LateUpdate()=>EvaluateMix(Time.unscaledDeltaTime);
        public void EvaluateMix(float dt)
        {
            if(game==null||source==null)return;
            if(!game.Active){source.Pause();return;}
            AudioClip theme = CurrentTheme;
            bool selected = theme != null;
            if (selected)
            {
                storiesWasSelected = StoriesSelected;
                if (source.clip != theme)
                {
                    source.Stop();
                    source.clip = theme;
                    weight = 0;
                }
            }
            if (StoriesOwnsMix) game.SkinMusic?.PauseForStoriesTheme();
            bool available=selected&&game.Resonance.Active<0&&!game.EventMusicHasPriority&&!game.WearingHeadphones;
            weight=TodaySkinMusic.Fade(weight,available?1:0,dt);
            source.volume=DarklightAutomation.Silent?0:game.MusicVolume*weight;
            if(DarklightAutomation.Silent){source.Pause();return;}
            if(weight>0)
            {
                source.UnPause();if(!source.isPlaying)source.Play();
            }
            else if(selected)source.Pause();
            else source.Stop();
        }
        void OnDisable(){if(source!=null)source.Stop();weight=0;}
    }
}
