using UnityEngine;
using UnityEngine.UI;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        RectTransform gameOverArtwork;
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
            var scene=DarklightCrimsonMenu.Artwork("SceneDeath");
            Layer("VesperaAprovada",0,0,640,360,scene,scene!=null?Color.white:new Color(.018f,.01f,.024f));
            var frame=Layer("MolduraOriginal",8,8,624,344,null,Color.white);
            DarklightCrimsonMenu.Frame(frame,false);
            frame.color=new Color(.67f,.48f,.78f,.7f);
            var logo=Layer("MarcaOriginal",228,20,184,58,DarklightCrimsonMenu.Artwork("TitleWordmark"),Color.white);
            logo.preserveAspect=true;logo.enabled=logo.sprite!=null;
            var divider=DarklightCrimsonMenu.Artwork("Divider");
            Layer("Divisor",182,138,276,15,divider,Color.white).enabled=divider!=null;
            Layer("DivisorInferior",231,306,178,16,divider,Color.white).enabled=divider!=null;

        }
        void TickGameOverArtwork()
        {
            if(gameOverArtwork==null)return;
            bool visible=panel=="Death"&&!Training;
            gameOverArtwork.gameObject.SetActive(visible);
            if(!visible)return;
            float elapsed=Time.unscaledTime-gameOverOpenedAt;
            menuFade.alpha=Mathf.Clamp01(elapsed/.3f);
        }
    }
}
