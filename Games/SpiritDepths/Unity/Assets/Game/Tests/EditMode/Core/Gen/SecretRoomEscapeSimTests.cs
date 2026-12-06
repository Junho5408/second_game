#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// [Sim] F-011 AC-10 — R-020 "비밀 방 탈출 보장" (design 034·035, F-013 AC-28): on every generated normal floor with a secret
    /// room, ① the secret door is a non-corner cell of the secret room's surrounding ring and lies at distance 1 from a floor
    /// cell inside the room, ② the secret room's floor cells all reach one another on foot (the room sealed — the door hidden),
    /// ③ with the secret door counted as passable, every secret-room floor cell is reachable on foot from the entrance.
    /// Seeds 1..200 (starter = seed mod 3, like GenSimTests) × floors 1..4·6..9 (floor 1 never has a secret room — F-011 AC-04 —
    /// so it only adds to the count of floors checked). dotnet only:
    /// <c>dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim</c>. The checker is <see cref="SecretRoomEscapeCheck"/>;
    /// its self-tests and the 1–3 seed companion are in <see cref="SecretRoomEscapeTests"/> (AD-22, review 037 W-6).
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public class SecretRoomEscapeSimTests
    {
        private const int SeedCount = 200;

        private sealed class Result
        {
            internal int Floors;
            internal int SecretFloors;
            internal readonly List<string> Violations = new List<string>();
        }

        [Test]
        public void F011_AC10_ASecretRoomIsAlwaysEscapable()
        {
            _ = GenFixtures.Db; // load content once before the parallel loop
            var results = new Result[SeedCount + 1];
            Parallel.For(1, SeedCount + 1, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
                i => results[i] = Check((uint)i));

            int floors = 0, secret = 0;
            var all = new List<string>();
            for (int i = 1; i <= SeedCount; i++)
            {
                floors += results[i].Floors;
                secret += results[i].SecretFloors;
                all.AddRange(results[i].Violations);
            }
            TestContext.WriteLine("[Sim] F-011 AC-10: seeds 1–" + SeedCount + " × floors 1–4·6–9 = " + floors + " floors checked, "
                                  + secret + " with a secret room, violations " + all.Count);
            Assert.AreEqual(SeedCount * GenFixtures.NormalFloors.Length, floors);
            Assert.Greater(secret, 0, "the Sim must see secret rooms");
            if (all.Count > 0)
                Assert.Fail("F-011 AC-10: " + all.Count + " problems, first: " + string.Join(" | ", all.GetRange(0, Math.Min(5, all.Count))));
        }

        private static Result Check(uint seed)
        {
            var res = new Result();
            List<FloorTrace> trace = GenFixtures.Trace(seed, GenFixtures.StarterFor(seed), 9);
            foreach (int fl in GenFixtures.NormalFloors)
            {
                FloorState f = trace[fl - 1].Floor;
                res.Floors++;
                RoomInfo room = SecretRoomEscapeCheck.SecretRoom(f);
                if (room == null) continue;
                res.SecretFloors++;
                foreach (string v in SecretRoomEscapeCheck.Escape(f, room)) res.Violations.Add("seed " + seed + " floor " + fl + ": " + v);
            }
            return res;
        }
    }
}
#endif
