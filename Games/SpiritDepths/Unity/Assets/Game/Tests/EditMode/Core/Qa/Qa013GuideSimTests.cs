#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using SpiritDepths.Core.Session;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 [Sim] (AD-22, dotnet only): <see cref="Qa013GuideTests"/> on 300 seeds per starter (the F-025 seeds), each with a fresh profile
    /// (every guide can fire): no repeats, the world-state guides fire exactly on the first step their condition holds,
    /// id order, nothing on the run-ending step, the stored record = the guides shown.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class Qa013GuideSimTests
    {
        private const int SeedsPerStarter = 300;

        [Test]
        public void FreshProfiles_900HostedRuns()
        {
            int n = Qa013.Starters.Length * SeedsPerStarter;
            var problems = new List<string>();
            var counts = new Dictionary<string, int>();
            int premises = 0;
            Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
            {
                uint seed = (uint)(i % SeedsPerStarter + 1);
                string starter = Qa013.Starters[i / SeedsPerStarter];
                var store = new MemorySaveStore();
                Qa013GuideTests.HostedRun run = Qa013GuideTests.Play(store, seed, starter);
                var stored = new List<string>(new GameHost(Qa013.Db, store).Profile.GuidesSeen);
                var fired = new List<string>(run.Fired);
                stored.Sort(System.StringComparer.Ordinal);
                fired.Sort(System.StringComparer.Ordinal);
                lock (problems)
                {
                    foreach (string p in run.Problems) problems.Add(starter + "#" + seed + " " + p);
                    if (string.Join(",", stored) != string.Join(",", fired)) problems.Add(starter + "#" + seed + " stored record " + string.Join(",", stored) + " ≠ shown " + string.Join(",", fired));
                    premises += run.RunEndPremises;
                    foreach (string id in run.Fired)
                    {
                        counts.TryGetValue(id, out int c);
                        counts[id] = c + 1;
                    }
                }
            });
            TestContext.WriteLine("guides fired: " + Qa013.Counts(counts) + "; run-ending steps where an unseen guide's condition held: " + premises);
            CollectionAssert.IsEmpty(problems);
            Assert.Greater(premises, 0);
            Assert.GreaterOrEqual(counts.Count, 11, "premise: almost every guide fired somewhere");
        }
    }
}
#endif
