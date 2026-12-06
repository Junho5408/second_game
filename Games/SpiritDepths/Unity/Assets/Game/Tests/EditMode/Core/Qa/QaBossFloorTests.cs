using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA SPIRITDEPTHS-009 — F-011 AC-07 / CONTENT §10 boss floors, checked against the coordinate lists written in the
    /// spec text (not the map pictures the developer's test copies): pillars, water squares, arrival, boss, stairs cell,
    /// ally arrival cells (10,18)/(10,17); no rolls (same for every seed/starter); the generation state is untouched; the
    /// boss acts at arrival + 1.0 after a fractional-time descent.
    /// </summary>
    public class QaBossFloorTests
    {
        private static ContentDb Db => QaGen.Db;

        private static HashSet<Pos> Cells(params (int x, int y)[] list)
        {
            var s = new HashSet<Pos>();
            foreach ((int x, int y) in list) s.Add(new Pos(x, y));
            return s;
        }

        private static HashSet<Pos> Square(int x0, int x1, int y0, int y1)
        {
            var s = new HashSet<Pos>();
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++) s.Add(new Pos(x, y));
            return s;
        }

        /// <summary>The CONTENT §10 shape described in words: 21×21, open hall x 3..17 × y 3..17, a 1-cell neck (10,18), the
        /// arrival stairs (10,19), everything else wall; pillars (wall) and water inside the hall.</summary>
        private static void AssertShape(FloorState f, HashSet<Pos> pillars, HashSet<Pos> water)
        {
            Assert.AreEqual(21, f.Grid.Width);
            Assert.AreEqual(21, f.Grid.Height);
            int floorCells = 0;
            for (int y = 0; y < 21; y++)
            {
                for (int x = 0; x < 21; x++)
                {
                    var p = new Pos(x, y);
                    bool hall = x >= 3 && x <= 17 && y >= 3 && y <= 17;
                    Tile want;
                    if (p == new Pos(10, 19)) want = Tile.StairsUp;
                    else if (p == new Pos(10, 18)) want = Tile.Floor;
                    else if (!hall || pillars.Contains(p)) want = Tile.Wall;
                    else if (water.Contains(p)) want = Tile.Water;
                    else want = Tile.Floor;
                    Assert.AreEqual(want, f.Grid[p], "cell " + p);
                    if (f.Grid[p] == Tile.Floor) floorCells++;
                }
            }
            Assert.AreEqual(15 * 15 - pillars.Count - water.Count + 1, floorCells);
        }

        [Test]
        public void F011_AC07_MoundMotherFloorMatchesTheCoordinateList()
        {
            var floors = QaGen.Run(3, "sparknut", 5);
            FloorState f = floors[4].Floor;
            AssertShape(f, Cells((6, 6), (14, 6), (6, 14), (14, 14)), new HashSet<Pos>());
            Assert.AreEqual(FloorKind.Boss, f.Kind);
            Assert.AreEqual(new Pos(10, 19), f.Arrival);
            Assert.AreEqual(new Pos(10, 4), f.BossStairsCell);
            Assert.IsNull(f.StairsDown);
            Assert.AreEqual(1, floors[4].Wilds.Count);
            Creature boss = floors[4].Wilds[0];
            Assert.AreEqual("moundmother", boss.SpeciesId);
            Assert.AreEqual(new Pos(10, 7), boss.Pos);
            Assert.AreEqual(8, boss.Level);
            Assert.IsTrue(boss.IsBoss);
            Assert.AreEqual(WildAiState.Sleeping, boss.Ai);
            Assert.AreEqual(0, f.Traps.Count);
            Assert.AreEqual(0, f.Piles.Count);
            Assert.IsNull(f.SpawnDeck);
            Assert.IsFalse(f.RespawnEnabled);
            Assert.AreEqual(0, f.InitialWildCount);
        }

        [Test]
        public void F011_AC07_BellCrabFloorMatchesTheCoordinateList()
        {
            var floors = QaGen.Run(3, "puddlit", 10);
            FloorState f = floors[9].Floor;
            var water = Square(4, 5, 4, 5);
            water.UnionWith(Square(15, 16, 4, 5));
            water.UnionWith(Square(4, 5, 15, 16));
            water.UnionWith(Square(15, 16, 15, 16));
            AssertShape(f, Cells((7, 7), (13, 7), (7, 13), (13, 13)), water);
            Assert.AreEqual(new Pos(10, 19), f.Arrival);
            Assert.IsNull(f.BossStairsCell, "floor 10 has no stairs (victory)");
            Assert.IsNull(f.StairsDown);
            Assert.AreEqual(1, floors[9].Wilds.Count);
            Creature boss = floors[9].Wilds[0];
            Assert.AreEqual("bellcrab", boss.SpeciesId);
            Assert.AreEqual(new Pos(10, 8), boss.Pos);
            Assert.AreEqual(15, boss.Level);
            Assert.AreEqual(WildAiState.Sleeping, boss.Ai);
            Assert.IsNull(f.SpawnDeck);
            Assert.IsFalse(f.RespawnEnabled);
        }

        /// <summary>No rolls on boss floors: identical for many seeds and every starter; the generation state passes through
        /// unchanged (floor 5 consumes no deck or guarantee).</summary>
        [Test]
        public void R020_BossFloorsUseNoRollsAndLeaveTheGenerationStateAlone()
        {
            string five = null, ten = null;
            for (uint seed = 1; seed <= 12; seed++)
            {
                string starter = QaGen.StarterOf(seed);
                var floors = QaGen.Run(seed, starter, 10);
                string s5 = QaGen.FloorSignature(floors[4].Floor, floors[4].Wilds);
                string s10 = QaGen.FloorSignature(floors[9].Floor, floors[9].Wilds);
                five = five ?? s5;
                ten = ten ?? s10;
                Assert.AreEqual(five, s5, "seed " + seed);
                Assert.AreEqual(ten, s10, "seed " + seed);
                Assert.AreEqual(QaGen.GenSig(floors[3].GenAfter), QaGen.GenSig(floors[4].GenAfter), "floor 5 changes no generation state");
                Assert.AreEqual(QaGen.GenSig(floors[8].GenAfter), QaGen.GenSig(floors[9].GenAfter), "floor 10 changes no generation state");
            }
        }

        /// <summary>CONTENT §10 "동료 도착 칸": first ally (10,18), second (10,17); the boss (and allies) keep R-002 times after a
        /// descent at a fractional time.</summary>
        [TestCase(4)]
        [TestCase(9)]
        public void R019_AlliesArriveOnTheSpecCellsAndTheBossActsOneTurnAfterArrival(int from)
        {
            GameSession s = SpiritDepths.Core.Testing.ScenarioBuilder.FromNewRun(Db, 21, "frostbun", from, QaGen.Rules()).Build();
            World w = s.World;
            s.Testing.WaitUntil(w.Now.AsDouble + 3.5); // whole turns; make it fractional below
            w.SetNow(w.Now + new GameTime(2));          // x.5 (internal, AD-21) — a slowed hero could descend at x.5
            w.Hero.NextTime = w.Now;
            Pos h = w.Hero.Pos;
            var free = new List<Pos>();
            foreach (Dir d in Dirs.All)
            {
                var q = new Pos(h.X + Dirs.Dx(d), h.Y + Dirs.Dy(d));
                if (Tiles.Passable(w.Floor.Grid[q]) && w.CreatureAt(q) == null && w.Floor.TrapAt(q) == null) free.Add(q);
            }
            Assert.IsTrue(free.Count >= 2, "two free cells next to the hero");
            Creature first = w.Get(s.Testing.Spawn("clodpup", 3, Side.Ally, free[0].X, free[0].Y).Id);
            Creature second = w.Get(s.Testing.Spawn("diverbug", 3, Side.Ally, free[1].X, free[1].Y).Id);
            GameTime arrival = w.Now;

            FloorTransition.Descend(w);

            Assert.AreEqual(from + 1, w.Floor.Number);
            Assert.AreEqual(new Pos(10, 19), w.Hero.Pos);
            Assert.AreEqual(new Pos(10, 18), first.Pos, "first ally");
            Assert.AreEqual(new Pos(10, 17), second.Pos, "second ally");
            Assert.AreEqual(arrival, w.Floor.ArrivalTime);
            Creature boss = QaGen.Wilds(w)[0];
            Assert.AreEqual(arrival + GameTime.FromTurns(1), boss.NextTime);
            Assert.IsFalse(arrival.IsWhole);
        }
    }
}
