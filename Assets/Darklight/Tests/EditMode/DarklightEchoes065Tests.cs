using NUnit.Framework;

namespace Darklight.Tests
{
    public class DarklightEchoes065Tests
    {
        [Test] public void CuratedDiscoveriesKeepAllPersistentIndicesAndVisitorContracts()
        {
            var entries=DarklightMultiverseCatalog.Entries;
            Assert.That(entries.Length,Is.EqualTo(12));
            var progress=new DarklightProgress();
            for(int i=0;i<entries.Length;i++)
            {
                Assert.That(entries[i].Art,Is.EqualTo(i),"Existing relic artwork index changed");
                Assert.That(entries[i].Chapter,Is.InRange(0,9));
                Assert.That(progress.ReadMultiverse(i),Is.True);
                Assert.That(progress.multiverseRead,Is.EqualTo((1<<(i+1))-1));
                Assert.That(progress.ReadMultiverse(i),Is.False);
            }
            Assert.That(entries[1].Challenge,Is.EqualTo(DarklightVisitor.MossDetonator));
            Assert.That(entries[4].Challenge,Is.EqualTo(DarklightVisitor.NeonRevenant));
            Assert.That(entries[5].Challenge,Is.EqualTo(DarklightVisitor.AshRonin));
            Assert.That(entries[5].Chapter,Is.EqualTo(4),"Fox shrine belongs to the garden");
            Assert.That(entries[6].Chapter,Is.EqualTo(3),"Catalogued relic belongs to the laboratory");
            Assert.That(entries[7].Chapter,Is.EqualTo(5));
            Assert.That(entries[7].Title,Is.EqualTo("O ÚLTIMO PEREGRINO"));
            Assert.That(entries[7].Text,Does.Contain("somente os santuários"),"Discovery must not imply successful persistence");
        }
    }
}
