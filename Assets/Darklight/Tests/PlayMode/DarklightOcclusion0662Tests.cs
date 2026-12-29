#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightOcclusion0662Tests
    {
        static readonly string Output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa0663/Occlusion"));
        [UnityTest]
        public IEnumerator ModesKeepOpaquePropsAndUseOnlyTheCurrentWholeActorFrame()
        {
            var sourceRoot=new GameObject("OcclusionTestActor");var propRoot=new GameObject("OcclusionTestProp");
            var tex=new Texture2D(8,8,TextureFormat.RGBA32,false);
            var colors=new Color[64];for(int i=0;i<64;i++)colors[i]=Color.white;
            tex.SetPixels(colors);tex.Apply();
            var sprite=Sprite.Create(tex,new Rect(0,0,8,8),Vector2.one*.5f,8);
            var source=sourceRoot.AddComponent<SpriteRenderer>();source.sprite=sprite;source.sortingOrder=2;
            var prop=propRoot.AddComponent<SpriteRenderer>();prop.sprite=sprite;prop.sortingOrder=3;prop.color=new Color(.4f,.3f,.2f,1);
            int mode=DarklightSettings0662.Current.occlusion;
            var surface=DarklightOcclusionSurface.Register(prop);var service=DarklightDynamicOcclusion.Instance;
            service.ConfigureForTests();service.Track(source);
            try {
                DarklightSettings0662.Current.occlusion=0;
                service.Tick(.16f);
                Assert.That(service.ActiveSilhouettes,Is.GreaterThanOrEqualTo(1));
                Assert.That(prop.color.a,Is.EqualTo(1));
                var overlays=service.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(Array.Exists(overlays,r=>r.enabled&&r.sprite==source.sprite),Is.True,"The whole current actor frame supplies the silhouette.");
                DarklightSettings0662.Current.occlusion=1;service.Tick(.16f);
                Assert.That(prop.color.a,Is.EqualTo(.52f).Within(.001f));
                Assert.That(service.ActiveSilhouettes,Is.Zero);
                DarklightSettings0662.Current.occlusion=2;service.Tick(.16f);
                Assert.That(prop.color.a,Is.EqualTo(1));Assert.That(service.ActiveSilhouettes,Is.Zero);
                surface.room=1;
                Assert.That(DarklightDynamicOcclusion.OverlapsBehind(source,surface),Is.False);
                surface.room=0;surface.elevation=1;
                Assert.That(DarklightDynamicOcclusion.OverlapsBehind(source,surface),Is.False);
                surface.elevation=0;source.sortingOrder=4;
                Assert.That(DarklightDynamicOcclusion.OverlapsBehind(source,surface),Is.False,"A foreground actor must never receive an x-ray overlay.");
            }
            finally {
                DarklightSettings0662.Current.occlusion=mode;
                UnityEngine.Object.DestroyImmediate(sourceRoot);UnityEngine.Object.DestroyImmediate(propRoot);
                UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(service.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator CaptureRealFabiusWalkingAndAttackingBehindWinterPine()
        {
            if(Environment.GetEnvironmentVariable("DARKLIGHT_OCCLUSION_CAPTURE")!="1")
                Assert.Ignore("Set DARKLIGHT_OCCLUSION_CAPTURE=1 for the real Unity comparative sequence.");
            Directory.CreateDirectory(Output);
            string save=Path.GetFullPath(Path.Combine(Application.dataPath,"../work/occlusion-tests",Guid.NewGuid()+".json"));
            using var isolated=DarklightProgress.IsolateStorageForTests(save);
            bool silent=DarklightAutomation.Silent,pause=AudioListener.pause;float volume=AudioListener.volume;
            int oldMode=DarklightSettings0662.Current.occlusion;
            try {
                DarklightAutomation.Silent=true;AudioListener.pause=true;AudioListener.volume=0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;yield return null;
                var game=DarklightCampaign.Instance;var lab=DarklightCombatLab.Instance;
                var start=typeof(DarklightCampaign).GetMethod("StartWinterPrologue",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
                Assert.That(start,Is.Not.Null,"The approved official prologue must supply the real scene.");
                start.Invoke(game,null);yield return null;yield return null;
                var source=lab.Player.transform.Find("FabioVisual")?.GetComponent<SpriteRenderer>();
                Assert.That(source,Is.Not.Null);
                DarklightOcclusionSurface pine=null;
                foreach(var item in UnityEngine.Object.FindObjectsByType<DarklightOcclusionSurface>(FindObjectsSortMode.None))
                    if(item.Renderer?.sprite!=null&&(item.name.IndexOf("pine",StringComparison.OrdinalIgnoreCase)>=0||item.Renderer.sprite.texture.name.IndexOf("pine",StringComparison.OrdinalIgnoreCase)>=0)){pine=item;break;}
                Assert.That(pine,Is.Not.Null,"An authored transparent pine must be present in the playable map.");
                lab.SetPaused(true);lab.Player.enabled=false;
                var follow=lab.WorldCamera.GetComponent<DarklightLabCamera>();if(follow!=null)follow.enabled=false;
                var cameraPoint=lab.WorldCamera.transform.position;
                lab.WorldCamera.transform.position=new Vector3(pine.Renderer.transform.position.x,pine.Renderer.transform.position.y+1,cameraPoint.z);
                var model=lab.Player.Model;int shows=0;
                foreach(int mode in new[]{0,1,2}){
                    DarklightSettings0662.Current.occlusion=mode;
                    string folder=Path.Combine(Output,"mode"+mode);Directory.CreateDirectory(folder);
                    for(int f=0;f<42;f++){
                        yield return null;
                        float phase=f/41f;
                        Vector2 p=(Vector2)pine.Renderer.transform.position+new Vector2(Mathf.Lerp(-1.1f,1.1f,phase),.15f);
                        lab.Player.transform.position=p;lab.Player.GetComponent<Rigidbody2D>().position=p;
                        var view=lab.Player.GetComponent<DarklightCharacterView>();
                        // The actual complete authored walking/attack frames remain driven by the real model.
                        if(f==17){model.TriggerAttack(lab.Player.loadout.heavy);}
                        model.Tick(1f/30,new CombatInput{move=Vector2.right,aim=Vector2.right});
                        view.Present(model,model.State==CombatState.Attack?Vector2.zero:Vector2.right,1f/30);
                        var late=typeof(DarklightCharacterView).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance);
                        late?.Invoke(view,null);
                        source.sortingOrder=pine.Order-1;
                        DarklightDynamicOcclusion.Instance.Tick(1f/30);
                        if(DarklightDynamicOcclusion.Instance.ActiveSilhouettes>0)shows++;
                        DarklightNativeCapture.Screen(Path.Combine(folder,"frame-"+f.ToString("D3")+".png"));
                        yield return null;
                    }
                    Assert.That(pine.Renderer.color.a,Is.EqualTo(mode==1?.52f:1).Within(.02f));
                }
                Assert.That(shows,Is.GreaterThan(0),"At least one real frame must show a masked actor.");
                File.WriteAllText(Path.Combine(Output,"receipt.txt"),"Actual Unity world camera + HUD frames. Modes 0 silhouette, 1 transparency, 2 natural. No physical Android validation.");
            }
            finally {
                DarklightSettings0662.Current.occlusion=oldMode;DarklightAutomation.Silent=silent;
                AudioListener.pause=pause;AudioListener.volume=volume;
            }
        }
    }
}
#endif
