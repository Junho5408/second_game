#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 [Sim] (AD-22, dotnet only): the leak fuzz of <see cref="Qa013LeakFuzzTests"/> on 100 seeds per starter, every
    /// second bot decision — a few thousand party views of real floors 1–10 (boss floors included).
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class Qa013LeakFuzzSimTests
    {
        private const int SeedsPerStarter = 100;

        private static Qa013.LeakReport[] _reports;

        private static Qa013.LeakReport[] Reports()
        {
            if (_reports != null) return _reports;
            int n = Qa013.Starters.Length * SeedsPerStarter;
            var reps = new Qa013.LeakReport[n];
            Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 },
                i => reps[i] = Qa013.LeakFuzz((uint)(i % SeedsPerStarter + 1), Qa013.Starters[i / SeedsPerStarter], 2, 100000));
            return _reports = reps;
        }

        private static void Clean(string part)
        {
            Qa013.LeakReport[] reps = Reports();
            var sb = new StringBuilder();
            int bad = 0;
            for (int i = 0; i < reps.Length; i++)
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
