using NUnit.Framework;

namespace Darklight.Tests
{
    public sealed class DarklightMobileQualityTests
    {
        [Test]
        public void StableWindowsPreventOscillationsAndIgnoreResume()
        {
            var adaptive=new DarklightMobileQuality();
            int height=0;
            for(int i=0;i<120;i++)height=adaptive.Sample(.025f,8192,60,false);
            Assert.That(height,Is.EqualTo(720));
            for(int i=0;i<140;i++)height=adaptive.Sample(.025f,8192,60,false);
            Assert.That(height,Is.EqualTo(540));
            for(int i=0;i<1700;i++)height=adaptive.Sample(1f/60,8192,60,false);
            Assert.That(height,Is.EqualTo(900));
            Assert.That(adaptive.Sample(10,8192,60,false),Is.EqualTo(900));
            Assert.That(adaptive.Sample(0,4096,60,false),Is.EqualTo(720));
            Assert.That(adaptive.Sample(0,3072,60,false),Is.EqualTo(540));
            Assert.That(adaptive.Sample(0,8192,30,true),Is.EqualTo(540));
        }
    }
}
