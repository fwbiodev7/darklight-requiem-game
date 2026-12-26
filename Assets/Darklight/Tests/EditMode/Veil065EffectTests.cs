using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public class Veil065EffectTests
    {
        [TestCase("amber"),TestCase("rupture"),TestCase("seraph"),TestCase("stories")]
        [TestCase("shrine"),TestCase("save"),TestCase("ward"),TestCase("impact")]
        public void SheetsMatchPixelFxGrid(string name)
        {
            var key = "veil-" + name;
            Assert.That(DarklightPixelFXBank.HasEffect(key));
            var tex = Resources.Load<Texture2D>("Darklight/PixelFX/" + key);
            Assert.That(tex, Is.Not.Null);
            Assert.That(tex.width, Is.EqualTo(256));
            Assert.That(tex.height, Is.EqualTo(192));
            Assert.That(tex.mipmapCount, Is.EqualTo(1));
            Assert.That(tex.filterMode, Is.EqualTo(FilterMode.Point));
        }
    }
}
