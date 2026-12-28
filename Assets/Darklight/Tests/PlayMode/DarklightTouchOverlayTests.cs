#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Darklight.Tests
{

    public sealed class DarklightTouchOverlayTests
    {
        [TestCase(2340,1080,64,24,2212,1020)]
        [TestCase(1080,2340,0,96,1080,2148)]
        [TestCase(1280,720,0,0,1280,720)]
        [TestCase(640,360,16,0,608,344)]
        public void SafeAreaKeepsTheEntireOriginalHUDInsideInsets(int width,int height,int x,int y,int safeWidth,int safeHeight)
        {
            var safe=DarklightTouchOverlay.ClampSafeArea(new Rect(x,y,safeWidth,safeHeight),new Vector2(width,height));
            var fitted=DarklightTouchOverlay.FitHUD(safe);
            Assert.That(fitted.xMin,Is.GreaterThanOrEqualTo(safe.xMin-.01f));
            Assert.That(fitted.yMin,Is.GreaterThanOrEqualTo(safe.yMin-.01f));
            Assert.That(fitted.xMax,Is.LessThanOrEqualTo(safe.xMax+.01f));
            Assert.That(fitted.yMax,Is.LessThanOrEqualTo(safe.yMax+.01f));
            Assert.That(fitted.width/fitted.height,Is.EqualTo(16f/9f).Within(.001f));
            Assert.That(88*DarklightTouchOverlay.TouchScale(new Vector2(width,height)),Is.GreaterThanOrEqualTo(44));
        }

        [UnityTest]
        public IEnumerator SimulatedTouchOverlayRoutesIndependentPointersMenusAndCapturesResponsiveLayouts()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)Assert.Ignore("Touch overlay evidence requires graphics.");
            string save=Path.GetFullPath(Path.Combine(Application.dataPath,"../work/touch-overlay-tests",Guid.NewGuid()+".json"));
            using var isolated=DarklightProgress.IsolateStorageForTests(save);
            bool oldSilent=DarklightAutomation.Silent,oldAudioPause=AudioListener.pause;float oldVolume=AudioListener.volume;
            DarklightTouchOverlay overlay=null;
            try
            {
                DarklightAutomation.Silent=true;AudioListener.pause=true;AudioListener.volume=0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;yield return null;
                var game=DarklightCampaign.Instance;var lab=DarklightCombatLab.Instance;
                Assert.That(game,Is.Not.Null);game.PreviewCampaign();yield return null;
                overlay=DarklightTouchOverlay.Install(lab.PixelHUD,true);yield return null;
                Assert.That(overlay,Is.Not.Null);Assert.That(EventSystem.current,Is.Not.Null);
                var canvas=overlay.GetComponent<Canvas>();
                var primary=overlay.transform.Find("SafeArea/Gameplay/Light").GetComponent<DarklightTouchButton>();
                var heavy=overlay.transform.Find("SafeArea/Gameplay/Heavy").GetComponent<DarklightTouchButton>();
                Assert.That(heavy.Face.sprite,Is.Not.Null);
                Assert.That(heavy.Face.sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
                Assert.That(heavy.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite,Is.Not.Null);
                Assert.That(heavy.Face.sprite.texture.width,Is.EqualTo(1254));
                Assert.That(heavy.transform.Find("Label").GetComponent<Text>().enabled,Is.False);
                Assert.That(heavy.GetComponent<RectTransform>().rect.width,Is.GreaterThanOrEqualTo(88));
                Assert.That(overlay.transform.Find("SafeArea/Gameplay/MOVER/Label").GetComponent<Text>().enabled,Is.False);
                lab.SetPaused(false);
                Assert.That(lab.Input.Mobile,Is.SameAs(DarklightMobileInput.Current));
                var left=new PointerEventData(EventSystem.current){pointerId=31};
                var right=new PointerEventData(EventSystem.current){pointerId=32};
                primary.OnPointerDown(left);heavy.OnPointerDown(right);yield return null;
                Assert.That(lab.Input.Action("Light").IsPressed(),Is.True,$"action={primary.Action} available={primary.isActiveAndEnabled} panel={game.TouchPanel} gameplay={lab.Input.Gameplay.enabled} mobile={lab.Input.Mobile.HasDevice} controls={lab.Input.Action("Light").controls.Count} first={lab.Input.Action("Light").controls[0].path} device={InputSystem.GetDevice<DarklightMobileDevice>()?.enabled} focus={Application.isFocused}");
                Assert.That(lab.Input.Action("Heavy").IsPressed(),Is.True);
                primary.OnPointerUp(left);yield return null;
                Assert.That(lab.Input.Action("Light").IsPressed(),Is.False);
                Assert.That(lab.Input.Action("Heavy").IsPressed(),Is.True,"Releasing one finger must preserve the other");
                heavy.OnPointerUp(right);yield return null;
                Image PlayerFace() => System.Array.Find(lab.PixelHUD.GetComponentsInChildren<Image>(), i => i.name == "Fábio");
                Assert.That(game.TryEquipCosmetic(0), Is.True);
                yield return null;
                string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa0661/Mobile"));Directory.CreateDirectory(output);
                yield return null;
                Assert.That(PlayerFace().sprite.name, Is.EqualTo("SkinFace-0"));
                Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"01-landscape-safe-gameplay.png"));
                yield return null;
                Capture(overlay,lab,720,1280,new Rect(0,52,720,1188),Path.Combine(output,"02-portrait-safe-gameplay.png"));
                var more=overlay.transform.Find("SafeArea/Gameplay/Mais").GetComponent<DarklightTouchButton>();
                more.OnPointerDown(left);more.OnPointerUp(left);
                Assert.That(overlay.transform.Find("SafeArea/ExtraActions").gameObject.activeSelf,Is.True);
                yield return null;
                Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"03-extra-actions.png"));
                more.OnPointerDown(left);more.OnPointerUp(left);
                Assert.That(game.TryEquipCosmetic(1),Is.True);
                yield return null;yield return null;
                Assert.That(PlayerFace().sprite.name, Is.EqualTo("SkinFace-1"));
                Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"06-timelines.png"));
                Assert.That(game.TryEquipCosmetic(2),Is.True);
                yield return null;yield return null;
                Assert.That(PlayerFace().sprite.name, Is.EqualTo("SkinFace-2"));
                Assert.That(DarklightCampaign.SkinFace(0,1).name, Is.EqualTo("SkinFace-3"));
                Assert.That(DarklightCampaign.SkinFace(0,2).name, Is.EqualTo("SkinFace-4"));
                Assert.That(DarklightCampaign.SkinFace(1,2).name, Is.EqualTo("SkinFace-5"));
                Assert.That(primary.gameObject.activeInHierarchy,Is.False);
                Assert.That(heavy.gameObject.activeInHierarchy,Is.True);
                Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"05-thunder.png"));
                yield return null; // Dispose the previous capture camera before creating another.
                Capture(overlay,lab,1600,720,new Rect(60,0,1530,720),Path.Combine(output,"07-wide-thunder.png"));
                game.PreviewPanel("Pause");yield return null;
                Assert.That(overlay.transform.Find("SafeArea/Gameplay").gameObject.activeSelf,Is.False);
                Assert.That(overlay.transform.Find("SafeArea/Menu").gameObject.activeSelf,Is.True);
                Assert.That(lab.Input.Action("Heavy").IsPressed(),Is.False);
                yield return null;
                Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"04-pause-touch-navigation.png"));
                game.ConfigureTouchMenuTargets();
                var menuTargets=lab.PixelHUD.GetComponentsInChildren<DarklightTouchMenuItem>(true);
                Assert.That(menuTargets.Length,Is.GreaterThan(0),"Existing campaign menu rows must also receive direct touch");
                foreach(var target in menuTargets)Assert.That(target.GetComponent<Image>().raycastTarget,Is.True);
                Assert.That(canvas.sortingOrder,Is.GreaterThan(lab.PixelHUD.canvas.sortingOrder));
                File.WriteAllText(Path.Combine(output,"evidence.txt"),"Simulated touch pointers 31/32; isolated saves; portrait/landscape safe-area simulations; native world+HUD+touch canvas render. Physical devices and performance not tested.");
            }
            finally
            {
                DarklightMobileInput.Current?.ReleaseAll();
                if(overlay!=null)UnityEngine.Object.DestroyImmediate(overlay.gameObject);
                DarklightTestCleanup.ResetCampaignAndStorage();DarklightAutomation.Silent=oldSilent;AudioListener.pause=oldAudioPause;AudioListener.volume=oldVolume;
                foreach(string suffix in new[]{"",".bak",".tmp",".visual",".visual.tmp"})if(File.Exists(save+suffix))File.Delete(save+suffix);
            }
        }

        static void Capture(DarklightTouchOverlay overlay,DarklightCombatLab lab,int width,int height,Rect safe,string path)
        {
            var canvas=overlay.GetComponent<Canvas>();var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldDistance=canvas.planeDistance;
            var active=RenderTexture.active;Texture2D pixels=null;
            try
            {
                using var frame=new DarklightNativeCapture.FrameSession(width,height);
                var captureCamera=GameObject.Find("CameraDeCaptura").GetComponent<Camera>();
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=captureCamera;canvas.planeDistance=1;
                overlay.SimulateLayoutForTests(new Vector2(width,height),safe);Canvas.ForceUpdateCanvases();frame.RenderFrame();
                var pause=(RectTransform)overlay.transform.Find("SafeArea/Pausa");
                if(width>height && pause.gameObject.activeInHierarchy)
                {
                    float right=safe.xMin+(pause.anchoredPosition.x+pause.sizeDelta.x)*canvas.scaleFactor;
                    Rect hud=DarklightTouchOverlay.FitHUD(safe);
                    Assert.That(right,Is.LessThanOrEqualTo(hud.xMax-hud.width*104f/640f),
                        "Pause hit area must stay to the left of the minimap");
                }
                RenderTexture.active=frame.Target;pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());
                Assert.That(new FileInfo(path).Length,Is.GreaterThan(2048));
            }
            finally
            {
                RenderTexture.active=active;canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;
                if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
#endif
