using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Darklight.Tests
{
    public sealed class DarklightMap8ReviewTests
    {
        static string Folder => DarklightTestOutput.GetDirectory("mapas-reforma-20261016/map8");
        DarklightCampaign game;DarklightCombatLab lab;
        bool priorSilent,priorAudioPause;float priorVolume;IDisposable saveScope;Scene reviewScene;
        static void Call(object o,string method,params object[] args)=>o.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,args);
        [UnitySetUp]public IEnumerator Setup()
        {
            priorSilent=DarklightAutomation.Silent;priorVolume=AudioListener.volume;priorAudioPause=AudioListener.pause;
            DarklightAutomation.Silent=true;AudioListener.volume=0;AudioListener.pause=true;
#if UNITY_EDITOR
            saveScope=DarklightProgress.IsolateStorageForTests(Path.Combine(Application.dataPath,"../work/map8-review/"+Guid.NewGuid().ToString("N")+"/campaign.json"));
#endif
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            reviewScene=SceneManager.GetActiveScene();yield return null;yield return null;
            game=DarklightCampaign.Instance;lab=DarklightCombatLab.Instance;
            Assert.That(game,Is.Not.Null);Assert.That(lab,Is.Not.Null);
        }
        [UnityTearDown]public IEnumerator TearDown()
        {
            // Destroy the fixture scene while silence and isolated save storage remain active.
            if(reviewScene.IsValid()&&reviewScene.isLoaded)
                foreach(var root in reviewScene.GetRootGameObjects())Object.Destroy(root);
            yield return null;
            saveScope?.Dispose();saveScope=null;
            AudioListener.volume=priorVolume;AudioListener.pause=priorAudioPause;DarklightAutomation.Silent=priorSilent;
        }
        void Move(Vector2 point){lab.Player.ResetModel();var b=lab.Player.GetComponent<Rigidbody2D>();b.position=point;lab.Player.transform.position=point;Physics2D.SyncTransforms();}
        [UnityTest] public IEnumerator Veil065UltimateLokiCombatCaptures()
        {
            Assert.That(DarklightProgress.HasIsolatedTestStorage && DarklightAutomation.Silent);
            int previousRate=Time.captureFramerate;
            try
            {
                Time.captureFramerate=30;
                game.PreviewChapter(5);
                yield return null;
                game.Progress.weaponUnlocks |= 1<<2;
                game.Progress.equippedWeapon=2;
                game.Weapons.Restore();
                Assert.That(game.TryEquipCosmetic(1));
                Call(game,"SetTrainingForm",2);
                for(int i=0;i<75;i++)yield return null;
                var fighter=lab.Player;
                Assert.That(fighter.Model.Loadout.weapon,Is.EqualTo(2));
                Assert.That(game.PresentedForm,Is.EqualTo(2));
                var prompt=lab.PixelHUD.death.gameObject;
                Assert.That(fighter.GetComponent<HealthSystem>().IsDead,Is.False);
                prompt.SetActive(true);
                yield return null;
                Assert.That(prompt.activeSelf,Is.False,"Stale defeat prompt while alive");
                var folder=DarklightTestOutput.GetDirectory("veil065/combat");
                for(int d=0;d<8;d++)
                {
                    var aim=(Vector2)(Quaternion.Euler(0,0,d*45)*Vector3.down);
                    foreach(bool guard in new[]{false,true})
                    {
                        fighter.ResetModel();
                        if(guard)fighter.Model.Tick(.001f,new CombatInput{parryPressed=true,aim=aim});
                        else fighter.Model.TriggerAttack(fighter.loadout.lights[0],aim);
                        for(int i=0;i<(guard?13:24);i++)
                        {
                            yield return null;
                            if(d>0 && i!=3 && i!=6 && i!=8)continue;
                            Capture(Path.Combine(folder,(d==0?"":"dir"+d)+(guard?"ward":"burst")+i.ToString("D2")+".png"));
                        }
                    }
                }
            }
            finally{Time.captureFramerate=previousRate;}
        }
        [UnityTest] public IEnumerator Veil065ArtInteriors()
        {
            Assert.That(DarklightProgress.HasIsolatedTestStorage && DarklightAutomation.Silent);
            var folder=DarklightTestOutput.GetDirectory("veil065/interiors");
            for(int i=0;i<10;i++)
            {
                game.PreviewChapter(i);
                yield return null; yield return null; yield return null;
                Assert.That(game.Map.Approved);
                var cam=lab.WorldCamera.transform;
                var previous=cam.position;
                var center=game.Map.Bounds.center;
                try
                {
                    cam.position=new Vector3(center.x,center.y,previous.z);
                    Capture(Path.Combine(folder,$"map{i+1:00}.png"));
                }
                finally{cam.position=previous;}
            }
        }

        [UnityTest] public IEnumerator Veil065ArtPortalStride()
        {
            Assert.That(DarklightProgress.HasIsolatedTestStorage && DarklightAutomation.Silent);
            var folder=DarklightTestOutput.GetDirectory("veil065/portal");
            int rate=Time.captureFramerate;
            Time.captureFramerate=32;
            game.PreviewChapter(5);
            yield return null;
            var fighter=lab.Player;
            var body=fighter.GetComponent<Rigidbody2D>();
            var origin=body.position;
            const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
            var view=fighter.GetComponent<DarklightCharacterView>();
            var display=(SpriteRenderer)typeof(DarklightCharacterView).GetField("display",hidden).GetValue(view);
            lab.SetPaused(true);
            var model=fighter.Model;
            var clock=model.Clock;
            try
            {
                for(int d=0;d<8;d++)
                {
                    var heading=(Vector2)(Quaternion.Euler(0,0,d*45)*Vector3.down);
                    var destination=origin+heading*1.5f;
                    var portal=DarklightCampaignPortal.Create(game.transform,5,destination,true,true);
                    portal.BeginEntry(true);
                    var poses=new HashSet<Sprite>();
                    for(int frame=1;frame<=24;frame++)
                    {
                        var pos=Vector2.Lerp(origin,destination,frame/24f);
                        body.position=pos;
                        fighter.transform.position=pos;
                        Call(fighter,"PresentPortalStep",heading,heading*2f,1f/32f);
                        yield return null;
                        poses.Add(display.sprite);
                        if(d==4 || frame==6 || frame==14 || frame==22)
                            Capture(Path.Combine(folder,$"dir{d}-{frame:00}.png"));
                    }
                    Call(fighter,"FinishPortalStep");
                    Object.Destroy(portal.gameObject);
                    Debug.Log($"Portal stride {d}: {poses.Count} distinct sprites");
                    Assert.That(poses.Count,Is.GreaterThan(1),$"Frozen stride {d}");
                    Assert.That(model.Clock,Is.EqualTo(clock).Within(.001f));
                    body.position=origin;
                    fighter.transform.position=origin;
                    yield return null;
                }
            }
            finally
            {
                Call(fighter,"FinishPortalStep");
                lab.SetPaused(false);
                Time.captureFramerate=rate;
            }
        }

        [UnityTest] public IEnumerator Veil065RegionCapturesAndSaveFeedback()
        {
            Assert.That(DarklightProgress.HasIsolatedTestStorage && DarklightAutomation.Silent);
            for(int i=0;i<10;i++)
            {
                game.PreviewChapter(i);
                yield return null; yield return null;
                Assert.That(game.Map.Approved);
                Capture(Path.Combine(DarklightTestOutput.GetDirectory("veil065"),$"map{i+1:00}.png"));
            }
            var progress=game.Progress;
            int level=progress.level;
            Call(game,"AwardExperience",progress.NeededXP-1,false);
            Assert.That(progress.level,Is.EqualTo(level));
            Call(game,"AwardExperience",1,false);
            Assert.That(progress.level,Is.EqualTo(level+1));
            Assert.That(DarklightPixelFXBank.EnsureInstance().LastKey,Does.StartWith("veil-"));
            var method=typeof(DarklightCampaign).GetMethod("SaveCheckpoint",BindingFlags.NonPublic|BindingFlags.Instance);
            bool Save() => (bool)method.Invoke(game,null);
            Assert.That(Save());
            var label=typeof(DarklightCampaign).GetField("saveLabel",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game) as UnityEngine.UI.Text;
            Assert.That(label.text,Is.EqualTo("JOGO SALVO"));
            Assert.That(Save());
            string path=DarklightProgress.Path;
            Assert.That(File.Exists(path+".bak"));
            string saved=File.ReadAllText(path);
            Directory.CreateDirectory(path+".tmp");
            try
            {
                LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("UnauthorizedAccessException|IOException"));
                Assert.That(Save(),Is.False);
                Assert.That(label.text,Is.EqualTo("FALHA AO SALVAR"));
                Assert.That(File.ReadAllText(path),Is.EqualTo(saved));
            }
            finally { Directory.Delete(path+".tmp"); }
            Assert.That(Save());
            Assert.That(label.text,Is.EqualTo("JOGO SALVO"));
        }
        [UnityTest]public IEnumerator CaptureFourOriginalMaps()
        {
            for(int n=6;n<10;n++){game.PreviewChapter(n);yield return null;yield return null;yield return CaptureAreas(n,"before");}
        }
        IEnumerator CaptureAreas(int n,string phase)
        {
            lab.SetPaused(true);var follow=lab.WorldCamera.GetComponent<DarklightLabCamera>();follow.enabled=false;
            var points=new List<Vector2>{game.Map.Spawn};points.AddRange(game.Map.Art.areas.Select(a=>game.Map.Art.World(a.point)));
            for(int i=0;i<points.Count;i++)
            {
                Vector2 p=game.Map.SafeSpawn(points[i]);Move(p);lab.WorldCamera.transform.position=(Vector3)p+new Vector3(0,.75f,-10);yield return null;Canvas.ForceUpdateCanvases();Capture(Path.Combine(Folder,phase)+"/map"+(n+1)+"-area"+i+".png");
            }
            follow.enabled=true;lab.SetPaused(false);
        }
        [UnityTest]public IEnumerator Map8PhysicalCapsuleRoutesBothDirectionsAndOldCheckpoints()
        {
            game.PreviewChapter(7);yield return null;yield return null;lab.SetPaused(true);Physics2D.SyncTransforms();
            var body=lab.Player.GetComponent<Rigidbody2D>();var path=new List<Vector2>();var spawn=game.Map.SafeSpawn(game.Map.Spawn);
            var targets=new List<Vector2>(game.Map.Arenas){game.Map.Ally,game.Map.Relic,game.Map.Portal};targets.AddRange(game.Map.Checkpoints);targets.AddRange(game.Map.Art.areas.Select(a=>game.Map.Art.World(a.point)));
            Assert.That(game.Map.Approved,Is.True,"Review must exercise ApprovedMaps, not legacy geometry");
            Assert.That(game.Map.Art.walk,Is.Not.Empty);
            Assert.That(game.Map.Checkpoints,Has.Length.EqualTo(4));
            int steps=0,routes=0;
            foreach(var target in targets)
            {
                var end=game.Map.SafeSpawn(target);Assert.That(Vector2.Distance(target,end),Is.LessThan(.8f),"New anchor intersects scenery: "+target);
                for(int direction=0;direction<2;direction++)
                {
                    var from=direction==0?spawn:end;var to=direction==0?end:spawn;
                    Assert.That(DarklightNavigation.Instance.FindPath(from,to,path),Is.True,"No path to "+target);
                    Move(from);
                    foreach(var waypoint in path)
                    {
                        for(int i=0;i<250&&Vector2.Distance(body.position,waypoint)>.01f;i++){DarklightNavigation.SafeStep(body,Vector2.ClampMagnitude(waypoint-body.position,.12f),.3f);Physics2D.SyncTransforms();steps++;}
                        Assert.That(Vector2.Distance(body.position,waypoint),Is.LessThan(.015f),"Capsule blocked at "+game.Map.Art.Pixel(body.position)+" toward "+game.Map.Art.Pixel(waypoint));
                    }
                    Assert.That(Vector2.Distance(body.position,to),Is.LessThan(.015f));routes++;
                }
                yield return null;
            }
            for(int checkpoint=0;checkpoint<=4;checkpoint++)
            {
                game.Progress.checkpoint=checkpoint;Call(game,"LoadMap",7);yield return null;Physics2D.SyncTransforms();
                Assert.That(game.Map.Art.Contains(body.position),Is.True);Assert.That(game.Progress.checkpoint,Is.EqualTo(checkpoint));
                var expected=game.Map.SafeSpawn(checkpoint==4?game.Map.Arenas[3]:game.Map.Checkpoints[checkpoint]);
                Assert.That(Vector2.Distance(body.position,expected),Is.LessThan(.015f),"Checkpoint did not restore its approved anchor");
                foreach(var collider in Physics2D.OverlapCircleAll(body.position,.28f))
                    Assert.That(collider.isTrigger||collider.GetComponentInParent<DarklightCombatant>()!=null,Is.True,"Checkpoint intersects "+collider.name);
            }
            File.WriteAllText(Path.Combine(Folder,"map8-physical-metrics.json"),"{\"routes\":"+routes+",\"capsuleSteps\":"+steps+",\"checkpoints\":5,\"radius\":0.3}");
        }
        [UnityTest]public IEnumerator Map8NativeDetailsAndRealCameraCaptures()
        {
            game.PreviewChapter(7);yield return null;yield return null;
            Assert.That(game.Map.Approved,Is.True);
            var scenery=GameObject.Find("MapaIlustradoAprovado");Assert.That(scenery,Is.Not.Null);
            var ground=scenery.transform.Find("ComposiÃ§Ã£o aprovada")?.GetComponent<SpriteRenderer>();
            Assert.That(ground,Is.Not.Null);Assert.That(ground.sprite,Is.Not.Null);
            Assert.That(game.Map.Art.floorDetails,Is.Not.Empty);
            foreach(var detail in game.Map.Art.floorDetails)
            {
                var sprite=Resources.Load<Sprite>("Darklight/ApprovedMaps/08/GroundDetail/"+detail.asset);
                Assert.That(sprite,Is.Not.Null,"Missing approved floor detail "+detail.asset);
                Assert.That(sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
                Assert.That(sprite.texture.mipmapCount,Is.EqualTo(1));
                var renderer=scenery.transform.Find(detail.asset)?.GetComponent<SpriteRenderer>();
                Assert.That(renderer,Is.Not.Null,"Approved floor detail was not built "+detail.asset);
                Assert.That(renderer.sprite,Is.EqualTo(sprite));
                var expectedSize=new Vector2(detail.width,detail.height)/game.Map.Art.pixelsPerUnit;
                Assert.That(Vector2.Distance(renderer.bounds.size,expectedSize),Is.LessThan(.01f));
                Assert.That(renderer.sortingOrder,Is.EqualTo(detail.baseLayer?-199:-198));
            }
            yield return CaptureAreas(7,"approved");
        }

        [UnityTest]public IEnumerator Map8LegacySeraphineProbeKeepsThreePhasesAndPause()
        {
            game.PreviewChapter(7);game.Progress.checkpoint=3;game.Progress.bossPhase=1;Call(game,"LoadMap",7);Call(game,"Close");
            // The current route ends this region with guards. Keep the legacy boss
            // phase/pause regression as an explicitly spawned probe on the real map.
            Assert.That(DarklightCampaignRoute.TryBoss(7,out _),Is.False);
            typeof(DarklightCampaign).GetField("chapterCleared",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,true);
            Move(game.Map.SafeSpawn(game.Map.Arenas[3]+Vector2.down));
            Call(game,"Spawn",RequiemEnemyKind.Seraphine,game.Map.SafeSpawn(game.Map.Arenas[3]),false);
            yield return null;yield return null;
            Assert.That(game.MapEnemies.Count(e=>e.Boss),Is.EqualTo(1));
            var boss=game.CurrentBoss;Assert.That(boss,Is.Not.Null);Assert.That(boss.Phase,Is.EqualTo(1));
            float deadline=Time.realtimeSinceStartup+3;
            while(!boss.AcceptDamage&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(boss.AcceptDamage,Is.True,"Initial phase presentation did not finish");
            boss.Health.TakeDamage(boss.Health.MaxHealth*.4f);
            deadline=Time.realtimeSinceStartup+3;while(boss.Phase<2&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(boss.Phase,Is.EqualTo(2));Assert.That(boss.AcceptDamage,Is.False);
            game.PreviewPanel("Pause");float clock=lab.Player.Model.Clock;
            yield return new WaitForSecondsRealtime(.05f);
            Assert.That(lab.Player.Model.Clock,Is.EqualTo(clock));Assert.That(boss.AcceptDamage,Is.False,"Pause advanced the phase presentation");
            Call(game,"Close");deadline=Time.realtimeSinceStartup+3;
            while(!boss.AcceptDamage&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(boss.AcceptDamage,Is.True,"Second phase presentation did not finish");
            boss.Health.TakeDamage(boss.Health.MaxHealth*.35f);
            deadline=Time.realtimeSinceStartup+3;while(boss.Phase<3&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(boss.Phase,Is.EqualTo(3));
        }
        [UnityTest]public IEnumerator Map8AtmosphereIsOptionalBoundedSilentAndPauses()
        {
            game.PreviewChapter(7);Call(game,"Close");yield return null;
            var effect=DarklightAtmosphereController.Current;Assert.That(effect,Is.Not.Null);
            Assert.That(effect.PresetIndex,Is.EqualTo(7));
            effect.SetEffectsEnabled(true);effect.SetAllRegionsEnabled(true);effect.SetIntensity(1,false);
            lab.SetPaused(true);string progress=JsonUtility.ToJson(game.Progress);
            var clock=typeof(DarklightAtmosphereController).GetField("clock",BindingFlags.Instance|BindingFlags.NonPublic);
            Assert.That(clock,Is.Not.Null);float before=(float)clock.GetValue(effect);
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That((float)clock.GetValue(effect),Is.EqualTo(before),"Atmosphere advanced while combat was paused");
            Assert.That(effect.ActiveParticleCount,Is.InRange(0,effect.MaxParticles));
            Assert.That(effect.LivingCount,Is.InRange(0,96));
            effect.SetEffectsEnabled(false);yield return null;
            Assert.That(effect.EffectsEnabled,Is.False);
            Assert.That(effect.ActiveParticleCount,Is.Zero);Assert.That(effect.LivingCount,Is.Zero);
            Assert.That(JsonUtility.ToJson(game.Progress),Is.EqualTo(progress));
            foreach(var source in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))Assert.That(source.isPlaying,Is.False);
            lab.SetPaused(false);
        }

        [UnityTest]public IEnumerator Map8OriginalWeaponsContactEightDirectionsInNewArena()
        {
            game.PreviewChapter(7);Call(game,"Close");game.Progress.weaponUnlocks=7;yield return null;lab.SetPaused(true);
            Vector2 center=game.Map.SafeSpawn(game.Map.Arenas[0]);Call(game,"Spawn",RequiemEnemyKind.Crawler,center,false);yield return null;
            var enemy=game.MapEnemies.Last();enemy.enabled=false;enemy.Health.SetMaxHealth(100000);enemy.Health.FullHeal();enemy.Health.SetInvincibilityDuration(0);
            for(int weapon=0;weapon<3;weapon++)
            {
                lab.Player.ResetModel();game.Weapons.Request(weapon);game.Weapons.BeforeTick(.01f,true);
                for(int direction=0;direction<8;direction++)
                {
                    float angle=direction*Mathf.PI/4;Vector2 aim=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));Move(center);
                    var attack=lab.Player.loadout.lights[0];lab.Player.Model.TriggerAttack(attack,aim);
                    Vector2 e=center+aim*attack.range*.6f;enemy.transform.position=e;enemy.GetComponent<Rigidbody2D>().position=e;Physics2D.SyncTransforms();
                    Assert.That(game.Map.Art.Contains(e),Is.True,"Target outside authored arena");
                    lab.Player.Model.Tick(attack.startup+attack.active*.6f,new CombatInput{aim=aim});float hp=enemy.Health.CurrentHealth;
                    Call(lab.Player,"ResolveStrike",game);Assert.That(enemy.Health.CurrentHealth,Is.LessThan(hp),"Map8 contact failed weapon "+weapon+" dir "+direction);
                }
            }
            lab.SetPaused(false);
        }
        [UnityTest]public IEnumerator Map8RescueAndThreeDefenceWavesPreserveCampaignProgression()
        {
            game.PreviewChapter(7);Call(game,"Close");Move(game.Map.SafeSpawn(game.Map.Arenas[0]));yield return null;yield return null;
            Assert.That(game.MapEnemies.Count(e=>!e.Health.IsDead),Is.GreaterThan(0));
            foreach(var e in game.MapEnemies.ToArray())e.Health.TakeDamage(e.Health.MaxHealth+1);
            bool RescueReady()=>game.TryGetInteraction(out var candidate)&&candidate.Id=="narrative";
            for(int i=0;i<20&&!RescueReady();i++)yield return null;
            Assert.That(RescueReady(),Is.True);Move(game.Map.SafeSpawn(game.Map.Arenas[0]));
            Assert.That(game.TryGetInteraction(out var rescue),Is.True);Assert.That(rescue.Id,Is.EqualTo("narrative"));Assert.That(game.TryInteract(),Is.True);yield return null;
            Assert.That(game.Progress.checkpoint,Is.EqualTo(1));
            for(int i=0;i<8&&!game.Active;i++){Call(game,"NextDialogue");yield return null;}
            Move(game.Map.SafeSpawn(game.Map.Arenas[1]));yield return null;yield return null;
            for(int wave=0;wave<3;wave++)
            {
                Assert.That(game.Progress.missionWave,Is.EqualTo(wave));var live=game.MapEnemies.Where(e=>!e.Health.IsDead).ToArray();Assert.That(live.Length,Is.GreaterThan(0));
                foreach(var e in live){Assert.That(game.Map.Art.Contains(e.transform.position),Is.True);e.Health.TakeDamage(e.Health.MaxHealth+1);}
                for(int i=0;i<20&&game.Progress.missionWave==wave&&game.Progress.checkpoint==1;i++)yield return null;
            }
            Assert.That(game.Progress.checkpoint,Is.EqualTo(2));
            File.WriteAllText(Path.Combine(Folder,"mission-evidence.json"),"{\"rescue\":true,\"waves\":3,\"checkpoint\":2}");
        }
        // Capture the actual world RenderTexture and its HUD, without relying on
        // WaitForEndOfFrame (which does not advance in headless Editor batches).
        static void Capture(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));var lab=DarklightCombatLab.Instance;var canvas=lab.PixelHUD.canvas;
            var nodes=canvas.GetComponentsInChildren<Transform>(true);var layers=new int[nodes.Length];for(int i=0;i<nodes.Length;i++){layers[i]=nodes[i].gameObject.layer;nodes[i].gameObject.layer=30;}
            var mode=canvas.renderMode;var previousCamera=canvas.worldCamera;float plane=canvas.planeDistance,scale=canvas.scaleFactor,scaler=lab.PixelHUD.scaler.scaleFactor;
            var go=new GameObject("QA_RegionCapture");var camera=go.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=5;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var rt=new RenderTexture(1280,720,24){antiAliasing=1};rt.Create();camera.targetTexture=rt;var previous=RenderTexture.active;var image=new Texture2D(1280,720,TextureFormat.RGBA32,false);
            try{camera.transform.position=new Vector3(0,0,-10);canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;lab.PixelHUD.scaler.scaleFactor=2;canvas.scaleFactor=2;Canvas.ForceUpdateCanvases();lab.WorldCamera.Render();camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());Assert.That(image.GetPixels32().Count(p=>p.r+p.g+p.b>100),Is.GreaterThan(10000));}
            finally{canvas.renderMode=mode;canvas.worldCamera=previousCamera;canvas.planeDistance=plane;lab.PixelHUD.scaler.scaleFactor=scaler;canvas.scaleFactor=scale;for(int i=0;i<nodes.Length;i++)if(nodes[i]!=null)nodes[i].gameObject.layer=layers[i];RenderTexture.active=previous;rt.Release();Object.Destroy(rt);Object.Destroy(image);Object.Destroy(go);}
        }
    }
}
