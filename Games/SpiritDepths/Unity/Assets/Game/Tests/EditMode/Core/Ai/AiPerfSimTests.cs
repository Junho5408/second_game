#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>
    /// ARCHITECTURE §11 "Move/Wait 1회 처리(야생 10, 동료 2) 평균 ≤ 0.2 ms": measured, not asserted (CI machines vary — the
    /// numbers go to the report via TestContext). Debug build, single thread. Run:
    /// <c>dotnet test Games/SpiritDepths/Core.Tests --filter "TestCategory=Sim&amp;FullyQualifiedName~AiPerf"</c>.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class AiPerfSimTests
    {
        private const int Steps = 2000;

        /// <summary>Real generated floors (seed, floor 2/7): the generated wilds replaced by 10 unkillable wilds spread over the
        /// floor, 2 allies, an unkillable hero waiting (so the counts stay 10 + 2 for the whole measurement).
        /// <paramref name="sleepingOf10"/> = how many start asleep (floor generation: about 6 of 10, R-017); the rest wander.</summary>
        [TestCase(1u, 2, 6)]
        [TestCase(2u, 2, 6)]
        [TestCase(3u, 7, 6)]
        [TestCase(1u, 2, 0)]
        [TestCase(2u, 2, 0)]
        [TestCase(3u, 7, 0)]
        public void Perf_WaitStep_RealFloor_10Wilds_2Allies(uint seed, int floor, int sleepingOf10)
        {
            ScenarioBuilder b = ScenarioBuilder.FromNewRun(AiFixtures.Db, seed, "sparknut", floor);
            b.FindFirst("sparknut").Stats(30000, 1, 999, null);
            GameSession s = b.Build();
            World w = s.World;
            AddAllies(s);
            ReplaceWilds(s, 10, sleepingOf10);
            Measure(s, "real floor seed " + seed + " floor " + floor + " (" + w.Floor.Grid.Width + "x" + w.Floor.Grid.Height + "), "
                       + sleepingOf10 + "/10 asleep at start");
        }

        /// <summary>Worst case for far-goal BFS: an open 78×38 room, 10 wanderers far from the party.</summary>
        [Test]
        public void Perf_WaitStep_OpenRoom78x38_10Wanderers_2Allies()
        {
            var b = new ScenarioBuilder(AiFixtures.Db);
            b.Room(78, 38);
            b.Hero("sparknut", 1, 2, 2).Stats(30000, 1, 999, null);
            b.Put("clodpup", 5, Side.Ally, 3, 2).Stats(30000, null, 999, null);
            b.Put("clodpup", 5, Side.Ally, 2, 3).Stats(30000, null, 999, null);
            for (int i = 0; i < 10; i++) b.Put("clodpup", 1, Side.Wild, 40 + 3 * i, 10 + 2 * i).Ai(WildAiState.Wandering).Stats(30000, null, 999, null);
            GameSession s = b.Build();
            Measure(s, "open room 78x38");
        }

        private static void Measure(GameSession s, string label)
        {
            World w = s.World;
            for (int i = 0; i < 50; i++) s.Submit(Command.Wait()); // warm-up (JIT, caches)
            var sw = Stopwatch.StartNew();
            int done = 0;
            for (int i = 0; i < Steps && s.State == SessionState.AwaitingCommand; i++)
            {
                s.Submit(Command.Wait());
                done++;
            }
            sw.Stop();
            int wilds = 0;
            var states = new Dictionary<WildAiState, int>();
            foreach (Creature c in w.Creatures)
            {
                if (c.Side != Side.Wild) continue;
                wilds++;
                states.TryGetValue(c.Ai, out int n);
                states[c.Ai] = n + 1;
            }
            double avg = sw.Elapsed.TotalMilliseconds / done;
            string st = "";
            foreach (KeyValuePair<WildAiState, int> kv in states) st += kv.Key + "=" + kv.Value + " ";
            TestContext.WriteLine(label + ": " + done + " Wait steps, avg " + avg.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                                  + " ms/step, wilds at end " + wilds + " (" + st.Trim() + "), allies " + w.Allies.Count);
            Assert.Greater(done, 0);
        }

        private static void AddAllies(GameSession s)
        {
            World w = s.World;
            int added = 0;
            for (int i = 0; i < Dirs.All.Count && added < 2; i++)
            {
                Pos p = w.Hero.Pos.Step(Dirs.All[i]);
                if (!Free(w, p)) continue;
                s.Testing.Spawn("clodpup", 5, Side.Ally, p.X, p.Y).Stats(30000, null, 999, null);
                added++;
            }
        }

        private static void ReplaceWilds(GameSession s, int target, int sleeping)
        {
            World w = s.World;
            var gone = new List<int>();
            foreach (Creature c in w.Creatures)
            {
                if (c.Side == Side.Wild) gone.Add(c.Id);
            }
            foreach (int id in gone) s.Testing.Remove(id);
            var g = w.Floor.Grid;
            var cells = new List<Pos>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (Free(w, p) && Pos.Chebyshev(p, w.Hero.Pos) >= 12) cells.Add(p);
                }
            }
            for (int i = 0; i < target; i++)
            {
                Pos p = cells[i * cells.Count / target]; // spread over the floor deterministically
                WildAiState ai = i * 10 / target < sleeping ? WildAiState.Sleeping : WildAiState.Wandering;
                s.Testing.Spawn("clodpup", 2, Side.Wild, p.X, p.Y).Ai(ai).Stats(30000, null, 999, null);
            }
        }

        private static bool Free(World w, Pos p) =>
            w.Floor.Grid.InBounds(p) && Tiles.IsFloorLike(w.Floor.Grid[p]) && w.CreatureAt(p) == null && w.Floor.TrapAt(p) == null;
    }
}
#endif
