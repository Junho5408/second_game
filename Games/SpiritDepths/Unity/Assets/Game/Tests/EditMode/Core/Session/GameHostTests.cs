using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Session
{
    /// <summary>
    /// IC-14a host skeleton with a fake persistence set explicitly after construction (AD-33: the installed persistence and
    /// the host's InstalledModules are not asserted — P10/P11 install them).
    /// </summary>
    public class GameHostTests
    {
        [Test]
        public void AD33_MarkInstalledTwiceThrows()
        {
            var h = new GameHost(SessionFixtures.Db, new MemorySaveStore(), SessionFixtures.Rules());

            h.MarkInstalled("test-module");

            CollectionAssert.Contains(h.InstalledModules, "test-module");
            Assert.Throws<InvalidOperationException>(() => h.MarkInstalled("test-module"));
            Assert.Throws<ArgumentNullException>(() => h.MarkInstalled(null));
        }

        [Test]
        public void IC14a_NewRunSavesAfterArrivalAndObserversSeeEveryStep()
        {
            var store = new MemorySaveStore();
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            var fake = new FakePersistence();
            h.Persistence = fake;
            var log = new List<string>();
            h.Observers.Add(new RecordingObserver("1", log));
            h.Observers.Add(new RecordingObserver("2", log));

            StepResult start = h.NewRun(5, "sparknut");

            Assert.IsNotNull(h.Session);
            Assert.AreEqual(1, store.RunWrites, "saved right after floor 1 arrival");
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);
            Assert.AreEqual(2, log.Count, "observers in order");
            StringAssert.StartsWith("1:", log[0]);
            StringAssert.StartsWith("2:", log[1]);
            Assert.AreEqual(EventKind.GuideTriggered, start.Events[start.Events.Count - 1].Kind, "observers may append");

            h.Submit(Command.Wait());
            Assert.AreEqual(1, store.RunWrites, "no save without a floor change");
            Assert.AreEqual(4, log.Count);
        }

        [Test]
        public void IC14a_FloorArrivalSavesAgain()
        {
            var store = new MemorySaveStore();
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3).Stairs(2, 2);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();
            GameHost h = GameHost.Attach(s, store);
            h.Persistence = new FakePersistence();

            h.Submit(Command.Descend());

            Assert.AreEqual(1, store.RunWrites);
            Assert.AreSame(s, h.Session);
            Assert.AreSame(s.World.Rules, h.Rules);
            Assert.AreSame(s.World.Content, h.Content);
        }

        [Test]
        public void IC14a_RunEndDeletesTheSaveRecordsAndSavesTheProfile()
        {
            var store = new MemorySaveStore();
            store.WriteRun("old");
            var b = SessionFixtures.SessionOnly(r => r.TimePhases.Add(new RecordingPhase("end", 100, null, (w, t) =>
                w.EndInDefeat(HpCause.Burn, null, null)))); // AD-35: the Session announces RunEnded
            b.Room(3, 3);
            b.Hero("sparknut", 1, 2, 2);
            GameHost h = GameHost.Attach(b.Build(), store);
            var fake = new FakePersistence();
            h.Persistence = fake;

            StepResult r = h.Submit(Command.Wait());

            Assert.AreEqual(SessionState.RunEnded, r.State);
            Assert.IsFalse(store.HasRun, "the save is deleted");
            CollectionAssert.Contains(fake.Calls, "runEnd:Defeat");
            Assert.AreEqual("그을음", fake.RecordedCause);
            Assert.AreEqual("profile:1", store.ReadProfile());
            Assert.AreEqual(SaveSlotStatus.None, h.SaveStatus);

            fake.Calls.Clear();
            h.Submit(Command.Wait()); // rejected (RunEnded): no second record
            CollectionAssert.DoesNotContain(fake.Calls, "runEnd:Defeat");
        }

        [Test]
        public void R028_NewRunOverAResumableSaveRecordsAnAbandon()
        {
            var store = new MemorySaveStore();
            store.WriteRun("saved");
            var fake = new FakePersistence();
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.Persistence = fake;
            fake.DecodedWorld = GameSession.NewRun(SessionFixtures.Db, 9, "frostbun", SessionFixtures.Rules()).World;
            h.RefreshSaveStatus(); // internal (AD-21): re-probe with the fake codec — P04 installs no persistence
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);
            fake.Calls.Clear();

            h.NewRun(1, "sparknut");

            CollectionAssert.AreEqual(new[] { "decode:saved", "abandon", "encodeProfile:1", "encode@0" }, fake.Calls);
            Assert.AreEqual("run@0", store.ReadRun());
            Assert.AreEqual(1, h.Profile.TotalRuns);
        }

        [Test]
        public void R028_NewRunOverAnIncompatibleSaveOnlyDeletesIt()
        {
            var store = new MemorySaveStore();
            store.WriteRun("bad");
            var fake = new FakePersistence();
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.Persistence = fake;
            h.RefreshSaveStatus(); // internal (AD-21), see above
            Assert.AreEqual(SaveSlotStatus.Incompatible, h.SaveStatus);

            h.NewRun(1, "sparknut");

            CollectionAssert.DoesNotContain(fake.Calls, "abandon");
            CollectionAssert.DoesNotContain(fake.Calls, "decode:bad");
            Assert.AreEqual("run@0", store.ReadRun());
            Assert.AreEqual(0, h.Profile.TotalRuns);
        }

        [Test]
        public void IC14a_DeleteSaveAndSaveNowWithoutARun()
        {
            var store = new MemorySaveStore();
            store.WriteRun("saved");
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.Persistence = new FakePersistence();

            h.SaveNow(); // no session: nothing happens
            Assert.AreEqual("saved", store.ReadRun());
            h.DeleteSave();
            Assert.IsFalse(store.HasRun);
            Assert.AreEqual(SaveSlotStatus.None, h.SaveStatus);
        }

        [Test]
        public void IC14a_ContinueRunKeepsTheSave()
        {
            var store = new MemorySaveStore();
            var fake = new FakePersistence();
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.Persistence = fake;

            LoadResult none = h.ContinueRun();
            Assert.IsFalse(none.Ok);
            Assert.AreEqual(LoadError.Corrupt, none.Error);

            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 2, 2);
            fake.DecodedWorld = b.BuildWithoutStart().World;
            store.WriteRun("saved");
            LoadResult r = h.ContinueRun();

            Assert.IsTrue(r.Ok);
            Assert.AreSame(fake.DecodedWorld, h.Session.World);
            Assert.AreEqual(SessionState.AwaitingCommand, h.Session.State, "started");
            Assert.AreEqual("saved", store.ReadRun(), "loading does not delete the save");
        }

        [Test]
        public void IC14a_SaveNowStopsTravelThenSaves()
        {
            var store = new MemorySaveStore();
            var b = SessionFixtures.SessionOnly();
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameHost h = GameHost.Attach(b.Build(), store);
            h.Persistence = new FakePersistence();
            h.Submit(Command.Travel(new Pos(9, 1)));
            Assert.AreEqual(SessionState.AutoActive, h.Session.State);

            h.SaveNow();

            Assert.AreEqual(SessionState.AwaitingCommand, h.Session.State);
            Assert.AreEqual("run@1", store.ReadRun());
            h.CloseRun();
            Assert.IsNull(h.Session);
            Assert.Throws<InvalidOperationException>(() => h.Submit(Command.Wait()));
        }

        [Test]
        public void IC14a_AttachUsesTheGivenProfileOrReadsTheStore()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();
            var p = new Profile();

            Assert.AreSame(p, GameHost.Attach(s, new MemorySaveStore(), p).Profile);
            Assert.IsNotNull(GameHost.Attach(s, new MemorySaveStore()).Profile);
        }

        [Test]
        public void IC14a_SettingsAndGuidesGoToTheProfile()
        {
            var store = new MemorySaveStore();
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.Persistence = new FakePersistence();

            h.UpdateSettings(new Settings(10, 20, true, false));
            h.SetGuidesEnabled(false);
            h.Profile.MarkGuideSeen("G02");
            h.ResetGuides();

            Assert.AreEqual(10, h.Profile.Settings.BgmVolume);
            Assert.AreEqual(20, h.Profile.Settings.SfxVolume);
            Assert.IsTrue(h.Profile.Settings.FastMoves);
            Assert.IsFalse(h.Profile.GuidesEnabled);
            CollectionAssert.IsEmpty(h.Profile.GuidesSeen);
            Assert.AreEqual("profile:0", store.ReadProfile());
            Assert.Throws<ArgumentNullException>(() => h.UpdateSettings(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Settings(101, 0, false, false));
        }

        [Test]
        public void IC19d_MarkRegionStorySeenRecordsOnceAndSaves()
        {
            var store = new MemorySaveStore();
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.Persistence = new FakePersistence();
            store.WriteProfile("before");
            Assert.IsTrue(h.MarkRegionStorySeen("moss"), "first time");
            Assert.AreEqual("profile:0", store.ReadProfile(), "the profile was written");
            store.WriteProfile("marker");
            Assert.IsFalse(h.MarkRegionStorySeen("moss"), "already recorded");
            Assert.IsFalse(h.MarkRegionStorySeen(null));
            Assert.AreEqual("marker", store.ReadProfile(), "no write when nothing changed");
            Assert.IsTrue(h.MarkRegionStorySeen("kiln"));
            CollectionAssert.AreEqual(new[] { "moss", "kiln" }, h.Profile.RegionStoriesSeen);
        }

        [Test]
        public void IC19d_ResetGuidesAlsoForgetsTheRegionStories()
        {
            var store = new MemorySaveStore();
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.Persistence = new FakePersistence();
            h.Profile.MarkGuideSeen("G01");
            h.MarkRegionStorySeen("moss");
            store.WriteProfile("before");
            h.ResetGuides();
            CollectionAssert.IsEmpty(h.Profile.GuidesSeen);
            CollectionAssert.IsEmpty(h.Profile.RegionStoriesSeen, "055 가이드 초기화");
            Assert.AreNotEqual("before", store.ReadProfile(), "saved");
        }

        [Test]
        public void IC19d_UpdateSettingsKeepsTheNewValues()
        {
            var store = new MemorySaveStore();
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.UpdateSettings(Settings.Default.WithHoldToWalk(false).WithZoomOffset(1).WithScreenFx(ScreenFxLevel.Weak).WithGrid(true));
            Assert.IsFalse(h.Profile.Settings.HoldToWalk);
            Assert.AreEqual(1, h.Profile.Settings.ZoomOffset);
            Assert.AreEqual(ScreenFxLevel.Weak, h.Profile.Settings.ScreenFx);
            Assert.IsTrue(h.Profile.Settings.Grid);
        }

        [Test]
        public void IC14a_ProfileKeepsTenRecentRunsAndOrderedGuides()
        {
            var p = new Profile();
            for (int i = 1; i <= 12; i++) p.AddRecent(new RunRecord(RunResult.Defeat, i, "sparknut", "sparknut", 1, "1", null, "그을음", (uint)i));
            p.MarkGuideSeen("G03");
            p.MarkGuideSeen("G01");
            Assert.IsFalse(p.MarkGuideSeen("G03"));

            Assert.AreEqual(10, p.Recent.Count, "DS-21: recent 10");
            Assert.AreEqual(12, p.Recent[0].Floor, "newest first");
            Assert.AreEqual(3, p.Recent[9].Floor);
            CollectionAssert.AreEqual(new[] { "G01", "G03" }, p.GuidesSeen);
            Assert.IsTrue(p.GuidesEnabled);
            Assert.AreEqual(80, p.Settings.BgmVolume, "DS-21 default volume");
            Assert.AreEqual(0, p.WinsOf("sparknut"));
            CollectionAssert.IsEmpty(p.Recent[0].AllySpeciesIds);
        }

        [Test]
        public void IC14a_MemorySaveStoreAndLoadResult()
        {
            var store = new MemorySaveStore();
            Assert.IsFalse(store.HasRun);
            Assert.IsNull(store.ReadRun());
            Assert.IsNull(store.ReadProfile());
            store.WriteRun("a");
            store.WriteRun("b");
            store.WriteProfile("p");
            Assert.AreEqual(2, store.RunWrites);
            Assert.AreEqual("b", store.ReadRun());
            Assert.AreEqual("p", store.ReadProfile());
            store.DeleteRun();
            Assert.IsFalse(store.HasRun);

            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 2, 2);
            World w = b.BuildWithoutStart().World;
            LoadResult ok = LoadResult.Success(w, 1);
            Assert.IsTrue(ok.Ok);
            Assert.AreSame(w, ok.World);
            Assert.AreEqual(LoadError.None, ok.Error);
            LoadResult bad = LoadResult.Failure(LoadError.Version, 2, "v2");
            Assert.IsFalse(bad.Ok);
            Assert.IsNull(bad.World);
            Assert.AreEqual(2, bad.FoundVersion);
            Assert.Throws<ArgumentNullException>(() => LoadResult.Success(null, 1));
            Assert.Throws<ArgumentException>(() => LoadResult.Failure(LoadError.None, 1, null));
        }

        // ---- review 012 W-3: a bad save never makes ContinueRun / NewRun throw ----

        /// <summary>A codec that throws from DecodeRun (fault injection through the public Persistence seam) or returns a
        /// world chosen by the test; RecordAbandon may throw to show that only the load path is guarded.</summary>
        private sealed class FaultyPersistence : IRunPersistence
        {
            internal Exception DecodeThrows { get; set; }
            internal World Decoded { get; set; }
            internal bool AbandonThrows { get; set; }
            internal int Abandons { get; private set; }

            public SaveSlotStatus Probe(string runJson) => string.IsNullOrEmpty(runJson) ? SaveSlotStatus.None : SaveSlotStatus.Resumable;

            public string EncodeRun(World w) => "run@" + w.Now;

            public LoadResult DecodeRun(string runJson, SpiritDepths.Core.Content.ContentDb db, RuleSet rules)
            {
                if (DecodeThrows != null) throw DecodeThrows;
                return LoadResult.Success(Decoded, 1);
            }

            public Profile DecodeProfile(string json) => new Profile();

            public string EncodeProfile(Profile p) => "profile:" + p.TotalRuns;

            public void RecordRunEnd(Profile p, World w)
            {
            }

            public void RecordAbandon(Profile p, World savedWorld)
            {
                if (AbandonThrows) throw new InvalidOperationException("record bug");
                Abandons++;
            }
        }

        private static GameHost FaultyHost(MemorySaveStore store, FaultyPersistence fake)
        {
            store.WriteRun("saved");
            var h = new GameHost(SessionFixtures.Db, store, SessionFixtures.Rules());
            h.Persistence = fake;
            h.RefreshSaveStatus(); // internal (AD-21): re-probe with the fake codec
            return h;
        }

        /// <summary>A world the decoder would reject but a buggy codec could hand over: the hero acts before now, so
        /// <see cref="GameSession.Start"/> throws.</summary>
        private static World FailsAtStart()
        {
            ScenarioBuilder b = SessionFixtures.SessionOnly().Room(3, 3).Time(5);
            b.Hero("sparknut", 1, 2, 2);
            World w = b.BuildWithoutStart().World;
            w.Hero.NextTime = GameTime.Zero;
            Assert.Throws<InvalidOperationException>(() => GameSession.FromWorld(w).Start(), "premise: Start throws");
            return w;
        }

        [Test]
        public void W3_ContinueRunTurnsADecodeExceptionIntoCorrupt()
        {
            foreach (Exception e in new Exception[] { new OutOfMemoryException("huge grid"), new NullReferenceException("codec bug"), new InvalidOperationException("x") })
            {
                var store = new MemorySaveStore();
                GameHost h = FaultyHost(store, new FaultyPersistence { DecodeThrows = e });

                LoadResult r = h.ContinueRun();

                Assert.AreEqual(LoadError.Corrupt, r.Error, e.GetType().Name);
                StringAssert.Contains(e.Message, r.Message);
                Assert.IsNull(h.Session);
                Assert.IsTrue(store.HasRun, "the save stays for DeleteSave");
            }
        }

        [Test]
        public void W3_ContinueRunTurnsAStartFailureIntoCorrupt()
        {
            var store = new MemorySaveStore();
            GameHost h = FaultyHost(store, new FaultyPersistence { Decoded = FailsAtStart() });

            LoadResult r = h.ContinueRun();

            Assert.AreEqual(LoadError.Corrupt, r.Error);
            Assert.IsNull(r.World);
            Assert.IsNull(h.Session, "no half-started session");
            Assert.IsTrue(store.HasRun);
        }

        [Test]
        public void W3_NewRunDropsASaveThatCannotBeDecoded()
        {
            var store = new MemorySaveStore();
            var fake = new FaultyPersistence { DecodeThrows = new OutOfMemoryException("huge grid") };
            GameHost h = FaultyHost(store, fake);

            h.NewRun(1, "sparknut");

            Assert.AreEqual(0, fake.Abandons, "an unreadable save is not recorded (R-028)");
            Assert.AreEqual(0, h.Profile.TotalRuns);
            Assert.IsNotNull(h.Session);
            Assert.AreEqual("run@0", store.ReadRun(), "the new run replaced it");
        }

        [Test]
        public void W3_OnlyTheLoadPathIsGuarded()
        {
            var store = new MemorySaveStore();
            var fake = new FaultyPersistence { Decoded = GameSession.NewRun(SessionFixtures.Db, 9, "frostbun", SessionFixtures.Rules()).World, AbandonThrows = true };
            GameHost h = FaultyHost(store, fake);

            Assert.Throws<InvalidOperationException>(() => h.NewRun(1, "sparknut"), "a failing record is a bug, not a bad save");
        }

        // ---- SPIRITDEPTHS-040 (review 012 W-6 / W-9): ContinueRun resumes only a run in progress with a near hero turn ----

        [Test]
        public void W9_ContinueRunRefusesAFinishedRunAndNewRunDoesNotRecordIt()
        {
            foreach (RunResult result in new[] { RunResult.Victory, RunResult.Defeat })
            {
                World ended = GameSession.NewRun(SessionFixtures.Db, 9, "frostbun", SessionFixtures.Rules()).World;
                ended.Run.Result = result;
                var store = new MemorySaveStore();
                var fake = new FaultyPersistence { Decoded = ended };
                GameHost h = FaultyHost(store, fake);

                LoadResult r = h.ContinueRun();

                Assert.AreEqual(LoadError.Corrupt, r.Error, result.ToString());
                StringAssert.Contains("already over", r.Message);
                Assert.IsNull(h.Session, result + ": no session");
                Assert.IsTrue(store.HasRun, result + ": the save stays for DeleteSave");

                h.NewRun(1, "sparknut");
                Assert.AreEqual(0, fake.Abandons, result + ": a finished run is not an abandon");
            }
        }

        [Test]
        public void W6_ContinueRunRefusesAHeroDueTooFarAheadOrTooLongForcedToWait()
        {
            ScenarioBuilder b = SessionFixtures.SessionOnly().Room(3, 3);
            b.Hero("sparknut", 1, 2, 2);
            World late = b.BuildWithoutStart().World;
            late.Hero.NextTime = late.Now + GameTime.FromTurns(GameHost.MaxResumeDelayTurns) + new GameTime(1);
            StringAssert.Contains("turns after now", GameHost.ResumeProblem(late));

            ScenarioBuilder d = SessionFixtures.SessionOnly().Room(3, 3);
            d.Hero("sparknut", 1, 2, 2).Status("dazed", GameHost.MaxResumeForcedWaits + 1);
            World dazed = d.BuildWithoutStart().World;
            StringAssert.Contains("forced waits", GameHost.ResumeProblem(dazed));

            foreach (World w in new[] { late, dazed })
            {
                var store = new MemorySaveStore();
                GameHost h = FaultyHost(store, new FaultyPersistence { Decoded = w });
                LoadResult r = h.ContinueRun();
                Assert.AreEqual(LoadError.Corrupt, r.Error, r.Message);
                Assert.IsNull(h.Session);
                Assert.IsTrue(store.HasRun);
            }

            ScenarioBuilder ok = SessionFixtures.SessionOnly().Room(3, 3);
            ok.Hero("sparknut", 1, 2, 2).Status("dazed", GameHost.MaxResumeForcedWaits);
            World atLimit = ok.BuildWithoutStart().World;
            atLimit.Hero.NextTime = atLimit.Now + GameTime.FromTurns(GameHost.MaxResumeDelayTurns);
            Assert.IsNull(GameHost.ResumeProblem(atLimit), "both limits themselves are resumable");
        }

        [Test]
        public void IC14a_NullPersistenceSavesNothing()
        {
            var p = new NullRunPersistence();

            Assert.AreEqual(SaveSlotStatus.None, p.Probe(null));
            Assert.AreEqual(SaveSlotStatus.None, p.Probe("{}"));
            Assert.IsNull(p.EncodeRun(null));
            Assert.IsNull(p.EncodeProfile(new Profile()));
            Assert.IsNotNull(p.DecodeProfile(null));
            Assert.AreEqual(LoadError.Corrupt, p.DecodeRun("{}", SessionFixtures.Db, null).Error);
        }
    }
}
