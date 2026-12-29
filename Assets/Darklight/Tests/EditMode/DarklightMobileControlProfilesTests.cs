using NUnit.Framework;
using UnityEngine;
namespace Darklight.Tests
{
    public sealed class DarklightMobileControlProfilesTests
    {
        string saved;bool existed;
        [SetUp] public void Before(){existed=PlayerPrefs.HasKey(DarklightMobileControlProfiles.PreferenceKey);saved=PlayerPrefs.GetString(DarklightMobileControlProfiles.PreferenceKey);PlayerPrefs.DeleteKey(DarklightMobileControlProfiles.PreferenceKey);}
        [TearDown] public void After(){if(existed)PlayerPrefs.SetString(DarklightMobileControlProfiles.PreferenceKey,saved);else PlayerPrefs.DeleteKey(DarklightMobileControlProfiles.PreferenceKey);PlayerPrefs.Save();}
        [Test] public void ThreeProfilesRoundTripIndependentlyOfCampaign()
        {
            var data=DarklightMobileControlProfiles.Load();data.Current.controls.Add(new DarklightMobileControl{id="Light",center=new Vector2(.8f,.2f),size=1.4f,opacity=.6f});
            data.selected=2;data.Current.leftHanded=true;data.Save();
            var loaded=DarklightMobileControlProfiles.Load();Assert.That(loaded.selected,Is.EqualTo(2));Assert.That(loaded.Current.leftHanded,Is.True);
            Assert.That(loaded.profiles[0].Find("Light").center,Is.EqualTo(new Vector2(.8f,.2f)));Assert.That(loaded.profiles[1].controls,Is.Empty);
            loaded.ResetCurrent();Assert.That(loaded.Current.leftHanded,Is.False);Assert.That(loaded.profiles[0].Find("Light").size,Is.EqualTo(1.4f));
        }
        [Test] public void CorruptAndUnknownVersionPreferencesReturnSafeDefaults()
        {
            foreach(string value in new[]{"invalid","{}","{\"version\":900,\"selected\":2}"})
            {PlayerPrefs.SetString(DarklightMobileControlProfiles.PreferenceKey,value);var result=DarklightMobileControlProfiles.Load();Assert.That(result.version,Is.EqualTo(2));Assert.That(result.profiles.Length,Is.EqualTo(3));}
        }
        [Test] public void InvalidValuesDuplicateControlsAndMissingProfilesAreRepaired()
        {
            var data=new DarklightMobileControlProfiles{selected=99};data.profiles[1]=null;
            data.profiles[0].controls.Add(new DarklightMobileControl{id="Heavy",center=new Vector2(float.NaN,5),size=9,opacity=-3,deadzone=float.PositiveInfinity});
            data.profiles[0].controls.Add(new DarklightMobileControl{id="Heavy"});data.Sanitize();
            var c=data.profiles[0].Find("Heavy");Assert.That(data.selected,Is.EqualTo(2));Assert.That(data.profiles[1],Is.Not.Null);
            Assert.That(data.profiles[0].controls.Count,Is.EqualTo(1));Assert.That(c.size,Is.EqualTo(1.8f));Assert.That(c.opacity,Is.EqualTo(.2f));Assert.That(c.center,Is.EqualTo(new Vector2(0,1)));
        }
        [TestCase(1280,720)] [TestCase(1440,720)] [TestCase(1560,720)] [TestCase(1600,720)] [TestCase(1680,720)] [TestCase(960,720)] [TestCase(720,1280)]
        public void AllSizesStayInsideNormalizedSafeAreaWithMirroring(float width,float height)
        {
            foreach(float size in new[]{.7f,1,1.8f})foreach(Vector2 center in new[]{Vector2.zero,Vector2.one,new Vector2(.8f,.2f)})
            {
                var c=new DarklightMobileControl{center=center,size=size};var safe=new Vector2(width,height);
                var right=DarklightMobileControlProfiles.Bounds(c,safe,new Vector2(128,128),false);var left=DarklightMobileControlProfiles.Bounds(c,safe,new Vector2(128,128),true);
                Assert.That(right.xMin,Is.GreaterThanOrEqualTo(0));Assert.That(right.xMax,Is.LessThanOrEqualTo(width));Assert.That(right.yMin,Is.GreaterThanOrEqualTo(0));Assert.That(right.yMax,Is.LessThanOrEqualTo(height));
                Assert.That(left.center.x,Is.EqualTo(width-right.center.x).Within(.01f));Assert.That(left.width,Is.GreaterThanOrEqualTo(48));
            }
        }
        [Test] public void JoystickDeadzoneIsIndividualAndDoesNotChangeEightDirectionQuantization()
        {
            Assert.That(DarklightTouchStick.ApplyDeadzone(new Vector2(.25f,0),.3f),Is.EqualTo(Vector2.zero));
            Assert.That(DarklightTouchStick.ApplyDeadzone(new Vector2(.25f,0),.1f).x,Is.EqualTo(.25f));
            Assert.That(Vector2.Distance(DarklightMobileInput.EightDirections(new Vector2(.7f,.8f)),Vector2.one.normalized),Is.LessThan(.001f));
        }
    }
}
