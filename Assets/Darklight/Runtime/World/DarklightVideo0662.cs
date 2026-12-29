using UnityEngine;
using UnityEngine.UI;

namespace Darklight
{
    // World rendering only: UI stays at native display resolution.
    public static class DarklightVideo0662
    {
        static Material presentation;
        static float lastBrightness=-1;
        public static float Zoom => Mathf.Clamp(DarklightSettings0662.Current.zoom, .8f, 1.4f);
        public static float Shake => Mathf.Clamp01(DarklightSettings0662.Current.shake);
        public static int Particles => Mathf.Clamp(DarklightSettings0662.Current.particles, 0, 3);
        public static bool Supports(string option)
        {
            switch(option)
            {
                case "renderScale": case "zoom": case "shake": case "brightness": case "fog":
                case "flashes": case "lighting": case "shadows": case "particles": case "pixelFX":
                case "reflections": case "normals": case "atmosphere": case "shafts": case "wind": case "postFX":
                case "shadowStrength": case "actorLight": case "hd25": case "relief": case "hdPixel":
                    return SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
                default: return false;
            }
        }
        public static Vector2Int WorldSize(int width, int height, float scale, bool mobile, int maximumHeight)
        {
            width = Mathf.Max(1,width); height = Mathf.Max(1,height);
            scale = float.IsNaN(scale) || float.IsInfinity(scale) ? 1f : Mathf.Clamp(scale,.5f,1f);
            var viewport = DarklightViewport.WorldFit(width,height,mobile);
            float ratio = viewport.width / viewport.height;
            int h = Mathf.Max(1,Mathf.RoundToInt(Mathf.Min(viewport.height,maximumHeight) * scale));
            return new Vector2Int(Mathf.Max(1,Mathf.RoundToInt(h*ratio)),h);
        }
        public static void Apply()
        {
            foreach(var remaster in Object.FindObjectsByType<DarklightRemaster>(FindObjectsSortMode.None)) remaster.RefreshVideo();
            DarklightAtmosphereController.Current?.RefreshVideo();
            DarklightWindController.Active?.RefreshVideo();
            var hud = DarklightCombatLab.Instance?.PixelHUD;
            if(hud != null) ConfigureWorldImage(hud.worldImage);
        }
        public static void ConfigureWorldImage(RawImage image)
        {
            if(image == null) return;
            if(presentation == null)
            {
                var shader = Resources.Load<Shader>("Darklight/Rendering/WorldPresentation0662");
                if(shader != null) presentation = new Material(shader) { name="DarklightWorldPresentation0662" };
            }
            if(presentation != null)
            {
                float brightness=Mathf.Clamp(DarklightSettings0662.Current.brightness,.6f,1.4f);
                if(lastBrightness!=brightness){presentation.SetFloat("_Brightness",brightness);lastBrightness=brightness;}
                if(image.material!=presentation)image.material=presentation;
            }
            if(DarklightMobileQuality.Active)
            {
                FitWorldToCanvas(image);
            }
        }
        // The world is a child of the safe 16:9 informational HUD. Compensate that
        // parent's scale/offset so the scenario covers the display independently.
        public static void FitWorldToCanvas(RawImage image)
        {
            if(image==null||image.canvas==null)return;
            var canvasRect=image.canvas.transform as RectTransform;
            var parent=image.transform.parent as RectTransform;
            if(canvasRect==null||parent==null)return;
            var rect=image.rectTransform;
            var lower=parent.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.min));
            var upper=parent.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.max));
            var center=(lower+upper)*.5f;
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
            rect.localScale=Vector3.one;
            rect.localPosition=new Vector3(center.x,center.y,0);
            rect.sizeDelta=new Vector2(upper.x-lower.x,upper.y-lower.y);
        }
    }
}
