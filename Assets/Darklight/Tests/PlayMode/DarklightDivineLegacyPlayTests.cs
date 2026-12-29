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
using Object = UnityEngine.Object;
namespace Darklight.Tests
{
    // Integration coverage deliberately prepares trial victory. Combat balance and survival
    // duration need a separate live playthrough; discovery, E's shared interaction path,
    // cinematic playback, award dates and isolated disk persistence execute real game code.
    public sealed class DarklightDivineLegacyPlayTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        DarklightCampaign game; DarklightCombatLab lab; Scene scene; IDisposable storage;
        bool priorSilent, priorPause; string folder;
        static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method,Hidden).Invoke(target,args);
        static T Get<T>(object target,string field) => (T)target.GetType().GetField(field,Hidden).GetValue(target);
        static void Set(object target,string field,object value) => target.GetType().GetField(field,Hidden).SetValue(target,value);
        [UnitySetUp] public IEnumerator Setup()
        {
            priorSilent=DarklightAutomation.Silent; priorPause=AudioListener.pause;
            DarklightAutomation.Silent=true; AudioListener.pause=true;
            folder=Path.Combine(Application.dataPath,"../work/divine-legacy-playtests",Guid.NewGuid().ToString("N"));
            storage=DarklightProgress.IsolateStorageForTests(Path.Combine(folder,"campaign.json"));
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            scene=SceneManager.GetActiveScene(); yield return null; yield return null;
            game=DarklightCampaign.Instance; lab=DarklightCombatLab.Instance;
            Assert.That(game,Is.Not.Null); Assert.That(lab,Is.Not.Null);
            Assert.That(DarklightProgress.HasIsolatedTestStorage,Is.True);
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            // Keep silence and isolated storage until the fixture scene is destroyed.
            if(scene.IsValid() && scene.isLoaded) foreach(var root in scene.GetRootGameObjects())Object.Destroy(root);
            yield return null;
            storage?.Dispose(); storage=null;
            AudioListener.pause=priorPause; DarklightAutomation.Silent=priorSilent;
            if(Directory.Exists(folder))Directory.Delete(folder,true);
        }
        void Prepare(int chapter)
        {
            game.PreviewChapter(chapter);
            // Clear the main-route encounter gate only; sanctuary discovery and proximity
            // checks stay active, and these tests do not claim campaign combat coverage.
            Set(game,"chapterCleared",true); Set(game,"encounterStarted",false);
        }
        void Move(Vector2 point)
        {
            lab.Player.ResetModel(); var body=lab.Player.GetComponent<Rigidbody2D>();
            body.position=point; lab.Player.transform.position=point; Physics2D.SyncTransforms();
        }
        void InteractAt(int point,string expected)
        {
            Move(Get<List<Vector2>>(game,"divinePoints")[point]);
            Assert.That(game.TryGetInteraction(out var target),Is.True,expected);
            Assert.That(target.Id,Is.EqualTo(expected),"Nearest accessible target must be the sanctuary reference");
            Assert.That(game.TryInteract(),Is.True,"Runs the same interaction dispatcher as keyboard E and mobile prompt");
        }
        IEnumerator FinishManifestation()
        {
            Assert.That(Get<bool>(game,"divineScene"),Is.True);
            Assert.That(game.Active,Is.False,"Cinematic pauses gameplay");
            float deadline=Time.realtimeSinceStartup+8;
            while(Get<bool>(game,"divineScene") && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(Get<bool>(game,"divineScene"),Is.False,"Cinematic must finish within its bounded duration");
        }
        [UnityTest] public IEnumerator BothSanctuariesHaveAuthoredSpritesAndSixReadablePersistentMemories()
        {
            for(int region=0;region<2;region++)
            {
                Prepare(region==0?4:6);
                Assert.That(game.DivineSanctuary,Is.EqualTo(region));
                var points=Get<List<Vector2>>(game,"divinePoints"); Assert.That(points.Count,Is.EqualTo(5));
                Move(points[0]+Vector2.down);
                Assert.That(game.TryGetInteraction(out var approach),Is.True,"Approach from the south");
                Assert.That(approach.Id,Is.EqualTo("divine_relic"),"Legacy should not overlap the existing fox shrine");
                var root=Get<Transform>(game,"levelRoot"); int art=0;
                foreach(var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                    if(renderer.name.StartsWith("Legados Divinos",StringComparison.Ordinal))
                    { art++; Assert.That(renderer.sprite,Is.Not.Null); Assert.That(renderer.enabled,Is.True); }
                Assert.That(art,Is.EqualTo(6),"Shrine, statue, two inscriptions, relic and brothers seal");
                for(int memory=0;memory<3;memory++)
                {
                    InteractAt(memory+1,"divine_memory_"+memory);
                    Assert.That(Get<string>(game,"panel"),Is.EqualTo("Dialogue"));
                    Assert.That(string.Join(" ",Get<string[]>(game,"dialogue")),Does.Contain("INSCRIÇÃO SEM NOME"));
                    Assert.That(game.Progress.divineMemoryMask & (1<<(region*3+memory)),Is.Not.Zero);
                    Call(game,"Close");
                }
                game.Progress.Save();
                Assert.That(DarklightProgress.Load().divineMemoryMask & (7<<(region*3)),Is.EqualTo(7<<(region*3)));
                yield return null;
            }
            Prepare(0); Assert.That(game.DivineSanctuary,Is.EqualTo(-1),"Expansion does not create shrines on every map");
            foreach(var source in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))Assert.That(source.isPlaying,Is.False);
        }
        [UnityTest] public IEnumerator TrialVictoryReceivesEachLegacyThroughRealRelicInteractionAndCinematic()
        {
            for(int region=0;region<2;region++)
            {
                Prepare(region==0?4:6);
                // Focused integration fixture: the separate combat/puzzle attempt is won.
                Set(game,"divineWon",true);
                float zoom=lab.WorldCamera.orthographicSize;
                InteractAt(0,"divine_relic");
                yield return FinishManifestation();
                Assert.That(region==0?game.Progress.EternityLegacy:game.Progress.ThunderLegacy,Is.True);
                Assert.That(game.Progress.GetAwardDate(25+region),Is.Not.Null);
                Assert.That(game.Progress.DivineAchievementMask & (1<<(25+region)),Is.Not.Zero);
                Assert.That(lab.WorldCamera.orthographicSize,Is.EqualTo(zoom).Within(.001f));
                Assert.That(game.Form,Is.Zero,"Cosmetic legacy never introduces a transformation state");
                Call(game,"Close");
                InteractAt(0,"divine_relic");
                Assert.That(Get<bool>(game,"divineScene"),Is.False,"Owned relic stays accessible without replaying its reward");
                Call(game,"Close");
            }
        }
        [UnityTest] public IEnumerator InterruptedManifestationRestoresCameraAndDoesNotGrantReward()
        {
            Prepare(4);Set(game,"divineWon",true);
            var follow=lab.WorldCamera.GetComponent<DarklightLabCamera>();
            bool followBefore=follow.enabled;float zoomBefore=lab.WorldCamera.orthographicSize;
            InteractAt(0,"divine_relic");
            Assert.That(Get<bool>(game,"divineScene"),Is.True);Assert.That(follow.enabled,Is.False);
            Call(game,"Close");yield return null;yield return null;
            Assert.That(Get<bool>(game,"divineScene"),Is.False);
            Assert.That(game.Progress.EternityLegacy,Is.False);Assert.That(game.Progress.GetAwardDate(25),Is.Null);
            Assert.That(follow.enabled,Is.EqualTo(followBefore));
            Assert.That(lab.WorldCamera.orthographicSize,Is.EqualTo(zoomBefore).Within(.001f));
            foreach(var renderer in Get<Transform>(game,"levelRoot").GetComponentsInChildren<SpriteRenderer>())
                Assert.That(renderer.name,Is.Not.EqualTo("Memória inteira"));
        }
        [UnityTest] public IEnumerator StormWarningSupportsWorldOriginAndRemainsUntilLastImpact()
        {
            Prepare(6);Move(game.DivineSanctuaryPoint);
            Set(game,"divineTrial",true);Set(game,"divineTime",17f);Set(game,"divineStorm",1f);
            // World origin is a valid warning point even when no shrine is built there.
            Call(game,"WarnDivineStorm",Vector2.zero);
            Assert.That(Get<bool>(game,"divineWarningActive"),Is.True);
            var marker=Get<GameObject>(game,"divineStormMarker");Assert.That(marker.activeSelf,Is.True);
            Assert.That(marker.GetComponent<SpriteRenderer>().sprite,Is.Not.Null);
            Call(game,"TickDivineLegacy",1f);
            Assert.That(Get<bool>(game,"divineWarningActive"),Is.False);
            Assert.That(Get<bool>(game,"divineWon"),Is.True);
            Assert.That(game.DivineTrialActive,Is.False);
            Assert.That(marker.activeSelf,Is.False);
            yield return null;
        }
        [UnityTest] public IEnumerator AbandoningTemporalTrialRemovesEnemiesAndCannotFarmExperience()
        {
            Prepare(4);Move(game.DivineSanctuaryPoint);
            int xp=game.Progress.xp;Call(game,"BeginDivineTrial");
            var echoes=Get<List<DarklightEnemy>>(game,"divineEnemies");Assert.That(echoes.Count,Is.EqualTo(3));
            var first=echoes[0];
            Assert.That((bool)Call(game,"DivineEnemyDefeated",first),Is.True);
            Assert.That(game.Progress.xp,Is.EqualTo(xp));
            Object.Destroy(first.gameObject);Call(game,"CancelDivineTrial");
            Assert.That(echoes.Count,Is.Zero);Assert.That(game.DivineTrialActive,Is.False);
            Assert.That(Get<bool>(game,"divineWon"),Is.False);Assert.That(game.Progress.xp,Is.EqualTo(xp));
            yield return null;
        }
        void FinishDialogueNormally()
        {
            int pages=0;
            while(Get<string>(game,"panel")=="Dialogue" && pages++<32)Call(game,"NextDialogue");
            Assert.That(Get<string>(game,"panel"),Is.Not.EqualTo("Dialogue"));
        }
        [UnityTest] public IEnumerator BothProductionTrialsPuzzleStormAndOathCompleteWithoutVictoryFlags()
        {
            // Lower enemy HP and raise player HP to test real hit detection and the full
            // narrative state machine deterministically; this is not a combat balance test.
            for(int region=0;region<2;region++)
            {
                Prepare(region==0?4:6);lab.Player.GetComponent<HealthSystem>().SetMaxHealth(10000,false);
                for(int memory=0;memory<3;memory++) { InteractAt(memory+1,"divine_memory_"+memory);FinishDialogueNormally(); }
                InteractAt(0,"divine_relic");FinishDialogueNormally();
                Assert.That(game.DivineTrialActive,Is.True);
                var foes=Get<List<DarklightEnemy>>(game,"divineEnemies");
                Assert.That(foes.Count,Is.EqualTo(region==0?3:1));
                var targets=new List<DarklightEnemy>(foes);
                foreach(var target in targets)
                {
                    target.Health.SetMaxHealth(1,false);
                    float until=Time.realtimeSinceStartup+8;
                    while(target!=null && !target.Health.IsDead && Time.realtimeSinceStartup<until)
                    {
                        if(lab.Player.Model.State==CombatState.Neutral)
                        {
                            Vector2 approach=game.Map.SafeSpawn((Vector2)target.transform.position+Vector2.down*.85f);
                            Move(approach);
                            var aim=((Vector2)target.transform.position-approach).normalized;
                            lab.Player.Model.TriggerAttack(target.kind==RequiemEnemyKind.Armored?lab.Player.loadout.heavy:lab.Player.loadout.lights[0],aim);
                        }
                        // Leave the production fighter active long enough to enter its hit window.
                        yield return new WaitForSecondsRealtime(.12f);
                    }
                    Assert.That(target==null || target.Health.IsDead,Is.True,"Production player hitbox did not defeat the trial opponent");
                    yield return null;yield return null;
                }
                Assert.That(foes.Count,Is.Zero,"Production death callback removes each trial opponent");
                Move(game.DivineSanctuaryPoint);
                if(region==0)
                {
                    foreach(int choice in new[]{1,0,2})InteractAt(choice+1,"divine_memory_"+choice);
                }
                else
                {
                    float until=Time.realtimeSinceStartup+35;
                    while(game.DivineTrialActive && Time.realtimeSinceStartup<until)yield return null;
                    Assert.That(Get<float>(game,"divineTime"),Is.GreaterThanOrEqualTo(18));
                    Assert.That(Get<bool>(game,"divineWarningActive"),Is.False,"The final telegraphed strike must resolve");
                }
                Assert.That(Get<bool>(game,"divineWon"),Is.True);
                InteractAt(0,"divine_relic");yield return FinishManifestation();FinishDialogueNormally();
                Assert.That(region==0?game.Progress.EternityLegacy:game.Progress.ThunderLegacy,Is.True);
                Assert.That(game.Progress.GetAwardDate(25+region),Is.Not.Null);
            }
            Assert.That(game.Progress.EternityLegacy && game.Progress.ThunderLegacy,Is.True,"Second trial must retain the first relic through production saves");
            InteractAt(4,"divine_oath");yield return FinishManifestation();FinishDialogueNormally();
            Assert.That(game.Progress.DivineAchievementMask,Is.EqualTo(7<<25));
            game.Progress.Save();var restored=DarklightProgress.Load();
            Assert.That(restored.BrothersOath,Is.True);Assert.That(restored.GetAwardDate(27),Is.Not.Null);
        }
        [UnityTest] public IEnumerator BothRelicsRevealSecretOathAndPersistThirdInsignia()
        {
            Prepare(6);
            InteractAt(4,"divine_oath");
            Assert.That(game.Progress.BrothersOath,Is.False);
            Assert.That(string.Join(" ",Get<string[]>(game,"dialogue")),Does.Contain("Falta a outra metade"));
            Call(game,"Close");
            game.Progress.ConsecrateDivineLegacy(0);game.Progress.ConsecrateDivineLegacy(1);
            InteractAt(4,"divine_oath");
            yield return FinishManifestation();
            Assert.That(game.Progress.BrothersOath,Is.True);
            Assert.That(game.Progress.GetAwardDate(27),Is.Not.Null);
            Assert.That(game.Progress.DivineAchievementMask,Is.EqualTo(7<<25));
            string ending=string.Join(" ",Get<string[]>(game,"dialogue"));
            Assert.That(ending,Does.Contain("Silêncio Branco")); Assert.That(ending,Does.Contain("Do outro lado"));
            game.Progress.Save(); var restored=DarklightProgress.Load();
            Assert.That(restored.BrothersOath && restored.EternityLegacy && restored.ThunderLegacy,Is.True);
            Assert.That(restored.GetAwardDate(27),Is.EqualTo(game.Progress.GetAwardDate(27)));
        }
    }
}
#endif
