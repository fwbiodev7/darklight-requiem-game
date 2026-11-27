using UnityEngine;
using UnityEngine.UI;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        RectTransform gameOverArtwork;
        Image gameOverMist;
        float gameOverOpenedAt;
        void EnsureGameOverArtwork()
        {
            if(gameOverArtwork!=null)return;
            gameOverArtwork=RectAt(overlay,"GameOverVespera",0,0,640,360);
            gameOverArtwork.SetSiblingIndex(menuRoot.GetSiblingIndex());
            Image Layer(string name,float x,float y,float width,float height,Sprite sprite,Color tint)
            {
                var image=ImageAt(gameOverArtwork,name,x,y,width,height,sprite);
                image.material=null;image.color=tint;return image;
            }
            Layer("VesperaAprovada",0,0,640,360,Resources.Load<Sprite>("Darklight/Menu/Vespera"),new Color(.48f,.41f,.51f));
            gameOverMist=Layer("NevoaOriginal",-20,234,680,112,Resources.Load<Sprite>("Darklight/Menu/Mist"),new Color(.67f,.59f,.74f,.12f));
            Layer("Pórtico",10,25,164,319,DarklightCrimsonMenu.Artwork("DefeatLeft"),Color.white);
            Layer("Eclipse",452,11,177,330,DarklightCrimsonMenu.Artwork("DefeatRight"),Color.white);
            var frame=Layer("MolduraOriginal",8,8,624,344,null,Color.white);
            DarklightCrimsonMenu.Frame(frame,false);
            var logo=Layer("MarcaOriginal",239,26,162,54,Resources.Load<Sprite>("Darklight/Branding/GameLogo"),Color.white);
            logo.preserveAspect=true;
            Layer("Divisor",237,124,166,12,DarklightCrimsonMenu.Artwork("Divider"),Color.white);

        }
        void TickGameOverArtwork()
        {
            if(gameOverArtwork==null)return;
            bool visible=panel=="Death"&&!Training;
            gameOverArtwork.gameObject.SetActive(visible);
            if(!visible)return;
            float elapsed=Time.unscaledTime-gameOverOpenedAt;
            menuFade.alpha=Mathf.Clamp01(elapsed/.3f);
            gameOverMist.rectTransform.anchoredPosition=new Vector2(-20+(ReducedFlashes?0:Mathf.Sin(elapsed*.12f)*8),-234);
        }
    }
}
