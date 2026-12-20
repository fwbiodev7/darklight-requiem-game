using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed partial class DarklightWeaponRedesignGameplayTests
    {
        [UnityTest]
        public IEnumerator LivingParticlesBoundedAcrossMapReloadAndQualityChanges()
        {
            var remaster=game.GetComponent<DarklightRemaster>();
            int quality=DarklightRemaster.QualityLevel;
            var key=typeof(DarklightParticleSettings).GetField("ReviewDensity",BindingFlags.NonPublic|BindingFlags.Static);
            object previous=key.GetValue(null);
            var step=typeof(DarklightAtmosphereController).GetMethod("AdvanceAtmosphere",BindingFlags.Instance|BindingFlags.NonPublic);
            var refresh=typeof(DarklightAtmosphereController).GetMethod("Refresh",BindingFlags.Instance|BindingFlags.NonPublic);
            object[] args={.05f};
            try
            {
                if(game.Training){game.ExitTraining();yield return null;}
                remaster.SetQuality(3,false);
                for(int cycle=0;cycle<3;cycle++)
                {
                    key.SetValue(null,3);
                    int i=game.MapRegion;
                    yield return null;
                    yield return null;
                    var controller=DarklightAtmosphereController.Current;
                    controller.SetEffectsEnabled(true);
                    controller.SetIntensity(.85f,false);
                    controller.SetAllRegionsEnabled(true);
                    controller.ApplyRegion(i);
                    Assert.Greater(controller.LivingSources,0,"No light anchors on map "+i);
                    int sources=controller.LivingSources;
                    Assert.AreEqual(1,System.Array.FindAll(controller.GetComponentsInChildren<MeshRenderer>(true),m=>m.name=="Partículas vivas").Length);
                    foreach(int level in new[]{3,0,1,2,0})
                    {
                        key.SetValue(null,level);
                        refresh.Invoke(controller,null);
                        for(int n=0;n<36;n++)step.Invoke(controller,args);
                        Assert.AreEqual(sources,controller.LivingSources);
                        if(level==0)
                        {
                            Assert.AreEqual(0,controller.LivingCount);
                            Assert.AreEqual(0,controller.ActiveParticleCount);
                        }
                        else Assert.That(controller.LivingCount,Is.InRange(1,level==1?24:level==2?54:96));
                    }
                }
            }
            finally
            {
                key.SetValue(null,previous);
                remaster.SetQuality(quality,false);
            }
        }
    }
}
