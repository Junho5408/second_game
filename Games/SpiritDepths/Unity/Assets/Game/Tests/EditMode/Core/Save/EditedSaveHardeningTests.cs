using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Rules.Growth;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;
using static SpiritDepths.Tests.Save.SaveFixtures;

namespace SpiritDepths.Tests.Save
{
    /// <summary>
    /// SPIRITDEPTHS-040 — edited-save hardening (review 012 W-6..W-10, R-8c): a hand-edited save never makes the title spin,
    /// never loads a pending item choice that throws or deadlocks, never loads a finished run, keeps every counter it accepts
    /// re-savable after play, and keeps the stat arithmetic inside int. Everything goes through the real codec and
    /// <see cref="GameHost"/>, as the title does.
    /// </summary>
    public sealed class EditedSaveHardeningTests
    {
        private static string N(long v) => v.ToString(CultureInfo.InvariantCulture);

        /// <summary>A title host over <paramref name="json"/>: ContinueRun with its wall-clock time.</summary>
        private static GameHost ContinueFrom(string json, out LoadResult r, out long ms, MemorySaveStore store = null)
        {
            store = store ?? new MemorySaveStore();
            store.WriteRun(json);
            var h = new GameHost(Db, store, DefaultRules);
            Stopwatch sw = Stopwatch.StartNew();
            r = h.ContinueRun();
            sw.Stop();
            ms = sw.ElapsedMilliseconds;
            return h;
        }

        private static void AssertRefused(string json, string tag)
        {
            var store = new MemorySaveStore();
            GameHost h = ContinueFrom(json, out LoadResult r, out long ms, store);
            Assert.IsFalse(r.Ok, tag + ": must not continue");
            Assert.AreEqual(LoadError.Corrupt, r.Error, tag + ": " + r.Message);
            Assert.IsNull(r.World, tag);
            Assert.IsNotNull(r.Message, tag);
            Assert.IsNull(h.Session, tag + ": no session");
            Assert.AreEqual(json, store.ReadRun(), tag + ": the save stays for DeleteSave");
            Assert.AreEqual(0, h.Profile.TotalRuns, tag + ": nothing recorded");
        }

        /// <summary>A 12×3 room at turn 10: hero sparknut (1,1), a wandering wild clodpup (10,3) — the shape of a mid-run save.</summary>
        private static GameSession SmallRun()
        {
            ScenarioBuilder b = Builder().Room(12, 3).Time(10);
            b.Hero("sparknut", 3, 1, 1);
            b.Put("clodpup", 2, Side.Wild, 10, 3).Ai(WildAiState.Wandering);
            return b.Build();
        }

        // =====================================================================================
        // W-6: ContinueRun never spins on an edited save
        // =====================================================================================

        [Test]
        public void W6_HeroDueFarAheadWithHugeHp_IsCorruptWithinABoundedTime()
        {
            // Review 012 W-6 probe: hp ≈ int.Max keeps the hero alive while TurnEngine plays every turn until its next action.
            GameSession s = SmallRun();
            string json = EditedSave(s.World, "creatures[0].next", N(s.World.Now.Quarters + 2000000L));
            json = JsonEdit.Set(json, "world.creatures[0].hp", N(HpLimit));
            Assert.IsTrue(Load(json).Ok, "premise: the decoder accepts it (next has no upper bound, hp is at its engine limit, DS-20)");

            ContinueFrom(json, out LoadResult r, out long ms);

            Assert.AreEqual(LoadError.Corrupt, r.Error, r.Message);
            Assert.Less(ms, 2000, "ContinueRun must answer at once, not play 500000 turns");
            AssertRefused(json, "hero due 500000 turns ahead");
        }

        [Test]
        public void W6_HeroWithHugeForcedWaits_IsCorruptWithinABoundedTime()
        {
            GameSession s = SmallRun();
            int now = s.World.Now.Quarters;
            string json = EditedSave(s.World, "creatures[0].statuses", "[{'id':'dazed','at':" + N(now) + ",'dur':0,'actions':1000000}]");
            json = JsonEdit.Set(json, "world.creatures[0].hp", N(HpLimit));
            Assert.IsTrue(Load(json).Ok, "premise: the decoder accepts it (status actions have no upper bound, DS-20)");

            ContinueFrom(json, out LoadResult r, out long ms);

            Assert.AreEqual(LoadError.Corrupt, r.Error, r.Message);
            Assert.Less(ms, 2000, "ContinueRun must answer at once, not sit out a million dazed turns");
            AssertRefused(json, "dazed for a million actions");
        }

        [Test]
        public void W6_TheResumeLimitsThemselvesStillContinue()
        {
            // The legal values are far below (DS-20 / IC-14a: hero due at now, ≤ 4 turns with a pending choice; ≤ 4 forced
            // waits from content); the limits themselves continue, one past them does not.
            GameSession s = SmallRun();
            int now = s.World.Now.Quarters;
            int delay = GameHost.MaxResumeDelayTurns * GameTime.QuartersPerTurn;
            // hp 100000: the hero must outlive the catch-up turns (the wild fights it meanwhile) so only the limit is judged.
            string Tough(string json) => JsonEdit.Set(json, "world.creatures[0].hp", "100000");
            string due = Tough(EditedSave(s.World, "creatures[0].next", N(now + delay)));
            ContinueFrom(due, out LoadResult atLimit, out _);
            Assert.IsTrue(atLimit.Ok, "hero due exactly MaxResumeDelayTurns ahead: " + atLimit.Message);
            AssertRefused(Tough(EditedSave(s.World, "creatures[0].next", N(now + delay + 1))), "one quarter past the delay limit");

            string Forced(int actions) => Tough(
                EditedSave(s.World, "creatures[0].statuses", "[{'id':'asleep','at':" + N(now) + ",'dur':0,'actions':" + N(actions) + "}]"));
            ContinueFrom(Forced(GameHost.MaxResumeForcedWaits), out LoadResult forcedOk, out _);
            Assert.IsTrue(forcedOk.Ok, "exactly MaxResumeForcedWaits forced waits: " + forcedOk.Message);
            AssertRefused(Forced(GameHost.MaxResumeForcedWaits + 1), "one forced wait past the limit");
        }

        [Test]
        public void W6_NewRunDoesNotRecordAnAbandonOfASaveThatCannotBeResumed()
        {
            // AD-55: after a failed continue the new run starts without the abandon modal — so NewRun must not record it either.
            GameSession s = SmallRun();
            string json = EditedSave(s.World, "creatures[0].next", N(s.World.Now.Quarters + 2000000L));
            var store = new MemorySaveStore();
            store.WriteRun(json);
            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus, "premise: valid JSON v1");

            h.NewRun(1, "sparknut");

            Assert.AreEqual(0, h.Profile.TotalRuns, "no abandon record for a save ContinueRun refuses");
            Assert.AreNotEqual(json, store.ReadRun(), "the new run replaced it");
        }

        // =====================================================================================
        // W-7: a pending item choice is one its effect can take
        // =====================================================================================

        /// <summary>Hero sparknut (1,1), ally clodpup (2,1) (both tempering candidates), two unidentified dews in the bag.</summary>
        private static GameSession ChoiceRun()
        {
            ScenarioBuilder b = Builder().Room(5, 3).Bag("dew_heal", 2).Bag("dew_haste", 1);
            b.Hero("sparknut", 3, 1, 1);
            b.Put("clodpup", 2, Side.Ally, 2, 1);
            return b.Build();
        }

