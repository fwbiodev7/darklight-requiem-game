#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Darklight.Tests
{
    public sealed class DarklightWinterOfficial0663Tests
    {
        DarklightCampaign game;DarklightCombatLab lab;
        string output;int frames,samples;
        readonly StringBuilder trace=new("frame,x,y,state,footprints\n");
        static readonly BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        void Capture(string name)
        {
            if(output!=null&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                DarklightNativeCapture.Screen(Path.Combine(output,name+".png"));
        }
        IEnumerator Walk(Vector2 target)
        {
            int limit=500;
            while(Vector2.Distance(lab.Player.transform.position,target)>.16f&&limit-->0)
            {
                Vector2 current=lab.Player.transform.position;
                lab.Input.Mobile.SetMove(877,(target-current).normalized);
                yield return null;
                frames++;
                current=lab.Player.transform.position;
                trace.Append(frames).Append(',').Append(current.x.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(current.y.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(lab.Player.Model.State).Append(',').Append(game.WinterPrologue.Footprints).AppendLine();
                if(frames%7==0&&samples<160)Capture("walk-"+(samples++).ToString("D3"));
            }
            lab.Input.Mobile.Release(877);yield return null;
            Assert.That(Vector2.Distance(lab.Player.transform.position,target),Is.LessThan(.22f),"Real input failed to reach route waypoint "+target);
            Assert.IsTrue(game.WinterPrologue.InRoute(lab.Player.transform.position));
        }
        IEnumerator FollowRoute(Vector2[] route,int from,int to)
        {
            int step=to>=from?1:-1;
            for(int i=from;;i+=step){yield return Walk(route[i]);if(i==to)break;}
        }
        [UnityTest]
        public IEnumerator RoutesRefugePersistenceAndCampaignRestore()
        {
            string session=Path.Combine(Application.dataPath,"../work/winter-official-tests",Guid.NewGuid().ToString());
            string save=Path.Combine(session,"save.json");
            using var storage=DarklightProgress.IsolateStorageForTests(save);
            bool silent=DarklightAutomation.Silent,pause=AudioListener.pause;float volume=AudioListener.volume;
            float fixedCapture=Time.captureDeltaTime;int fps=Application.targetFrameRate,vsync=QualitySettings.vSyncCount;
            var background=InputSystem.settings.backgroundBehavior;
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa0665/Winter"));
            Directory.CreateDirectory(output);
            try{
                DarklightAutomation.Silent=true;AudioListener.pause=true;AudioListener.volume=0;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Time.captureDeltaTime=1f/30;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;yield return null;
                game=DarklightCampaign.Instance;lab=DarklightCombatLab.Instance;
                for(int i=0;i<240&&(game.Map==null||string.IsNullOrEmpty(game.LevelRootName));i++)yield return null;
                for(int i=0;i<400&&((bool)typeof(DarklightCampaign).GetField("phaseLoading",Hidden).GetValue(game)||(bool)typeof(DarklightCampaign).GetField("screenTransitionBusy",Hidden).GetValue(game));i++)yield return null;
                Assert.IsFalse((bool)typeof(DarklightCampaign).GetField("phaseLoading",Hidden).GetValue(game));
                Assert.NotNull(game.Map);
                var original=game.Progress;original.potions=4;original.Save();
                byte[] originalSave=File.ReadAllBytes(save);
                var oldPosition=lab.Player.transform.position;
                var follow=lab.WorldCamera.GetComponent<DarklightLabCamera>();var oldBounds=follow.bounds;
                game.PreviewPanel("Main");yield return null;
                var entries=(System.Collections.IEnumerable)typeof(DarklightCampaign).GetField("buttons",Hidden).GetValue(game);
                Action enter=null;
                foreach(var button in entries){
                    var values=(System.Runtime.CompilerServices.ITuple)button;
                    if(((UnityEngine.UI.Text)values[1]).text=="PRÓLOGO DE INVERNO")enter=(Action)values[3];
                }
                Assert.NotNull(enter,"Official menu must offer the prologue");enter();
                yield return null;yield return null;yield return null;
                Assert.IsTrue(game.WinterPrologueActive);Assert.IsTrue(game.Active);
                Assert.AreNotSame(original,game.Progress);Capture("00-entry");yield return null;
                var winter=game.WinterPrologue;
                Assert.That(winter.MainRoute.Length,Is.GreaterThan(10));
                Assert.That(winter.Props.Count,Is.GreaterThanOrEqualTo(7));
                winter.ExportCollisionDiagnostic(Path.Combine(output,"collision-diagnostic.png"));
                var terrain=GameObject.Find("WinterTerrain").GetComponent<SpriteRenderer>();
                Assert.That(terrain.bounds.size.x,Is.EqualTo(32).Within(.01f));
                Assert.That(terrain.bounds.size.y,Is.EqualTo(21.3333f).Within(.01f));
                yield return FollowRoute(winter.MainRoute,0,6);
                // Free off-road snow exploration (central clearing + behind pine for occlusion).
                Assert.IsTrue(winter.InRoute(DarklightWinterPrologue.Pixel(570,745)),"Lower-west snow clearing must be walkable");
                Assert.IsTrue(winter.InRoute(DarklightWinterPrologue.Pixel(910,490)),"East rune snow clearing must be walkable");
                Assert.IsTrue(winter.InRoute(DarklightWinterPrologue.Pixel(628,460)),"Behind pine B must be walkable for occlusion");
                Assert.IsFalse(winter.InRoute(DarklightWinterPrologue.Pixel(628,488)),"Pine B trunk base must be blocked");
                yield return Walk(DarklightWinterPrologue.Pixel(670,515));
                yield return Walk(DarklightWinterPrologue.Pixel(668,470));
                yield return Walk(DarklightWinterPrologue.Pixel(628,452));
                Capture("free-behind-pine");yield return null;
                yield return Walk(DarklightWinterPrologue.Pixel(668,470));
                yield return Walk(DarklightWinterPrologue.Pixel(760,520));
                yield return Walk(DarklightWinterPrologue.Pixel(835,540));
                Capture("free-offroad");yield return null;
                yield return Walk(DarklightWinterPrologue.Pixel(760,520));
                yield return Walk(DarklightWinterPrologue.Pixel(720,580));
                var hp=lab.Player.GetComponent<HealthSystem>();hp.TakeDamage(12);Assert.Less(hp.CurrentHealth,hp.MaxHealth);
                winter.Interact();yield return null;
                Assert.IsTrue(winter.RefugeReached);Assert.AreEqual(hp.MaxHealth,hp.CurrentHealth);
                Assert.IsTrue(game.TryGetInteraction(out var target));Assert.That(target.Label,Does.Contain("ABRIGO"));
                Assert.IsTrue(File.Exists(Path.Combine(session,"winter-discoveries-v1.json")));
                Capture("01-refuge");yield return null;
                yield return FollowRoute(winter.WinchRoute,0,winter.WinchRoute.Length-1);
                winter.Interact();Capture("02-winch");yield return null;
                yield return FollowRoute(winter.WinchRoute,winter.WinchRoute.Length-1,0);
                yield return FollowRoute(winter.LiftRoute,0,winter.LiftRoute.Length-1);
                winter.Interact();yield return null;Assert.AreEqual(3,winter.Discoveries);
                Capture("03-lift");yield return null;
                yield return FollowRoute(winter.LiftRoute,winter.LiftRoute.Length-1,0);
                Assert.Greater(winter.Footprints,0);
                lab.Input.Mobile.Press("Dodge",879);yield return null;lab.Input.Mobile.Release(879);
                for(int i=0;i<3;i++)yield return null;
                Assert.Greater(winter.ActiveSnowPuffs,0);Capture("04-dodge-snow");yield return null;
                lab.Player.GetComponent<Rigidbody2D>().position=new Vector2(14,-9);lab.Player.transform.position=new Vector2(14,-9);yield return null;yield return null;
                Assert.IsTrue(winter.InRoute(lab.Player.transform.position),"Invalid teleport must be constrained");
                winter.Teleport(winter.MainRoute[6]);yield return null;
                hp.InstantKill();yield return null;yield return null;
                Assert.IsFalse(hp.IsDead);Assert.Less(Vector2.Distance(lab.Player.transform.position,winter.RecoveryPoint),.1f);
                game.PreviewPanel("Pause");yield return null;Assert.IsTrue(lab.Paused);
                game.PreviewPanel("Options");yield return null;Assert.IsTrue(game.SettingsOpen0662);
                typeof(DarklightCampaign).GetMethod("Close",Hidden).Invoke(game,null);yield return null;
                yield return FollowRoute(winter.MainRoute,6,winter.MainRoute.Length-1);
                Capture("05-monastery");yield return null;
                winter.Interact();yield return null;yield return null;
                Assert.IsFalse(game.WinterPrologueActive);
                Assert.AreSame(original,game.Progress);Assert.AreEqual(4,game.Progress.potions);
                CollectionAssert.AreEqual(originalSave,File.ReadAllBytes(save));
                Assert.That(Vector3.Distance(oldPosition,lab.Player.transform.position),Is.LessThan(.01f));
                Assert.AreEqual(oldBounds,follow.bounds);
                game.StartWinterPrologue();yield return null;yield return null;
                Assert.AreEqual(3,game.WinterPrologue.Discoveries);Assert.IsTrue(game.WinterPrologue.RefugeReached);
                Assert.Less(Vector2.Distance(game.WinterPrologue.RecoveryPoint,lab.Player.transform.position),.1f);
                game.ExitWinterPrologue();yield return null;
                File.WriteAllText(Path.Combine(output,"movement.csv"),trace.ToString());
                File.WriteAllText(Path.Combine(output,"receipt.txt"),"Actual Unity campaign scene. Official menu action, real player input across all three routes, refuge/healing, bounds, dodge snow, death/respawn, pause/settings, save byte preservation, progress/camera/position restoration and independent discovery persistence. Audio remained silent. Android physical validation is pending.");
            }
            finally{
                lab?.Input?.Mobile.ReleaseAll();
                if(game!=null&&game.WinterPrologueActive)game.ExitWinterPrologue();
                InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editor;
                DarklightAutomation.Silent=silent;AudioListener.pause=pause;AudioListener.volume=volume;
                Time.captureDeltaTime=fixedCapture;Application.targetFrameRate=fps;QualitySettings.vSyncCount=vsync;
            }
        }
    }
}
#endif
