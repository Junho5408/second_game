using NUnit.Framework;
using Origami.Core;

namespace Origami.Tests
{
    // Engine-free: runs under both `dotnet test` (Core.Tests) and Unity EditMode.
    public class GameInfoTests
    {
        [Test]
        public void NameMatchesGame()
        {
            Assert.AreEqual("Origami", GameInfo.Name);
        }

        [Test]
        public void VersionIsV3()
        {
            // ARCHITECTURE §15.9: v3 → "3.0.0".
            Assert.AreEqual("3.0.0", GameInfo.Version);
        }
    }
}