        private static string WithChoice(World w, string itemId, string candidates) =>
            EditedSave(w, "pending.item", "{'item':'" + itemId + "','candidates':" + candidates + ",'readAt':" + N(w.Now.Quarters) + "}");

        private const string TwoMembers = "[{'creature':1},{'creature':2}]";
        private const string TwoKinds = "[{'item':'dew_heal'},{'item':'dew_haste'}]";

        [TestCase("charm_temper", TwoMembers, TestName = "W7_TemperOverTwoMembersLoads")]
        [TestCase("charm_identify", TwoKinds, TestName = "W7_IdentifyOverTwoKindsLoads")]
        public void W7_ChoicesTheEngineMakesLoad(string item, string candidates)
        {
            LoadResult r = Load(WithChoice(ChoiceRun().World, item, candidates));
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(item, r.World.Pending.Item.ItemId);
        }

        [TestCase("charm_map", TwoMembers, TestName = "W7_ACharmWithoutAChoiceIsCorrupt")]
        [TestCase("dew_heal", TwoMembers, TestName = "W7_ADewIsCorrupt")]
        [TestCase("bond_ribbon", TwoMembers, TestName = "W7_ARibbonIsCorrupt")]
        [TestCase("sturdy_knot", TwoMembers, TestName = "W7_AKnotIsCorrupt")]
        [TestCase("revival_lamp", TwoMembers, TestName = "W7_TheLampIsCorrupt")]
        [TestCase("charm_temper", TwoKinds, TestName = "W7_TemperOverItemKindsIsCorrupt")]
        [TestCase("charm_identify", TwoMembers, TestName = "W7_IdentifyOverCreaturesIsCorrupt")]
        [TestCase("charm_temper", "[{'creature':1},{'item':'dew_heal'}]", TestName = "W7_MixedCandidatesAreCorrupt")]
        [TestCase("charm_temper", "[{'creature':1}]", TestName = "W7_OneCandidateIsCorrupt")]
        [TestCase("charm_temper", "[]", TestName = "W7_NoCandidateIsCorrupt")]
        public void W7_AChoiceTheEffectCannotTakeIsCorrupt(string item, string candidates)
        {
            AssertCorrupt(WithChoice(ChoiceRun().World, item, candidates), item + " " + candidates);
        }

