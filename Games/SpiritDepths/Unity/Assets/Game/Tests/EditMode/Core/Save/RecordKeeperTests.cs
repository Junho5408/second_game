using System;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Save.SaveFixtures;

namespace SpiritDepths.Tests.Save
{
    /// <summary>R-027 / R-028 record keeping (DS-21) on worlds that ended (or were abandoned) — no host involved.</summary>
    public class RecordKeeperTests
    {
        /// <summary>F-001 AC-05 world: hero sparknut HP 1 next to a hunting clodpup with only the basic attack → Wait → defeat.</summary>
        private static GameSession Defeated(int floor)
        {
            var b = Builder().Room(5, 5).Floor(floor).Seed(31);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hunting(1, 1).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            return s;
        }

        [Test]
        public void R027_DefeatRecord()
        {
            GameSession s = Defeated(3);
            var p = new Profile();
            RecordKeeper.OnRunEnd(p, s.World);
            Assert.AreEqual(1, p.TotalRuns);
            Assert.AreEqual(0, p.Wins);
            Assert.AreEqual(0, p.WinsOf("sparknut"));
            Assert.AreEqual(3, p.BestFloor);
            RunRecord r = p.Recent[0];
            Assert.AreEqual(RunResult.Defeat, r.Result);
            Assert.AreEqual(3, r.Floor);
            Assert.AreEqual("sparknut", r.StarterId);
            Assert.AreEqual("sparknut", r.HeroSpeciesId);
            Assert.AreEqual(1, r.HeroLevel);
            Assert.AreEqual(s.World.Now.ToString(), r.Time);
            Assert.AreEqual("흙강아지 · 기본 공격", r.Cause);
            Assert.AreEqual(31u, r.Seed);
            CollectionAssert.IsEmpty(r.AllySpeciesIds);
        }

        /// <summary>F-001 AC-10: best floor = the highest floor reached over the runs (floor 3 defeat, then floor 2 → 3).</summary>
        [Test]
        public void F001_AC10_BestFloorIsTheMaximum()
        {
            var p = new Profile();
            RecordKeeper.OnRunEnd(p, Defeated(3).World);
            RecordKeeper.OnRunEnd(p, Defeated(2).World);
            Assert.AreEqual(3, p.BestFloor);
            Assert.AreEqual(2, p.TotalRuns);
            Assert.AreEqual(2, p.Recent[0].Floor, "newest first");
            Assert.AreEqual(3, p.Recent[1].Floor);
        }

        [Test]
        public void R027_VictoryCountsTheWinAndTheStartersWin()
        {
            var b = Builder().Room(15, 12).Floor(10).Starter("frostbun");
            b.Hero("frostbun", 1, 10, 8);
            b.Put("clodpup", 1, Side.Ally, 9, 8);
            b.Put("bellcrab", 1, Side.Wild, 10, 7).Phase(2).Hp(1).Hunting(10, 8);
            b.Roll(1, 100);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.N));
            Assert.AreEqual(RunResult.Victory, s.World.Run.Result);

