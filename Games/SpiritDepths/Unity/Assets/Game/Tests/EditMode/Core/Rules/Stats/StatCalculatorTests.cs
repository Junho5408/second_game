using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Stats
{
    public class StatCalculatorTests
    {
        private static int[] All(World w, Creature c) => new[]
        {
            StatCalculator.Get(w, c, StatKind.Hp), StatCalculator.Get(w, c, StatKind.Atk),
            StatCalculator.Get(w, c, StatKind.Def), StatCalculator.Get(w, c, StatKind.Agi),
        };

        [Test]
        public void R005_ExampleClodpupLv5Wild()
        {
            // R-005 example: HP floor(22+4.5×4)=40 → 30, ATK floor(6+1.3×4)=11 → 7, DEF 11, AGI 5.
            World w = StatsFixtures.MakeWorld();
            Creature c = StatsFixtures.Put(w, "clodpup", 5, Side.Wild);
            SpeciesDef s = w.Content.Species("clodpup");
            Assert.AreEqual(40, StatCalculator.LevelValue(s, StatKind.Hp, 5));
            Assert.AreEqual(11, StatCalculator.LevelValue(s, StatKind.Atk, 5));
            CollectionAssert.AreEqual(new[] { 30, 7, 11, 5 }, All(w, c));
            Assert.AreEqual(30, c.MaxHp);
            Assert.AreEqual(30, c.Hp);
        }

        [TestCase("sparknut", Side.Hero, 20, 7, 4, 6)]
        [TestCase("puddlit", Side.Hero, 23, 6, 5, 5)]
        [TestCase("frostbun", Side.Hero, 25, 5, 6, 4)]
        [TestCase("clodpup", Side.Wild, 16, 4, 6, 4)]
        [TestCase("frostcap", Side.Wild, 13, 3, 5, 3)]
        [TestCase("diverbug", Side.Wild, 11, 4, 6, 6)]
        public void CommonValues_Lv1Stats(string species, Side side, int hp, int atk, int def, int agi)
        {
            // FEATURE_SPECS 공통 표기 "자주 쓰는 값" (R-005, CONTENT §2): starters as hero, the three wilds with the wild correction.
            World w = StatsFixtures.MakeWorld();
            Creature c = StatsFixtures.Put(w, species, 1, side);
            CollectionAssert.AreEqual(new[] { hp, atk, def, agi }, All(w, c));
        }

        [Test]
        public void R005_Stage2_WildCorrectionSkipsAlliesAndBosses()
        {
            World w = StatsFixtures.MakeWorld();
            Creature ally = StatsFixtures.Put(w, "clodpup", 1, Side.Ally);
            CollectionAssert.AreEqual(new[] { 22, 6, 6, 4 }, All(w, ally), "ally: no wild correction");
            Creature boss = StatsFixtures.Put(w, "moundmother", 7, Side.Wild, 2, 2);
            // Boss: base values regardless of level, no correction (둔덕어미 180·13·13·3).
            CollectionAssert.AreEqual(new[] { 180, 13, 13, 3 }, All(w, boss));
            Assert.AreEqual(180, StatCalculator.LevelValue(w.Content.Species("moundmother"), StatKind.Hp, 7));
        }

        [Test]
        public void R005_Stage3_PermanentBonusAfterWildCorrection()
        {
            World w = StatsFixtures.MakeWorld();
            Creature c = StatsFixtures.Put(w, "clodpup", 1, Side.Wild);
            c.PermHp = 5;
            c.PermAtk = 2;
            c.PermDef = 1;
            // HP 22 → 16 (×75%) → +5 = 21; ATK 6 → 4 (×70%) → +2 = 6; DEF 6 + 1 = 7.
            CollectionAssert.AreEqual(new[] { 21, 6, 7, 4 }, All(w, c));
            Assert.AreEqual(21, StatCalculator.BaseBeforeModifiers(w, c, StatKind.Hp));
        }

        [Test]
        public void R005_StatOverrideReplacesStages1To3Only()
        {
            // Stats(50, ·, ·, ·) with a +3 HP knot source: the override replaces stages 1–3, stage 4 still applies.
            World w = StatsFixtures.MakeWorld(new FakeStatSource(RuleOrder.Knot, StatStage.Knot, StatKind.Hp, 3));
            Creature c = StatsFixtures.Put(w, "clodpup", 1, Side.Wild);
            c.Override = new StatOverride(50, null, null, null);
            Assert.AreEqual(50, StatCalculator.BaseBeforeModifiers(w, c, StatKind.Hp));
            Assert.AreEqual(53, StatCalculator.Get(w, c, StatKind.Hp));
            Assert.AreEqual(4, StatCalculator.Get(w, c, StatKind.Atk), "null = not overridden");
        }

        [Test]
        public void AD18_StatusMultipliersAreMultipliedThenFlooredOnce()
        {
            // ATK 11 × 130% × 120% = 17.16 → 17 (flooring after each would give floor(floor(14.3) × 1.2) = 16).
            World w = StatsFixtures.MakeWorld(
                new FakeStatSource(RuleOrder.StatusMul, StatStage.StatusMul, StatKind.Atk, 130),
                new FakeStatSource(RuleOrder.BossPhaseMul, StatStage.StatusMul, StatKind.Atk, 120));
            Creature c = StatsFixtures.Put(w, "clodpup", 1, Side.Wild);
            c.Override = new StatOverride(null, 11, null, null);
            Assert.AreEqual(17, StatCalculator.Get(w, c, StatKind.Atk));
        }

        [Test]
        public void R005_Stage6_MinimumZeroAfterTerrainAndStatusAdds()
        {
            // AGI 3 + terrain 3 − 4 (soaked) = 2; without the terrain bonus 3 − 4 → 0 (minimum 0), then × 150% stays 0.
            var terrain = new FakeStatSource(RuleOrder.Terrain, StatStage.Terrain, StatKind.Agi, 3);
            var soaked = new FakeStatSource(RuleOrder.StatusAdd, StatStage.StatusAdd, StatKind.Agi, -4);
            var mul = new FakeStatSource(RuleOrder.StatusMul, StatStage.StatusMul, StatKind.Agi, 150);
            World with = StatsFixtures.MakeWorld(terrain, soaked);
            Creature a = StatsFixtures.Put(with, "frostcap", 1, Side.Wild);
            Assert.AreEqual(2, StatCalculator.Get(with, a, StatKind.Agi));
            World without = StatsFixtures.MakeWorld(soaked, mul);
            Creature b = StatsFixtures.Put(without, "frostcap", 1, Side.Wild);
            Assert.AreEqual(0, StatCalculator.Get(without, b, StatKind.Agi));
        }

        [Test]
        public void R005_StagesApplyInStageOrderNotRegistrationOrder()
        {
            // Registered as mul, add, knot: result = (DEF 6 + 3 knot − 1 add) × 150% = 12. Multiplying first would give 9 + 2 = 11.
            World w = StatsFixtures.MakeWorld(
                new FakeStatSource(RuleOrder.StatusMul, StatStage.StatusMul, StatKind.Def, 150),
                new FakeStatSource(RuleOrder.StatusAdd, StatStage.StatusAdd, StatKind.Def, -1),
                new FakeStatSource(RuleOrder.Knot, StatStage.Knot, StatKind.Def, 3));
            Creature c = StatsFixtures.Put(w, "clodpup", 1, Side.Ally);
            Assert.AreEqual(12, StatCalculator.Get(w, c, StatKind.Def));
            Assert.AreEqual(6, StatCalculator.BaseBeforeModifiers(w, c, StatKind.Def));
        }

        [Test]
        public void R005_Stage5_TerrainSourceWaterAgi()
        {
            // R-003/R-005: a water-element creature on shallow water gets AGI +3 (puddlit 5 → 8); off the water 5.
            // (F-003 AC-08's movement and burn removal are P04.)
            World w = StatsFixtures.MakeWorld(new TerrainStatSource());
            w.Floor.Grid.SetTile(new Pos(2, 2), Tile.Water);
            Creature p = StatsFixtures.Put(w, "puddlit", 1, Side.Hero, 1, 1);
            Assert.AreEqual(5, StatCalculator.Get(w, p, StatKind.Agi));
            p.Pos = new Pos(2, 2);
            Assert.AreEqual(8, StatCalculator.Get(w, p, StatKind.Agi));
            Creature fire = StatsFixtures.Put(w, "sparknut", 1, Side.Ally, 3, 3);
            w.Floor.Grid.SetTile(new Pos(3, 3), Tile.Water);
            Assert.AreEqual(6, StatCalculator.Get(w, fire, StatKind.Agi), "not water element");
            Assert.AreEqual(23, StatCalculator.Get(w, p, StatKind.Hp), "terrain only touches AGI");
            var source = new TerrainStatSource();
            Assert.AreEqual(RuleOrder.Terrain, source.Order);
            Assert.AreEqual(StatStage.Terrain, source.Stage);
            Assert.AreEqual(100, source.PercentFor(w, p, StatKind.Agi));
        }

        [Test]
        public void R005_MaxHpIsAlwaysComputed()
        {
            World w = StatsFixtures.MakeWorld();
            Creature c = StatsFixtures.Put(w, "sparknut", 1, Side.Hero);
            Assert.AreEqual(20, c.MaxHp);
            c.Level = 2; // floor(20 + 4.0) = 24
            Assert.AreEqual(24, c.MaxHp);
            Assert.AreEqual(24, StatCalculator.Get(w, c, StatKind.Hp));
            c.PermHp = 3;
            Assert.AreEqual(27, c.MaxHp);
        }

        [TestCase(1, 22)]
        [TestCase(2, 26)]   // 22 + 4.5 = 26.5 → 26
        [TestCase(3, 31)]   // 22 + 9.0 = 31
        [TestCase(20, 107)] // 22 + 4.5 × 19 = 107.5 → 107
        public void R005_Stage1_LevelValueFloorsTenths(int level, int expectedHp)
        {
            Assert.AreEqual(expectedHp, StatCalculator.LevelValue(StatsFixtures.Db.Species("clodpup"), StatKind.Hp, level));
        }
    }
}