        [Test]
        public void W7_ChooseItemTargetNeverThrowsAfterAnyAcceptedLoad()
        {
            // Every item × candidate shape: whatever loads must accept every one of its candidates without throwing (no
            // deadlock: some ChooseItemTarget is accepted, so the run goes on).
            string[] shapes = { "[]", "[{'creature':1}]", TwoMembers, TwoKinds, "[{'creature':1},{'item':'dew_heal'}]", "[{'creature':2},{'creature':1}]" };
            World w = ChoiceRun().World;
            int loaded = 0;
            var problems = new List<string>();
            foreach (ItemDef item in Db.ItemList)
            {
                foreach (string shape in shapes)
                {
                    string json = WithChoice(w, item.Id, shape);
                    string tag = item.Id + " " + shape;
                    ContinueFrom(json, out LoadResult first, out _);
                    if (!first.Ok) continue;
                    loaded++;
                    foreach (ChoiceRef c in first.World.Pending.Item.Candidates)
                    {
                        GameHost h = ContinueFrom(json, out LoadResult again, out _);
                        Assert.IsTrue(again.Ok, tag);
                        try
                        {
                            StepResult step = h.Submit(Command.ChooseItemTarget(c));
                            if (!step.Accepted) problems.Add(tag + " → " + c + ": rejected " + step.Reject + " (the choice can never be answered)");
                        }
                        catch (Exception e)
                        {
                            problems.Add(tag + " → " + c + ": " + e.GetType().Name + " " + e.Message);
                        }
                    }
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.GreaterOrEqual(loaded, 3, "premise: the engine's own choices (temper over members, identify over kinds) load");
        }

        // Review 040 R-1: candidate sets the charms never make (CharmEffect.Choose: party members / bag kinds, each once).

        private static void AssertChoiceRefused(string json, string expected, string tag)
        {
            LoadResult r = Load(json);
            Assert.IsFalse(r.Ok, tag + ": must not load");
            Assert.AreEqual(LoadError.Corrupt, r.Error, tag);
            StringAssert.Contains(expected, r.Message, tag);
        }

        [Test]
        public void R1_CandidateSetsTheCharmsNeverMakeAreCorrupt()
        {
            World w = ChoiceRun().World;
            AssertChoiceRefused(WithChoice(w, "charm_temper", "[{'creature':1},{'creature':1}]"), "listed twice", "a member twice");
            AssertChoiceRefused(WithChoice(w, "charm_identify", "[{'item':'dew_heal'},{'item':'dew_heal'}]"), "listed twice", "a kind twice");
            AssertChoiceRefused(WithChoice(w, "charm_identify", "[{'item':'dew_heal'},{'item':'dew_cinder'}]"), "is not in the bag",
                "a kind the bag does not hold");

            // A wild candidate: temper offers party members only (the trial alone would accept it — Temper takes any creature).
            ScenarioBuilder b = Builder().Room(5, 3);
            b.Hero("sparknut", 3, 1, 1);
            b.Put("clodpup", 2, Side.Wild, 3, 1);
            AssertChoiceRefused(WithChoice(b.Build().World, "charm_temper", TwoMembers), "is not the hero or an ally", "a wild candidate");
        }

        [Test]
        public void R1_MoreItemKindsThanBagSlotsAreCorrupt()
        {
            // 17 distinct kinds can never be in a 16-slot bag; the count is refused before the bag check.
            var kinds = new List<string>();
            foreach (ItemDef d in Db.ItemList)
                if (kinds.Count <= Bag.Slots) kinds.Add("{'item':'" + d.Id + "'}");
            Assert.AreEqual(Bag.Slots + 1, kinds.Count, "premise: content has more kinds than bag slots");
            AssertChoiceRefused(WithChoice(ChoiceRun().World, "charm_identify", "[" + string.Join(",", kinds) + "]"),
                "than bag slots", "17 kinds");
        }

        [Test]
        public void R1_ThousandsOfDuplicateCandidatesAreCorruptWithinABoundedTime()
        {
            // Review 040 R-1 probe: N × the same kind made the trial decode the N-candidate file N times (O(N²)).
            var items = new List<string>();
            for (int i = 0; i < 10000; i++) items.Add("{'item':'dew_heal'}");
            string json = WithChoice(ChoiceRun().World, "charm_identify", "[" + string.Join(",", items) + "]");

            ContinueFrom(json, out LoadResult r, out long ms);

            Assert.AreEqual(LoadError.Corrupt, r.Error, r.Message);
            Assert.Less(ms, 2000, "ContinueRun must answer at once, not decode the file 10000 times");
            AssertRefused(json, "10000 duplicate candidates");
        }

        [Test]
        public void R1_ManyDistinctWildCandidatesAreCorruptWithinABoundedTime()
        {
            // Distinct existing creatures: no duplicate, every one passes Temper's ApplyChoice — only the party rule bounds it.
            ScenarioBuilder b = Builder().Room(38, 28); // the 40×30 grid of the generator (walls around)
            b.Hero("sparknut", 3, 1, 1);
            b.Put("clodpup", 2, Side.Ally, 2, 1);
            int wilds = 0;
            for (int y = 3; y <= 28; y++)
                for (int x = 1; x <= 38; x++) { b.Put("clodpup", 1, Side.Wild, x, y).Ai(WildAiState.Sleeping); wilds++; }
            World w = b.Build().World;
            var ids = new List<string> { "{'creature':1}", "{'creature':2}" };
            foreach (Creature c in w.Creatures)
                if (c.Side == Side.Wild) ids.Add("{'creature':" + N(c.Id) + "}");
            Assert.AreEqual(wilds + 2, ids.Count, "premise: every wild is a candidate");
            string json = WithChoice(w, "charm_temper", "[" + string.Join(",", ids) + "]");

            ContinueFrom(json, out LoadResult r, out long ms);

            Assert.AreEqual(LoadError.Corrupt, r.Error, r.Message);
            StringAssert.Contains("is not the hero or an ally", r.Message);
            Assert.Less(ms, 2000, "ContinueRun must answer at once, not decode the world once per candidate");
            AssertRefused(json, wilds + " wild candidates");
        }

        // =====================================================================================
        // W-8 / W-10: a counter at its decoder limit can be played on and saved again
        // =====================================================================================

        /// <summary>The largest value in lo..hi (lo loads) that loads when written by <paramref name="saveWith"/> (the decoder
        /// accepts a range starting at lo).</summary>
        private static long DecoderLimit(Func<long, string> saveWith, long lo, long hi)
        {
            Assert.IsTrue(Load(saveWith(lo)).Ok, "premise: " + lo + " loads: " + Load(saveWith(lo)).Message);
            while (lo < hi)
            {
                long mid = lo + (hi - lo + 1) / 2;
                if (Load(saveWith(mid)).Ok) lo = mid;
                else hi = mid - 1;
            }
            return lo;
        }

        /// <summary>SaveNow through a host attached to <paramref name="s"/>, then ContinueRun on a fresh title host.</summary>
        private static GameHost SaveAndContinue(GameSession s, string tag)
        {
            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            Assert.IsTrue(store.HasRun, tag + ": saved");
            var h = new GameHost(Db, store, DefaultRules);
            LoadResult r = h.ContinueRun();
            Assert.IsTrue(r.Ok, tag + ": the save after play must continue: " + r.Message);
            Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint(), tag);
            return h;
        }

        [Test]
        public void W8_RespawnsDoneAtItsDecoderLimit_PlaysThroughARespawnAndIsSavedAgain()
        {
            // A real floor 2 whose wilds are always "too few" (initial count raised), so every respawn check spawns one.
            GameSession s = ScenarioBuilder.FromNewRun(Db, 3, "sparknut", 2, DefaultRules).Build();
            new PutSpec(s.World.Hero.Id, s.World).Stats(100000, null, 1000, null);
            s.World.Floor.InitialWildCount = 99;
            for (int i = 0; i < 200 && s.World.Floor.RespawnsDone == 0; i++) Assert.IsTrue(s.Submit(Command.Wait()).Accepted);
            Assert.AreEqual(1, s.World.Floor.RespawnsDone, "premise: the first respawn check spawned a wild");

            string Edited(long v) => EditedSave(s.World, "floor.respawnsDone", N(v));
            long limit = DecoderLimit(Edited, 0, int.MaxValue);
            Assert.Less(limit, int.MaxValue, "the limit keeps the ++ of RespawnPhase inside int");
            Assert.GreaterOrEqual(limit, s.World.Floor.RespawnsDone, "the legal count loads");

            GameHost h = ContinueFrom(Edited(limit), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, r.Message);
            GameSession loaded = h.Session;
            for (int i = 0; i < 200 && loaded.World.Floor.RespawnsDone == limit; i++)
                Assert.IsTrue(loaded.Submit(Command.Wait()).Accepted, "wait " + i);
            Assert.AreEqual(limit + 1, loaded.World.Floor.RespawnsDone, "premise: one more respawn after the limit");
            SaveAndContinue(loaded, "respawnsDone " + (limit + 1));
        }

        [Test]
        public void W10_InvestigateWaitsAtItsDecoderLimit_CountsOnAndIsSavedAgain()
        {
            // A hunting wild that lost sight and stands on its last-seen cell = its 살핌 goal: its next turn investigates the same
            // goal (count kept, WildBrain) and adds a wait without the cap check (WildBrain.InvestigateTurn ++, review 012 W-10).
            ScenarioBuilder b = Builder().Room(20, 1).Time(10);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Stats(500, null, null, null).Hunting(16, 1);
            GameSession s = b.Build();
            int index = s.World.Creatures.Count - 1;
            Assert.AreEqual(wild.Id, s.World.Creatures[index].Id);
            string at = "creatures[" + index + "].";
            string goal = EditedSave(s.World, at + "aiGoal", "[16,1]");

            string Edited(long v) => JsonEdit.Set(goal, "world." + at + "investigateWaits", N(v));
            long limit = DecoderLimit(Edited, 0, int.MaxValue);

            GameHost h = ContinueFrom(Edited(limit), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, r.Message);
            Creature c = h.Session.World.Get(wild.Id);
            for (int i = 0; i < 4 && c.InvestigateWaits == limit; i++) Assert.IsTrue(h.Submit(Command.Wait()).Accepted);
            Assert.AreEqual(unchecked((int)limit + 1), c.InvestigateWaits, "premise: the wild counted one more wait at its goal");
            SaveAndContinue(h.Session, "investigateWaits " + c.InvestigateWaits);
        }

        // =====================================================================================
        // W-9: a finished run is never resumed (nor recorded from an edited file)
        // =====================================================================================

        [TestCase("'victory'", "null", TestName = "W9_AVictoryInASaveIsCorrupt")]
        [TestCase("'defeat'", "'흙강아지 · 기본 공격'", TestName = "W9_ADefeatInASaveIsCorrupt")]
        public void W9_AFinishedRunInASaveIsCorruptAndNotRecorded(string result, string cause)
        {
            GameSession s = SmallRun();
            string json = JsonEdit.Set(EditedSave(s.World, "run.result", result), "world.run.cause", cause);
            Assert.IsTrue(Load(json).Ok, "premise: the decoder accepts an ended run (WorldJson round trips of finished worlds)");

            AssertRefused(json, result);

            var store = new MemorySaveStore();
            store.WriteRun(json);
            var h = new GameHost(Db, store, DefaultRules);
            h.NewRun(1, "sparknut");
            Assert.AreEqual(0, h.Profile.TotalRuns, "an edited finished run is not recorded as an abandon");
            Assert.AreEqual(0, h.Profile.Wins);
        }

        [Test]
        public void W9_ARunThatEndsWhileItIsResumedIsCorrupt()
        {
            // Light out at a whole time that is a multiple of lightOutHpInterval with the hero at 1 HP: the pending time event at
            // now (events done a quarter before) defeats the hero inside Start. A legal save never does this (its Start
            // returns at once — the save was made at the hero's turn or a pending choice).
            int interval = Db.Balance.Get("lightOutHpInterval");
            ScenarioBuilder b = Builder().Room(5, 3).Time(interval).Light(0);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();
            int now = s.World.Now.Quarters;
            string json = EditedSave(s.World, "timeEventsDoneAt", N(now - 1));
            Assert.IsTrue(Load(json).Ok, "premise: the next time event is at now, which the decoder allows");
            GameSession probe = GameSession.FromWorld(Load(json).World);
            probe.Start();
            Assert.IsTrue(probe.World.Run.Ended, "premise: Start ends the run");

            AssertRefused(json, "run ending inside ContinueRun");

            // Review 040 W-2: NewRun uses the same resume check — a save ContinueRun refuses is deleted without a record.
            var store = new MemorySaveStore();
            store.WriteRun(json);
            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus, "premise: valid JSON v1");
            h.NewRun(1, "sparknut");
            Assert.AreEqual(0, h.Profile.TotalRuns, "a save that ends while it is resumed is not recorded as an abandon");
        }

