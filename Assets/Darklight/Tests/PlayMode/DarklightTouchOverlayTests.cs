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
        [TestCase(2400,1080,80,24,2240,1032)]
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
            bool animationEvidence=Array.IndexOf(Environment.GetCommandLineArgs(),"-darklight-mobile-evidence")>=0;
            DarklightTouchOverlay overlay=null;
            bool hadControls=PlayerPrefs.HasKey(DarklightMobileControlProfiles.PreferenceKey);
            string controls=PlayerPrefs.GetString(DarklightMobileControlProfiles.PreferenceKey);
            PlayerPrefs.DeleteKey(DarklightMobileControlProfiles.PreferenceKey);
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
                Assert.That(heavy.Face.sprite,Is.Null,"Polished control frame is a pixel-aligned mesh");
                Assert.That(heavy.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite,Is.Not.Null);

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
                string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa0665/Mobile"));Directory.CreateDirectory(output);
                yield return null;
                Assert.That(PlayerFace().sprite.name, Is.EqualTo("SkinFace-0"));
                Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"01-landscape-safe-gameplay.png"));
                yield return null;
                Capture(overlay,lab,2340,1080,new Rect(64,24,2212,1032),Path.Combine(output,"10-19.5x9-safe-gameplay.png"));
                yield return null;
                Capture(overlay,lab,2400,1080,new Rect(80,24,2240,1032),Path.Combine(output,"11-20x9-safe-gameplay.png"));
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
                DarklightTouchOverlay.OpenControlEditor();yield return null;
                Assert.That(DarklightTouchOverlay.EditingControls,Is.True);
                Assert.That(overlay.transform.Find("SafeArea/ControlEditor").gameObject.activeSelf,Is.True);
                overlay.SimulateLayoutForTests(new Vector2(1280,720),new Rect(46,18,1188,684));yield return null;
                overlay.SelectEditorControl("Light");
                var originalCenter=overlay.ControlProfiles.Current.Find("Light").center;
                for(int frameIndex=0;frameIndex<(animationEvidence?16:1);frameIndex++)
                {
                    overlay.DragEditorControl("Light",new Vector2(1100-frameIndex*13,150+frameIndex*4),null);
                    overlay.transform.Find("SafeArea/ControlEditor/Tamanho").GetComponent<Slider>().value=.7f+frameIndex*.065f;
                    yield return null;
                    Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"editor-"+frameIndex.ToString("D3")+".png"));yield return null;
                }
                Assert.That(overlay.ControlProfiles.Current.Find("Light").center,Is.Not.EqualTo(originalCenter));
                overlay.ControlProfiles.Current.Find("Light").center=originalCenter;overlay.ControlProfiles.Current.Find("Light").size=1;yield return null;
                var editor=overlay.transform.Find("SafeArea/ControlEditor");
                var campaignBeforeTraining=game.Progress;
                editor.Find("Treinar").GetComponent<Button>().onClick.Invoke();yield return null;yield return null;
                Assert.That(DarklightTouchOverlay.TestingControls,Is.True,"Default controls must validate before entering the existing arena");
                Assert.That(game.Training,Is.True);Assert.That(game.TouchPanel,Is.Empty);
                Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"09-control-training-arena.png"));yield return null;
                if(animationEvidence)
                {
                    var samples=new System.Text.StringBuilder("frame,unscaledTime,x,y\n");
                    Vector3 walkStart=lab.Player.transform.position;
                    lab.Input.Mobile.SetMove(701,Vector2.right);
                    for(int n=0;n<24;n++)
                    {
                        yield return new WaitForSecondsRealtime(.05f);
                        var position=lab.Player.transform.position;
                        samples.AppendLine(n+","+Time.unscaledTime.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+position.x.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+position.y.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"walk-"+n.ToString("D3")+".png"));yield return null;
                    }
                    lab.Input.Mobile.Release(701);yield return null;
                    Assert.That(Vector3.Distance(walkStart,lab.Player.transform.position),Is.GreaterThan(.2f),"Walk evidence must record actual movement");
                    File.WriteAllText(Path.Combine(output,"walk-samples.csv"),samples.ToString());
                    heavy.OnPointerDown(right);
                    int combatFrames=0;
                    for(int n=0;n<30;n++){
                        yield return new WaitForSecondsRealtime(.04f);
                        if(lab.Player.Model.State==CombatState.Attack)combatFrames++;
                        Capture(overlay,lab,1280,720,new Rect(46,18,1188,684),Path.Combine(output,"combat-"+n.ToString("D3")+".png"));yield return null;
                    }
                    heavy.OnPointerUp(right);yield return null;
                    Assert.That(combatFrames,Is.GreaterThan(0),"Combat evidence must contain a real touch-triggered attack");
                    foreach(int width in new[]{1280,1440,1560,1600,1680,960})
                    {
                        Capture(overlay,lab,width,720,new Rect(30,12,width-60,696),Path.Combine(output,"ratio-"+width+"x720.png"));yield return null;
                    }
                }
                overlay.transform.Find("SafeArea/RetornarDoTreino").GetComponent<Button>().onClick.Invoke();yield return null;
                Assert.That(DarklightTouchOverlay.EditingControls,Is.True);
                editor.Find("Fechar").GetComponent<Button>().onClick.Invoke();yield return null;
                Assert.That(game.Training,Is.False,"Campaign progress must be restored on leaving the temporary arena");
                Assert.That(game.Progress,Is.SameAs(campaignBeforeTraining));
                Assert.That(DarklightTouchOverlay.EditingControls,Is.False);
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
                Assert.That(overlay.transform.Find("SafeArea/Menu/NAVEGAR").gameObject.activeSelf,Is.False);
                Assert.That(overlay.transform.Find("SafeArea/Menu/Confirmar").gameObject.activeSelf,Is.False);
                Assert.That(overlay.transform.Find("SafeArea/Menu/Voltar").gameObject.activeSelf,Is.False);
                Assert.That(canvas.sortingOrder,Is.GreaterThan(lab.PixelHUD.canvas.sortingOrder));
                File.WriteAllText(Path.Combine(output,"evidence.txt"),"Simulated touch pointers 31/32; isolated saves; portrait/landscape safe-area simulations; native world+HUD+touch canvas render. Physical devices and performance not tested.");
            }
            finally
            {
                if(hadControls)PlayerPrefs.SetString(DarklightMobileControlProfiles.PreferenceKey,controls);else PlayerPrefs.DeleteKey(DarklightMobileControlProfiles.PreferenceKey);
                PlayerPrefs.Save();
                DarklightMobileInput.Current?.ReleaseAll();
                if(overlay!=null)UnityEngine.Object.DestroyImmediate(overlay.gameObject);
                DarklightTestCleanup.ResetCampaignAndStorage();DarklightAutomation.Silent=oldSilent;AudioListener.pause=oldAudioPause;AudioListener.volume=oldVolume;
                foreach(string suffix in new[]{"",".bak",".tmp",".visual",".visual.tmp"})if(File.Exists(save+suffix))File.Delete(save+suffix);
            }
        }

        [UnityTest]
        public IEnumerator InformationalHUDAndMinimapRespectAccessibleScalesWithoutMovingMenus()
        {
            string save=Path.GetFullPath(Path.Combine(Application.dataPath,"../work/hud-scale-tests",Guid.NewGuid()+".json"));
            using var isolated=DarklightProgress.IsolateStorageForTests(save);
            bool silent=DarklightAutomation.Silent;float volume=AudioListener.volume;
            var settings=DarklightSettings0662.Current;
            float oldHUD=settings.hud,oldText=settings.text,oldMap=settings.map;
            try
            {
                DarklightAutomation.Silent=true;AudioListener.volume=0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;yield return null;
                var game=DarklightCampaign.Instance;var lab=DarklightCombatLab.Instance;
                game.PreviewCampaign();settings=DarklightSettings0662.Current;
                settings.hud=settings.text=settings.map=1;
                yield return null;yield return null;
                var hud=(RectTransform)lab.PixelHUD.transform.Find("HUD640x360");
                var life=(RectTransform)hud.Find("VidaMoldura");var map=(RectTransform)hud.Find("Minimapa");
                var menus=(RectTransform)hud.Find("Menus");
                Vector2 baseline=life.anchoredPosition,menuPosition=menus.anchoredPosition;
                Vector3 menuScale=menus.localScale;
                var label=hud.Find("Nome").GetComponent<Text>();int labelSize=label.fontSize;
                foreach(float factor in new[]{1.2f,.8f,1.2f,1f})
                {
                    settings.hud=factor;settings.text=factor==1.2f?1.3f:1;settings.map=factor==1.2f?1.25f:.75f;
                    yield return null;yield return null;
                    Assert.That(life.localScale.x,Is.EqualTo(factor).Within(.001f));
                    Vector2 anchor=new(8,-8);
                    Assert.That(Vector2.Distance(life.anchoredPosition,anchor+(baseline-anchor)*factor),Is.LessThan(.001f));
                    Assert.That(label.fontSize,Is.EqualTo(Mathf.RoundToInt(labelSize*settings.text)));
                    Assert.That(map.localScale.x,Is.EqualTo(.8f*settings.map).Within(.001f));
                    Assert.That(map.anchoredPosition.x+map.rect.width*map.localScale.x,Is.EqualTo(632).Within(.001f));
                    Assert.That(menus.anchoredPosition,Is.EqualTo(menuPosition));Assert.That(menus.localScale,Is.EqualTo(menuScale));
                }
                Assert.That(life.anchoredPosition,Is.EqualTo(baseline),"Scaling must not accumulate offsets");
            }
            finally
            {
                settings.hud=oldHUD;settings.text=oldText;settings.map=oldMap;
                DarklightAutomation.Silent=silent;AudioListener.volume=volume;
            }
        }

        static void Capture(DarklightTouchOverlay overlay,DarklightCombatLab lab,int width,int height,Rect safe,string path)
        {
            var canvas=overlay.GetComponent<Canvas>();var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldDistance=canvas.planeDistance;
            var active=RenderTexture.active;Texture2D pixels=null;
            var oldTarget=lab.WorldCamera.targetTexture;float oldAspect=lab.WorldCamera.aspect;
            var image=lab.PixelHUD.worldImage;var oldImage=image.texture;var wr=image.rectTransform;
            var oldMin=wr.anchorMin;var oldMax=wr.anchorMax;var oldPivot=wr.pivot;var oldSize=wr.sizeDelta;var oldPos=wr.anchoredPosition;
            var mobileTarget=new RenderTexture(width,height,24){filterMode=FilterMode.Point,antiAliasing=1};mobileTarget.Create();
            try
            {
                using var frame=new DarklightNativeCapture.FrameSession(width,height);
                var captureCamera=GameObject.Find("CameraDeCaptura").GetComponent<Camera>();
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=captureCamera;canvas.planeDistance=1;
                lab.WorldCamera.targetTexture=mobileTarget;lab.WorldCamera.aspect=width/(float)height;
                image.texture=mobileTarget;
                overlay.SimulateLayoutForTests(new Vector2(width,height),safe);
                Canvas.ForceUpdateCanvases();DarklightVideo0662.FitWorldToCanvas(image);frame.RenderFrame();
                var safeRoot=(RectTransform)overlay.transform.Find("SafeArea");
                var light=(RectTransform)safeRoot.Find("Gameplay/Light");
                var caption=light.Find("Label").GetComponent<Text>();
                Assert.That(caption.fontSize,Is.EqualTo(36),"Touch typography must retain 3x rasterization");
                Assert.That(caption.rectTransform.rect.width*caption.rectTransform.localScale.x,
                    Is.EqualTo(light.rect.width-6).Within(.1f),"Stretched caption must follow responsive parent width");
                foreach(string name in new[]{"Pausa","Mapa","Gameplay/Light","Gameplay/Heavy","Gameplay/Dodge","Gameplay/Parry","Gameplay/Transform","Gameplay/WeaponNext"})
                {
                    var target=(RectTransform)safeRoot.Find(name);
                    if(target==null||!target.gameObject.activeInHierarchy)continue;
                    var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(safeRoot,target);
                    Assert.That(bounds.min.x,Is.GreaterThanOrEqualTo(-.1f),name+" left safe edge");
                    Assert.That(bounds.min.y,Is.GreaterThanOrEqualTo(-.1f),name+" bottom safe edge");
                    Assert.That(bounds.max.x,Is.LessThanOrEqualTo(safeRoot.rect.width+.1f),name+" right safe edge");
                    Assert.That(bounds.max.y,Is.LessThanOrEqualTo(safeRoot.rect.height+.1f),name+" top safe edge");
                }
                var worldCorners=new Vector3[4];wr.GetWorldCorners(worldCorners);
                var worldLo=RectTransformUtility.WorldToScreenPoint(captureCamera,worldCorners[0]);
                var worldHi=RectTransformUtility.WorldToScreenPoint(captureCamera,worldCorners[2]);
                Assert.That(worldHi.x-worldLo.x,Is.EqualTo(width).Within(1),"World must fill mobile capture width");
                var pause=(RectTransform)overlay.transform.Find("SafeArea/Pausa");
                if(width>height && pause.gameObject.activeInHierarchy)
                {
                    float right=safe.xMin+(pause.anchoredPosition.x+pause.sizeDelta.x)*canvas.scaleFactor;
                    Rect hud=DarklightTouchOverlay.FitHUD(safe);
                    Assert.That(right,Is.LessThanOrEqualTo(safe.xMax-hud.width*(120f*.8f*Mathf.Clamp(DarklightSettings0662.Current.map,.75f,1.25f)+8)/640f),
                        "Pause hit area must stay to the left of the minimap");
                }
                RenderTexture.active=frame.Target;pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());
                Assert.That(new FileInfo(path).Length,Is.GreaterThan(2048));
            }
            finally
            {
                lab.WorldCamera.targetTexture=oldTarget;lab.WorldCamera.aspect=oldAspect;
                image.texture=oldImage;wr.anchorMin=oldMin;wr.anchorMax=oldMax;wr.pivot=oldPivot;wr.sizeDelta=oldSize;wr.anchoredPosition=oldPos;
                mobileTarget.Release();UnityEngine.Object.DestroyImmediate(mobileTarget);
                RenderTexture.active=active;canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;
                if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
#endif
