#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 [Sim] (AD-22, dotnet only): the leak fuzz of <see cref="Qa013LeakFuzzTests"/> on 100 seeds per starter, every
    /// second bot decision — a few thousand party views of real floors 1–10 (boss floors included). SPIRITDEPTHS-051: the
    /// reports come from the shared run set <see cref="Qa013SimRuns"/> (the same probe on the same runs, played once together
    /// with the policy Sim).
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class Qa013LeakFuzzSimTests
    {
        private const int SeedsPerStarter = Qa013SimRuns.LeakSeedsPerStarter;

        /// <summary>SPIRITDEPTHS-051: <c>Qa013.LeakFuzz(seed, starter, 2, 100000)</c> on seeds 1–100 of each starter, from the shared
        /// run set (the same probe, riding on the policy Sim's play of the same run; played once per test process).</summary>
        private static IReadOnlyList<Qa013.LeakReport> Reports()
        {
            IReadOnlyList<Qa013.LeakReport> reps = Qa013SimRuns.LeakReports();
            Assert.AreEqual(Qa013.Starters.Length * SeedsPerStarter, reps.Count);
            return reps;
        }

        private static void Clean(string part)
        {
            IReadOnlyList<Qa013.LeakReport> reps = Reports();
            var sb = new StringBuilder();
            int bad = 0;
            for (int i = 0; i < reps.Count; i++)
            {
                if (reps[i].Count(part) == 0) continue;
                bad++;
                sb.Append(Qa013.Starters[i / SeedsPerStarter]).Append('#').Append(i % SeedsPerStarter + 1).Append(":\n").Append(reps[i].Examples(part)).Append('\n');
            }
            Assert.AreEqual(0, bad, part + " depends on hidden state in " + bad + " runs:\n" + sb);
        }

        [Test]
        public void Premises()
        {
            int samples = 0, unidentified = 0, traps = 0, visionChanged = 0;
            foreach (Qa013.LeakReport r in Reports())
            {
                samples += r.Samples;
                unidentified += r.UnidentifiedSeen;
                traps += r.HiddenTrapsInView;
                visionChanged += r.VisionChanged;
            }
            TestContext.WriteLine("samples " + samples + ", unidentified item infos " + unidentified + ", hidden traps in view "
                                  + traps + ", comparisons skipped (party vision differed) " + visionChanged);
            Assert.Greater(samples, 3000);
            Assert.Greater(unidentified, 0);
            Assert.Greater(traps, 0);
        }

        [Test]
        public void Inspect() => Clean("Inspect");

        [Test]
        public void UnidentifiedItems()
        {
            var problems = new List<string>();
            foreach (Qa013.LeakReport r in Reports()) problems.AddRange(r.ItemProblems);
            CollectionAssert.IsEmpty(problems);
        }

        [Test]
        public void ForThrow() => Clean("ForThrow");

        [Test]
        public void ForRibbon() => Clean("ForRibbon");

        [Test]
        public void ThrowPath() => Clean("ThrowPath");

        [Test]
        public void GuideConditions() => Clean("Guides");

        /// <summary>Re-test of the BUG-1 fix: bolt/beam probe moves with unseen wilds removed, on lines, on doors.</summary>
        [Test]
        public void Aim_UnseenWildsOnLinesAndDoors()
        {
            int lines = 0, doors = 0, candidates = 0;
            foreach (Qa013.LeakReport r in Reports())
            {
                lines += r.AimLinesThroughUnseen;
                doors += r.AimWildsOnDoors;
                candidates += r.AimCandidates;
            }
            TestContext.WriteLine("aim: candidates " + candidates + ", in-range lines through unseen cells " + lines
                                  + ", unseen wilds put on doors " + doors);
            Assert.Greater(lines, 0);
            Assert.Greater(doors, 0);
            Clean("Aim");
        }

        /// <summary>BUG-SPIRITDEPTHS-013-1.</summary>
        [Test]
        public void BUG1_ForMove() => Clean("ForMove");
    }
}
#endif