        [Test]
        public void W2_NewRunDoesNotRecordASaveWhoseStartThrows()
        {
            // Review 040 W-2: a save that decodes and passes ResumeProblem but whose Start throws (the next time event lies
            // before now — the decoder checks the clock only with a hero, so take the hero out of the party: the world has no
            // hero, which ResumeProblem leaves to Start) is refused by ContinueRun and not recorded by NewRun.
            GameSession s = SmallRun();
            string json = JsonEdit.Set(EditedSave(s.World, "creatures[0].side", "'wild'"), "world.party.hero", "null");
            json = JsonEdit.Set(json, "world.floor", "null");
            json = JsonEdit.Set(json, "world.creatures", "[]");
            LoadResult decoded = Load(json);
            Assert.IsTrue(decoded.Ok, "premise: a world without a floor and a hero decodes: " + decoded.Message); // review 040 W-B
            AssertRefused(json, "a world whose Start throws");

            var store = new MemorySaveStore();
            store.WriteRun(json);
            var h = new GameHost(Db, store, DefaultRules);
            h.NewRun(1, "sparknut");
            Assert.AreEqual(0, h.Profile.TotalRuns, "a save ContinueRun refuses is not recorded as an abandon");
        }

        // =====================================================================================
        // R-8c: perm / override stay inside the engine arithmetic
        // =====================================================================================

        [Test]
        public void R8c_PermAndOverrideAboveTheEngineLimitAreCorrupt()
        {
            World w = Rich();
            int max = WorldDecoder.MaxStatBoost;
            Assert.IsTrue(Load(EditedSave(w, "creatures[0].perm", "[" + N(max) + "," + N(max) + "," + N(max) + "]")).Ok, "perm at the limit");
            AssertCorrupt(EditedSave(w, "creatures[0].perm[2]", N(max + 1L)), "perm one past the limit");
            AssertCorrupt(EditedSave(w, "creatures[1].perm[2]", "2147483637"), "review 012 R-8c probe: ally def perm near int.Max");
            Assert.IsTrue(Load(EditedSave(w, "creatures[1].override", "[" + N(max) + "," + N(max) + "," + N(max) + "," + N(max) + "]")).Ok,
                "override at the limit");
            AssertCorrupt(EditedSave(w, "creatures[1].override[1]", N(max + 1L)), "override one past the limit");
            AssertCorrupt(EditedSave(w, "creatures[1].override[3]", "2147483647"), "override agi int.Max");
            Assert.IsTrue(Load(EditedSave(w, "creatures[1].override[0]", "-5")).Ok, "a low override is clamped by stage 6, no lower limit");
        }

        [Test]
        public void R8c_FightingAtThePermAndOverrideLimitNeverOverflows()
        {
            // Every stage-4..7 source at once: knots, empowered/guarded, a phase-2 boss (atk × 120 %), resonance; hero, ally and
            // boss swap hits for 30 steps. Each step's save loads again.
            int max = WorldDecoder.MaxStatBoost;
            ScenarioBuilder b = Builder().Room(6, 3);
            b.Hero("sparknut", 20, 2, 2).Perm(max, max, max).Knot("sturdy_knot").Status("empowered", 50).Status("guarded", 50);
            b.Put("clodpup", 20, Side.Ally, 1, 2).Stats(max, max, max, max).Knot("resonance_knot").Status("empowered", 50);
            b.Put("bellcrab", 20, Side.Wild, 3, 2).Stats(max, max, max, max).Phase(2).Status("empowered", 50).Status("guarded", 50)
                .Ai(WildAiState.Hunting);
            GameSession s = b.Build();
            Creature hero = s.World.Hero;
            Creature boss = s.World.Get(3);
            Assert.AreEqual("bellcrab", boss.SpeciesId, "premise: #3 is the boss");
            int heroHp = hero.Hp, bossHp = boss.Hp;
            int accepted = 0;
            for (int i = 0; i < 30 && !s.World.Run.Ended; i++)
            {
                StepResult r = i % 2 == 0 ? s.Submit(Command.Move(Dir.E)) : s.Submit(Command.UseMove(1, new Pos(3, 2)));
                if (r.Accepted) accepted++;
                if (s.World.Run.Ended) break;
                LoadResult back = SaveCodec.Decode(SaveCodec.Encode(s.World), Db, DefaultRules);
                Assert.IsTrue(back.Ok, "step " + i + ": " + back.Message);
                Assert.AreEqual(s.Fingerprint(), WorldJson.Encode(back.World), "step " + i);
            }
            // Review 040 W-5: the fight really ran through the stage-7 and HitRules arithmetic at the limit.
            Assert.GreaterOrEqual(accepted, 15, "most steps are accepted (bump attacks; the move on cooldown is rejected)");
            Assert.Less(hero.Hp, heroHp, "the boss hit the hero");
            Assert.Less(boss.Hp, bossHp, "the hero and the ally hit the boss");
            Assert.Greater(boss.MaxHp, 1000000, "premise: the boss fights with its limit stats (hp override 2^20)");
        }

        // =====================================================================================
        // SPIRITDEPTHS-041: the engine saturates what the decoder bounds (review 040 R-2, W-1, W-3)
        // =====================================================================================

        /// <summary>The hp engine limit (2^30, World.HpLimit) — written out so the tests state the number they pin.</summary>
        private const int HpLimit = 1 << 30;

        /// <summary>Hero sparknut Lv <paramref name="level"/> at (1,1) of a 5×3 room with <paramref name="item"/> (identified)
        /// in bag slot 0, saved with the hero's HP edited to <paramref name="hp"/> (null = unchanged).</summary>
        private static string HeroWithItem(int level, string item, long? hp, Action<PutSpec> hero = null)
        {
            ScenarioBuilder b = Builder().Room(5, 3).Bag(item, 1).Identified(item);
            PutSpec h = b.Hero("sparknut", level, 1, 1);
            hero?.Invoke(h);
            World w = b.Build().World;
            return hp.HasValue ? EditedSave(w, "creatures[0].hp", N(hp.Value)) : SaveCodec.Encode(w);
        }

        /// <summary>ContinueRun on <paramref name="json"/> (must load), then <paramref name="play"/> on the resumed session.</summary>
        private static GameSession ContinuePlay(string json, Action<GameSession> play)
        {
            GameHost h = ContinueFrom(json, out LoadResult r, out _);
            Assert.IsTrue(r.Ok, "the edited save loads: " + r.Message);
            play(h.Session);
            return h.Session;
        }

