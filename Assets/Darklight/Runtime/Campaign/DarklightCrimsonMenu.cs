using UnityEngine;
using UnityEngine.UI;

namespace Darklight
{
    public static class DarklightCrimsonMenu
    {
        const string Root = "Darklight/Menu/Crimson/";
        static Sprite panel, button, focusedButton, halo;

        public static Sprite Artwork(string name) => DarklightDeliveryAssets.Load<Sprite>(Root + name);

        public static void Frame(Image image, bool fill = true)
        {
            if (panel == null) panel = Artwork("Panel");
            image.material = null;
            image.sprite = panel;
            image.type = Image.Type.Sliced;
            image.fillCenter = fill;
            image.pixelsPerUnitMultiplier = 1.8f;
            image.raycastTarget = false;
            image.color = panel!=null ? Color.white : new Color(.035f,.014f,.027f,.98f);
        }

        public static Image FocusEffect(RectTransform control)
        {
            if(halo==null)
            {
                const int width=40,height=28,padding=5;
                var texture=new Texture2D(width,height,TextureFormat.RGBA32,false)
                {
                    filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name="Halo carmesim"
                };
                var pixels=new Color32[width*height];
                for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                {
                    float dx=Mathf.Max(padding-x,x-(width-1-padding));
                    float dy=Mathf.Max(padding-y,y-(height-1-padding));
                    float signedDistance=Mathf.Max(Mathf.Max(dx,dy),(dx+dy+3)*.7071f);
                    float alpha=Mathf.Clamp01(1-Mathf.Abs(signedDistance-.7f)/4.8f);
                    pixels[y*width+x]=new Color32(255,3,35,(byte)(alpha*alpha*112));
                }
                texture.SetPixels32(pixels);texture.Apply(false,true);
                halo=Sprite.Create(texture,new Rect(0,0,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(13,12,13,12));
            }
            var effect=new GameObject("Halo de seleção",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            var rect=effect.rectTransform;
            rect.SetParent(control,false);rect.SetAsFirstSibling();
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(-5,-5);rect.offsetMax=new Vector2(5,5);
            effect.sprite=halo;effect.type=Image.Type.Sliced;effect.raycastTarget=false;effect.enabled=false;
            return effect;
        }

        public static void Button(Image image, bool focused, bool enabled)
        {
            if (button == null) button = Artwork("Button");
            if (focusedButton == null) focusedButton = Artwork("ButtonFocus");
            image.material = null;
            image.type = Image.Type.Sliced;
            image.sprite = focused ? focusedButton : button;
            image.pixelsPerUnitMultiplier = 1.8f;
            image.color = image.sprite==null ? (focused?new Color(.36f,.025f,.06f):new Color(.045f,.025f,.041f)) : enabled ? Color.white : new Color(.5f,.46f,.5f);
        }
    }
}
