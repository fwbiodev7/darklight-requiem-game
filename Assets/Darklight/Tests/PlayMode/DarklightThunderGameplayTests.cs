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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{

    public sealed class DarklightThunderGameplayTests
    {
        const float Step = 1f / 30f;
        static readonly string[] Dirs = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        static readonly Vector2[] Vectors = { Vector2.down, new(-1,-1), Vector2.left, new(-1,1), Vector2.up, new(1,1), Vector2.right, new(1,-1) };
        static readonly MethodInfo LatePresentation = typeof(DarklightCharacterView).GetMethod("LateUpdate", BindingFlags.NonPublic|BindingFlags.Instance);

        [UnityTest]
        public IEnumerator RealPlayerShowsAllThunderDirectionsActionsAndCapturesEastHammerTiming()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                Assert.Ignore("Thunder gameplay evidence requires a graphics device.");
            string qa=Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa-divine10"));
            string output=Path.Combine(qa,"Gameplay"),gif=Path.Combine(qa,"Gif");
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
                void Capture(string path,int direction)
                {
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

                Assert.That(game.TryEquipCosmetic(1),Is.True);
                Reset(0);Assert.That(game.PresentedForm,Is.Zero,"Comparison must show untransformed Stories");
                Assert.That(art.sprite.name,Is.EqualTo("FabiusStoriesV3_Idle_S"));
                Capture(Path.Combine(output,"00-stories-normal-S.png"),0);
                for(int d=1;d<8;d++)
                {
                    Reset(d);
                    Capture(Path.Combine(output,"00-stories-normal-"+Dirs[d]+".png"),d);
                }
                Assert.That(game.TryEquipCosmetic(2),Is.True);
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
                        if(frame>=1&&frame<=3)walkFrames.Add(frame);
                    }
                    Assert.That(walkFrames,Is.EquivalentTo(new[]{1,2,3}),"Walking must cycle all authored figures: "+Dirs[direction]);
                    if(direction==0)Capture(Path.Combine(output,"walk-S.png"),direction);
                    Reset(direction);player.Model.Tick(Step,new CombatInput{aim=Vectors[direction],heavyPressed=true,heavyReleased=true});
                    var attackFrames=new HashSet<int>();bool contact=false;
                    for(int step=0;step<30;step++)
                    {
                        Present(Vector2.zero);int frame=ThunderFrame(direction);
                        if(player.Model.State==CombatState.Attack)attackFrames.Add(frame);
                        if(frame==6)
                        {
                            Effect("thunder-strike",true);Effect("thunder-ground",true);
                            if(!contact)Capture(Path.Combine(output,"impact-"+Dirs[direction]+".png"),direction);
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
                    Assert.That(attackFrames,Is.EquivalentTo(new[]{4,5,6,7}),"Windup, contact and recovery: "+Dirs[direction]);
                    Assert.That(contact,Is.True);Assert.That(player.Model.State,Is.EqualTo(CombatState.Neutral));
                    Reset(direction);player.Model.Tick(Step,new CombatInput{move=Vectors[direction],aim=Vectors[direction],dodgePressed=true});
                    Present(Vectors[direction]);Assert.That(ThunderFrame(direction),Is.EqualTo(8));Effect("thunder-dodge",true);
                    if(direction==0)Capture(Path.Combine(output,"dodge-S.png"),direction);
                    Reset(direction);player.Model.Tick(Step,new CombatInput{aim=Vectors[direction],parryPressed=true});
                    Present(Vector2.zero);Assert.That(ThunderFrame(direction),Is.EqualTo(9));
                    if(direction==0)Capture(Path.Combine(output,"guard-S.png"),direction);
                    Reset(direction);player.Model.Hurt(false);Present(Vector2.zero);Assert.That(ThunderFrame(direction),Is.EqualTo(10));
                    if(direction==0)Capture(Path.Combine(output,"hurt-S.png"),direction);
                    Reset(direction);player.Model.Hurt(true);Present(Vector2.zero);Assert.That(ThunderFrame(direction),Is.EqualTo(11));
                    if(direction==0)Capture(Path.Combine(output,"death-S.png"),direction);
                }

                // The actual player model advances at 30 Hz, one PNG per combat tick.
                // Pausing the scene prevents background AI/input from changing these samples.
                Reset(6);int capture=0;
                for(int idle=0;idle<2;idle++)
                {
                    Present(Vector2.zero);Capture(Path.Combine(gif,(capture++).ToString("D3")+"-idle-before.png"),6);
                    player.Model.Tick(Step,new CombatInput{aim=Vector2.right});
                }
                player.Model.Tick(Step,new CombatInput{aim=Vector2.right,heavyPressed=true,heavyReleased=true});
                int attackSamples=0;
                do
                {
                    Present(Vector2.zero);Capture(Path.Combine(gif,(capture++).ToString("D3")+"-hammer-E.png"),6);
                    attackSamples++;player.Model.Tick(Step,new CombatInput{aim=Vector2.right});
                    Assert.That(attackSamples,Is.LessThan(60),"Hammer must leave recovery");
                }while(player.Model.State==CombatState.Attack);
                Assert.That(attackSamples,Is.GreaterThanOrEqualTo(18));
                for(int idle=0;idle<2;idle++)
                {
                    Present(Vector2.zero);Assert.That(ThunderFrame(6),Is.Zero);
                    Capture(Path.Combine(gif,(capture++).ToString("D3")+"-idle-after.png"),6);
                    player.Model.Tick(Step,new CombatInput{aim=Vector2.right});
                }
                File.WriteAllLines(Path.Combine(qa,"thunder-gameplay-captures.csv"),log);
                File.WriteAllText(Path.Combine(gif,"timing.txt"),"30 frames/second; one real-player CombatModel tick per PNG; startup/contact/full recovery; scene paused for deterministic capture.");
                Assert.That(game.TryEquipCosmetic(1),Is.True);Reset(6);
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