        [Test]
        public void S041_HpDecoderLimitIsTheEngineLimit()
        {
            World w = SmallRun().World;
            string Edited(long v) => EditedSave(w, "creatures[0].hp", N(v));
            Assert.AreEqual(HpLimit, DecoderLimit(Edited, 0, int.MaxValue), "hp ≤ 2^30 (DS-20 값 범위)");
            Assert.AreEqual(HpLimit, World.HpLimit);
            Assert.Less(Db.Species("clodpup").Base.Hp * 1000L, HpLimit, "premise: far above any legal HP");
        }

        /// <summary>The one HpChanged of <paramref name="cause"/> in <paramref name="events"/>.</summary>
        private static HpChangedEvent HpChange(IReadOnlyList<GameEvent> events, HpCause cause)
        {
            HpChangedEvent found = null;
            foreach (HpChangedEvent e in Of<HpChangedEvent>(events))
            {
                if (e.Cause != cause) continue;
                Assert.IsNull(found, "one HpChanged(" + cause + ")");
                found = e;
            }
            Assert.IsNotNull(found, "an HpChanged(" + cause + ") is emitted (max HP grew)");
            return found;
        }

        [TestCase(0, TestName = "S041_LevelUpAtTheHpLimit_SaturatesAndIsSavedAgain")]
        [TestCase(1, TestName = "S041_LevelUpOneBelowTheHpLimit_GainsOneAndIsSavedAgain")]
        public void S041_LevelUpNearTheHpLimit(int below)
        {
            StepResult r = null;
            GameSession s = ContinuePlay(HeroWithItem(3, "dew_insight", HpLimit - below), g =>
            {
                r = g.Submit(Command.UseItem(0));
                Assert.IsTrue(r.Accepted);
                Assert.AreEqual(4, g.World.Hero.Level, "premise: the insight dew levelled the hero up");
            });
            Assert.AreEqual(HpLimit, s.World.Hero.Hp, "level-up HP growth stops at the engine limit");
            HpChangedEvent e = HpChange(r.Events, HpCause.LevelUp);
            Assert.AreEqual(below, e.Delta, "review 041 W-2: the event carries the HP actually gained");
            Assert.AreEqual(HpLimit, e.HpAfter);
            SaveAndContinue(s, "level-up at the hp limit");
        }

        [TestCase(0, TestName = "S041_EvolutionAtTheHpLimit_SaturatesAndIsSavedAgain")]
        [TestCase(1, TestName = "S041_EvolutionOneBelowTheHpLimit_GainsOneAndIsSavedAgain")]
        public void S041_EvolutionNearTheHpLimit(int below)
        {
            int evolve = Db.Progression.EvolveLevel;
            StepResult r = null;
            GameSession s = ContinuePlay(HeroWithItem(evolve - 1, "dew_insight", HpLimit - below), g =>
            {
                r = g.Submit(Command.UseItem(0));
                Assert.IsTrue(r.Accepted);
                Assert.AreNotEqual("sparknut", g.World.Hero.SpeciesId, "premise: the hero evolved");
            });
            Assert.AreEqual(HpLimit, s.World.Hero.Hp, "level-up and evolution HP growth stop at the engine limit");
            Assert.AreEqual(below, HpChange(r.Events, HpCause.LevelUp).Delta, "W-2: the level-up gains what is left");
            HpChangedEvent e = HpChange(r.Events, HpCause.Evolve);
            Assert.AreEqual(0, e.Delta, "W-2: the evolution gains nothing at the limit");
            Assert.AreEqual(HpLimit, e.HpAfter);
            SaveAndContinue(s, "evolution at the hp limit");
        }

        [Test]
        public void S041_SetLevelAtTheHpLimit_KeepsTheRatioWithoutOverflow()
        {
            GameSession s = ContinuePlay(HeroWithItem(3, "dew_heal", HpLimit), g =>
            {
                Creature hero = g.World.Hero;
                GrowthRules.SetLevel(g.World, hero, 5, true);
                Assert.AreEqual(hero.MaxHp, hero.Hp, "HP above max HP keeps a ratio > 100 % → max HP (no hp × 100 overflow)");
                GrowthRules.SetLevel(g.World, hero, 6, false);
                Assert.AreEqual(hero.MaxHp, hero.Hp, "HP growth path stays within max HP");
            });
            SaveAndContinue(s, "SetLevel at the hp limit");
        }

        [Test]
        public void S041_HealAndRegenAtTheHpLimit_ChangeNothingAndAreSavedAgain()
        {
            // Heal (Rules/Combat) clamps to max HP; above max it changes nothing (no hp + amount overflow below 2^31).
            GameSession s = ContinuePlay(HeroWithItem(3, "dew_heal", HpLimit), g =>
            {
                Assert.IsTrue(g.Submit(Command.UseItem(0)).Accepted);
                for (int i = 0; i < 20; i++) Assert.IsTrue(g.Submit(Command.Wait()).Accepted, "wait " + i);
            });
            Assert.AreEqual(HpLimit, s.World.Hero.Hp);
            SaveAndContinue(s, "heal at the hp limit");
        }

        [Test]
        [TestCase(0, TestName = "S041_SturdyDewAtTheHpLimit_SaturatesAndIsSavedAgain")]
        [TestCase(1, TestName = "S041_SturdyDewOneBelowTheHpLimit_GainsOneAndIsSavedAgain")]
        public void S041_SturdyDewNearTheHpLimit(int below)
        {
            StepResult r = null;
            GameSession s = ContinuePlay(HeroWithItem(3, "dew_sturdy", HpLimit - below), g =>
            {
                r = g.Submit(Command.UseItem(0));
                Assert.IsTrue(r.Accepted);
            });
            Assert.AreEqual(6, s.World.Hero.PermHp, "premise: the dew was drunk");
            Assert.AreEqual(HpLimit, s.World.Hero.Hp, "the sturdy dew's HP gain stops at the engine limit");
            HpChangedEvent e = HpChange(r.Events, HpCause.Dew);
            Assert.AreEqual(below, e.Delta, "review 041 W-2: the event carries the HP actually gained");
            Assert.AreEqual(HpLimit, e.HpAfter);
            SaveAndContinue(s, "sturdy dew at the hp limit");
        }

        [Test]
        public void S041_SturdyDewAtThePermLimit_SaturatesAndIsSavedAgain()
        {
            int max = WorldDecoder.MaxStatBoost;
            GameSession s = ContinuePlay(HeroWithItem(3, "dew_sturdy", null, h => h.Perm(max, 0, 0)), g =>
            {
                Assert.IsTrue(g.Submit(Command.UseItem(0)).Accepted);
                Assert.AreEqual(0, g.World.Bag.Count("dew_sturdy"), "premise: the dew was drunk");
            });
            Assert.AreEqual(max, s.World.Hero.PermHp, "perm HP stops at MaxStatBoost");
            SaveAndContinue(s, "sturdy dew at the perm limit");
        }

