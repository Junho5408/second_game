using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>bosses.json against CONTENT §10.1 / §10.2 (maps, every cell of the coordinate lists) and R-026.</summary>
    public class BossDataTests
    {
        private static readonly string[] MoundmotherMap =
        {
            "#####################",
            "#####################",
            "#####################",
            "###...............###",
            "###.......x.......###",
            "###...............###",
            "###...P.......P...###",
            "###.......B.......###",
            "###...............###",
            "###...............###",
            "###...............###",
            "###...............###",
            "###...............###",
            "###...............###",
            "###...P.......P...###",
            "###...............###",
            "###...............###",
            "###...............###",
            "##########.##########",
            "##########<##########",
            "#####################",
        };

        private static readonly string[] BellcrabMap =
        {
            "#####################",
            "#####################",
            "#####################",
            "###...............###",
            "###.ww.........ww.###",
            "###.ww.........ww.###",
            "###...............###",
            "###....P.....P....###",
            "###.......B.......###",
            "###...............###",
            "###...............###",
            "###...............###",
            "###...............###",
            "###....P.....P....###",
            "###...............###",
            "###.ww.........ww.###",
            "###.ww.........ww.###",
            "###...............###",
            "##########.##########",
            "##########<##########",
            "#####################",
        };

        [Test]
        public void Content10_1_MoundmotherMapAndCells()
        {
            BossDef b = TestContent.Db.BossForFloor(5);
            Assert.IsNotNull(b);
            Assert.AreEqual("moundmother", b.SpeciesId);
            Assert.AreEqual(5, b.Floor);
            CollectionAssert.AreEqual(MoundmotherMap, b.MapRows);
            AssertSize21(b);
            // §10.1 coordinate list: arrival (10,19), boss (10,7), stairs (10,4), pillars (6,6) (14,6) (6,14) (14,14)
            Assert.AreEqual(new Pos(10, 19), b.ArrivalCell);
            Assert.AreEqual(new Pos(10, 7), b.BossCell);
            Assert.AreEqual(new Pos(10, 4), b.StairsCell);
            Assert.AreEqual('<', At(b, 10, 19));
            Assert.AreEqual('B', At(b, 10, 7));
            Assert.AreEqual('x', At(b, 10, 4));
            CollectionAssert.AreEquivalent(new[] { new Pos(6, 6), new Pos(14, 6), new Pos(6, 14), new Pos(14, 14) }, Cells(b, 'P'));
            // ally arrival cells (10,18), (10,17) and the first two burrow_call cells (10,6), (11,6) are floor
            CollectionAssert.AreEqual(new[] { new Pos(10, 18), new Pos(10, 17) }, b.ExpectedAllyCells);
            Assert.AreEqual('.', At(b, 10, 18));
            Assert.AreEqual('.', At(b, 10, 17));
            Assert.AreEqual('.', At(b, 10, 6));
            Assert.AreEqual('.', At(b, 11, 6));
            Assert.AreEqual(0, Cells(b, 'w').Count);
        }

        [Test]
        public void Content10_1_MoundmotherRules()
        {
            BossDef b = TestContent.Db.BossForFloor(5);
            Assert.AreEqual(50, b.Phase2HpPct, "phase 2 at HP ≤ 90 of 180");
            Assert.AreEqual("guarded", b.Phase2SelfStatusId);
            Assert.AreEqual(10, b.Phase2SelfStatusTurns);
            Assert.AreEqual("burrow_call", b.Phase2ForcedMoveId);
            Assert.IsFalse(b.Phase2ClearStatuses);
            Assert.AreEqual("dew_sturdy 1, bond_ribbon 1, glow_fruit 1", ContentDataFormat.Counts(b.Reward));
            Assert.AreEqual(40, b.KillExp);
            Assert.IsFalse(b.Victory);
        }

        [Test]
        public void Content10_2_BellcrabMapAndCells()
        {
            BossDef b = TestContent.Db.BossForFloor(10);
            Assert.IsNotNull(b);
            Assert.AreEqual("bellcrab", b.SpeciesId);
            Assert.AreEqual(10, b.Floor);
            CollectionAssert.AreEqual(BellcrabMap, b.MapRows);
            AssertSize21(b);
            // §10.2 coordinate list: arrival (10,19), boss (10,8), pillars (7,7) (13,7) (7,13) (13,13), water 4 blocks of 2×2
            Assert.AreEqual(new Pos(10, 19), b.ArrivalCell);
            Assert.AreEqual(new Pos(10, 8), b.BossCell);
            Assert.IsNull(b.StairsCell);
            Assert.AreEqual('<', At(b, 10, 19));
            Assert.AreEqual('B', At(b, 10, 8));
            Assert.AreEqual(0, Cells(b, 'x').Count);
            CollectionAssert.AreEquivalent(new[] { new Pos(7, 7), new Pos(13, 7), new Pos(7, 13), new Pos(13, 13) }, Cells(b, 'P'));
            var water = new List<Pos>();
            foreach (int x0 in new[] { 4, 15 })
            {
                foreach (int y0 in new[] { 4, 15 })
                {
                    for (int dy = 0; dy < 2; dy++)
                    {
                        for (int dx = 0; dx < 2; dx++) water.Add(new Pos(x0 + dx, y0 + dy));
                    }
                }
            }
            CollectionAssert.AreEquivalent(water, Cells(b, 'w'));
            CollectionAssert.AreEqual(new[] { new Pos(10, 18), new Pos(10, 17) }, b.ExpectedAllyCells);
            Assert.AreEqual('.', At(b, 10, 18));
            Assert.AreEqual('.', At(b, 10, 17));
        }

        [Test]
        public void Content10_2_BellcrabRules()
        {
            BossDef b = TestContent.Db.BossForFloor(10);
            Assert.AreEqual(50, b.Phase2HpPct, "phase 2 at HP ≤ 180 of 360");
            Assert.IsNull(b.Phase2SelfStatusId);
            Assert.AreEqual(0, b.Phase2SelfStatusTurns);
            Assert.IsNull(b.Phase2ForcedMoveId);
            Assert.IsTrue(b.Phase2ClearStatuses, "모든 상태 제거");
            Assert.AreEqual(0, b.Reward.Count);
            Assert.AreEqual(0, b.KillExp);
            Assert.IsTrue(b.Victory, "처치 → 승리");
        }

        [Test]
        public void R009_BossBurnTick()
        {
            // R-009: boss burn tick max(1, floor(maxHP × 2/100)) = 둔덕어미 3, 벼락종게 7.
            int pct = TestContent.Db.Status("burn").Params["bossTickPct"];
            Assert.AreEqual(3, TestContent.Db.Species("moundmother").Base.Hp * pct / 100);
            Assert.AreEqual(7, TestContent.Db.Species("bellcrab").Base.Hp * pct / 100);
        }

        private static void AssertSize21(BossDef b)
        {
            Assert.AreEqual(21, b.MapRows.Count);
            foreach (string row in b.MapRows) Assert.AreEqual(21, row.Length);
        }

        private static char At(BossDef b, int x, int y) => b.MapRows[y][x];

        private static List<Pos> Cells(BossDef b, char symbol)
        {
            var list = new List<Pos>();
            for (int y = 0; y < b.MapRows.Count; y++)
            {
                for (int x = 0; x < b.MapRows[y].Length; x++)
                {
                    if (b.MapRows[y][x] == symbol) list.Add(new Pos(x, y));
                }
            }
            return list;
        }
    }
}
