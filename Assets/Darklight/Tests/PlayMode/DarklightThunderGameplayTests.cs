#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{

    public sealed class DarklightThunderGameplayTests
    {
        bool polish066;
        bool thunder20;
        static FieldInfo LightingSwitch => typeof(DarklightCharacterView).Assembly.GetType("Darklight.DarklightThunderPresentation")?.GetField("LightsEnabled",BindingFlags.Static|BindingFlags.Public);
        static void SetCaptureLights(bool enabled)
        {
            Assert.That(LightingSwitch,Is.Not.Null,"0.6.6 must expose the presentation-only lighting switch");
            LightingSwitch.SetValue(null,enabled);
        }
        [UnityTest]
        public IEnumerator ElectricPolish066CapturesLightingDirectionsPosesAndDodge()
        {
            Assert.That(LightingSwitch,Is.Not.Null);
            bool previous=(bool)LightingSwitch.GetValue(null);polish066=true;
            try{SetCaptureLights(true);yield return RealPlayerShowsAllThunderDirectionsActionsAndCapturesEastHammerTiming();}
            finally{SetCaptureLights(previous);polish066=false;}
        }

        [UnityTest]
        public IEnumerator Thunder20CapturesAllDirectionsActionsAndLighting()
        {
            Assert.That(LightingSwitch,Is.Not.Null);
            bool previous=(bool)LightingSwitch.GetValue(null);polish066=true;thunder20=true;
            try{SetCaptureLights(true);yield return RealPlayerShowsAllThunderDirectionsActionsAndCapturesEastHammerTiming();}
            finally{SetCaptureLights(previous);polish066=false;thunder20=false;}
        }

        const float Step = 1f / 30f;
        static readonly string[] Dirs = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        static readonly Vector2[] Vectors = { Vector2.down, new(-1,-1), Vector2.left, new(-1,1), Vector2.up, new(1,1), Vector2.right, new(1,-1) };
        static readonly MethodInfo LatePresentation = typeof(DarklightCharacterView).GetMethod("LateUpdate", BindingFlags.NonPublic|BindingFlags.Instance);

        [UnityTest]
        public IEnumerator RealPlayerShowsAllThunderDirectionsActionsAndCapturesEastHammerTiming()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                Assert.Ignore("Thunder gameplay evidence requires a graphics device.");
            string qa=Path.GetFullPath(Path.Combine(Application.dataPath,thunder20?"../../qa-thunder20":polish066?"../../qa066":"../../qa-divine10"));
            string output=Path.Combine(qa,"Gameplay"),gif=Path.Combine(qa,polish066?"AfterLightsOn":"Gif");
            Directory.CreateDirectory(output);Directory.CreateDirectory(gif);
            string save=Path.GetFullPath(Path.Combine(Application.dataPath,"../work/thunder-play-tests",Guid.NewGuid()+".json"));
            using var storage=DarklightProgress.IsolateStorageForTests(save);
            bool priorSilent=DarklightAutomation.Silent,priorAudioPause=AudioListener.pause;
            float priorVolume=AudioListener.volume;
            var log=new List<string>{"file,direction,sprite,state,stateTime,clock"};
            try
            {
                DarklightAutomation.Silent=true;AudioListener.pause=true;AudioListener.volume=0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;yield return null;
                var game=DarklightCampaign.Instance;var lab=DarklightCombatLab.Instance;
                Assert.That(game,Is.Not.Null);Assert.That(lab?.Player,Is.Not.Null);
                game.PreviewCampaign();yield return null;lab.SetPaused(true);
                if(polish066)
                {
                    Assert.That(DarklightRemaster.QualityLevel,Is.GreaterThanOrEqualTo(1),"Lighting evidence requires a non-economy desktop quality profile");
                    Assert.That(game.ReducedFlashes,Is.False,"Lighting comparison requires the ordinary-flash QA profile");
                }
                game.SelectSkin(0,false);game.Progress.equippedWeapon=0;game.Weapons.Restore();
                foreach(var enemy in game.MapEnemies)if(enemy!=null)enemy.enabled=false;
                var player=lab.Player;var view=player.GetComponent<DarklightCharacterView>();
                var body=player.GetComponent<Rigidbody2D>();
                var art=player.transform.Find("FabioVisual").GetComponent<SpriteRenderer>();
                var follow=lab.WorldCamera.GetComponent<DarklightLabCamera>();if(follow!=null)follow.enabled=false;
                Vector2 origin=body.position;
                lab.WorldCamera.transform.position=(Vector3)origin+new Vector3(0,.8f,-10);

                void Present(Vector2 movement)
                {
                    view.Present(player.Model,movement,Step);
                    LatePresentation.Invoke(view,null);
                }
                void Reset(int direction)
                {
                    player.ResetModel();body.position=origin;player.transform.position=origin;
                    player.Model.Tick(Step,new CombatInput{aim=Vectors[direction]});
                    Present(Vector2.zero);
                }
                int ThunderFrame(int direction)
                {
                    string prefix="FabiusThunder_"+direction+"_";
                    Assert.That(art.sprite,Is.Not.Null);
                    Assert.That(art.sprite.name,Does.StartWith(prefix),"Real player renderer must own this direction");
                    Assert.That(art.sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
                    Assert.That(art.color,Is.EqualTo(Color.white),"Whole character colors must remain authored");
                    return int.Parse(art.sprite.name.Substring(prefix.Length),CultureInfo.InvariantCulture);
                }
                // The simulation advances inside a single paused Editor frame. Finish the same
                // late light updates as a live frame before submitting each URP camera request.
                var remaster=UnityEngine.Object.FindFirstObjectByType<DarklightRemaster>();
                var lightLate=typeof(Light2D).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance);
                var actorLighting=typeof(DarklightRemaster).GetMethod("UpdateActorLighting",BindingFlags.NonPublic|BindingFlags.Instance);
                void Capture(string path,int direction)
                {
                    if(polish066)
                    {
                        foreach(var lamp in player.GetComponentsInChildren<Light2D>())
                            if(lamp.isActiveAndEnabled)lightLate.Invoke(lamp,null);
                        actorLighting.Invoke(remaster,null);
                    }
                    DarklightNativeCapture.Screen(path);
                    Assert.That(new FileInfo(path).Length,Is.GreaterThan(1024));
                    log.Add(Path.GetFileName(path)+","+Dirs[direction]+","+art.sprite.name+","+player.Model.State+","+
                        player.Model.StateTime.ToString("F4",CultureInfo.InvariantCulture)+","+player.Model.Clock.ToString("F4",CultureInfo.InvariantCulture));
                }
                void Effect(string name,bool expected)
                {
                    Renderer found=null;
                    foreach(var renderer in player.GetComponentsInChildren<Renderer>(true))
                        if(renderer.name==name){found=renderer;break;}
                    if(found==null&&!expected)return; // Effects are allocated lazily at their first authored tick.
                    Assert.That(found,Is.Not.Null,name+" must be attached to the real player");
                    Assert.That(found.enabled&&found.gameObject.activeInHierarchy,Is.EqualTo(expected),name+" at "+player.Model.State+" "+player.Model.StateTime);
                }

                // This deterministic sequence ticks the fighter while the normal HUD loop is paused.
                void EquipForCapture(int cosmetic)
                {
                    Assert.That(game.TryEquipCosmetic(cosmetic),Is.True);
                    typeof(DarklightCampaign).GetMethod("TickMinimalHUD",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
                    var face=Array.Find(lab.PixelHUD.GetComponentsInChildren<UnityEngine.UI.Image>(true),i=>i.name=="Fábio");
                    Assert.That(face.sprite,Is.SameAs(DarklightCampaign.SkinFace(cosmetic,game.PresentedForm)));
                }
                EquipForCapture(1);
                Reset(0);Assert.That(game.PresentedForm,Is.Zero,"Comparison must show untransformed Stories");
                Assert.That(art.sprite.name,Is.EqualTo("FabiusStoriesV3_Idle_S"));
                Capture(Path.Combine(output,"00-stories-normal-S.png"),0);
                for(int d=1;d<8;d++)
                {
                    Reset(d);
                    Capture(Path.Combine(output,"00-stories-normal-"+Dirs[d]+".png"),d);
                }
                EquipForCapture(2);
                Assert.That(game.SelectedSkin,Is.Zero,"Divine cosmetics must not replace the legacy selected-skin channel");
                Assert.That(player.Model.HammerSkin,Is.True);

                for(int direction=0;direction<8;direction++)
                {
                    Reset(direction);Assert.That(ThunderFrame(direction),Is.Zero);
                    Effect("thunder-strike",false);Effect("thunder-ground",false);Effect("thunder-dodge",false);
                    Capture(Path.Combine(output,"idle-"+Dirs[direction]+".png"),direction);
                    var walkFrames=new HashSet<int>();
                    for(int step=0;step<40;step++)
                    {
                        Vector2 move=Vectors[direction].normalized;
                        player.Model.Tick(Step,new CombatInput{aim=move,move=move});
                        body.position+=move*.045f;player.transform.position=body.position;
                        Present(move);int frame=ThunderFrame(direction);
                        if(frame>=1&&frame<=3||frame==13)walkFrames.Add(frame);
                    }
                    Assert.That(walkFrames,Is.EquivalentTo(new[]{1,2,3,13}),"Walking must cycle all authored figures: "+Dirs[direction]);
                    if(direction==0||polish066)Capture(Path.Combine(output,"walk-"+Dirs[direction]+".png"),direction);
                    Reset(direction);player.Model.Tick(Step,new CombatInput{aim=Vectors[direction],heavyPressed=true,heavyReleased=true});
                    var attackFrames=new HashSet<int>();bool contact=false;
                    string sequence=Path.Combine(qa,"Attack-"+Dirs[direction]);
                    if(thunder20)Directory.CreateDirectory(sequence);
                    var sequenceFiles=new List<string>();
                    for(int step=0;step<30;step++)
                    {
                        Present(Vector2.zero);int frame=ThunderFrame(direction);
                        if(player.Model.State==CombatState.Attack)attackFrames.Add(frame);
                        if(thunder20)
                        {
                            string file=step.ToString("D3")+"-hammer-"+Dirs[direction]+".png";
                            Capture(Path.Combine(sequence,file),direction);sequenceFiles.Add(file);
                        }
                        if(frame==6)
                        {
                            Effect("thunder-strike",true);Effect("thunder-ground",true);
                            if(!contact)
                            {
                                Assert.That(player.Model.ActiveThisTick,Is.True,"Damage and first contact must coincide");
                                var bolt=player.transform.Find("thunder-strike").GetComponent<SpriteRenderer>();
                                Assert.That(bolt.sprite.name,Does.StartWith("thunder-bolt-").And.EndWith("-1"));
                                Assert.That(bolt.sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
                                Capture(Path.Combine(output,"impact-"+Dirs[direction]+".png"),direction);
                                if(thunder20)
                                {
                                    var cam=lab.WorldCamera;
                                    float originalSize=cam.orthographicSize;
                                    var position=cam.transform.position;
                                    try
                                    {
                                        cam.orthographicSize=bolt.bounds.size.y*.84f;
                                        cam.transform.position=new Vector3(origin.x,bolt.bounds.center.y-bolt.bounds.size.y*.22f,position.z);
                                        Capture(Path.Combine(output,"full-"+Dirs[direction]+".png"),direction);
                                    }
                                    finally{cam.orthographicSize=originalSize;cam.transform.position=position;}
                                }
                            }
                            contact=true;
                            if(direction==6 && step==9)
                            {
                                var timer=System.Diagnostics.Stopwatch.StartNew();
                                long before=GC.GetAllocatedBytesForCurrentThread();
                                for(int repeat=0;repeat<240;repeat++) view.Present(player.Model,Vector2.zero,0f);
                                long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                                timer.Stop();
                                Debug.Log($"ThunderPresentation 240 calls {timer.Elapsed.TotalMilliseconds:F3} ms / {bytes} B");
                                Effect("thunder-trail",true);
                                foreach(var key in new[]{"thunder-strike","thunder-ground","thunder-trail"})
                                {
                                    int count=0;
                                    foreach(var r in player.GetComponentsInChildren<SpriteRenderer>(true))
                                        if(r.name==key && r.enabled){count++;Assert.That(r.sortingOrder,Is.GreaterThan(art.sortingOrder));}
                                    Assert.That(count,Is.EqualTo(1),key);
                                }
                            }
                        }
                        player.Model.Tick(Step,new CombatInput{aim=Vectors[direction]});
                    }
                    if(thunder20)File.WriteAllLines(Path.Combine(sequence,"frames.txt"),sequenceFiles);
                    Assert.That(attackFrames,Is.EquivalentTo(new[]{4,5,12,6,7}),"Windup, contact and recovery: "+Dirs[direction]);
                    Assert.That(contact,Is.True);Assert.That(player.Model.State,Is.EqualTo(CombatState.Neutral));
                    Reset(direction);player.Model.Tick(Step,new CombatInput{move=Vectors[direction],aim=Vectors[direction],dodgePressed=true});
                    Present(Vectors[direction]);Assert.That(ThunderFrame(direction),Is.EqualTo(8));Effect("thunder-dodge",true);
                    if(direction==0||polish066)Capture(Path.Combine(output,"dodge-"+Dirs[direction]+".png"),direction);
                    Reset(direction);player.Model.Tick(Step,new CombatInput{aim=Vectors[direction],parryPressed=true});
                    Present(Vector2.zero);Assert.That(ThunderFrame(direction),Is.EqualTo(9));
                    if(direction==0||polish066)Capture(Path.Combine(output,"guard-"+Dirs[direction]+".png"),direction);
                    Reset(direction);player.Model.Hurt(false);Present(Vector2.zero);Assert.That(ThunderFrame(direction),Is.EqualTo(10));
                    if(direction==0||polish066)Capture(Path.Combine(output,"hurt-"+Dirs[direction]+".png"),direction);
                    Reset(direction);player.Model.Hurt(true);Present(Vector2.zero);Assert.That(ThunderFrame(direction),Is.EqualTo(11));
                    if(direction==0||polish066)Capture(Path.Combine(output,"death-"+Dirs[direction]+".png"),direction);
                }

                // One actual-player model tick per PNG; the existing camera/HUD owns all rendering.
                Sprite pairedContact=null;float pairedStateTime=-1,pairedClock=-1;
                void CaptureHammerSequence(string folder,bool lights)
                {
                    Directory.CreateDirectory(folder);
                    if(polish066)SetCaptureLights(lights);
                    Reset(6);int capture=0;var manifest=new List<string>();
                    void Save(string name)
                    {
                        string file=(capture++).ToString("D3")+"-"+name+".png";
                        Capture(Path.Combine(folder,file),6);manifest.Add(file);
                    }
                    for(int idle=0;idle<2;idle++)
                    {
                        Present(Vector2.zero);Save("idle-before");player.Model.Tick(Step,new CombatInput{aim=Vector2.right});
                    }
                    player.Model.Tick(Step,new CombatInput{aim=Vector2.right,heavyPressed=true,heavyReleased=true});
                    int attackSamples=0;bool contactSeen=false;
                    do
                    {
                        Present(Vector2.zero);int frame=ThunderFrame(6);Save("hammer-E");
                        if(frame==6&&!contactSeen)
                        {
                            contactSeen=true;var sprite=art.sprite;float stateTime=player.Model.StateTime;
                            if(lights){pairedContact=sprite;pairedStateTime=stateTime;pairedClock=player.Model.Clock;}
                            else{Assert.That(sprite,Is.SameAs(pairedContact));Assert.That(stateTime,Is.EqualTo(pairedStateTime));Assert.That(player.Model.Clock,Is.EqualTo(pairedClock));}
                            if(polish066)
                            {
                                int activeLights=0;
                                foreach(var lamp in player.GetComponentsInChildren<Light2D>(true))
                                    if(lamp.name.StartsWith("Thunder light ",StringComparison.Ordinal)&&lamp.enabled&&lamp.intensity>.0001f)activeLights++;
                                if(lights)Assert.That(activeLights,Is.GreaterThan(0),"Presentation-only light switch ON");
                                else Assert.That(activeLights,Is.Zero,"Presentation-only light switch OFF");
                                Capture(Path.Combine(output,lights?"east-contact-lights-on.png":"east-contact-lights-off.png"),6);
                                Assert.That(art.sprite,Is.SameAs(sprite));Assert.That(player.Model.StateTime,Is.EqualTo(stateTime));
                            }
                        }
                        attackSamples++;player.Model.Tick(Step,new CombatInput{aim=Vector2.right});
                        Assert.That(attackSamples,Is.LessThan(60),"Hammer must leave recovery");
                    }while(player.Model.State==CombatState.Attack);
                    Assert.That(contactSeen,Is.True);Assert.That(attackSamples,Is.GreaterThanOrEqualTo(18));
                    for(int idle=0;idle<2;idle++)
                    {
                        Present(Vector2.zero);Assert.That(ThunderFrame(6),Is.Zero);Save("idle-after");
                        player.Model.Tick(Step,new CombatInput{aim=Vector2.right});
                    }
                    File.WriteAllLines(Path.Combine(folder,"frames.txt"),manifest);
                    File.WriteAllText(Path.Combine(folder,"timing.txt"),"30 frames/second; real player model, startup/contact/full recovery, two idle frames before and after; lights="+lights);
                }
                CaptureHammerSequence(gif,true);
                if(polish066)
                {
                    CaptureHammerSequence(Path.Combine(qa,"AfterLightsOff"),false);SetCaptureLights(true);
                    Assert.That(File.ReadAllBytes(Path.Combine(output,"east-contact-lights-off.png")),
                        Is.Not.EqualTo(File.ReadAllBytes(Path.Combine(output,"east-contact-lights-on.png"))),
                        "Dynamic lighting must produce a real camera-image difference at identical sprite and combat time");
                    for(int dodgeDirection=0;dodgeDirection<(thunder20?8:1);dodgeDirection++)
                    {
                    int dd=thunder20?dodgeDirection:6;Vector2 dodgeAim=Vectors[dd];
                    string dodge=Path.Combine(qa,dd==6?"Dodge":"Dodge-"+Dirs[dd]);Directory.CreateDirectory(dodge);Reset(dd);
                    var manifest=new List<string>();int capture=0;
                    void DodgeFrame(string name)
                    {
                        string file=(capture++).ToString("D3")+"-"+name+".png";
                        Capture(Path.Combine(dodge,file),dd);manifest.Add(file);
                    }
                    for(int idle=0;idle<2;idle++){Present(Vector2.zero);DodgeFrame("idle-before");player.Model.Tick(Step,new CombatInput{aim=dodgeAim});}
                    player.Model.Tick(Step,new CombatInput{aim=dodgeAim,move=dodgeAim,dodgePressed=true});
                    int guard=0;
                    do
                    {
                        body.position+=player.Model.Motion*Step;player.transform.position=body.position;
                        Present(player.Model.Motion);Assert.That(ThunderFrame(dd),Is.EqualTo(8));DodgeFrame("dodge-"+Dirs[dd]);
                        player.Model.Tick(Step,new CombatInput{aim=dodgeAim});
                        Assert.That(++guard,Is.LessThan(30));
                    }while(player.Model.State==CombatState.Dodge);
                    for(int idle=0;idle<2;idle++){Present(Vector2.zero);DodgeFrame("idle-after");player.Model.Tick(Step,new CombatInput{aim=dodgeAim});}
                    File.WriteAllLines(Path.Combine(dodge,"frames.txt"),manifest);
                    File.WriteAllText(Path.Combine(dodge,"timing.txt"),"30 frames/second; real player dodge clock and root motion; existing gameplay camera.");
                    }
                }
                File.WriteAllLines(Path.Combine(qa,"thunder-gameplay-captures.csv"),log);

                EquipForCapture(1);Reset(6);
                Assert.That(art.sprite.name,Does.StartWith("FabiusStoriesV3_"));
                Assert.That(player.Model.HammerSkin,Is.False,"Leaving Thunder restores the existing weapon profile");
                Capture(Path.Combine(output,"stories-restored-E.png"),6);
            }
            finally
            {
                DarklightTestCleanup.ResetCampaignAndStorage();
                DarklightAutomation.Silent=priorSilent;AudioListener.pause=priorAudioPause;AudioListener.volume=priorVolume;
                foreach(string suffix in new[]{"",".bak",".tmp",".visual",".visual.tmp"})if(File.Exists(save+suffix))File.Delete(save+suffix);
            }
        }
    }
}
#endif
