using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Darklight.Tests
{
    public sealed class DarklightCombat20Tests
    {
        [NUnit.Framework.Test]
        public void ContactRespectsHeightSweepAndIndependentTargets()
        {
            for(int i=0;i<8;i++)
            {
                float angle=i*UnityEngine.Mathf.PI/4;
                var v=new UnityEngine.Vector2(UnityEngine.Mathf.Cos(angle),UnityEngine.Mathf.Sin(angle));
                var box=new UnityEngine.Rect(-1,-1,2,2);
                var p=DarklightStrikeResolver.SweepContact(box,v*3,-v*3,v*3,-v*3);
                NUnit.Framework.Assert.That(UnityEngine.Vector2.Dot(v,p),NUnit.Framework.Is.GreaterThan(.99f));
            }
            foreach(float y in new[]{.2f,.8f,1.7f})
            foreach(float x in new[]{1f,2f})
            {
                var a=new UnityEngine.Vector2(0,y);
                var b=new UnityEngine.Vector2(3,y);
                var p=DarklightStrikeResolver.SweepContact(new UnityEngine.Rect(x,0,.5f,2),a,b,a,b);
                NUnit.Framework.Assert.That(p.x,NUnit.Framework.Is.EqualTo(x).Within(.001f));
                NUnit.Framework.Assert.That(p.y,NUnit.Framework.Is.EqualTo(y).Within(.001f));
            }
            var start=new UnityEngine.Vector2(0,-1);
            var end=new UnityEngine.Vector2(0,1);
            var hit=DarklightStrikeResolver.SweepContact(new UnityEngine.Rect(1,0,.5f,.5f),start,start+UnityEngine.Vector2.right*2,end,end+UnityEngine.Vector2.right*2);
            NUnit.Framework.Assert.That(hit.y,NUnit.Framework.Is.EqualTo(0).Within(.001f));
        }
        DarklightCombatProfiles profiles;WeaponDefinition[] weapons;
        // Startup runs at full speed, then the approved light cut runs at 94%.
        static void FinishLight(CombatModel model)
        {
            var attack=model.Attack;
            model.Tick(attack.startup+(attack.active+attack.recovery)/.94f+.001f,default);
            Assert.That(model.State,Is.EqualTo(CombatState.Neutral));
        }
        [TestCase(0,30)][TestCase(0,60)][TestCase(0,120)]
        [TestCase(2,30)][TestCase(2,60)][TestCase(2,120)]
        public void LightContactAndExitRespectRealTimeAtDifferentFrameRates(int weapon,int fps)
        {
            var model=new CombatModel(weapons[weapon].loadout);
            float dt=1f/fps;
            model.Tick(dt,new CombatInput{lightPressed=true});
            var attack=model.Attack;
            float expected=attack.startup+(attack.active+attack.recovery)/.94f;
            int ticks=0,firstContact=0;
            while(model.State==CombatState.Attack && ticks<fps*2)
            {
                model.Tick(dt,default);
                ticks++;
                if(model.ActiveThisTick && firstContact==0)firstContact=ticks;
            }
            Assert.That(firstContact,Is.Positive);
            Assert.That(firstContact*dt,Is.InRange(attack.startup-.0001f,attack.startup+dt+.0001f));
            Assert.That(model.State,Is.EqualTo(CombatState.Neutral));
            Assert.That(ticks*dt,Is.InRange(expected-.0001f,expected+dt+.0001f));
        }
        [SetUp]public void Profiles()
        {
            var originals=new[]{"Requiem","PresasDoVeu","LacoDaRuptura"};var source=new WeaponDefinition[3];
            for(int i=0;i<3;i++){source[i]=AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Darklight/Data/Weapons/"+originals[i]+".asset");Assert.That(source[i],Is.Not.Null);}
            profiles=new DarklightCombatProfiles();weapons=profiles.Create(source);
        }
        [TearDown]public void Dispose()=>profiles?.Dispose();
        [TestCase(0,0)][TestCase(0,1)][TestCase(0,2)][TestCase(2,0)][TestCase(2,1)][TestCase(2,2)]
        public void RealProfilesConnectTwoLightsIntoTheirHeavyBranch(int weapon,int form)
        {
            var loadout=weapons[weapon].loadout;var model=new CombatModel(loadout){FormStyle=form};
            model.Tick(.001f,new CombatInput{lightPressed=true});Assert.That(model.Attack,Is.SameAs(loadout.lights[0]));
            FinishLight(model);Assert.That(model.State,Is.EqualTo(CombatState.Neutral));
            model.Tick(.001f,new CombatInput{lightPressed=true});Assert.That(model.Attack,Is.SameAs(loadout.lights[1]));
            var second=model.Attack;
            model.Tick(second.startup+second.active+second.recovery*.2f,default);
            model.Tick(.001f,new CombatInput{heavyPressed=true});model.Tick(second.recovery*.3f,default);model.Tick(.001f,default);
            Assert.That(model.Attack,Is.SameAs(loadout.heavyBranch));Assert.That(model.Branch,Is.EqualTo(2));
        }
        [TestCase(0)][TestCase(2)]public void DeliberatePauseSelectsTheActualAlternativeCombo(int weapon)
        {
            var loadout=weapons[weapon].loadout;var model=new CombatModel(loadout);
            model.Tick(.001f,new CombatInput{lightPressed=true});FinishLight(model);
            model.Tick(.22f,default);model.Tick(.001f,new CombatInput{lightPressed=true});
            Assert.That(model.Attack,Is.SameAs(loadout.pauseBranch));Assert.That(model.Branch,Is.EqualTo(1));
        }
        [Test]public void KatanaLaunchChaseAndSlamRespectTheExistingJuggleLimit()
        {
            var l=weapons[0].loadout;Assert.That(l.heavyBranch.launch,Is.True);
            Assert.That(l.airFinisher,Is.Not.Null);Assert.That(l.airFinisher.launch,Is.False);
            Assert.That(l.airFinisher.airReaction,Is.EqualTo(DarklightAirReaction.Slam));
            var body=new DarklightAirBody();Assert.That(body.React(l.heavyBranch.airReaction,l.heavyBranch.launchSpeed),Is.True);
            body.Tick(.15f);body.HoldForChase();Assert.That(body.React(DarklightAirReaction.Suspend),Is.True);
            Assert.That(body.React(l.airFinisher.airReaction),Is.True);Assert.That(body.React(DarklightAirReaction.Suspend),Is.False);
            Assert.That(body.Tick(.5f),Is.True);Assert.That(body.React(DarklightAirReaction.Launch),Is.False);
            body.Tick(.81f);Assert.That(body.React(DarklightAirReaction.Launch),Is.True);
            var resistant=new DarklightAirBody();Assert.That(resistant.React(l.heavyBranch.airReaction,l.heavyBranch.launchSpeed,true),Is.False);
        }
        [Test]public void ProfileCreationDoesNotRewriteTheApprovedKatanaAssets()
        {
            var original=AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Darklight/Data/Weapons/Requiem.asset");
            string before=JsonUtility.ToJson(original.loadout.heavy)+JsonUtility.ToJson(original.loadout.aerial);
            var another=new DarklightCombatProfiles();try
            {
                var copy=another.Create(new[]{original})[0];Assert.That(copy.loadout.heavyBranch,Is.Not.SameAs(original.loadout.heavy));
                Assert.That(copy.loadout.airFinisher,Is.Not.SameAs(original.loadout.aerial));
                Assert.That(DarklightCombatProfiles.AttackAnimationKey(copy.loadout.heavyBranch),Is.EqualTo("Pesado"));
                Assert.That(DarklightCombatProfiles.AttackAnimationKey(copy.loadout.airFinisher),Is.EqualTo(DarklightCombatProfiles.AttackAnimationKey(original.loadout.aerial)));
                Assert.That(JsonUtility.ToJson(original.loadout.heavy)+JsonUtility.ToJson(original.loadout.aerial),Is.EqualTo(before));
            }finally{another.Dispose();}
        }
    }
}
