using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Qa.Qa012;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 012 records / profile (R-027, R-028, DS-21, F-001 AC-05·07·10, F-019 AC-03·05·09·10) on real runs through
    /// <see cref="GameHost"/>, each step checked in a fresh host on the same store (the profile file is what persists).
    /// "Starters unlocked": the design has no unlocks (GAME_DESIGN 범위 밖 "영구 메타 성장(해금…)") — every starter can start a
    /// run on a fresh profile and the profile lists all three in winsByStarter.
    /// </summary>
    public sealed class Qa012RecordTests
    {
        /// <summary>Light 0 and HP 1, then Wait until the light-out tick (time 5) ends the run: defeat "빛이 꺼짐".</summary>
        private static StepResult DieOfDarkness(GameHost h)
        {
            World w = h.Session.World;
            w.SetLight(0);
            w.Hero.Hp = 1;
            StepResult r = null;
            for (int i = 0; i < 12 && !w.Run.Ended; i++) r = h.Submit(Command.Wait());
            Assert.AreEqual(RunResult.Defeat, w.Run.Result, "premise: defeat");
            return r;
        }

        [Test]
        public void Records_AbandonDefeatVictory_PersistAcrossHosts()
        {
            var store = new MemorySaveStore();

            // Host 1: a run reaching floor 3 with an ally, closed to the title (saved on each arrival).
            var h1 = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(0, h1.Profile.TotalRuns);
            h1.NewRun(5, "sparknut");
            DescendNow(h1);
            DescendNow(h1);
            World w1 = h1.Session.World;
            Assert.AreEqual(3, w1.Floor.Number);
            Pos? cell = FreeNeighbour(w1, w1.Hero.Pos);
            w1.AddCreature(new CreatureInit("clodpup", 2, Side.Ally, cell.Value, w1.Now));
            h1.SaveNow();
            h1.CloseRun();
            Assert.AreEqual(0, h1.Profile.TotalRuns, "closing records nothing");

            // Host 2: "new run" over the resumable save → abandon (floor 3, the ally), then a defeat on floor 1.
            var h2 = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Resumable, h2.SaveStatus);
            h2.NewRun(6, "puddlit");
            Assert.AreEqual(1, h2.Profile.TotalRuns);
            RunRecord abandon = h2.Profile.Recent[0];
            Assert.AreEqual(RunResult.Abandon, abandon.Result);
            Assert.AreEqual(3, abandon.Floor);
            Assert.AreEqual("sparknut", abandon.StarterId);
            Assert.AreEqual("sparknut", abandon.HeroSpeciesId);
            Assert.AreEqual(5u, abandon.Seed);
            Assert.IsNull(abandon.Cause);
            CollectionAssert.AreEqual(new[] { "clodpup" }, abandon.AllySpeciesIds.ToArray());
            Assert.AreEqual(3, h2.Profile.BestFloor);
            Assert.AreEqual(0, h2.Profile.Wins);
            Assert.IsTrue(store.HasRun, "the new run is saved");
            Assert.AreEqual(6u, SaveCodec.Decode(store.ReadRun(), Db, DefaultRules).World.Run.Seed);

            DieOfDarkness(h2);
            Assert.IsFalse(store.HasRun, "no save after defeat");
            Assert.AreEqual(2, h2.Profile.TotalRuns);
            RunRecord defeat = h2.Profile.Recent[0];
            Assert.AreEqual(RunResult.Defeat, defeat.Result);
            Assert.AreEqual(1, defeat.Floor);
            Assert.AreEqual("빛이 꺼짐", defeat.Cause);
            Assert.AreEqual("puddlit", defeat.HeroSpeciesId);
            Assert.AreEqual(3, h2.Profile.BestFloor, "best floor stays 3 after a floor-1 defeat (F-001 AC-10)");

            // Host 3 sees both records from the file; no save.
            var h3 = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.None, h3.SaveStatus);
            Assert.AreEqual(2, h3.Profile.TotalRuns);
            CollectionAssert.AreEqual(new[] { RunResult.Defeat, RunResult.Abandon }, h3.Profile.Recent.Select(r => r.Result).ToArray());

            // A victory on the real floor 10 attached to the same store (the profile is read from the file).
            ScenarioBuilder b = FromNewRun(9, "frostbun", 10);
            b.FindFirst("bellcrab").Phase(2).Hp(1).Hunting(10, 9);
            b.MoveHero(10, 9);
            b.Roll(1, 100);
            GameHost h4 = GameHost.Attach(b.Build(), store);
            Assert.AreEqual(2, h4.Profile.TotalRuns, "Attach reads the profile");
            h4.SaveNow();
            h4.Submit(Command.Move(Dir.N));
            Assert.AreEqual(RunResult.Victory, h4.Session.World.Run.Result);
            Assert.IsFalse(store.HasRun);

            // Host 5: everything persisted.
            Profile p = new GameHost(Db, store, DefaultRules).Profile;
            Assert.AreEqual(3, p.TotalRuns);
            Assert.AreEqual(1, p.Wins);
            Assert.AreEqual(0, p.WinsOf("sparknut"));
            Assert.AreEqual(0, p.WinsOf("puddlit"));
            Assert.AreEqual(1, p.WinsOf("frostbun"));
            Assert.AreEqual(10, p.BestFloor);
            CollectionAssert.AreEqual(new[] { RunResult.Victory, RunResult.Defeat, RunResult.Abandon }, p.Recent.Select(r => r.Result).ToArray());
            RunRecord win = p.Recent[0];
            Assert.AreEqual(10, win.Floor);
            Assert.AreEqual("frostbun", win.StarterId);
            Assert.AreEqual(9u, win.Seed);
            Assert.IsNull(win.Cause);
            StringAssert.Contains("\"winsByStarter\":[[\"sparknut\",0],[\"puddlit\",0],[\"frostbun\",1]]", store.ReadProfile());
        }

        /// <summary>F-019 AC-09 on a boss floor: the abandon of a run saved mid-fight on floor 5 records floor 5, the hero's
        /// species / level and the ally; the profile survives the deleted save (AC-05).</summary>
        [Test]
        public void Abandon_OfAMidBossFightSave_RecordsFloor5()
        {
            var store = new MemorySaveStore();
            store.WriteRun(Qa012CorruptSaveTests.BaseSave());
            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);
            World saved = SaveCodec.Decode(store.ReadRun(), Db, DefaultRules).World;

            h.NewRun(1, "sparknut");

            RunRecord r = h.Profile.Recent[0];
            Assert.AreEqual(RunResult.Abandon, r.Result);
            Assert.AreEqual(5, r.Floor);
            Assert.AreEqual(saved.Hero.SpeciesId, r.HeroSpeciesId);
            Assert.AreEqual(saved.Hero.Level, r.HeroLevel);
            Assert.AreEqual(saved.Now.ToString(), r.Time);
            CollectionAssert.AreEqual(new[] { "frostcap" }, r.AllySpeciesIds.ToArray());
            Assert.AreEqual(5, h.Profile.BestFloor);
            Assert.AreEqual(5, new GameHost(Db, store, DefaultRules).Profile.BestFloor, "persisted");
        }

        /// <summary>No unlock gate: each starter starts a run on a fresh profile; a fresh profile file lists the three starters
        /// in starter order with 0 wins (DS-21).</summary>
        [Test]
        public void Starters_AllAvailableOnAFreshProfile()
        {
            Assert.AreEqual(3, Db.Starters.Count);
            foreach (SpeciesDef starter in Db.Starters)
            {
                var store = new MemorySaveStore();
                var h = new GameHost(Db, store, DefaultRules);
                StepResult r = h.NewRun(1, starter.Id);
                Assert.IsTrue(r.Accepted, starter.Id);
                Assert.AreEqual(starter.Id, h.Session.World.Hero.SpeciesId);
                Assert.AreEqual(starter.Id, h.Session.World.Run.StarterId);
                Assert.IsTrue(store.HasRun, starter.Id + " saved on arrival");
            }
            string fresh = ProfileCodec.Encode(new Profile());
            StringAssert.Contains("\"winsByStarter\":[[\"sparknut\",0],[\"puddlit\",0],[\"frostbun\",0]]", fresh);
            CollectionAssert.AreEqual(new[] { "sparknut", "puddlit", "frostbun" }, Db.Starters.Select(s => s.Id).ToArray());
        }

        /// <summary>R-028 / DS-21: twelve recorded runs over fresh hosts keep the ten newest, newest first; totals count all.</summary>
        [Test]
        public void Recent_KeepsTenNewestAcrossHosts()
        {
            var store = new MemorySaveStore();
            for (uint seed = 1; seed <= 12; seed++)
            {
                var h = new GameHost(Db, store, DefaultRules);
                h.NewRun(seed, "frostbun");
                DieOfDarkness(h);
            }
            Profile p = new GameHost(Db, store, DefaultRules).Profile;
            Assert.AreEqual(12, p.TotalRuns);
            Assert.AreEqual(10, p.Recent.Count);
            CollectionAssert.AreEqual(Enumerable.Range(3, 10).Reverse().Select(i => (uint)i).ToArray(), p.Recent.Select(r => r.Seed).ToArray());
        }

        /// <summary>DS-21: an unreadable profile file → a new profile (no exception); the next record overwrites the file with
        /// a valid one. F-019 AC-10: deleting an incompatible save leaves the profile untouched.</summary>
        [TestCase("garbage")]
        [TestCase("{\"profileVersion\":2}")]
        [TestCase("{\"profileVersion\":1,\"totalRuns\":-4}")]
        [TestCase("{\"profileVersion\":1}")]
        public void UnreadableProfile_StartsFreshAndIsRewritten(string profile)
        {
            var store = new MemorySaveStore();
            store.WriteProfile(profile);
            store.WriteRun("{\"saveVersion\":2,\"world\":{}}");
            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(0, h.Profile.TotalRuns);
            Assert.AreEqual(SaveSlotStatus.Incompatible, h.SaveStatus);
            h.DeleteSave();
            Assert.AreEqual(profile, store.ReadProfile(), "no record for an incompatible save");

            h.NewRun(2, "sparknut");
            DieOfDarkness(h);
            Profile reread = new GameHost(Db, store, DefaultRules).Profile;
            Assert.AreEqual(1, reread.TotalRuns);
            Assert.AreEqual(RunResult.Defeat, reread.Recent[0].Result);
        }
    }
}