        [Test]
        public void S041_TemperAtThePermLimit_SaturatesAndIsSavedAgain()
        {
            int max = WorldDecoder.MaxStatBoost;
            // One candidate (no ally next to the hero) → applied at once.
            GameSession s = ContinuePlay(HeroWithItem(3, "charm_temper", null, h => h.Perm(0, max, max)), g =>
            {
                Assert.IsTrue(g.Submit(Command.UseItem(0)).Accepted);
                Assert.AreEqual(0, g.World.Bag.Count("charm_temper"), "premise: the charm was read");
            });
            Assert.AreEqual(max, s.World.Hero.PermAtk, "perm ATK stops at MaxStatBoost");
            Assert.AreEqual(max, s.World.Hero.PermDef, "perm DEF stops at MaxStatBoost");
            SaveAndContinue(s, "temper at the perm limit");

            // The pending-choice path (ChooseItemTarget → ApplyChoice) on a loaded choice: an ally at its limit is tempered.
            ScenarioBuilder b = Builder().Room(5, 3);
            b.Hero("sparknut", 3, 1, 1);
            b.Put("clodpup", 2, Side.Ally, 2, 1).Perm(0, max, max);
            World w = b.Build().World;
            string json = EditedSave(w, "pending.item", "{'item':'charm_temper','candidates':" + TwoMembers + ",'readAt':" + N(w.Now.Quarters) + "}");
            GameSession chosen = ContinuePlay(json, g =>
                Assert.IsTrue(g.Submit(Command.ChooseItemTarget(ChoiceRef.Creature(2))).Accepted));
            Assert.AreEqual(max, chosen.World.Get(2).PermAtk);
            Assert.AreEqual(max, chosen.World.Get(2).PermDef);
            SaveAndContinue(chosen, "temper choice at the perm limit");
        }

        /// <summary>
        /// The deck at <paramref name="path"/> of <paramref name="json"/> with its counters set to <paramref name="draws"/>
        /// draws, <paramref name="draws"/> / size refills and the cards' remaining counts making up draws mod size taken
        /// cards (Deck.Draw's relation) — plus <paramref name="extraTaken"/> more taken cards, which breaks the relation.
        /// </summary>
        private static string WithDeckCounters(string json, string path, int draws, int extraTaken = 0)
        {
            JsonValue deck = JsonReader.Parse(json)["world"];
            foreach (string key in path.Split('.')) deck = deck[key];
            IReadOnlyList<JsonValue> cards = deck["cards"].Items;
            int size = 0;
            foreach (JsonValue c in cards) size += c.Items[1].AsInt;
            int take = draws % size + extraTaken;
            Assert.Less(take, size, "premise: at least one card stays");
            var parts = new List<string>();
            foreach (JsonValue c in cards)
            {
                int weight = c.Items[1].AsInt;
                int t = Math.Min(weight, take);
                take -= t;
                parts.Add("['" + c.Items[0].AsString + "'," + N(weight) + "," + N(weight - t) + "]");
            }
            string raw = "{'cards':[" + string.Join(",", parts) + "],'draws':" + N(draws) + ",'refills':" + N(draws / size) + "}";
            return JsonEdit.Set(json, "world." + path, raw);
        }

        private const string CategoryDeck = "gen.genDecks.category";

        private static int DeckSize(string json, string path)
        {
            JsonValue deck = JsonReader.Parse(json)["world"];
            foreach (string key in path.Split('.')) deck = deck[key];
            int size = 0;
            foreach (JsonValue c in deck["cards"].Items) size += c.Items[1].AsInt;
            return size;
        }

        [TestCase(0, false, TestName = "S041_DeckDrawsAtTheirLimit_GenerateAFloorAndAreSavedAgain")]
        [TestCase(1, false, TestName = "S041_DeckDrawsOneBelowTheirLimit_GenerateAFloorAndAreSavedAgain")]
        [TestCase(0, true, TestName = "S041_AFrozenDeckWithOneCardLeft_RefillsWithoutCountingAndIsSavedAgain")]
        public void S041_DeckDrawsNearTheirLimit_GenerateAFloorAndAreSavedAgain(int below, bool oneLeft)
        {
            // Descending generates floor 2, which draws the item category deck several times (FloorAttempt).
            GameSession start = ScenarioBuilder.FromNewRun(Db, 3, "sparknut", 1, DefaultRules).Build();
            string save = SaveCodec.Encode(start.World);

            GameHost control = ContinueFrom(save, out LoadResult c, out _);
            Assert.IsTrue(c.Ok, c.Message);
            int before = control.Session.World.Gen.GenDecks.Category.DrawCount;
            DescendNow(control);
            int drawn = control.Session.World.Gen.GenDecks.Category.DrawCount - before;
            Assert.GreaterOrEqual(drawn, 2, "premise: the floor draws the category deck at least twice");

            int limit = int.MaxValue;
            int size = DeckSize(save, CategoryDeck);
            // Review 041 R-2: one card left in a frozen deck → the first draw empties it, so a refill happens while frozen.
            int extra = oneLeft ? size - 1 - limit % size : 0;
            GameHost h = ContinueFrom(WithDeckCounters(save, CategoryDeck, limit - below, extra), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, "the deck at " + (limit - below) + " draws loads: " + r.Message);
            if (oneLeft) Assert.AreEqual(1, h.Session.World.Gen.GenDecks.Category.Remaining, "premise: one card left");
            DescendNow(h);
            Deck deck = h.Session.World.Gen.GenDecks.Category;
            Assert.AreEqual(limit, deck.DrawCount, "the draw counter stops at int.MaxValue");
            Assert.AreEqual(limit / deck.Size, deck.RefillCount, "the refill counter stops where the draw counter stopped");
            if (oneLeft)
                Assert.AreEqual(deck.Size - (drawn - 1) % deck.Size, deck.Remaining, "the first draw refilled the frozen deck");
            Assert.AreEqual(JsonWriter.Write(JsonReader.Parse(WorldJson.Encode(control.Session.World))["floor"]["tiles"]),
                JsonWriter.Write(JsonReader.Parse(WorldJson.Encode(h.Session.World))["floor"]["tiles"]),
                "the counters change nothing else: the same floor");
            SaveAndContinue(h.Session, "deck at its draw limit");
        }

        [Test]
        public void S041_ASaturatedDeckLoadsOnlyWithItsFrozenRefillCount()
        {
            string save = SaveCodec.Encode(ScenarioBuilder.FromNewRun(Db, 3, "sparknut", 1, DefaultRules).Build().World);
            // Cards drawn after the counters stopped: the remaining counts no longer follow draws, the refills stay draws / size.
            Assert.IsTrue(Load(WithDeckCounters(save, CategoryDeck, int.MaxValue, 1)).Ok, "saturated deck, cards drawn on");
            string wrongRefills = JsonEdit.Set(WithDeckCounters(save, CategoryDeck, int.MaxValue), "world." + CategoryDeck + ".refills", "0");
            AssertCorrupt(wrongRefills, "saturated draws with refills that never stopped there");
            AssertCorrupt(WithDeckCounters(save, CategoryDeck, int.MaxValue - 1, 1), "below the limit the relation still holds");
        }

        // ---- nextCreatureId: World.AddCreature hands out no Id past the decoder limit (2^30) ----

        private static string WithNextCreatureId(World w, long next) => EditedSave(w, "nextCreatureId", N(next));

        [Test]
        public void S041_NextCreatureIdDecoderLimitIsTheEngineLimit()
        {
            World w = SmallRun().World;
            Assert.AreEqual(World.MaxNextCreatureId, DecoderLimit(v => WithNextCreatureId(w, v), w.NextCreatureIdPeek, int.MaxValue));
            Assert.AreEqual(1 << 30, World.MaxNextCreatureId);
        }

