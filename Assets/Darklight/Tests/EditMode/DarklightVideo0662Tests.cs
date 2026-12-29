using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightVideo0662Tests
    {
        [TestCase(1920,1080)][TestCase(2160,1080)][TestCase(2340,1080)]
        [TestCase(2400,1080)][TestCase(2520,1080)][TestCase(2048,1536)]
        public void MobileWorldFillsDisplayWithoutLetterboxing(int width,int height)
        {
            var rect=DarklightViewport.WorldFit(width,height,true);
            Assert.That(rect,Is.EqualTo(new Rect(0,0,width,height)));
            var size=DarklightVideo0662.WorldSize(width,height,1,true,height);
            Assert.That(size,Is.EqualTo(new Vector2Int(width,height)));
        }
        [TestCase(.5f)][TestCase(.75f)][TestCase(1f)]
        public void InternalScaleChangesOnlyWorldTargetAndPreservesAspect(float scale)
        {
            var size=DarklightVideo0662.WorldSize(2400,1080,scale,true,1080);
            Assert.That(size.y,Is.EqualTo(Mathf.RoundToInt(1080*scale)));
            Assert.That((float)size.x/size.y,Is.EqualTo(2400f/1080).Within(.002));
            Assert.That(DarklightViewport.WorldFit(2400,1080,true).size,Is.EqualTo(new Vector2(2400,1080)));
        }
        [Test]
        public void DesktopRetainsApprovedSixteenNinePresentation()
        {
            Assert.That(DarklightViewport.WorldFit(2560,1080,false),Is.EqualTo(DarklightViewport.Fit(2560,1080)));
            Assert.That(DarklightVideo0662.WorldSize(2560,1080,1,false,1080),Is.EqualTo(new Vector2Int(1920,1080)));
        }
        [Test]
        public void BadDimensionsAndNonFiniteScaleCannotCreateInvalidTargets()
        {
            var size=DarklightVideo0662.WorldSize(0,0,float.NaN,true,1080);
            Assert.That(size.x,Is.GreaterThanOrEqualTo(1));Assert.That(size.y,Is.GreaterThanOrEqualTo(1));
        }
        [Test]
        public void AdaptiveResolutionIgnoresResumeStallsAndRecoversWithHysteresis()
        {
            var quality=new DarklightMobileQuality();
            for(int i=0;i<30;i++)quality.SampleLoad(2f,60);
            Assert.That(quality.AdaptiveScale,Is.EqualTo(1));
            for(int i=0;i<900;i++)quality.SampleLoad(1f/30,60);
            Assert.That(quality.AdaptiveScale,Is.EqualTo(.75f));
            for(int i=0;i<1800;i++)quality.SampleLoad(1f/60,60);
            Assert.That(quality.AdaptiveScale,Is.EqualTo(1));
        }
        [Test]
        public void WorldPresentationShaderCompiles()
        {
            var shader=Resources.Load<Shader>("Darklight/Rendering/WorldPresentation0662");
            Assert.That(shader,Is.Not.Null);
            foreach(var message in UnityEditor.ShaderUtil.GetShaderMessages(shader))
                Assert.That(message.severity.ToString(),Is.Not.EqualTo("Error"),message.message);
        }
    }
}
