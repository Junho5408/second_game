using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Bot
{
    /// <summary>
    /// Light companions of the Sim runs (AD-22): F-001 AC-03 (300 bot commands replay identically), F-025 AC-01/AC-02 on a
    /// few seeds, the runner's limits and <see cref="BalanceReport"/> arithmetic on hand-made results. The 900-run measurement
    /// is <c>BotSimTests</c> (Sim, Explicit).
    /// </summary>
    public class BotRunTests
    {
        private static ContentDb Db => TestContent.Db;

        private static readonly string[] Starters = { "sparknut", "puddlit", "frostbun" };

        // ---- F-001 AC-03 ----

        /// <summary>The first seed (1, 2, …) on which the bot plays at least <paramref name="count"/> commands with
        /// <paramref name="starter"/> (many bot runs end early on floor 1 — CONTENT §13 is not tuned yet), and those commands.</summary>
        private static uint LongSeed(RuleSet rules, string starter, int count, out IReadOnlyList<Command> commands)
        {
            for (uint seed = 1; seed <= 200; seed++)
            {
                commands = BotRunner.RecordCommands(Db, rules, seed, starter, count);
                if (commands.Count == count) return seed;
            }
            Assert.Fail("no seed in 1..200 lasts " + count + " bot commands with " + starter);
            commands = null;
            return 0;
        }

        [TestCase("sparknut")]
        [TestCase("frostbun")]
        public void F001_AC03_SameCommandsOnTwoNewRunsGiveTheSameWorld(string starter)
        {
            RuleSet rules = RuleSetFactory.CreateDefault();
            uint seed = LongSeed(rules, starter, 300, out IReadOnlyList<Command> commands);
            Assert.AreEqual(300, commands.Count);

            GameSession a = GameSession.NewRun(Db, seed, starter, rules);
            GameSession b = GameSession.NewRun(Db, seed, starter, rules);
            BotRunner.Replay(a, commands);
            BotRunner.Replay(b, commands);

            Assert.AreEqual(a.World.Now, b.World.Now);
            Assert.AreEqual(a.World.Floor.Number, b.World.Floor.Number);
            Assert.AreEqual(a.World.Creatures.Count, b.World.Creatures.Count);
            for (int i = 0; i < a.World.Creatures.Count; i++)
            {
                Creature x = a.World.Creatures[i], y = b.World.Creatures[i];
                Assert.AreEqual(x.Id, y.Id);
                Assert.AreEqual(x.Pos, y.Pos);
                Assert.AreEqual(x.Hp, y.Hp);
                Assert.AreEqual(x.Statuses.Count, y.Statuses.Count);
            }
            // Positions, HP, statuses, bag and identification are all in the fingerprint (WorldJson).
            Assert.AreEqual(a.Fingerprint(), b.Fingerprint());
            Assert.IsTrue(a.World.Now > GameTime.Zero, "premise: time passed");
        }

        [Test]
        public void F001_AC03_RecordedCommandsReproduceTheRecordingRun()
        {
            RuleSet rules = RuleSetFactory.CreateDefault();
            uint seed = LongSeed(rules, "puddlit", 301, out IReadOnlyList<Command> longer);
            var commands = new List<Command>();
            for (int i = 0; i < 300; i++) commands.Add(longer[i]);
            GameSession replay = GameSession.NewRun(Db, seed, "puddlit", rules);
            BotRunner.Replay(replay, commands);

            // Re-deciding on the replayed run gives the same next command as continuing the recording did.
            Assert.AreEqual(longer[300].ToString(), new ReferenceBot().Decide(replay).ToString());
        }

        // ---- F-025 AC-01 / AC-02 light ----

        [Test]
        public void F025_AC01_Light_OneSeedPerStarterEndsInsideTheLimits()
        {
            RuleSet rules = RuleSetFactory.CreateDefault();
            foreach (string starter in Starters)
            {
                BotRunResult r = BotRunner.Run(Db, rules, 11, starter);

                Assert.AreNotEqual(RunResult.None, r.Result, starter);
                Assert.IsTrue(r.EndTime <= GameTime.FromTurns(15000), starter);
                Assert.AreEqual(0, r.RejectedCommands, starter + ": every bot command is accepted (no NotSupported)");
                Assert.AreEqual(11u, r.Seed);
                Assert.AreEqual(starter, r.StarterId);
                Assert.GreaterOrEqual(r.FloorReached, 1);
                Assert.AreEqual(1, r.Fingerprints.Count);
                if (r.Result == RunResult.Defeat) Assert.IsNotNull(r.DeathFloor);
            }
        }

        [Test]
        public void F025_AC02_Light_TheSameSeedGivesTheSameResult()
        {
            RuleSet rules = RuleSetFactory.CreateDefault();
            BotRunResult a = BotRunner.Run(Db, rules, 5, "frostbun");
            BotRunResult b = BotRunner.Run(Db, RuleSetFactory.CreateDefault(), 5, "frostbun");

            Assert.AreEqual(a.Result, b.Result);
            Assert.AreEqual(a.FloorReached, b.FloorReached);
            Assert.AreEqual(a.EndTime, b.EndTime);
            Assert.AreEqual(a.CommandCount, b.CommandCount);
            CollectionAssert.AreEqual(a.Fingerprints, b.Fingerprints);
            CollectionAssert.AreEqual(a.FloorDurations, b.FloorDurations);
        }

        // ---- R-4: the Recorder's §13.1 inputs on real runs ----

        /// <summary>The first seed in 1..<paramref name="maxSeed"/> whose bot run with <paramref name="starter"/> matches.</summary>
        private static BotRunResult FirstRun(string starter, uint maxSeed, Func<BotRunResult, bool> match)
        {
            RuleSet rules = RuleSetFactory.CreateDefault();
            for (uint seed = 1; seed <= maxSeed; seed++)
            {
                BotRunResult r = BotRunner.Run(Db, rules, seed, starter);
                if (match(r)) return r;
            }
            Assert.Fail("no " + starter + " seed in 1.." + maxSeed + " matches");
            return null;
        }

        [Test]
        public void Recorder_AVictoryRun()
        {
            BotRunResult r = FirstRun("puddlit", 80, x => x.Result == RunResult.Victory);

            Assert.AreEqual(10, r.FloorReached);
            Assert.IsTrue(r.ReachedBoss1);
            Assert.IsTrue(r.Boss1Won);
            Assert.IsNotNull(r.Boss1EntryLevel);
            Assert.IsNotNull(r.Boss2EntryLevel);
            Assert.GreaterOrEqual(r.Boss2EntryLevel.Value, r.Boss1EntryLevel.Value);
            Assert.IsNotNull(r.Boss2EntryLight);
            Assert.AreEqual(8, r.FloorDurations.Count, "normal floors 1–4 and 6–9; the boss floors are not counted");
            for (int i = 0; i < r.FloorDurations.Count; i++) Assert.IsTrue(r.FloorDurations[i] > GameTime.Zero, "floor " + i);
            Assert.IsNull(r.DeathFloor);
            Assert.IsTrue(r.EndTime > GameTime.Zero);
        }

        [Test]
        public void Recorder_ADefeatRunPastFloorOne()
        {
            BotRunResult r = FirstRun("frostbun", 80, x => x.Result == RunResult.Defeat && x.FloorReached >= 2 && x.FloorReached <= 4);

            Assert.AreEqual(r.FloorReached, r.DeathFloor, "a bot never goes back up: it dies on the deepest floor");
            Assert.AreEqual(r.FloorReached - 1, r.FloorDurations.Count, "one duration per normal floor left behind");
            Assert.IsFalse(r.ReachedBoss1);
            Assert.IsFalse(r.Boss1Won);
            Assert.IsNull(r.Boss1EntryLevel);
            Assert.IsNull(r.Boss2EntryLevel);
            Assert.IsNull(r.Boss2EntryLight);
        }

        [Test]
        public void Recorder_AFloorOneDefeat()
        {
            BotRunResult r = FirstRun("sparknut", 40, x => x.Result == RunResult.Defeat && x.FloorReached == 1);

            Assert.AreEqual(1, r.DeathFloor);
            CollectionAssert.IsEmpty(r.FloorDurations);
        }

        [Test]
        public void Runner_LimitsStopTheRunWithoutAResult()
        {
            BotRunResult byTime = BotRunner.Run(Db, null, 1, "sparknut", maxTime: 0);
            Assert.AreEqual(RunResult.None, byTime.Result);
            Assert.AreEqual(0, byTime.CommandCount);

            BotRunResult byCommands = BotRunner.Run(Db, null, 1, "sparknut", maxCommands: 3);
            Assert.AreEqual(3, byCommands.CommandCount);

            Assert.Throws<ArgumentNullException>(() => BotRunner.Run(null, null, 1, "sparknut"));
            Assert.Throws<ArgumentOutOfRangeException>(() => BotRunner.Run(Db, null, 1, "sparknut", maxTime: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BotRunner.Run(Db, null, 1, "sparknut", maxCommands: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BotRunner.RecordCommands(Db, null, 1, "sparknut", -1));
        }

        [Test]
        public void Digest_IsStableFnv1a64()
        {
            Assert.AreEqual("cbf29ce484222325", BotRunner.Digest(string.Empty), "FNV-1a 64 offset basis");
            Assert.AreEqual(BotRunner.Digest("abc"), BotRunner.Digest("abc"));
            Assert.AreNotEqual(BotRunner.Digest("abc"), BotRunner.Digest("abd"));
        }

        // ---- BalanceReport arithmetic ----

        private static BotRunResult Result(string starter, RunResult result, int floor, int endTurns, int? deathFloor = null,
            int? boss1Level = null, int boss1Allies = 0, bool boss1Won = false, int? boss2Level = null, int boss2Allies = 0,
            int? boss2Light = null, bool lightZero = false, bool dimNoFruit = false, int[] floorTurns = null, int lightDim = 150)
        {
            var durations = new List<GameTime>();
            if (floorTurns != null)
            {
                for (int i = 0; i < floorTurns.Length; i++) durations.Add(GameTime.FromTurns(floorTurns[i]));
            }
            return new BotRunResult(1, starter, result, floor, GameTime.FromTurns(endTurns), 10, boss1Level, boss2Level, boss1Allies,
                boss2Allies, boss1Level.HasValue, boss1Won, lightZero, dimNoFruit, boss2Light, durations.AsReadOnly(), deathFloor,
                new List<string>().AsReadOnly(), 0, lightDim);
        }

        private static List<BotRunResult> Sample()
        {
            return new List<BotRunResult>
            {
                Result("sparknut", RunResult.Victory, 10, 3000, null, 7, 1, true, 13, 2, 200, false, true, new[] { 200, 300 }),
                Result("sparknut", RunResult.Defeat, 3, 700, 3, floorTurns: new[] { 250, 260 }),
                Result("puddlit", RunResult.Defeat, 6, 1500, 6, 6, 1, true, floorTurns: new[] { 300 }),
                Result("puddlit", RunResult.Defeat, 1, 100, 1, lightZero: true),
            };
        }

        [Test]
        public void BalanceReport_ComputesTheSection13Metrics()
        {
            BalanceSummary s = BalanceReport.Aggregate(Sample());

            Assert.AreEqual(4, s.Runs);
            Assert.AreEqual(4, s.Finished);
            CollectionAssert.AreEqual(new[] { "sparknut", "puddlit" }, s.Starters);
            Assert.AreEqual(250, s.Find("win_rate").ValueTenths, "1 of 4 = 25.0%");
            Assert.IsTrue(s.Find("win_rate").Pass);
            Assert.AreEqual(500, s.Find("win_rate:sparknut").ValueTenths);
            Assert.IsFalse(s.Find("win_rate:sparknut").Pass, "50% is outside 25% ± 10%p");
            Assert.AreEqual(0, s.Find("win_rate:puddlit").ValueTenths);
            Assert.AreEqual(500, s.Find("boss1_reach").ValueTenths, "2 of 4");
            Assert.AreEqual(1000, s.Find("boss1_win").ValueTenths);
            Assert.AreEqual(30000, s.Find("win_time_median").ValueTenths);
            Assert.AreEqual(2600, s.Find("floor_time_median").ValueTenths, "median of 200, 250, 260, 300, 300 turns");
            Assert.AreEqual(65, s.Find("boss1_level_median").ValueTenths, "median of 6 and 7 = 6.5");
            Assert.AreEqual(130, s.Find("boss2_level_median").ValueTenths);
            Assert.AreEqual(10, s.Find("boss1_allies_mean").ValueTenths);
            Assert.AreEqual(20, s.Find("boss2_allies_mean").ValueTenths);
            Assert.AreEqual(250, s.Find("light_zero_rate").ValueTenths);
            Assert.AreEqual(250, s.Find("dim_no_fruit_rate").ValueTenths);
            Assert.AreEqual("빛 ≤ 희미함 기준(150) + 열매 없음 차례가 있었던 런 비율", s.Find("dim_no_fruit_rate").Name,
                "the label shows the runs' lightDim (SPIRITDEPTHS-045), not a hard-coded 100");
            Assert.AreEqual(2000, s.Find("boss2_light_median").ValueTenths);
            Assert.AreEqual(333, s.Find("death_share:1").ValueTenths, "1 of 3 deaths");
            Assert.AreEqual(333, s.Find("death_share:3").ValueTenths);
            Assert.AreEqual(0, s.Find("death_share:2").ValueTenths);
            Assert.IsNull(s.Find("death_share:5"), "boss floors are not in the normal-floor table");
            Assert.IsNull(s.Find("death_share:10"));

            // Per starter (review 013 W-4): sparknut's one death is on floor 3, puddlit's two on floors 6 and 1.
            Assert.AreEqual(1000, s.Find("death_share:sparknut:3").ValueTenths);
            Assert.IsFalse(s.Find("death_share:sparknut:3").Pass);
            Assert.AreEqual(0, s.Find("death_share:sparknut:1").ValueTenths);
            Assert.AreEqual(500, s.Find("death_share:puddlit:1").ValueTenths);
            Assert.AreEqual(500, s.Find("death_share:puddlit:6").ValueTenths);
            Assert.AreEqual(0, s.Find("death_share:puddlit:2").ValueTenths);
            Assert.IsTrue(s.Find("death_share:puddlit:2").Pass);
            Assert.IsNull(s.Find("death_share:puddlit:5"));
            Assert.AreEqual(500, s.Find("floor1_death_gap").ValueTenths, "50% − 0%");
            Assert.IsFalse(s.Find("floor1_death_gap").Pass);

            // Verdicts against the §13.1 bounds.
            Assert.IsFalse(s.Find("boss1_reach").Pass, "50% < 75%");
            Assert.IsTrue(s.Find("boss1_win").Pass);
            Assert.IsTrue(s.Find("win_time_median").Pass);
            Assert.IsTrue(s.Find("floor_time_median").Pass);
            Assert.IsTrue(s.Find("boss1_level_median").Pass);
            Assert.IsTrue(s.Find("boss2_level_median").Pass);
            Assert.IsTrue(s.Find("boss1_allies_mean").Pass);
            Assert.IsTrue(s.Find("boss2_allies_mean").Pass);
            Assert.IsFalse(s.Find("light_zero_rate").Pass, "25% > 15%");
            Assert.IsTrue(s.Find("dim_no_fruit_rate").Pass);
            Assert.IsTrue(s.Find("boss2_light_median").Pass);
            Assert.IsFalse(s.Find("death_share:1").Pass, "33.3% > 25%");
            Assert.IsFalse(s.AllPass);
        }

        [Test]
        public void BalanceReport_UnmeasurableMetricsFail()
        {
            BalanceSummary s = BalanceReport.Aggregate(new List<BotRunResult> { Result("frostbun", RunResult.Defeat, 1, 50, 1) });

            BalanceMetric winTime = s.Find("win_time_median");
            Assert.IsNull(winTime.ValueTenths, "no victory → no median");
            Assert.IsFalse(winTime.Pass);
            Assert.AreEqual("—", winTime.ValueText);
            Assert.IsNull(s.Find("boss1_win").ValueTenths);
        }

        [Test]
        public void BalanceReport_AnUnfinishedRunCountsAgainstAllPass()
        {
            BalanceSummary s = BalanceReport.Aggregate(new List<BotRunResult> { Result("frostbun", RunResult.None, 1, 15000) });

            Assert.AreEqual(1, s.Runs);
            Assert.AreEqual(0, s.Finished);
            Assert.IsFalse(s.AllPass);
        }

        [Test]
        public void BalanceReport_MarkdownHasTheTable()
        {
            string md = BalanceReport.Aggregate(Sample()).ToMarkdown();

            StringAssert.StartsWith("## 밸런스 보고", md);
            StringAssert.Contains("| 지표 | 값 | 목표 | 판정 | 표본 |", md);
            StringAssert.Contains("| 기준 봇 승률(전체) | 25.0% | 20.0% ~ 40.0% | OK | 4 |", md);
            StringAssert.Contains("sparknut", md);
        }

        [Test]
        public void BalanceReport_RejectsNullAndEmpty()
        {
            Assert.Throws<ArgumentNullException>(() => BalanceReport.Aggregate(null));
            Assert.Throws<ArgumentException>(() => BalanceReport.Aggregate(new List<BotRunResult>()));
        }

        [Test]
        public void BalanceReport_DimLabelFollowsTheRunsLightDim()
        {
            BalanceSummary s = BalanceReport.Aggregate(new List<BotRunResult> { Result("frostbun", RunResult.Defeat, 1, 50, 1, lightDim: 120) });

            Assert.AreEqual("빛 ≤ 희미함 기준(120) + 열매 없음 차례가 있었던 런 비율", s.Find("dim_no_fruit_rate").Name);
            Assert.Throws<ArgumentException>(() => BalanceReport.Aggregate(new List<BotRunResult>
            {
                Result("frostbun", RunResult.Defeat, 1, 50, 1, lightDim: 150),
                Result("frostbun", RunResult.Defeat, 1, 50, 1, lightDim: 100),
            }), "one report = one dim threshold");
        }

        /// <summary>Review 045 R-2: <see cref="BotRunResult.LightDim"/> on the runner path — <c>BotRunner.Run</c> fills it from
        /// balance.lightDim (150 in the content; 120 in an edited copy), and the report label shows that value.</summary>
        [Test]
        public void BotRunner_FillsLightDimFromTheBalanceData_AndTheLabelShowsIt()
        {
            BotRunResult real = BotRunner.Run(Db, RuleSetFactory.CreateDefault(), 1, "sparknut", maxTime: 20);
            Assert.AreEqual(150, Db.Balance.Get("lightDim"), "premise: CONTENT §13.3 lightDim 150");
            Assert.AreEqual(150, real.LightDim);

            ContentDb edited = SpiritDepths.Tests.Gen.GenFixtures.DbWith("balance", "values.lightDim", "120");
            BotRunResult r = BotRunner.Run(edited, RuleSetFactory.CreateDefault(), 1, "sparknut", maxTime: 20);
            Assert.AreEqual(120, r.LightDim);
            StringAssert.Contains("(120)", BalanceReport.Aggregate(new[] { r }).Find("dim_no_fruit_rate").Name);
        }

        [Test]
        public void BalanceMetric_Formatting()
        {
            Assert.AreEqual("25.3", BalanceMetric.Format(253));
            Assert.AreEqual("0.0", BalanceMetric.Format(0));
            Assert.AreEqual("-1.5", BalanceMetric.Format(-15));
        }
    }
}
