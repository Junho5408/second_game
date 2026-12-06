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
    /// <summary>Run end / abandon through <see cref="GameHost"/> with the P10 persistence: save deleted, records written to the
    /// profile file (F-001 AC-05·07, F-019 AC-03·09).</summary>
    public class RunEndRecordTests
    {
        /// <summary>F-001 AC-05: defeat → no save, total runs +1, wins unchanged, then RunEnded rejections.</summary>
        [Test]
        public void F001_AC05_DefeatDeletesTheSaveAndCountsTheRun()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hunting(1, 1).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();
            var store = new MemorySaveStore();
            var h = GameHost.Attach(s, store);
            h.SaveNow();
            Assert.IsTrue(store.HasRun);
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);

            StepResult r = h.Submit(Command.Wait());

            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual("흙강아지 · 기본 공격", s.World.Run.DeathCause);
            Assert.IsFalse(store.HasRun, "no save after defeat (F-019 AC-03)");
            Assert.AreEqual(SaveSlotStatus.None, h.SaveStatus);
            Assert.AreEqual(1, h.Profile.TotalRuns);
            Assert.AreEqual(0, h.Profile.Wins);
            Assert.AreEqual(RunResult.Defeat, h.Profile.Recent[0].Result);
            Assert.AreEqual(1, Of<RunEndedEvent>(r.Events).Count);
            Profile stored = ProfileCodec.Decode(store.ReadProfile());
            Assert.AreEqual(1, stored.TotalRuns, "profile file written");
            Assert.AreEqual(RejectReason.RunEnded, h.Submit(Command.Move(Dir.E)).Reject);

            h.SaveNow();
            Assert.IsFalse(store.HasRun, "an ended run is never saved");
        }

        /// <summary>F-001 AC-07: floor 10, bellcrab HP 1 (phase 2), hero's basic attack hits → victory, wins +1, the starter's wins
        /// +1, no save.</summary>
        [Test]
        public void F001_AC07_VictoryCountsTheWinAndDeletesTheSave()
        {
            var b = Builder().Room(15, 12).Floor(10);
            b.Hero("sparknut", 1, 10, 8);
            b.Put("bellcrab", 1, Side.Wild, 10, 7).Phase(2).Hp(1).Hunting(10, 8);
            b.Roll(1, 100);
            GameSession s = b.Build();
            var store = new MemorySaveStore();
            store.WriteProfile(ProfileCodec.Encode(new Profile()));
            var h = GameHost.Attach(s, store);
            h.SaveNow();
            Assert.IsTrue(store.HasRun);

            h.Submit(Command.Move(Dir.N));

            Assert.AreEqual(RunResult.Victory, s.World.Run.Result);
            Assert.IsFalse(store.HasRun, "no save after victory (F-019 AC-03)");
            Assert.AreEqual(1, h.Profile.Wins);
            Assert.AreEqual(1, h.Profile.WinsOf("sparknut"));
            Assert.AreEqual(1, h.Profile.TotalRuns);
            Assert.AreEqual(10, h.Profile.BestFloor);
            Profile stored = ProfileCodec.Decode(store.ReadProfile());
            Assert.AreEqual(1, stored.Wins);
            Assert.AreEqual(1, stored.WinsOf("sparknut"));
            Assert.AreEqual(RunResult.Victory, stored.Recent[0].Result);
        }

        /// <summary>F-019 AC-09: a run saved on floor 3, then "new run" confirmed → total +1, recent "abandon" at floor 3, best floor
        /// 3, wins unchanged; the new run starts on floor 1 and is saved.</summary>
        [Test]
        public void F019_AC09_NewRunOverASaveRecordsAnAbandon()
        {
            var b = Builder().Room(6, 6).Floor(3).Seed(21);
            b.Hero("puddlit", 5, 1, 1);
            b.Put("clodpup", 2, Side.Ally, 2, 1);
            GameSession old = b.Build();
            var store = new MemorySaveStore();
            var profile = new Profile { Wins = 1 };
            store.WriteProfile(ProfileCodec.Encode(profile));
            GameHost.Attach(old, store).SaveNow();

            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);
            h.NewRun(4, "sparknut");

            Assert.AreEqual(1, h.Profile.TotalRuns);
            Assert.AreEqual(1, h.Profile.Wins);
            Assert.AreEqual(3, h.Profile.BestFloor);
            RunRecord r = h.Profile.Recent[0];
            Assert.AreEqual(RunResult.Abandon, r.Result);
            Assert.AreEqual(3, r.Floor);
            Assert.AreEqual("puddlit", r.HeroSpeciesId);
            Assert.AreEqual(5, r.HeroLevel);
            Assert.AreEqual(21u, r.Seed);
            CollectionAssert.AreEqual(new[] { "clodpup" }, r.AllySpeciesIds);
            Assert.AreEqual(1, ProfileCodec.Decode(store.ReadProfile()).TotalRuns, "profile file written");

            Assert.AreEqual(1, h.Session.World.Floor.Number);
            Assert.AreEqual(4u, h.Session.World.Run.Seed);
            Assert.IsTrue(store.HasRun, "the new run is saved on arrival");
            LoadResult saved = SaveCodec.Decode(store.ReadRun(), Db, DefaultRules);
            Assert.AreEqual(4u, saved.World.Run.Seed);
        }

        /// <summary>F-001 AC-10 through the host: floor 3 defeat, then floor 2 defeat → best floor 3.</summary>
        [Test]
        public void F001_AC10_BestFloorAcrossHostRuns()
        {
            var store = new MemorySaveStore();
            foreach (int floor in new[] { 3, 2 })
            {
                var b = Builder().Room(5, 5).Floor(floor);
                b.Hero("sparknut", 1, 1, 1).Hp(1);
                b.Put("clodpup", 1, Side.Wild, 2, 1).Hunting(1, 1).Moves();
                b.Roll(1, 100);
                GameHost h = GameHost.Attach(b.Build(), store);
                h.Submit(Command.Wait());
            }
            Profile p = new GameHost(Db, store, DefaultRules).Profile;
            Assert.AreEqual(2, p.TotalRuns);
            Assert.AreEqual(3, p.BestFloor);
            Assert.AreEqual(0, p.Wins);
        }
    }
}
