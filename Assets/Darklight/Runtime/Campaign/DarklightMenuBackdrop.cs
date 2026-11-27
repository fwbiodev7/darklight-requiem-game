using UnityEngine;

namespace Darklight
{
    public sealed class DarklightMenuBackdrop : MonoBehaviour
    {
        UnityEngine.UI.Image scenery;
        readonly UnityEngine.UI.Image[] embers=new UnityEngine.UI.Image[8];
        bool animatedScenery;
        UnityEngine.UI.Image Layer(string name,float x,float y,float w,float h,Sprite sprite)
        {
            var r=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
            r.SetParent(transform,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
            var image=r.GetComponent<UnityEngine.UI.Image>();image.raycastTarget=false;image.sprite=sprite;return image;
        }
        public void Initialize()
        {
            scenery=Layer("Paisagem da interface",0,0,640,360,null);
            for(int i=0;i<embers.Length;i++)
                embers[i]=Layer("Brasa "+i,0,0,1,1,null);
        }
        public void ShowPanel(string panel)
        {
            string key=panel switch
            {
                "Main"=>"SceneMain", "Pause"=>"ScenePause", "LoadGames"=>"SceneLoad",
                "Credits"=>"SceneCredits", "Weapons"=>"SceneArsenal",
                "Transformations"=>"SceneForms", "Training"=>"SceneArena", "Options"=>"SceneOptions",
                _=>"MoonLake"
            };
            scenery.sprite=DarklightCrimsonMenu.Artwork(key)??DarklightCrimsonMenu.Artwork("MoonLake");
            scenery.color=scenery.sprite!=null?Color.white:new Color(.023f,.014f,.033f);
            animatedScenery=panel=="Main"||panel=="Weapons"||panel=="Transformations"||panel=="Credits";
            foreach(var ember in embers)ember.enabled=animatedScenery;
        }
        void Update()
        {
            if(!animatedScenery)return;
            bool reduced=DarklightCampaign.Instance?.ReducedFlashes==true;
            float time=Time.unscaledTime;
            for(int i=0;i<embers.Length;i++)
            {
                var ember=embers[i];
                float phase=Mathf.Repeat((reduced?0:time)*.06f+i*.146f,1);
                float x=(i<4?34:523)+i%4*24+Mathf.Round(Mathf.Sin(phase*6+i)*6);
                ember.rectTransform.anchoredPosition=new Vector2(x,-Mathf.Round(322-phase*91));
                ember.color=new Color(.94f,.23f,.31f,Mathf.Sin(phase*Mathf.PI)*.47f);
            }
        }
    }
}