            var p = new Profile();
            p.SetWins("frostbun", 4);
            RecordKeeper.OnRunEnd(p, s.World);
            Assert.AreEqual(1, p.Wins);
            Assert.AreEqual(5, p.WinsOf("frostbun"));
            Assert.AreEqual(0, p.WinsOf("sparknut"));
            RunRecord r = p.Recent[0];
            Assert.AreEqual(RunResult.Victory, r.Result);
            Assert.AreEqual(10, r.Floor);
            Assert.IsNull(r.Cause);
            CollectionAssert.AreEqual(new[] { "clodpup" }, r.AllySpeciesIds, "last allies (R-027)");
        }

        /// <summary>R-028 / F-019 AC-09: abandon = total +1, "abandon" at the floor reached, best floor, wins unchanged; the allies are
        /// the saved party in recruit order.</summary>
        [Test]
        public void R028_AbandonRecord()
        {
            var b = Builder().Room(6, 6).Floor(3).Seed(9);
            b.Hero("puddlit", 4, 1, 1);
            b.Put("frostcap", 2, Side.Ally, 2, 1);
            b.Put("clodpup", 1, Side.Ally, 3, 1);
            GameSession s = b.Build();
            var p = new Profile { Wins = 2 };
            RecordKeeper.OnAbandon(p, s.World);
            Assert.AreEqual(1, p.TotalRuns);
            Assert.AreEqual(2, p.Wins);
            Assert.AreEqual(3, p.BestFloor);
            RunRecord r = p.Recent[0];
            Assert.AreEqual(RunResult.Abandon, r.Result);
            Assert.AreEqual(3, r.Floor);
            Assert.AreEqual("puddlit", r.HeroSpeciesId);
            Assert.AreEqual(4, r.HeroLevel);
            Assert.IsNull(r.Cause);
            Assert.AreEqual(9u, r.Seed);
            CollectionAssert.AreEqual(new[] { "frostcap", "clodpup" }, r.AllySpeciesIds);
        }

        // ---- review 012 R-3: the record names the current (evolved) hero, not the starter (DS-21 example) ----

        [Test]
        public void R3_DefeatRecordOfAnEvolvedHero()
        {
            var b = Builder().Room(5, 5).Floor(4).Starter("sparknut");
            b.Hero("hearthtail", 14, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hunting(1, 1).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);

            var p = new Profile();
            RecordKeeper.OnRunEnd(p, s.World);

            RunRecord r = p.Recent[0];
            Assert.AreEqual("sparknut", r.StarterId);
            Assert.AreEqual("hearthtail", r.HeroSpeciesId);
            Assert.AreEqual(14, r.HeroLevel);
        }

        [Test]
        public void R3_AbandonRecordOfAnEvolvedHero()
        {
            var b = Builder().Room(5, 5).Floor(4).Starter("sparknut");
            b.Hero("hearthtail", 14, 1, 1);
            GameSession s = b.Build();

            var p = new Profile();
            RecordKeeper.OnAbandon(p, Reload(s.World)); // as GameHost.NewRun: the decoded save

            RunRecord r = p.Recent[0];
            Assert.AreEqual("sparknut", r.StarterId);
            Assert.AreEqual("hearthtail", r.HeroSpeciesId);
            Assert.AreEqual(14, r.HeroLevel);
        }

        // ---- review 012 R-4: allies and floor sources ----

        [Test]
        public void R4_AbandonAlliesFollowRecruitOrderNotIdOrder()
        {
            var b = Builder().Room(6, 6).Floor(2);
            b.Hero("puddlit", 4, 1, 1);
            PutSpec first = b.Put("frostcap", 2, Side.Ally, 2, 1);
            PutSpec second = b.Put("clodpup", 1, Side.Ally, 3, 1);
            GameSession s = b.Build();
            // Recruit order ≠ Id order: #second was recruited first (internal API, AD-21 — the builder adds allies in Id order).
            s.World.RestoreParty(s.World.Hero.Id, new[] { second.Id, first.Id });

            var p = new Profile();
            RecordKeeper.OnAbandon(p, Reload(s.World)); // the saved world keeps the recruit order (IC-14b step 8)

            CollectionAssert.AreEqual(new[] { "clodpup", "frostcap" }, p.Recent[0].AllySpeciesIds);
        }

        /// <summary>The run-end allies are <c>Run.FinalAllySpeciesIds</c> (the party at the moment the run ended, R-027), not
        /// the live party. Built with the internal API (AD-21): a real run end makes both equal or leaves the live party empty.</summary>
        [Test]
        public void R4_RunEndAlliesComeFromFinalAlliesNotTheLiveParty()
        {
            var b = Builder().Room(6, 6).Floor(3);
            b.Hero("sparknut", 2, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 2, 1);
            World w = b.Build().World;
            w.Run.Result = RunResult.Defeat;
            w.Run.DeathCause = "그을음";
            w.Run.SetFinalAllies(new[] { "frostcap", "diverbug" });

            var p = new Profile();
            RecordKeeper.OnRunEnd(p, w);

            CollectionAssert.AreEqual(new[] { "frostcap", "diverbug" }, p.Recent[0].AllySpeciesIds);
        }

        /// <summary>Floor reached = max(Run.MaxFloorReached, Floor.Number), both sides (internal API, AD-21: in play the two
        /// only differ transiently).</summary>
        [TestCase(5, 3, 5)]
        [TestCase(1, 3, 3)]
        public void R4_FloorReachedIsTheLargerOfMaxFloorAndTheCurrentFloor(int maxFloor, int floor, int expected)
        {
            var b = Builder().Room(4, 4).Floor(floor);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;
            w.Run.MaxFloorReached = maxFloor;
            w.Run.Result = RunResult.Defeat;

            var p = new Profile();
            RecordKeeper.OnRunEnd(p, w);
            RecordKeeper.OnAbandon(p, w);

            Assert.AreEqual(expected, p.Recent[0].Floor, "abandon");
            Assert.AreEqual(expected, p.Recent[1].Floor, "run end");
            Assert.AreEqual(expected, p.BestFloor);
        }

        [Test]
        public void R028_RecentKeepsTenNewestFirst()
        {
            var p = new Profile();
            for (int i = 1; i <= 12; i++) RecordKeeper.OnRunEnd(p, Defeated(i % 2 + 1).World);
            Assert.AreEqual(12, p.TotalRuns);
            Assert.AreEqual(Profile.RecentCapacity, p.Recent.Count);
        }

        [Test]
        public void R027_RunThatHasNotEndedIsRejected()
        {
            var b = Builder().Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            var p = new Profile();
            Assert.Throws<InvalidOperationException>(() => RecordKeeper.OnRunEnd(p, s.World));
            Assert.AreEqual(0, p.TotalRuns);
            Assert.Throws<ArgumentNullException>(() => RecordKeeper.OnRunEnd(null, s.World));
            Assert.Throws<ArgumentNullException>(() => RecordKeeper.OnAbandon(p, null));
        }
    }
}