        [TestCase(0, TestName = "S041_RespawnsAtTheNextCreatureIdLimit_SpawnNothingAndAreSavedAgain")]
        [TestCase(1, TestName = "S041_RespawnsOneBelowTheNextCreatureIdLimit_SpawnOnceAndAreSavedAgain")]
        public void S041_RespawnsNearTheNextCreatureIdLimit(int below)
        {
            // W-8's floor: every respawn check finds "too few" wilds, so each one draws, rolls and wants to add a wild.
            GameSession s = ScenarioBuilder.FromNewRun(Db, 3, "sparknut", 2, DefaultRules).Build();
            new PutSpec(s.World.Hero.Id, s.World).Stats(100000, null, 1000, null);
            s.World.Floor.InitialWildCount = 99;
            int next = World.MaxNextCreatureId - below;
            GameHost h = ContinueFrom(WithNextCreatureId(s.World, next), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, r.Message);
            World w = h.Session.World;
            int creatures = w.Creatures.Count;
            int draws = w.Floor.SpawnDeck.DrawCount;
            var spawned = new List<CreatureSpawnedEvent>();
            for (int i = 0; i < 400 && w.Floor.RespawnsDone < 2; i++)
            {
                StepResult step = h.Submit(Command.Wait());
                Assert.IsTrue(step.Accepted, "wait " + i);
                spawned.AddRange(Of<CreatureSpawnedEvent>(step.Events));
            }
            Assert.AreEqual(2, w.Floor.RespawnsDone, "premise: two respawn checks ran (each counts, created or not)");
            Assert.AreEqual(below, spawned.Count, "only the Ids below the limit are handed out");
            foreach (CreatureSpawnedEvent e in spawned) Assert.IsNotNull(w.Get(e.Id), "a spawn event names a real creature");
            Assert.AreEqual(World.MaxNextCreatureId, w.NextCreatureIdPeek, "the counter stops at the limit");
            Assert.LessOrEqual(w.Creatures.Count, creatures + below);
            Assert.AreEqual(draws + 2, w.Floor.SpawnDeck.DrawCount, "review 041 W-1: every check still draws its card");
            SaveAndContinue(h.Session, "respawns at the nextCreatureId limit");
        }

        [Test]
        public void S041_ARespawnCheckAtTheLimitDrawsAndRollsLikeOneThatSpawns()
        {
            // Review 041 W-1 (DECISIONS 2026-12-06): at the limit the check draws the species card, rolls the level and picks
            // the cell, then adds nothing — the Progress stream and the spawn deck end where a spawning check leaves them.
            GameSession s = ScenarioBuilder.FromNewRun(Db, 3, "sparknut", 2, DefaultRules).Build();
            new PutSpec(s.World.Hero.Id, s.World).Stats(100000, null, 1000, null);
            s.World.Floor.InitialWildCount = 99;
            GameHost spawns = ContinueFrom(WithNextCreatureId(s.World, World.MaxNextCreatureId - 1), out LoadResult a, out _);
            GameHost stops = ContinueFrom(WithNextCreatureId(s.World, World.MaxNextCreatureId), out LoadResult b, out _);
            Assert.IsTrue(a.Ok && b.Ok, a.Message + " / " + b.Message);
            for (int i = 0; i < 200 && spawns.Session.World.Floor.RespawnsDone == 0; i++)
            {
                Assert.IsTrue(spawns.Submit(Command.Wait()).Accepted);
                Assert.IsTrue(stops.Submit(Command.Wait()).Accepted);
            }
            Assert.AreEqual(1, spawns.Session.World.Floor.RespawnsDone, "premise: the first check ran");
            Assert.AreEqual(1, stops.Session.World.Floor.RespawnsDone, "premise: the same step ran it at the limit");
            Assert.AreEqual(1, spawns.Session.World.Creatures.Count - stops.Session.World.Creatures.Count, "premise: only one spawned");
            JsonValue x = JsonReader.Parse(WorldJson.Encode(spawns.Session.World));
            JsonValue y = JsonReader.Parse(WorldJson.Encode(stops.Session.World));
            Assert.AreEqual(JsonWriter.Write(x["progress"]), JsonWriter.Write(y["progress"]), "the same Progress rolls");
            Assert.AreEqual(JsonWriter.Write(x["floor"]["spawnDeck"]), JsonWriter.Write(y["floor"]["spawnDeck"]), "the same card drawn");
        }

        // ---- review 041 R-1: a creature id at or past the limit is Corrupt (never an exception out of Decode) ----

        /// <summary>SaveCodec.Decode must answer, never throw (IC-14b: every corrupt input → LoadError.Corrupt).</summary>
        private static LoadResult LoadWithoutThrowing(string json, string tag)
        {
            try
            {
                return Load(json);
            }
            catch (Exception e)
            {
                Assert.Fail(tag + ": Decode threw " + e.GetType().Name + ": " + e.Message);
                return null;
            }
        }

        [TestCase(1 << 30, false)]
        [TestCase(int.MaxValue, false)]
        [TestCase(1 << 30, true)]
        [TestCase(int.MaxValue, true)]
        public void S041_ACreatureIdAtOrPastTheLimitIsCorrupt(int id, bool nextAtLimit)
        {
            World w = SmallRun().World;
            string json = EditedSave(w, "creatures[1].id", N(id));
            if (nextAtLimit) json = JsonEdit.Set(json, "world.nextCreatureId", N(World.MaxNextCreatureId));
            string tag = "creature id " + id + ", nextCreatureId " + (nextAtLimit ? "2^30" : "original");
            LoadResult r = LoadWithoutThrowing(json, tag);
            Assert.IsFalse(r.Ok, tag);
            Assert.AreEqual(LoadError.Corrupt, r.Error, tag + ": " + r.Message);
            AssertRefused(json, tag);
        }

        [Test]
        public void S041_TheLastIdBelowTheLimitLoads()
        {
            World w = SmallRun().World;
            string json = JsonEdit.Set(EditedSave(w, "creatures[1].id", N(World.MaxNextCreatureId - 1)),
                "world.nextCreatureId", N(World.MaxNextCreatureId));
            Assert.IsTrue(LoadWithoutThrowing(json, "id 2^30 − 1").Ok, "the largest id the engine hands out loads");
        }

