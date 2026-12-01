using NUnit.Framework;
using SpiritDepths.Core;

namespace SpiritDepths.Tests
{
    // Engine-free: runs under both `dotnet test` (Core.Tests) and Unity EditMode.
    public class GameInfoTests
    {
        [Test]
        public void NameMatchesGame()
        {
            Assert.AreEqual("SpiritDepths", GameInfo.Name);
        }
    }
}
