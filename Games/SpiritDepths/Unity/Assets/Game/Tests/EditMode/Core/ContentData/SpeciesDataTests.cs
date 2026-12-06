using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>species.json against CONTENT §2 / §2.1 / §10 (every column) and the R-005 "자주 쓰는 값".</summary>
    public class SpeciesDataTests
    {
        // CONTENT §2 row: id, name, element, stage, evolvesTo, HP, +HP, ATK, +ATK, DEF, +DEF, AGI, +AGI, fast, flee (0 = "—"), §2.1 learnset
        [TestCase("sparknut", "불씨톨", "fire", "first", "hearthtail", 24, 4.0, 7, 1.5, 5, 0.9, 6, 0.6, false, 0, "1 spark_flick, 3 cinder_nip, 5 hearth_glow")]
        [TestCase("hearthtail", "화롯다람쥐", "fire", "second", null, 24, 4.5, 8, 1.8, 5, 1.1, 7, 0.7, false, 0, "9 ash_wave, 11 boulder_ram, 13 bonfire_lance")]
        [TestCase("puddlit", "퐁당이", "water", "first", "wellfawn", 23, 4.5, 6, 1.3, 5, 1.1, 5, 0.5, false, 0, "1 splash_shot, 3 drench, 5 spring_mend")]
        [TestCase("wellfawn", "샘사슴", "water", "second", null, 27, 5.0, 7, 1.5, 6, 1.3, 6, 0.6, false, 0, "9 ripple_ring, 11 quake_stomp, 13 geyser")]
        [TestCase("frostbun", "서리토", "ice", "first", "iciclehare", 25, 5.0, 5, 1.2, 5, 1.2, 4, 0.5, false, 0, "1 frost_flick, 3 frost_snare, 5 warmth_steal")]
        [TestCase("iciclehare", "고드름토끼", "ice", "second", null, 26, 5.0, 6, 1.4, 6, 1.4, 5, 0.6, false, 0, "9 hail_burst, 11 geyser, 13 snow_quilt")]
        [TestCase("clodpup", "흙강아지", "earth", "first", "cairnhound", 22, 4.5, 6, 1.3, 6, 1.3, 4, 0.4, false, 0, "1 mud_toss, 4 clay_shell, 6 sludge_snare")]
        [TestCase("cairnhound", "돌무지견", "earth", "second", null, 27, 5.0, 8, 1.6, 7, 1.5, 5, 0.5, false, 0, "9 quake_stomp, 12 boulder_ram")]
        [TestCase("staticfluff", "찌릿솜", "electric", "first", "stormjelly", 16, 3.5, 6, 1.4, 4, 0.9, 8, 0.8, true, 25, "1 zap_shot, 4 static_tap, 6 quick_current")]
        [TestCase("stormjelly", "우레해파리", "electric", "second", null, 20, 4.0, 7, 1.7, 5, 1.0, 9, 0.9, true, 25, "9 bolt_line, 12 crackle_ring")]
        [TestCase("frostcap", "서리갓", "ice", "single", null, 18, 4.0, 5, 1.2, 5, 1.0, 3, 0.4, false, 0, "1 frost_flick, 2 snow_lull, 5 warmth_steal, 9 snow_quilt, 11 hail_burst")]
        [TestCase("diverbug", "물방개", "water", "single", null, 15, 3.5, 6, 1.3, 6, 1.1, 6, 0.6, false, 0, "1 splash_shot, 4 drench, 7 ripple_ring, 11 geyser")]
        [TestCase("foxfire", "도깨비불", "fire", "single", null, 14, 3.5, 8, 1.6, 3, 0.8, 9, 0.8, true, 25, "1 spark_flick, 1 cinder_nip, 8 ash_wave, 11 bonfire_lance")]
        [TestCase("flickfinch", "번쩍깃새", "electric", "single", null, 15, 3.5, 7, 1.5, 4, 0.9, 10, 0.9, true, 0, "1 zap_shot, 7 quick_current, 8 bolt_line, 11 crackle_ring")]
        public void Content2_SpeciesRow(string id, string name, string element, string stage, string evolvesTo,
            int hp, double gHp, int atk, double gAtk, int def, double gDef, int agi, double gAgi, bool fast, int flee, string learnset)
        {
            SpeciesDef s = TestContent.Db.Species(id);
            Assert.AreEqual(name, s.Name);
            Assert.AreEqual(element, s.ElementId);
            Assert.AreEqual(stage, s.Stage.ToString().ToLowerInvariant());
            Assert.AreEqual(evolvesTo, s.EvolvesToId);
            Assert.AreEqual(hp, s.Base.Hp, "HP");
            Assert.AreEqual(atk, s.Base.Atk, "ATK");
            Assert.AreEqual(def, s.Base.Def, "DEF");
            Assert.AreEqual(agi, s.Base.Agi, "AGI");
            Assert.AreEqual(Tenths(gHp), s.Growth.HpTenths, "+HP");
            Assert.AreEqual(Tenths(gAtk), s.Growth.AtkTenths, "+ATK");
            Assert.AreEqual(Tenths(gDef), s.Growth.DefTenths, "+DEF");
            Assert.AreEqual(Tenths(gAgi), s.Growth.AgiTenths, "+AGI");
            Assert.AreEqual(fast, s.Fast, "이동");
            Assert.AreEqual(flee == 0 ? (int?)null : flee, s.FleeThresholdPct, "도망 임계");
            Assert.IsTrue(s.Recruitable, "영입");
            Assert.AreEqual(learnset, ContentDataFormat.Learnset(s.Learnset));
            Assert.AreEqual(0, s.BossPhases.Count);
            Assert.IsNull(s.BossScriptId);
        }

        [Test]
        public void Content2_FileOrderAndStarters()
        {
            var ids = new List<string>();
            foreach (SpeciesDef s in TestContent.Db.SpeciesList) ids.Add(s.Id);
            CollectionAssert.AreEqual(new[]
            {
                "sparknut", "hearthtail", "puddlit", "wellfawn", "frostbun", "iciclehare", "clodpup", "cairnhound",
                "staticfluff", "stormjelly", "frostcap", "diverbug", "foxfire", "flickfinch", "moundmother", "bellcrab",
            }, ids);

            var starters = new List<string>();
            foreach (SpeciesDef s in TestContent.Db.Starters) starters.Add(s.Id);
            CollectionAssert.AreEqual(new[] { "sparknut", "puddlit", "frostbun" }, starters);
            int starterCount = 0, bossCount = 0;
            foreach (SpeciesDef s in TestContent.Db.SpeciesList)
            {
                if (s.IsStarter) starterCount++;
                if (s.Stage == SpeciesStage.Boss) bossCount++;
            }
            Assert.AreEqual(3, starterCount);
            Assert.AreEqual(2, bossCount);
        }

        [TestCase("hearthtail", "sparknut")]
        [TestCase("wellfawn", "puddlit")]
        [TestCase("iciclehare", "frostbun")]
        [TestCase("cairnhound", "clodpup")]
        [TestCase("stormjelly", "staticfluff")]
        public void Content2_EvolvesFrom(string second, string first)
        {
            Assert.AreEqual(first, TestContent.Db.Species(second).EvolvesFromId);
            Assert.AreEqual(7, TestContent.Db.Progression.EvolveLevel, "진화 레벨은 모두 7");
        }

        [Test]
        public void Content10_1_MoundmotherBoss()
        {
            SpeciesDef s = TestContent.Db.Species("moundmother");
            Assert.AreEqual("둔덕어미", s.Name);
            Assert.AreEqual(SpeciesStage.Boss, s.Stage);
            Assert.AreEqual("earth", s.ElementId);
            AssertStats(s, 180, 13, 13, 3);
            Assert.AreEqual(0, s.Growth.HpTenths + s.Growth.AtkTenths + s.Growth.DefTenths + s.Growth.AgiTenths);
            Assert.IsFalse(s.Fast);
            Assert.IsNull(s.FleeThresholdPct);
            Assert.IsFalse(s.Recruitable);
            Assert.IsFalse(s.IsStarter);
            Assert.IsNull(s.EvolvesToId);
            Assert.AreEqual(0, s.Learnset.Count);
            Assert.AreEqual(8, s.BossDisplayLevel);
            Assert.AreEqual("moundmother", s.BossScriptId);
            Assert.AreEqual(2, s.BossPhases.Count);
            AssertPhase(s.BossPhases[0], "earth", 100, "mud_toss", "sludge_snare", "mound_quake");
            AssertPhase(s.BossPhases[1], "earth", 100, "mud_toss", "sludge_snare", "mound_quake", "burrow_call");
        }

        [Test]
        public void Content10_2_BellcrabBoss()
        {
            SpeciesDef s = TestContent.Db.Species("bellcrab");
            Assert.AreEqual("벼락종게", s.Name);
            Assert.AreEqual(SpeciesStage.Boss, s.Stage);
            Assert.AreEqual("electric", s.ElementId);
            AssertStats(s, 360, 36, 20, 7);
            Assert.AreEqual(0, s.Growth.HpTenths + s.Growth.AtkTenths + s.Growth.DefTenths + s.Growth.AgiTenths);
            Assert.IsFalse(s.Fast);
            Assert.IsNull(s.FleeThresholdPct);
            Assert.IsFalse(s.Recruitable);
            Assert.IsFalse(s.IsStarter);
            Assert.AreEqual(0, s.Learnset.Count);
            Assert.AreEqual(15, s.BossDisplayLevel);
            Assert.AreEqual("bellcrab", s.BossScriptId);
            Assert.AreEqual(2, s.BossPhases.Count);
            AssertPhase(s.BossPhases[0], "electric", 100, "zap_shot", "static_tap", "bell_storm");
            AssertPhase(s.BossPhases[1], "fire", 120, "molten_rain", "ash_wave", "cinder_nip");
            // §10.2: phase 2 ATK × 1.2 → 43 (ATK 36, SPIRITDEPTHS-043)
            Assert.AreEqual(43, s.Base.Atk * s.BossPhases[1].AtkPct / 100);
        }

        /// <summary>
        /// FEATURE_SPECS 공통 표기 "자주 쓰는 값" (R-005 steps 1–2 applied to the real data): starters Lv1 and wild Lv1,
        /// plus the R-005 example (wild clodpup Lv5 = the §10.1 burrow_call summon: HP 30, ATK 7, DEF 11, AGI 5).
        /// </summary>
        [TestCase("sparknut", 1, false, 24, 7, 5, 6)]
        [TestCase("puddlit", 1, false, 23, 6, 5, 5)]
        [TestCase("frostbun", 1, false, 25, 5, 5, 4)]
        [TestCase("clodpup", 1, true, 16, 4, 6, 4)]
        [TestCase("frostcap", 1, true, 13, 3, 5, 3)]
        [TestCase("diverbug", 1, true, 11, 4, 6, 6)]
        [TestCase("clodpup", 5, true, 30, 7, 11, 5)]
        public void R005_FrequentValues(string id, int level, bool wild, int hp, int atk, int def, int agi)
        {
            SpeciesDef s = TestContent.Db.Species(id);
            BalanceDef b = TestContent.Db.Balance;
            int lHp = LevelValue(s.Base.Hp, s.Growth.HpTenths, level);
            int lAtk = LevelValue(s.Base.Atk, s.Growth.AtkTenths, level);
            int lDef = LevelValue(s.Base.Def, s.Growth.DefTenths, level);
            int lAgi = LevelValue(s.Base.Agi, s.Growth.AgiTenths, level);
            if (wild)
            {
                lHp = lHp * b.Get("wildHpPct") / 100;
                lAtk = lAtk * b.Get("wildAtkPct") / 100;
            }
            Assert.AreEqual(new[] { hp, atk, def, agi }, new[] { lHp, lAtk, lDef, lAgi });
        }

        [Test]
        public void R005_ExampleClodpupLv5BeforeWildModifier()
        {
            // R-005 example: floor(22 + 4.5 × 4) = 40, floor(6 + 1.3 × 4) = 11.
            SpeciesDef s = TestContent.Db.Species("clodpup");
            Assert.AreEqual(40, LevelValue(s.Base.Hp, s.Growth.HpTenths, 5));
            Assert.AreEqual(11, LevelValue(s.Base.Atk, s.Growth.AtkTenths, 5));
        }

        /// <summary>R-005 step 1: floor(base + growth × (Lv − 1)), growth in tenths (AD-15).</summary>
        private static int LevelValue(int @base, int growthTenths, int level) => (@base * 10 + growthTenths * (level - 1)) / 10;

        private static int Tenths(double value) => (int)Math.Round(value * 10, MidpointRounding.AwayFromZero);

        private static void AssertStats(SpeciesDef s, int hp, int atk, int def, int agi)
        {
            Assert.AreEqual(new[] { hp, atk, def, agi }, new[] { s.Base.Hp, s.Base.Atk, s.Base.Def, s.Base.Agi }, s.Id);
        }

        private static void AssertPhase(BossPhaseDef p, string element, int atkPct, params string[] moves)
        {
            Assert.AreEqual(element, p.ElementId);
            Assert.AreEqual(atkPct, p.AtkPct);
            CollectionAssert.AreEqual(moves, p.Moves);
        }
    }
}
