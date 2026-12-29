using NUnit.Framework;
namespace Darklight.Tests
{
    public sealed class DarklightOcclusionSafetyTests
    {
        [TestCase(0,0,true,0,0,true)]
        [TestCase(0,0,false,0,0,false)]
        [TestCase(1,0,true,0,0,false)]
        [TestCase(0,1,true,0,0,false)]
        [TestCase(2,3,true,2,3,true)]
        public void SeparateRoomsAltitudesAndUnrevealedActorsNeverReveal(int room,int altitude,bool revealed,int propRoom,int propAltitude,bool expected)
            =>Assert.That(DarklightDynamicOcclusion.CanReveal(room,altitude,revealed,propRoom,propAltitude),Is.EqualTo(expected));
        [Test]public void TransitionMeetsAccessibilityTiming()
            =>Assert.That(DarklightDynamicOcclusion.TransitionSeconds,Is.InRange(.1f,.18f));
    }
}