        /// <summary>
        /// Review 041 R-1 audit: every number of two saves (a mid-run room and the rich fixture) set to each engine/decoder
        /// limit and its neighbours — Decode answers Ok or Corrupt, never an exception.
        /// </summary>
        [Test]
        public void S041_EveryNumberAtTheLimitsNeverThrowsOutOfDecode()
        {
            long[] values = { (1 << 20) - 1, 1 << 20, (1 << 20) + 1, (1 << 30) - 1, 1 << 30, (1 << 30) + 1, int.MaxValue - 1, int.MaxValue };
            var problems = new List<string>();
            int n = 0;
            foreach (string save in new[] { SaveCodec.Encode(SmallRun().World), SaveCodec.Encode(Rich()) })
            {
                foreach (KeyValuePair<string, JsonKind> leaf in Qa.Qa012CorruptSaveTests.LeafPaths(JsonReader.Parse(save)))
                {
                    if (leaf.Value != JsonKind.Number) continue;
                    foreach (long v in values)
                    {
                        n++;
                        try
                        {
                            Load(JsonEdit.Set(save, leaf.Key, N(v)));
                        }
                        catch (Exception e)
                        {
                            problems.Add(leaf.Key + " = " + v + ": " + e.GetType().Name + " " + e.Message);
                        }
                    }
                }
            }
            Assert.Greater(n, 500, "premise: many numbers");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // ---- review 041 W-3: the test hook at the limit ----

        [Test]
        public void S041_SpawnHookAtTheLimitThrowsInvalidOperation()
        {
            GameHost h = ContinueFrom(WithNextCreatureId(SmallRun().World, World.MaxNextCreatureId), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, r.Message);
            var e = Assert.Throws<InvalidOperationException>(() => h.Session.Testing.Spawn("clodpup", 1, Side.Wild, 5, 2));
            StringAssert.Contains("creature Id limit", e.Message);
        }

        // ---- review 041 W-5: hp% at the hp limit ----

        [Test]
        public void S041_RecruitAtTheHpLimit_UsesTheRealHpPercentAndIsSavedAgain()
        {
            // A wild far above its max HP (edited): hp% is huge, so the chance is recruitMin — not the wrapped 0 % (80).
            ScenarioBuilder b = Builder().Room(5, 3).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping);
            World w = b.Build().World;
            Assert.AreEqual(2, w.Creatures[1].Id, "premise: the wild is creatures[1]");
            GameHost h = ContinueFrom(EditedSave(w, "creatures[1].hp", N(HpLimit)), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, r.Message);
            Creature wild = h.Session.World.Get(2);
            Assert.AreEqual(Db.Balance.Get("recruitMin"), RecruitRules.Chance(h.Session.World, wild),
                "hp% far above 100 → the minimum (not the wrapped 0 %, which gives the maximum)");
            Assert.Greater(Targeting.HpPct(wild), 100, "Targeting hp% is far above 100, not the wrapped 0");

            h.Session.Testing.Roll(1); // d100 1 ≤ chance 5 → success
            StepResult step = h.Submit(Command.UseItem(0, TargetRef.Creature(2)));
            Assert.IsTrue(step.Accepted);
            Assert.AreEqual(Side.Ally, wild.Side, "premise: recruited");
            Assert.AreEqual(HpLimit, wild.Hp, "the recruit keeps its hp% → far above max HP, at most the engine limit");
            SaveAndContinue(h.Session, "recruit at the hp limit");
        }

        [Test]
        public void S041_TargetingHpPercentAtTheHpLimitIsNotDanger()
        {
            GameHost h = ContinueFrom(EditedSave(SmallRun().World, "creatures[0].hp", N(HpLimit)), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, r.Message);
            Creature hero = h.Session.World.Hero;
            Assert.AreEqual((int)Math.Min(int.MaxValue, (long)HpLimit * 100 / hero.MaxHp), Targeting.HpPct(hero));
        }

        [TestCase(0, TestName = "S041_SummonAtTheNextCreatureIdLimit_SummonsNothingAndIsSavedAgain")]
        [TestCase(1, TestName = "S041_SummonOneBelowTheNextCreatureIdLimit_SummonsOneAndIsSavedAgain")]
        public void S041_SummonNearTheNextCreatureIdLimit(int below)
        {
            // BossTests F018_AC03's shape without summons: the phase-2 moundmother's burrow_call wants to place two.
            ScenarioBuilder b = Builder().Room(20, 12);
            b.Hero("sparknut", 1, 2, 2);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Phase(2).Hp(80).Hunting(2, 2);
            GameSession s = b.Build();
            GameHost h = ContinueFrom(WithNextCreatureId(s.World, World.MaxNextCreatureId - below), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, r.Message);

            StepResult step = h.Submit(Command.Wait());

            Assert.IsTrue(step.Accepted);
            Assert.IsTrue(Of<MoveUsedEvent>(step.Events).Exists(e => e.UserId == boss.Id && e.MoveId == "burrow_call"),
                "premise: the boss used burrow_call");
            List<CreatureSpawnedEvent> spawned = Of<CreatureSpawnedEvent>(step.Events);
            Assert.AreEqual(below, spawned.Count, "only the Ids below the limit are handed out");
            foreach (CreatureSpawnedEvent e in spawned) Assert.IsNotNull(h.Session.World.Get(e.Id));
            Assert.AreEqual(World.MaxNextCreatureId, h.Session.World.NextCreatureIdPeek);
            SaveAndContinue(h.Session, "summon at the nextCreatureId limit");
            for (int i = 0; i < 10 && !h.Session.World.Run.Ended; i++) h.Submit(Command.Wait());
            if (!h.Session.World.Run.Ended) SaveAndContinue(h.Session, "the fight goes on at the limit");
        }

        [TestCase(1, TestName = "S041_DescendToANormalFloorAtTheNextCreatureIdLimit_HasNoWildsAndIsSavedAgain")]
        [TestCase(4, TestName = "S041_DescendToABossFloorAtTheNextCreatureIdLimit_HasNoBossAndIsSavedAgain")]
        public void S041_DescendAtTheNextCreatureIdLimit(int from)
        {
            // Accepted (DECISIONS 2026-12-06, 041): a boss floor reached at the limit has no boss — only an edited save gets there.
            GameSession s = ScenarioBuilder.FromNewRun(Db, 3, "sparknut", from, DefaultRules).Build();
            GameHost h = ContinueFrom(WithNextCreatureId(s.World, World.MaxNextCreatureId), out LoadResult r, out _);
            Assert.IsTrue(r.Ok, r.Message);
            StepResult step = DescendNow(h);
            World w = h.Session.World;
            Assert.AreEqual(from + 1, w.Floor.Number);
            Assert.AreEqual(from == 4 ? FloorKind.Boss : FloorKind.Normal, w.Floor.Kind, "premise: the floor kind");
            Assert.IsNotNull(w.Hero, "the party arrives");
            foreach (Creature c in w.Creatures) Assert.AreNotEqual(Side.Wild, c.Side, "no wild (and no boss) past the limit");
            Assert.AreEqual(World.MaxNextCreatureId, w.NextCreatureIdPeek);
            Assert.IsEmpty(Of<CreatureSpawnedEvent>(step.Events));
            SaveAndContinue(h.Session, "floor " + w.Floor.Number + " at the nextCreatureId limit");
            for (int i = 0; i < 5; i++) Assert.IsTrue(h.Submit(Command.Wait()).Accepted, "the run plays on: wait " + i);
            SaveAndContinue(h.Session, "after waiting on floor " + w.Floor.Number);
        }

        // =====================================================================================
        // Round-3 leftovers
        // =====================================================================================

        [Test]
        public void W2_ProfileCodecStarterOrderIsTheContentStarterOrder()
        {
            // The codec has no ContentDb, so DS-21's winsByStarter order is a constant there; it must equal species.json.
            JsonValue p = JsonReader.Parse(ProfileCodec.Encode(new Profile()));
            IReadOnlyList<JsonValue> wins = p["winsByStarter"].Items;
            Assert.AreEqual(Db.Starters.Count, wins.Count, "a fresh profile writes the starters only");
            for (int i = 0; i < Db.Starters.Count; i++)
                Assert.AreEqual(Db.Starters[i].Id, wins[i].Items[0].AsString, "starter " + i);
        }
    }
}
