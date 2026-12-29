#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Darklight.Tests
{
    public sealed class DarklightBrand0663Tests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static T Field<T>(DarklightCampaign game,string name)=>(T)typeof(DarklightCampaign).GetField(name,Private).GetValue(game);
        static void Call(DarklightCampaign game,string name,params object[] args)=>typeof(DarklightCampaign).GetMethod(name,Private).Invoke(game,args);

        [UnityTest]
        public IEnumerator GlobalTypographyAtNativeResolutions()
        {
            string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa0665/Typography"));
            Directory.CreateDirectory(output);
            using var storage=DarklightProgress.IsolateStorageForTests(Path.Combine(Application.dataPath,"../work/typography-tests",Guid.NewGuid().ToString(),"save.json"));
            bool silent=DarklightAutomation.Silent;
            float volume=AudioListener.volume;
            try
            {
                DarklightAutomation.Silent=true;
                AudioListener.volume=0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                var game=DarklightCampaign.Instance;
                for(int i=0;i<400 && (game.Map==null || game.PhaseLoading);i++) yield return null;
                foreach(string panel in new[]{"Main","Pause","Options","Skins","Dialogue","Achievements"})
                {
                    if(panel=="Dialogue")
                    {
                        game.StartWinterPrologue();
                        Assert.IsTrue(game.WinterPrologueActive);
                        game.OpenWinterJournal();
                        game.AdvanceDialogue();
                        Assert.That(game.DialogueVisibleCharacters,Is.GreaterThan(20));
                    }
                    else if(panel=="Achievements")
                    {
                        game.ExitWinterPrologue();
                        game.PreviewPanel("Main");
                        Call(game,"ShowAwards");
                        yield return new WaitForSecondsRealtime(.6f);
                    }
                    else game.PreviewPanel(panel);
                    yield return null;
                    yield return null;
                    var canvas=DarklightCombatLab.Instance.PixelHUD.canvas;
                    int sampled=0;
                    foreach(var label in canvas.GetComponentsInChildren<Text>())
                    {
                        if(!label.isActiveAndEnabled || string.IsNullOrEmpty(label.text) || label.font==null)continue;
                        if(label.font!=Resources.Load<Font>("Darklight/Fonts/PixelifySans"))continue;
                        Assert.That(DarklightHUD4Bank.SamplingFactor(label),Is.EqualTo(3),panel+"/"+label.name);
                        Assert.That(label.font.material.mainTexture.filterMode,Is.EqualTo(FilterMode.Bilinear),panel+"/"+label.name);
                        sampled++;
                    }
                    Assert.That(sampled,Is.GreaterThan(0),panel+" must render Pixelify Sans");
                    foreach(int width in new[]{1280,1920})
                    {
                        int height=width*9/16;
                        DarklightNativeCapture.Screen(Path.Combine(output,$"{panel}-{width}x{height}.png"),width,height);
                    }
                }
            }
            finally { DarklightAutomation.Silent=silent; AudioListener.volume=volume; }
        }
        [UnityTest]
        public IEnumerator MenusKeepApprovedSeveranceBrandCenteredAndWinterReachable()
        {
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa0665/Brand"));Directory.CreateDirectory(folder);
            using var storage=DarklightProgress.IsolateStorageForTests(Path.Combine(Application.dataPath,"../work/brand0663",Guid.NewGuid().ToString(),"save.json"));
            bool silent=DarklightAutomation.Silent;float audio=AudioListener.volume;
            try
            {
                DarklightAutomation.Silent=true;AudioListener.volume=0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");yield return null;yield return null;
                var game=DarklightCampaign.Instance;Assert.NotNull(game);
                var approved=Resources.Load<Sprite>("Darklight/Branding/GameLogo");Assert.NotNull(approved);
                foreach(string panel in new[]{"Main","LoadGames","Pause","Credits","Weapons","Transformations"})
                {
                    game.PreviewPanel(panel);yield return null;yield return null;
                    var logo=Field<Image>(game,"gameLogo");Assert.IsTrue(logo.gameObject.activeInHierarchy,panel);
                    Assert.AreSame(approved,logo.sprite,panel);Assert.IsTrue(logo.preserveAspect);
                    var r=logo.rectTransform;
                    Assert.That(r.rect.width/r.rect.height,Is.EqualTo(approved.rect.width/approved.rect.height).Within(.01f),panel+" rendered aspect");
                    Assert.That(r.anchoredPosition.x+r.rect.width*.5f,Is.EqualTo(320).Within(.5f),panel+" logo center");
                    Assert.That(r.anchoredPosition.y,Is.LessThanOrEqualTo(0),panel);
                    if(panel=="Main")
                    {
                        var buttons=Field<List<(RectTransform rect,Text text,Image image,Action action,bool enabled)>>(game,"buttons");
                        var winter=buttons.Find(b=>b.text.text=="PRÓLOGO DE INVERNO");
                        Assert.NotNull(winter.rect);Assert.IsTrue(winter.enabled&&winter.rect.gameObject.activeInHierarchy);
                        Assert.That(-winter.rect.anchoredPosition.y+winter.rect.rect.height,Is.LessThan(314),"Winter must remain above the theme selector");
                        foreach(var b in buttons)Assert.That(-b.rect.anchoredPosition.y+b.rect.rect.height,Is.LessThan(314),"Visible main entry "+b.text.text);
                        Assert.That(Field<Text>(game,"menuVersion").text,Is.EqualTo(Application.version));
                    }
                    DarklightNativeCapture.Screen(Path.Combine(folder,panel.ToLowerInvariant()+".png"));yield return null;
                }
                Call(game,"PreviewApprovedLoading",false);yield return null;var loading=Field<RectTransform>(game,"loadingRoot");loading.gameObject.SetActive(true);loading.SetAsLastSibling();
                var mark=loading.Find("Marca").GetComponent<Image>();Assert.AreSame(approved,mark.sprite);Assert.IsTrue(mark.preserveAspect);
                Assert.That(mark.rectTransform.anchoredPosition.x+mark.rectTransform.rect.width*.5f,Is.EqualTo(320).Within(.5f));
                yield return null;DarklightNativeCapture.Screen(Path.Combine(folder,"loading.png"));yield return null;
                loading.gameObject.SetActive(false);game.PreviewPanel("Main");
                bool changed=(bool)typeof(DarklightCampaign).GetMethod("SelectTitleTheme",Private).Invoke(game,new object[]{1f});
                if(changed){yield return null;DarklightNativeCapture.Screen(Path.Combine(folder,"theme-next.png"));yield return null;}
                Assert.That(AudioListener.volume,Is.Zero,"Brand audit remains silent");
            }
            finally{DarklightAutomation.Silent=silent;AudioListener.volume=audio;}
        }
    }
}
#endif
