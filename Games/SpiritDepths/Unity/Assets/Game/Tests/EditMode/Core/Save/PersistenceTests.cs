using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Save.SaveFixtures;

namespace SpiritDepths.Tests.Save
{
    /// <summary>P10 host install (IC-14a, AD-33) and the run save through <see cref="GameHost"/> (R-028, F-019).</summary>
    public class PersistenceTests
    {
        private const string StoredProfile =
            "{\"profileVersion\":1,\"totalRuns\":5,\"wins\":2,\"winsByStarter\":[[\"sparknut\",1],[\"puddlit\",0],[\"frostbun\",1]]," +
            "\"bestFloor\":7,\"recent\":[{\"result\":\"defeat\",\"floor\":7,\"starter\":\"puddlit\",\"hero\":\"puddlit\",\"level\":9," +
            "\"time\":\"1200.5\",\"allies\":[\"clodpup\"],\"cause\":\"그을음\",\"seed\":77}],\"guidesSeen\":[\"G01\"],\"guidesEnabled\":false," +
            "\"settings\":{\"bgmVolume\":30,\"sfxVolume\":60,\"fastMoves\":true,\"fullscreen\":true}}";

        private static void AssertStoredProfile(Profile p, string tag)
        {
            Assert.AreEqual(5, p.TotalRuns, tag);
            Assert.AreEqual(2, p.Wins, tag);
            Assert.AreEqual(1, p.WinsOf("sparknut"), tag);
            Assert.AreEqual(1, p.WinsOf("frostbun"), tag);
            Assert.AreEqual(7, p.BestFloor, tag);
            Assert.AreEqual(1, p.Recent.Count, tag);
            Assert.AreEqual("1200.5", p.Recent[0].Time, tag);
            CollectionAssert.AreEqual(new[] { "G01" }, p.GuidesSeen, tag);
            Assert.IsFalse(p.GuidesEnabled, tag);
            Assert.AreEqual(30, p.Settings.BgmVolume, tag);
        }

        // ---- install (AD-33, W2-06) ----

        [Test]
        public void AD33_HostInstallsPersistence()
        {
            var h = new GameHost(Db, new MemorySaveStore(), DefaultRules);
            CollectionAssert.Contains(h.InstalledModules, "persistence");
            Assert.IsTrue(h.Persistence is RunPersistence, "installed persistence: " + h.Persistence.GetType().Name);
        }

        [Test]
        public void W2_06_StoredProfileIsReadByTheConstructorAndByAttach()
        {
            var store = new MemorySaveStore();
            store.WriteProfile(StoredProfile);

            AssertStoredProfile(new GameHost(Db, store, DefaultRules).Profile, "constructor");

            ScenarioBuilder b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            GameHost attached = GameHost.Attach(s, store);
            CollectionAssert.Contains(attached.InstalledModules, "persistence");
            AssertStoredProfile(attached.Profile, "Attach");
        }

        [Test]
        public void W3_06_EmptyStoreHasNoSave()
        {
            var h = new GameHost(Db, new MemorySaveStore(), DefaultRules);
            Assert.AreEqual(SaveSlotStatus.None, h.SaveStatus);
            var p = new RunPersistence();
            Assert.AreEqual(SaveSlotStatus.None, p.Probe(null));
            Assert.AreEqual(SaveSlotStatus.None, p.Probe(""));
        }

        [Test]
        public void R028_ProbeReadsOnlyTheHeader()
        {
            var p = new RunPersistence();
            Assert.AreEqual(SaveSlotStatus.Resumable, p.Probe(SaveCodec.Encode(Rich())));
            Assert.AreEqual(SaveSlotStatus.Incompatible, p.Probe("{\"saveVersion\":2,\"world\":{}}"));
            Assert.AreEqual(SaveSlotStatus.Incompatible, p.Probe("garbage"));
            Assert.AreEqual(SaveSlotStatus.Incompatible, p.Probe("{\"world\":{}}"));
            Assert.AreEqual(SaveSlotStatus.Resumable, p.Probe("{\"saveVersion\":1,\"world\":{}}"), "a broken v1 body fails at ContinueRun");
        }

        [Test]
        public void R028_BrokenV1SaveFailsToContinueAndIsDroppedWithoutARecordByNewRun()
        {
            var store = new MemorySaveStore();
            store.WriteRun(RemovedSave(Rich(), "light"));
            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);
            LoadResult r = h.ContinueRun();
            Assert.AreEqual(LoadError.Corrupt, r.Error);
            Assert.IsNull(h.Session);

