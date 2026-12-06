#if !UNITY_5_3_OR_NEWER
using NUnit.Framework;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// [Sim] QA 012 DS-20 principle-1 re-test on many seeds (AD-22, dotnet only): every floor arrival 1..10 saved through the
    /// host and loaded by a fresh host (<see cref="Qa012LegalEdgeTests.ArrivalSweep"/>), starters rotated.
    /// Run with <c>dotnet test Games/SpiritDepths/Core.Tests --filter "TestCategory=Sim&amp;FullyQualifiedName~Qa012"</c>.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class Qa012LegalEdgeSimTests
    {
        [Test]
        public void EveryFloorArrival_Sim_60Seeds()
        {
            int lampFloors = 0, refills = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                string starter = Qa012.Db.Starters[(int)(seed % (uint)Qa012.Db.Starters.Count)].Id;
                Qa012LegalEdgeTests.ArrivalSweep(seed, starter, out bool lamp, out int r);
                if (lamp) lampFloors++;
                refills += r;
            }
            TestContext.WriteLine("lamp floors passed " + lampFloors + "/60, gen deck refills " + refills);
            Assert.Greater(lampFloors, 0);
        }
    }
}
#endif