            h.NewRun(1, "sparknut");
            Assert.AreEqual(0, h.Profile.TotalRuns, "an unreadable run is not recorded");
            Assert.AreEqual(1, h.Session.World.Floor.Number);
        }

        /// <summary>Review 012 R-2: the reviewer's probes on a real save — each returns Corrupt from ContinueRun (no throw, no
        /// session) so the title can offer "삭제" (F-019 AC-07).</summary>
        [TestCase("creatures[0].next", "-100")]
        [TestCase("creatures[0].x", "-3")]
        [TestCase("floor.number", "99")]
        public void R2_InvariantBreakingSaveIsCorruptThroughTheHost(string path, string raw)
        {
            var store = new MemorySaveStore();
            new GameHost(Db, store, DefaultRules).NewRun(11, "puddlit");
            store.WriteRun(SpiritDepths.Tests.Support.JsonEdit.Set(store.ReadRun(), "world." + path, raw));
            var h = new GameHost(Db, store, DefaultRules);

            LoadResult r = h.ContinueRun();

            Assert.AreEqual(LoadError.Corrupt, r.Error, r.Message);
            Assert.IsNull(h.Session);
            Assert.IsTrue(store.HasRun, "kept until the player deletes it");
        }

        /// <summary>
        /// Review 012 R-6 (reviewer probe X-1): a hasted hero focuses a sleeping wild, recruits it with a ribbon and releases
        /// it — the step ends at 0.5 with the focus on the gone #2 (FocusPhase releases it only at the next whole time). That
        /// world is a legal between-step state: it must save, continue, and lose the focus at time 1.
        /// </summary>
        [Test]
        public void R6_DanglingFocusBetweenWholeTimesSavesAndContinues()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Bag("bond_ribbon", 2);
            b.Hero("sparknut", 1, 1, 1).Status("hasted", 9);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted, "focus");
            s.Testing.Roll(1);
            Assert.IsTrue(s.Submit(Command.UseItem(0, TargetRef.Creature(wild.Id))).Accepted, "ribbon");
            Assert.AreEqual(Side.Ally, s.World.Get(wild.Id).Side, "premise: recruited");
            Assert.IsTrue(s.Submit(Command.Release(wild.Id)).Accepted, "release");
            World w = s.World;
            Assert.IsNull(w.Get(wild.Id), "premise: gone");
            Assert.AreEqual(wild.Id, w.Party.FocusId, "premise: the focus still names it");
            Assert.IsFalse(w.Now.IsWhole, "premise: between whole times (" + w.Now + ")");

            LoadResult direct = SaveCodec.Decode(SaveCodec.Encode(w), Db, DefaultRules);
            Assert.IsTrue(direct.Ok, direct.Message);

            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            var h = new GameHost(Db, store, DefaultRules);
            LoadResult r = h.ContinueRun();
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint());

            for (int i = 0; i < 4 && h.Session.World.Now < GameTime.FromTurns(2); i++)
            {
                s.Submit(Command.Wait());
                h.Submit(Command.Wait());
                Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint(), "wait " + i);
            }
            Assert.IsNull(h.Session.World.Party.FocusId, "released at the next whole time");
        }

        /// <summary>Review 012 W-5: the ally-faint variant of R-6 — the focused wild is recruited, then the new ally faints before
        /// the next whole time (an ally fainting does not clear the focus either); the save loads and plays on in lock step.</summary>
        [Test]
        public void W5_FocusedRecruitFaintingBetweenWholeTimesSavesAndContinues()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Bag("bond_ribbon", 2);
            b.Hero("sparknut", 1, 1, 1).Status("hasted", 9);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted, "focus");
            s.Testing.Roll(1);
            Assert.IsTrue(s.Submit(Command.UseItem(0, TargetRef.Creature(wild.Id))).Accepted, "ribbon");
            World w = s.World;
            Creature ally = w.Get(wild.Id);
            Assert.AreEqual(Side.Ally, ally.Side, "premise: recruited");
            // A hit between whole times (as a trap or a wild's blow would deal it) faints the new ally.
            w.Rules.Combat.ApplyDamage(w, ally, ally.Hp, HpCause.Trap, null, null, false);
            w.TakeEvents(); // outside a step: drop its events, which no save carries, so both runs log the same from here
            Assert.IsNull(w.Get(wild.Id), "premise: the ally fainted and is gone");
            Assert.AreEqual(wild.Id, w.Party.FocusId, "premise: the focus still names it");
            Assert.IsFalse(w.Now.IsWhole, "premise: between whole times (" + w.Now + ")");

            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            var h = new GameHost(Db, store, DefaultRules);
            LoadResult r = h.ContinueRun();
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint());

            for (int i = 0; i < 4 && h.Session.World.Now < GameTime.FromTurns(2); i++)
            {
                s.Submit(Command.Wait());
                h.Submit(Command.Wait());
                Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint(), "wait " + i);
            }
            Assert.IsNull(h.Session.World.Party.FocusId, "released at the next whole time");
        }

        // ---- F-001 AC-01, F-019 ----

        [Test]
        /// <remarks>Only the "중단 저장 있음" clause of F-001 AC-01 (needs the P10 persistence). Floor, time, hero stats/moves,
        /// allies, arrival cell and "not ended" are DungeonGeneratorTests.F001_AC01_Part_NewRunStartsOnFloorOneAtTheEntrance;
        /// light 500 and the start bag are LightGaugeTests.F001_AC01_Part_NewRunStartsWithLight500AndRibbonPlusSmallGlowFruit.</remarks>
        public void F001_AC01_Part_NewRunIsSavedOnArrival()
        {
            var store = new MemorySaveStore();
            var h = new GameHost(Db, store, DefaultRules);
            h.NewRun(1, "sparknut");
            Assert.IsTrue(store.HasRun);
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);
            Assert.AreEqual(1, SaveCodec.PeekVersion(store.ReadRun()));
            LoadResult r = SaveCodec.Decode(store.ReadRun(), Db, DefaultRules);
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(h.Session.Fingerprint(), WorldJson.Encode(r.World));
        }

        /// <summary>F-019 AC-01: saved right after arriving on floor 2 → load → same state (time, floor, map memory, creatures,
        /// bag, identification, every deck, the random stream).</summary>
        [Test]
        public void F019_AC01_FloorTwoArrivalSaveLoadsTheSameState()
        {
            var store = new MemorySaveStore();
            var h = new GameHost(Db, store, DefaultRules);
            h.NewRun(3, "frostbun");
            int writes = store.RunWrites;
            DescendNow(h);
            Assert.AreEqual(2, h.Session.World.Floor.Number);
            Assert.AreEqual(writes + 1, store.RunWrites, "saved on arrival");

            var again = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Resumable, again.SaveStatus);
            LoadResult r = again.ContinueRun();
            Assert.IsTrue(r.Ok, r.Message);
            World a = h.Session.World, b = again.Session.World;
            Assert.AreEqual(h.Session.Fingerprint(), again.Session.Fingerprint());
            Assert.AreEqual(a.Now, b.Now);
            Assert.AreEqual(2, b.Floor.Number);
            Assert.AreEqual(2, b.Run.MaxFloorReached);
            Assert.AreEqual(a.Progress.Core.State, b.Progress.Core.State);
            Assert.AreEqual(a.Floor.SpawnDeck.DrawCount, b.Floor.SpawnDeck.DrawCount);
            Assert.AreEqual(a.Creatures.Count, b.Creatures.Count);
            Assert.AreEqual(a.Hero.Pos, b.Hero.Pos);
        }

        private static List<Command> Commands(int count, ulong seed)
        {
            var rng = Pcg32.Seed(seed, 54);
            Dir[] dirs = { Dir.N, Dir.NE, Dir.E, Dir.SE, Dir.S, Dir.SW, Dir.W, Dir.NW };
            var list = new List<Command>();
            for (int i = 0; i < count; i++)
            {
                int r = rng.NextBelow(100);
                if (r < 60) list.Add(Command.Move(dirs[rng.NextBelow(dirs.Length)]));
                else if (r < 70) list.Add(Command.Wait());
                else if (r < 78) list.Add(Command.UseMove(0));
                else if (r < 84) list.Add(Command.Search());
                else if (r < 90) list.Add(Command.PickUp());
                else if (r < 95) list.Add(Command.SetPartyMode(r % 2 == 0 ? PartyMode.Fight : PartyMode.Follow));
                else list.Add(Command.Descend());
            }
            return list;
        }

        /// <summary>F-019 AC-02: save → load → 100 commands = the same 100 commands without saving.</summary>
        [TestCase(3u, "frostbun")]
        [TestCase(8u, "sparknut")]
        public void F019_AC02_LoadedRunPlaysLikeTheUnsavedOne(uint seed, string starter)
        {
            var store = new MemorySaveStore();
            var h = new GameHost(Db, store, DefaultRules);
            h.NewRun(seed, starter);
            DescendNow(h);

            var copy = new MemorySaveStore();
            copy.WriteRun(store.ReadRun());
            // Same profile on both hosts: the guides observer (F-021) then adds the same GuideTriggered events to both.
            string profile = store.ReadProfile();
            if (profile != null) copy.WriteProfile(profile);
            var loaded = new GameHost(Db, copy, DefaultRules);
            Assert.IsTrue(loaded.ContinueRun().Ok);
            CollectionAssert.AreEqual(h.Profile.GuidesSeen, loaded.Profile.GuidesSeen, "premise: same guide record");

            int accepted = 0;
            List<Command> commands = Commands(100, seed);
            for (int i = 0; i < commands.Count; i++)
            {
                StepResult ra = h.Session.State == SessionState.AutoActive ? h.Continue() : h.Submit(commands[i]);
                StepResult rb = loaded.Session.State == SessionState.AutoActive ? loaded.Continue() : loaded.Submit(commands[i]);
                Assert.AreEqual(ra.Accepted, rb.Accepted, "command " + i + " " + commands[i]);
                Assert.AreEqual(ra.Events.Count, rb.Events.Count, "events of command " + i);
                Assert.AreEqual(h.Session.Fingerprint(), loaded.Session.Fingerprint(), "after command " + i + " " + commands[i]);
                if (ra.Accepted) accepted++;
            }
            Assert.Greater(accepted, 30, "the commands really played");
        }

        /// <summary>F-019 AC-03 (second half): loading does not delete the save.</summary>
        [Test]
        /// <remarks>The first clause of F-019 AC-03 (no save after defeat / victory) is tested in RunEndRecordTests
        /// (F001_AC05_DefeatDeletesTheSaveAndCountsTheRun, F001_AC07_VictoryCountsTheWinAndDeletesTheSave).</remarks>
        public void F019_AC03_Part_LoadingKeepsTheSave()
        {
            var store = new MemorySaveStore();
            new GameHost(Db, store, DefaultRules).NewRun(5, "puddlit");
            string saved = store.ReadRun();
            var h = new GameHost(Db, store, DefaultRules);
            Assert.IsTrue(h.ContinueRun().Ok);
            Assert.IsTrue(store.HasRun);
            Assert.AreEqual(saved, store.ReadRun());
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);
        }

        /// <summary>F-019 AC-04 through the host: another saveVersion is Incompatible and ContinueRun returns Version.</summary>
        [Test]
        public void F019_AC04_OtherVersionThroughTheHost()
        {
            var store = new MemorySaveStore();
            store.WriteRun("{\"saveVersion\":2,\"gameVersion\":\"9.0.0\",\"world\":{}}");
            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Incompatible, h.SaveStatus);
            LoadResult r = h.ContinueRun();
            Assert.AreEqual(LoadError.Version, r.Error);
            Assert.AreEqual(2, r.FoundVersion);
            Assert.IsNull(h.Session);
        }

        /// <summary>F-019 AC-05: the profile survives the run save being deleted (run end, DeleteSave, a new host).</summary>
        [Test]
        public void F019_AC05_ProfileOutlivesTheRunSave()
        {
            var store = new MemorySaveStore();
            store.WriteProfile(StoredProfile);
            var h = new GameHost(Db, store, DefaultRules);
            h.NewRun(1, "sparknut");
            h.DeleteSave();
            Assert.IsFalse(store.HasRun);
            AssertStoredProfile(new GameHost(Db, store, DefaultRules).Profile, "after DeleteSave");
        }

        /// <summary>F-019 AC-08: saved while an item target choice (F-013 AC-18) is pending → loaded with the same pending
        /// choice; ChooseItemTarget(A) gives the same result as without saving.</summary>
        [Test]
        public void F019_AC08_PendingItemChoiceIsSavedAndRestored()
        {
            var b = Builder().Room(9, 9).Bag("charm_temper", 2).Time(5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec a = b.Put("puddlit", 1, Side.Ally, 2, 1).Next(100);
            b.Put("frostbun", 1, Side.Ally, 3, 1).Next(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.UseItem(0)).Accepted);
            Assert.AreEqual(SessionState.AwaitingItemChoice, s.State);

            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            var h = new GameHost(Db, store, DefaultRules);
            Assert.IsTrue(h.ContinueRun().Ok);
            GameSession loaded = h.Session;

            Assert.AreEqual(SessionState.AwaitingItemChoice, loaded.State);
            CollectionAssert.AreEqual(s.World.Pending.Item.Candidates, loaded.World.Pending.Item.Candidates);
            Assert.AreEqual(s.Fingerprint(), loaded.Fingerprint());
            Assert.AreEqual(RejectReason.ItemChoicePending, loaded.Submit(Command.Move(Dir.S)).Reject);

            StepResult ra = s.Submit(Command.ChooseItemTarget(ChoiceRef.Creature(a.Id)));
            StepResult rb = loaded.Submit(Command.ChooseItemTarget(ChoiceRef.Creature(a.Id)));
            Assert.IsTrue(ra.Accepted);
            Assert.IsTrue(rb.Accepted);
            Assert.AreEqual(s.Fingerprint(), loaded.Fingerprint());
            Assert.AreEqual(1, loaded.World.Get(a.Id).PermAtk);
        }

        /// <summary>F-019 AC-08: the move-learn choice (F-007 AC-05) too.</summary>
        [Test]
        public void F019_AC08_PendingLearnChoiceIsSavedAndRestored()
        {
            var b = Builder().Room(5, 5);
            PutSpec hero = b.Hero("hearthtail", 8, 1, 1);
            GameSession s = b.Build();
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.Testing.GiveExp(hero.Id, 45).State);

            GameSession loaded = ReloadSession(s);

            Assert.AreEqual(SessionState.AwaitingLearnChoice, loaded.State);
            Assert.AreEqual(s.Fingerprint(), loaded.Fingerprint());
            Assert.AreEqual(RejectReason.LearnPending, loaded.Submit(Command.Move(Dir.E)).Reject);
            StepResult ra = s.Submit(Command.LearnChoice(hero.Id, 1));
            StepResult rb = loaded.Submit(Command.LearnChoice(hero.Id, 1));
            Assert.IsTrue(ra.Accepted);
            Assert.IsTrue(rb.Accepted);
            Assert.AreEqual(s.Fingerprint(), loaded.Fingerprint());
            CollectionAssert.AreEqual(new[] { "ash_wave", "cinder_nip", "hearth_glow" }, loaded.World.Get(hero.Id).MoveSlots);
        }

        /// <summary>F-019 AC-10 (R-028): deleting a save of another version changes no record; so does replacing it by a new run.</summary>
        [Test]
        public void F019_AC10_DeletingAnIncompatibleSaveRecordsNothing()
        {
            var store = new MemorySaveStore();
            store.WriteProfile(StoredProfile);
            store.WriteRun("{\"saveVersion\":2,\"world\":{}}");
            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Incompatible, h.SaveStatus);

            h.DeleteSave();

            Assert.AreEqual(SaveSlotStatus.None, h.SaveStatus);
            Assert.IsFalse(store.HasRun);
            Assert.AreEqual(StoredProfile, store.ReadProfile(), "profile file untouched");
            AssertStoredProfile(h.Profile, "after delete");

            store.WriteRun("{\"saveVersion\":2,\"world\":{}}");
            var h2 = new GameHost(Db, store, DefaultRules);
            h2.NewRun(1, "sparknut");
            Assert.AreEqual(5, h2.Profile.TotalRuns, "an incompatible save replaced by a new run is not an abandon");
            Assert.AreEqual(1, h2.Profile.Recent.Count);
        }

        [Test]
        public void R028_SaveNowWritesTheCurrentState()
        {
            var store = new MemorySaveStore();
            var h = new GameHost(Db, store, DefaultRules);
            h.NewRun(2, "sparknut");
            h.Submit(Command.Wait());
            h.SaveNow();
            LoadResult r = SaveCodec.Decode(store.ReadRun(), Db, DefaultRules);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(h.Session.Fingerprint(), WorldJson.Encode(r.World));
        }
    }
}
