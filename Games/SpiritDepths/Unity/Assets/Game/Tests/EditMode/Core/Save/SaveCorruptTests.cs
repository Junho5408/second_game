using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Tests.Support;
using static SpiritDepths.Tests.Save.SaveFixtures;

namespace SpiritDepths.Tests.Save
{
    /// <summary>
    /// IC-14b / review 021 W-02 / F-019 AC-07: every unreadable save is <see cref="LoadError.Corrupt"/> (never an escaping
    /// NullReferenceException/OverflowException, never Ok with an unknown id); another saveVersion is
    /// <see cref="LoadError.Version"/> without a world (F-019 AC-04).
    /// </summary>
    public class SaveCorruptTests
    {
        // ---- the two cases IC-14b names ----

        [Test]
        public void IC14b_OneUnknownItemIdIsCorrupt()
        {
            AssertCorrupt(EditedSave(Rich(), "bag[0].item", "'no_such_item'"), "bag item");
        }

        [Test]
        public void IC14b_OneMissingKeyIsCorrupt()
        {
            AssertCorrupt(RemovedSave(Rich(), "light"), "light");
        }

        // ---- every key, every node ----

        /// <summary>Paths of every object member of the Rich() world JSON ("floor.traps[0].hidden").</summary>
        private static void KeyPaths(JsonValue v, string path, List<string> into)
        {
            if (v.Kind == JsonKind.Object)
            {
                foreach (KeyValuePair<string, JsonValue> m in v.Members)
                {
                    string child = path.Length == 0 ? m.Key : path + "." + m.Key;
                    into.Add(child);
                    KeyPaths(m.Value, child, into);
                }
            }
            else if (v.Kind == JsonKind.Array)
            {
                for (int i = 0; i < v.Items.Count; i++) KeyPaths(v.Items[i], path + "[" + i + "]", into);
            }
        }

        /// <summary>Paths of every value (members and array items).</summary>
        private static void NodePaths(JsonValue v, string path, List<string> into)
        {
            if (path.Length > 0) into.Add(path);
            if (v.Kind == JsonKind.Object)
            {
                foreach (KeyValuePair<string, JsonValue> m in v.Members) NodePaths(m.Value, path.Length == 0 ? m.Key : path + "." + m.Key, into);
            }
            else if (v.Kind == JsonKind.Array)
            {
                for (int i = 0; i < v.Items.Count; i++) NodePaths(v.Items[i], path + "[" + i + "]", into);
            }
        }

        private static JsonValue RichJson() => WorldJson.ToJson(Rich());

        private static JsonValue At(JsonValue root, string path)
        {
            JsonValue v = root;
            foreach (string part in path.Replace("[", ".[").Split('.'))
            {
                if (part.Length == 0) continue;
                v = part[0] == '[' ? v.Items[int.Parse(part.Substring(1, part.Length - 2), System.Globalization.CultureInfo.InvariantCulture)] : v[part];
            }
            return v;
        }

        [Test]
        public void W02_RemovingAnyKeyIsCorrupt()
        {
            var paths = new List<string>();
            KeyPaths(RichJson(), "", paths);
            Assert.Greater(paths.Count, 200, "the Rich world has every DS-20 key");
            var loaded = new List<string>();
            World w = Rich();
            foreach (string p in paths)
            {
                LoadResult r = Load(RemovedSave(w, p));
                if (r.Ok || r.Error != LoadError.Corrupt) loaded.Add(p + " → " + r.Error);
            }
            CollectionAssert.IsEmpty(loaded, "keys whose absence was not detected");
        }

        [Test]
        public void W02_AWrongKindAnywhereIsCorrupt()
        {
            // Numbers become a string, nulls (nullable ints, strings, positions, objects) a bool, everything else a number:
            // no DS-20 value accepts that.
            JsonValue root = RichJson();
            var paths = new List<string>();
            NodePaths(root, "", paths);
            var loaded = new List<string>();
            World w = Rich();
            foreach (string p in paths)
            {
                JsonKind kind = At(root, p).Kind;
                string raw = kind == JsonKind.Number ? "'x'" : kind == JsonKind.Null ? "true" : "7";
                LoadResult r = Load(EditedSave(w, p, raw));
                if (r.Ok || r.Error != LoadError.Corrupt) loaded.Add(p + " = " + raw + " → " + r.Error);
            }
            CollectionAssert.IsEmpty(loaded, "values of the wrong kind that were accepted");
        }

        // ---- unknown content ids (the internal API accepts them silently) ----

        [TestCase("bag[2].item", "'glow_fruitz'")]
        [TestCase("identify.assigned[0][0]", "'no_dew'")]
        [TestCase("identify.assigned[0][1]", "'mauve'")]
        [TestCase("identify.identified[0]", "'charm_none'")]
        [TestCase("gen.roomDecks[0].region", "'swamp'")]
        [TestCase("gen.roomDecks[0].deck.cards[0][0]", "'room_lava'")]
        [TestCase("gen.trapDecks[0].deck.cards[0][0]", "'trap_lava'")]
        [TestCase("gen.genDecks.category.cards[0][0]", "'gems'")]
        [TestCase("gen.genDecks.kinds[0].category", "'gems'")]
        [TestCase("gen.genDecks.kinds[0].deck.cards[0][0]", "'dew_none'")]
        [TestCase("gen.guarantees[0].item", "'dew_none'")]
        [TestCase("gen.guarantees[0].bundle", "99")]
        [TestCase("pending.learnQueue[0].move", "'no_move'")]
        [TestCase("pending.item.item", "'charm_none'")]
        [TestCase("pending.item.candidates[1]", "{'item':'dew_none'}")]
        [TestCase("floor.region", "'swamp'")]
        [TestCase("floor.rememberedItems[0][2]", "'dew_none'")]
        [TestCase("floor.traps[0].trap", "'trap_lava'")]
        [TestCase("floor.piles[0].stacks[0].item", "'fruit_none'")]
        [TestCase("floor.spawnDeck.cards[0][0]", "'dragon'")]
        [TestCase("floor.diagnostics.rooms[0].type", "'room_lava'")]
        [TestCase("floor.diagnostics.placements[0].item", "'fruit_none'")]
        [TestCase("creatures[0].species", "'dragon'")]
        [TestCase("creatures[0].element", "'plasma'")]
        [TestCase("creatures[0].knot", "'knot_none'")]
        [TestCase("creatures[0].moves[0]", "'no_move'")]
        [TestCase("creatures[2].cooldowns[0][0]", "'no_move'")]
        [TestCase("creatures[2].statuses[0].id", "'no_status'")]
        [TestCase("creatures[2].forcedMove", "'no_move'")]
        [TestCase("run.starter", "'dragon'")]
        [TestCase("run.finalAllies[0]", "'dragon'")]
        public void W02_UnknownIdIsCorrupt(string path, string raw)
        {
            AssertCorrupt(EditedSave(Rich(), path, raw), path);
        }

        // ---- ranges, spellings, numbers ----

        [TestCase("progress.inc", "'1234567890abcdef0'", TestName = "W02_HexTooLong")]
        [TestCase("progress.inc", "'ffffffffffffffffff'", TestName = "W02_HexOverflow")]
        [TestCase("progress.state", "'0123456789ABCDEF'", TestName = "W02_HexUpperCase")]
        [TestCase("progress.state", "'0123456789abcdeg'", TestName = "W02_HexNotHex")]
        [TestCase("progress.state", "'-123456789abcdef'", TestName = "W02_HexSign")]
        [TestCase("progress.inc", "'0000000000000002'", TestName = "W02_IncEven")]
        [TestCase("now", "99999999999", TestName = "W02_IntOverflow")]
        [TestCase("now", "1.5", TestName = "W02_NotAnInteger")]
        [TestCase("now", "1e3", TestName = "W02_Exponent")]
        [TestCase("run.seed", "-1", TestName = "W02_SeedNegative")]
        [TestCase("run.seed", "4294967296", TestName = "W02_SeedTooBig")]
        [TestCase("run.result", "'abandon'", TestName = "W02_AbandonIsNeverAWorldResult")]
        [TestCase("run.result", "'Victory'", TestName = "W02_EnumSpelling")]
        [TestCase("party.mode", "'rush'", TestName = "W02_UnknownMode")]
        [TestCase("party.hero", "3", TestName = "W02_HeroIsAWild")]
        [TestCase("party.allies", "[2]", TestName = "W02_AllyMissingFromParty")]
        [TestCase("party.allies", "[2,4,2]", TestName = "W02_AllyTwice")]
        [TestCase("bag[16]", "null", TestName = "W02_BagSeventeenSlots")]
        [TestCase("bag[0].count", "0", TestName = "W02_BagCountZero")]
        [TestCase("floor.tiles[1]", "'#..?..#'", TestName = "W02_UnknownTileLetter")]
        [TestCase("floor.tiles[1]", "'#....#'", TestName = "W02_ShortRow")]
        [TestCase("floor.remembered[1]", "'0020000'", TestName = "W02_RememberedNotBinary")]
        [TestCase("floor.width", "0", TestName = "W02_ZeroWidth")]
        [TestCase("floor.arrival", "[7,1]", TestName = "W02_ArrivalOutsideGrid")]
        [TestCase("floor.stairsDown", "[1,6]", TestName = "W02_StairsOutsideGrid")]
        [TestCase("floor.traps[0].y", "-1", TestName = "W02_TrapOutsideGrid")]
        [TestCase("floor.piles[0].stacks", "[]", TestName = "W02_EmptyPile")]
        [TestCase("floor.piles[1]", "{'x':2,'y':3,'stacks':[{'item':'dew_heal','count':1}]}", TestName = "W02_TwoPilesOnOneCell")]
        [TestCase("floor.spawnDeck.cards", "[]", TestName = "W02_DeckWithoutCards")]
        [TestCase("floor.spawnDeck.cards[0][1]", "0", TestName = "W02_CardWeightZero")]
        [TestCase("floor.spawnDeck.cards[0]", "['clodpup',1]", TestName = "W02_CardTupleShort")]
        [TestCase("gen.roomDecks[1].region", "'moss'", TestName = "W02_RegionTwice")]
        [TestCase("floor.diagnostics.deckDraws[1]", "['roomDeck',2]", TestName = "W02_DeckDrawsKeyTwice")]
        [TestCase("creatures[1].id", "1", TestName = "W02_CreatureIdsNotAscending")]
        [TestCase("creatures[0].id", "0", TestName = "W02_CreatureIdZero")]
        [TestCase("creatures[0].hp", "-1", TestName = "W02_NegativeHp")]
        [TestCase("creatures[0].side", "'neutral'", TestName = "W02_UnknownSide")]
        [TestCase("creatures[0].perm", "[1,2]", TestName = "W02_PermTupleShort")]
        [TestCase("creatures[1].override", "[1,2,3]", TestName = "W02_OverrideTupleShort")]
        [TestCase("creatures[2].statuses[0].dur", "-2", TestName = "W02_NegativeDuration")]
        [TestCase("pending.item.candidates[0]", "{'creature':1,'item':'dew_heal'}", TestName = "W02_CandidateWithTwoKeys")]
        [TestCase("pending.item.candidates[0]", "{'monster':1}", TestName = "W02_CandidateUnknownKey")]
        [TestCase("log[0].c", "'gossip'", TestName = "W02_UnknownLogCategory")]
        [TestCase("floor", "[]", TestName = "W02_FloorIsAnArray")]
        public void W02_BadValueIsCorrupt(string path, string raw)
        {
            AssertCorrupt(EditedSave(Rich(), path, raw), path + " = " + raw);
        }

        // ---- review 012 R-2: world invariants (each would throw later or soft-lock the run) ----
        // Rich(): now 12 (3.0 turns), creatures next 12; hero #1 (1,1), ally #2 (2,1), wild #3 (4,3), ally #4 (5,2) on a 7×6
        // Room(5,4) floor 1 with maxFloor 2 and nextCreatureId 5; focus #3, lastHeroTarget #3, learnQueue [#1], tempering candidates [#1, #2].

        [Test]
        public void R2_CreatureActingBeforeNowIsCorrupt()
        {
            AssertCorrupt(EditedSave(Rich(), "creatures[2].next", "11"), "next 11 < now 12");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[2].next", "12")).Ok, "next == now loads");
        }

        [TestCase(-3, 1, TestName = "R2_CreatureLeftOfTheGridIsCorrupt")]
        [TestCase(7, 1, TestName = "R2_CreatureRightOfTheGridIsCorrupt")]
        [TestCase(1, 6, TestName = "R2_CreatureBelowTheGridIsCorrupt")]
        public void R2_CreatureOffTheGridIsCorrupt(int x, int y)
        {
            string json = EditedSave(Rich(), "creatures[0].x", x.ToString(System.Globalization.CultureInfo.InvariantCulture));
            AssertCorrupt(JsonEdit.Set(json, "world.creatures[0].y", y.ToString(System.Globalization.CultureInfo.InvariantCulture)), "hero at " + x + "," + y);
        }

        [Test]
        public void R2_CreatureOnAWallIsCorrupt()
        {
            AssertCorrupt(EditedSave(Rich(), "creatures[0].y", "0"), "hero on the wall (1,0)");
            AssertCorrupt(EditedSave(Rich(), "floor.tiles[1]", "'#S.+..#'"), "hero on a secret door (1,1)");
        }

        [Test]
        public void R2_TwoCreaturesOnOneCellIsCorrupt()
        {
            AssertCorrupt(EditedSave(Rich(), "creatures[1].x", "1"), "ally #2 on the hero's cell (1,1)");
        }

        [TestCase("aiGoal")]
        [TestCase("lastSeen")]
        public void R2_AiCellOffTheGridIsCorrupt(string key)
        {
            AssertCorrupt(EditedSave(Rich(), "creatures[2]." + key, "[50,2]"), key + " off the grid");
        }

        [Test]
        public void R2_CreaturesWithoutAFloorAreCorrupt()
        {
            AssertCorrupt(EditedSave(Rich(), "floor", "null"), "creatures but no floor");
            // Only the floor rule applies here: one wild, no party, nothing pending.
            World w = Blank();
            Put(w, "clodpup", 1, Side.Wild, 1, 1);
            AssertCorrupt(SaveCodec.Encode(w), "a wild without a floor");
        }

        [Test]
        public void R2_RunInProgressWithoutAHeroIsCorrupt()
        {
            // #1 becomes a wild, the party has no hero.
            string noHero = JsonEdit.Set(EditedSave(Rich(), "creatures[0].side", "'wild'"), "world.party.hero", "null");
            AssertCorrupt(noHero, "no hero, run in progress");
            // Without Rich()'s pending temper choice: its candidate #1 is no party member any more once it is a wild (review 040
            // R-1 refuses that, whatever the run result).
            LoadResult ended = Load(JsonEdit.Set(JsonEdit.Set(noHero, "world.run.result", "'defeat'"), "world.pending.item", "null"));
            Assert.IsTrue(ended.Ok, "an ended run may have no hero: " + ended.Message);
        }

        [Test]
        public void R2_CandidateCreatureMustExist()
        {
            Assert.IsTrue(Load(EditedSave(Rich(), "pending.item.candidates[0].creature", "4")).Ok, "ally #4 is a valid candidate");
            string gone = JsonEdit.Set(EditedSave(Rich(), "pending.item.candidates[0].creature", "99"), "world.nextCreatureId", "100");
            AssertCorrupt(gone, "candidate #99");
            // Review 040 W-4: pinned to the existence check itself (CheckReferences) — the later party rule and the
            // ApplyChoice trial would refuse #99 too, so only the message shows which check fired.
            StringAssert.Contains("candidate creature #99 does not exist", Load(gone).Message);
        }

        [Test]
        public void R2_UnknownCandidateKindIsCorruptByTheIdCheck()
        {
            // Review 040 W-4: an identify choice (item-kind candidates) with an unknown kind is refused by the content id check
            // while the candidates are read (ReadPending → Item), not only by the later bag rule or the trial.
            World w = Rich();
            string json = EditedSave(w, "pending.item", "{'item':'charm_identify','candidates':[{'item':'dew_heal'},{'item':'dew_none'}],'readAt':"
                + w.Now.Quarters.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}");
            AssertCorrupt(json, "unknown kind dew_none");
            StringAssert.Contains("unknown item 'dew_none'", Load(json).Message);
        }

        [Test]
        public void R2_LearnQueueMembers()
        {
            AssertCorrupt(EditedSave(Rich(), "pending.learnQueue[0].member", "5"), "member id not yet handed out");
            AssertCorrupt(EditedSave(Rich(), "pending.learnQueue[0].member", "0"), "member id 0");
            // A queued request of a gone member is legal (GrowthRules skips it) unless it is the waiting choice.
            string waiting = EditedSave(Rich(), "pending.learnWaiting", "true");
            Assert.IsTrue(Load(waiting).Ok, "waiting choice of the hero");
            AssertCorrupt(JsonEdit.Set(waiting, "world.pending.learnQueue[0].member", "3"), "waiting choice of a wild");
            AssertCorrupt(JsonEdit.Set(waiting, "world.pending.learnQueue", "[]"), "waiting without a request");
        }

        [Test]
        public void R6_FocusMustBeAHandedOutId()
        {
            AssertCorrupt(EditedSave(Rich(), "party.focus", "0"), "focus id 0");
            AssertCorrupt(EditedSave(Rich(), "party.focus", "5"), "focus id not yet handed out (nextCreatureId 5)");
            Assert.IsTrue(Load(EditedSave(Rich(), "party.focus", "2")).Ok, "an existing (just recruited) creature until FocusPhase releases it");
            // A focus whose creature is gone is released by FocusPhase only at the next whole time (review 012 R-6), so it loads.
            World w = Rich();
            w.RemoveCreature(w.Get(3), RemovalReason.Released);
            Assert.AreEqual(3, Reload(w).Party.FocusId);
        }

        [Test]
        public void R2_LastHeroTargetMustBeAHandedOutId()
        {
            AssertCorrupt(EditedSave(Rich(), "lastHeroTarget", "5"), "id not yet handed out");
            AssertCorrupt(EditedSave(Rich(), "lastHeroTarget", "0"), "id 0");
            // The target fainted: MoveUse never clears lastHeroTarget, so a gone id loads.
            World w = Rich();
            w.RemoveCreature(w.Get(3), RemovalReason.Fainted);
            w.Party.FocusId = null;
            Assert.AreEqual(3, Reload(w).LastHeroTargetId);
        }

        [Test]
        public void R2_FloorNumberMustBeAContentFloor()
        {
            AssertCorrupt(EditedSave(Rich(), "floor.number", "0"), "floor 0");
            string count = Db.Floors.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string past = JsonEdit.Set(EditedSave(Rich(), "floor.number", (Db.Floors.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)),
                "world.run.maxFloor", count);
            AssertCorrupt(past, "floor past the last");
            string last = JsonEdit.Set(EditedSave(Rich(), "floor.number", count), "world.run.maxFloor", count);
            Assert.IsTrue(Load(last).Ok, "the last floor loads");
        }

        [Test]
        public void R2_MaxFloorBelowTheCurrentFloorIsCorrupt()
        {
            AssertCorrupt(EditedSave(Rich(), "run.maxFloor", "0"), "maxFloor 0 on floor 1");
            Assert.IsTrue(Load(EditedSave(Rich(), "run.maxFloor", "1")).Ok, "maxFloor == floor");
        }

        // ---- DS-20 값 범위 (QA 012 BUG-1..3): rules not covered by Qa012BugReproTests. Rich(): now 12 quarters (3.0 turns). ----

        private static string N(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

        [TestCase("timeEventsDoneAt", "13", TestName = "Range_TimeEventsDoneAtAfterNow")]
        [TestCase("nextCreatureId", "0", TestName = "Range_NextCreatureIdZero")]
        [TestCase("nextCreatureId", "1073741825", TestName = "Range_NextCreatureIdAboveTheCeiling")]
        [TestCase("log[0].t", "13", TestName = "Range_LogLineAfterNow")]
        [TestCase("floor.arrivalTime", "13", TestName = "Range_ArrivalAfterNow")]
        [TestCase("pending.item.readAt", "13", TestName = "Range_ReadAtAfterNow")]
        [TestCase("pending.item.readAt", "-1", TestName = "Range_ReadAtNegative")]
        [TestCase("creatures[0].exp", "20", TestName = "Range_ExpReachingTheNextLevel")] // hero Lv 3: need(3) = 5 × (3 + 1)
        [TestCase("creatures[0].dazeImmuneFrom", "13", TestName = "Range_DazeImmunityAfterNow")]
        [TestCase("creatures[0].bossPhase", "1", TestName = "Range_PhaseOfANonBoss")]
        [TestCase("creatures[0].perm[1]", "-1", TestName = "Range_NegativePermAtk")]
        [TestCase("creatures[0].perm[2]", "-1", TestName = "Range_NegativePermDef")]
        [TestCase("creatures[0].level", "0", TestName = "Range_LevelZero")]
        [TestCase("creatures[2].cooldowns[0][1]", "12", TestName = "Range_CooldownAlreadyOver")]
        [TestCase("creatures[2].statuses[0].at", "13", TestName = "Range_StatusAppliedAfterNow")]
        [TestCase("creatures[2].statuses[0].at", "-1", TestName = "Range_StatusAppliedBeforeTimeZero")]
        [TestCase("creatures[2].statuses[0].dur", "2147483647", TestName = "Range_StatusEndOverflows")]
        [TestCase("gen.guarantees[0].remaining", "3", TestName = "Range_GuaranteeAboveTheBundle")] // bundle 0 has 2 bond_ribbon (SPIRITDEPTHS-043)
        [TestCase("gen.lampFloor", "5", TestName = "Range_LampOnABossFloor")]
        [TestCase("floor.spawnDeck.draws", "1", TestName = "Range_DeckDrawsWithoutTakenCards")]
        [TestCase("floor.spawnDeck.refills", "1", TestName = "Range_DeckRefillsWithoutDraws")]
        [TestCase("floor.respawnsDone", "1", TestName = "Range_RespawnBeforeTheFirstCheckTime")] // arrival 1.5, now 3: no check yet
        public void Range_ValueOutsideItsRuleRangeIsCorrupt(string path, string raw)
        {
            AssertCorrupt(EditedSave(Rich(), path, raw), path + " = " + raw);
        }

        [Test]
        public void Range_ContentDerivedLimits()
        {
            int stackMax = Db.Item("dew_heal").StackMax;
            Assert.IsTrue(Load(EditedSave(Rich(), "bag[0].count", N(stackMax))).Ok, "a full stack loads");
            AssertCorrupt(EditedSave(Rich(), "bag[0].count", N(stackMax + 1)), "bag stack above stackMax");

            int light = System.Math.Max(Db.Balance.Get("lightMax"), Db.Balance.Get("lightStart"));
            Assert.IsTrue(Load(EditedSave(Rich(), "light", N(light))).Ok, "full light loads");
            Assert.IsTrue(Load(EditedSave(Rich(), "light", "0")).Ok, "light out loads");

            int unseen = Db.Balance.Get("focusUnseenTurns");
            Assert.IsTrue(Load(EditedSave(Rich(), "party.focusUnseen", N(unseen - 1))).Ok, "one unseen turn before the release loads");
            AssertCorrupt(EditedSave(Rich(), "party.focusUnseen", N(unseen)), "FocusPhase would have released the focus");

            int waits = Db.Balance.Get("investigateWaits");
            // Review 012 R-7: not capped by balance.investigateWaits — sourceless hits at the goal push the count past it in play
            // (SaveRangeFuzzTests). Review 012 W-10 / SPIRITDEPTHS-040: one wait per own action, each action moves next on —
            // so the count never passes the wild's own next (12 here).
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[2].investigateWaits", N(waits))).Ok, "waits counted up to the limit load");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[2].investigateWaits", N(waits + 1))).Ok, "waits past the limit load");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[2].investigateWaits", "12")).Ok, "a count up to the wild's next action loads");
            AssertCorrupt(EditedSave(Rich(), "creatures[2].investigateWaits", "13"), "more waits than quarters the wild has lived");
            AssertCorrupt(EditedSave(Rich(), "creatures[2].investigateWaits", "2147483647"), "a count that wraps on the next wait");
            AssertCorrupt(EditedSave(Rich(), "creatures[2].investigateWaits", "-1"), "a negative count");

            long flee = 12 + 4L * Db.Balance.Get("traitFleeTurns");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[2].fleeUntil", N(flee))).Ok, "a flee started now loads");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[2].fleeUntil", "0")).Ok, "a flee that is over loads (the brain clears it)");
            AssertCorrupt(EditedSave(Rich(), "creatures[2].fleeUntil", N(flee + 1)), "a flee longer than traitFleeTurns");

            int maxLevel = Db.Progression.MaxLevel;
            string top = JsonEdit.Set(EditedSave(Rich(), "creatures[0].level", N(maxLevel)), "world.creatures[0].exp", "0");
            Assert.IsTrue(Load(top).Ok, "the hero at the maximum level loads");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[0].exp", N(Db.NeedExp(3) - 1))).Ok, "need − 1 (the ally cap) loads");

            Assert.IsTrue(Load(EditedSave(Rich(), "gen.lampFloor", "0")).Ok, "no lamp floor chosen loads");
            Assert.IsTrue(Load(EditedSave(Rich(), "nextCreatureId", N(1 << 30))).Ok, "the id ceiling itself loads");
        }

        [Test]
        public void Range_BossPhaseFollowsTheSpecies()
        {
            // The wild #3 as a moundmother boss (two phases): 1 and 2 load, 0 and 3 do not.
            string boss = JsonEdit.Set(JsonEdit.Set(EditedSave(Rich(), "creatures[2].species", "'moundmother'"), "world.creatures[2].boss", "true"),
                "world.creatures[2].bossPhase", "1");
            Assert.IsTrue(Load(boss).Ok, "phase 1: " + Load(boss).Message);
            Assert.IsTrue(Load(JsonEdit.Set(boss, "world.creatures[2].bossPhase", "2")).Ok, "phase 2");
            AssertCorrupt(JsonEdit.Set(boss, "world.creatures[2].bossPhase", "0"), "a boss without a phase");
            AssertCorrupt(JsonEdit.Set(boss, "world.creatures[2].bossPhase", "3"), "a third phase");
        }

        [Test]
        public void Range_ConsistentDeckCountersLoad()
        {
            // spawnDeck = [clodpup ×1, frostcap ×2]: two cards taken = draws 2; one full cycle more = draws 5, refills 1.
            string taken = JsonEdit.Set(JsonEdit.Set(EditedSave(Rich(), "floor.spawnDeck.cards[1][2]", "0"), "world.floor.spawnDeck.draws", "2"),
                "world.floor.spawnDeck.refills", "0");
            Assert.IsTrue(Load(taken).Ok, Load(taken).Message);
            string cycled = JsonEdit.Set(JsonEdit.Set(taken, "world.floor.spawnDeck.draws", "5"), "world.floor.spawnDeck.refills", "1");
            Assert.IsTrue(Load(cycled).Ok, Load(cycled).Message);
            AssertCorrupt(JsonEdit.Set(taken, "world.floor.spawnDeck.draws", "3"), "one draw too many");
        }

        [Test]
        public void Range_TheNextTimeEventIsNeverBeforeNow()
        {
            // TurnEngine runs every time event before an action at the same or a later time. now = 12.
            Assert.IsTrue(Load(EditedSave(Rich(), "timeEventsDoneAt", "9")).Ok, "events done at 2.25: the next whole turn 3.0 is now");
            AssertCorrupt(EditedSave(Rich(), "timeEventsDoneAt", "4"), "the whole turn 2.0 was never processed");
            // A status ending at 2.5 (applied 0.5, 2 turns) lies between events done at 2.25 and now 3.0.
            string status = JsonEdit.Set(JsonEdit.Set(EditedSave(Rich(), "timeEventsDoneAt", "9"), "world.creatures[2].statuses[0].at", "2"),
                "world.creatures[2].statuses[0].dur", "2");
            AssertCorrupt(status, "status end 2.5 before now");
            Assert.IsTrue(Load(JsonEdit.Set(status, "world.creatures[2].statuses[0].dur", "3")).Ok, "status end 3.5 after now");
            // An ended run is never advanced: only the plain ranges apply.
            Assert.IsTrue(Load(JsonEdit.Set(EditedSave(Rich(), "timeEventsDoneAt", "4"), "world.run.result", "'defeat'")).Ok, "ended run");
        }

        [Test]
        public void Range_StatesTheRulesProduceLoad()
        {
            // Fields left unchecked or checked loosely on purpose (DS-20 값 범위 "검사하지 않음"): each of these is a state the
            // engine (or its test hooks) can make.
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[1].hp", "999")).Ok, "HP above max HP (max HP can drop without cutting HP)");
            Assert.IsTrue(Load(EditedSave(Rich(), "floor.piles[0].stacks[0].count", "99")).Ok, "a floor stack above stackMax (piles merge)");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[0].perm[0]", "60")).Ok, "large permanent boosts");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[2].next", "100000")).Ok, "a far next action");
            Assert.IsTrue(Load(EditedSave(Rich(), "creatures[2].cooldowns[0][1]", "100000")).Ok, "a long cooldown (test hooks set any)");
            Assert.IsTrue(Load(EditedSave(Rich(), "floor.initialWilds", "50")).Ok, "initialWilds is compared only");
            // floor.respawnsDone grows with time (one per respawn check) — its time-relative limit: EditedSaveHardeningTests.
        }

        [Test]
        public void Range_LevelAboveMaxAndHugeLevelAreCorruptThroughTheHost()
        {
            // QA 012 BUG-1 through GameHost on the Rich() save: Corrupt, nothing thrown, the save kept.
            foreach (string level in new[] { N(Db.Progression.MaxLevel + 1), "2147483647" })
            {
                string json = EditedSave(Rich(), "creatures[2].level", level);
                var store = new MemorySaveStore();
                store.WriteRun(json);
                var h = new GameHost(Db, store, DefaultRules);
                LoadResult r = h.ContinueRun();
                Assert.AreEqual(LoadError.Corrupt, r.Error, level);
                Assert.IsNull(h.Session, level);
                Assert.AreEqual(json, store.ReadRun(), level);
            }
        }

        // ---- review 012 R-1: the floor size is checked before anything is allocated ----

        private static string FloorShaped(int width, int height, string row, int rows)
        {
            var r = new System.Text.StringBuilder("[");
            var m = new System.Text.StringBuilder("[");
            for (int i = 0; i < rows; i++)
            {
                r.Append(i == 0 ? "'" : ",'").Append(row).Append('\'');
                m.Append(i == 0 ? "'" : ",'").Append(new string('0', row.Length)).Append('\'');
            }
            r.Append(']');
            m.Append(']');
            string json = EditedSave(Rich(), "floor.width", width.ToString(System.Globalization.CultureInfo.InvariantCulture));
            json = JsonEdit.Set(json, "world.floor.height", height.ToString(System.Globalization.CultureInfo.InvariantCulture));
            json = JsonEdit.Set(json, "world.floor.tiles", r.ToString());
            return JsonEdit.Set(json, "world.floor.remembered", m.ToString());
        }

        [Test]
        public void R1_HugeWidthWithAShortRowIsCorruptWithoutAllocating()
        {
            AssertCorrupt(FloorShaped(int.MaxValue, 1, "#", 1), "width int.MaxValue");
            AssertCorrupt(FloorShaped(1000000000, 2, "##", 2), "width 1e9");
        }

        [Test]
        public void R1_FloorLargerThanAnyContentFloorIsCorrupt()
        {
            int maxW = Db.Layout.MapWidth, maxH = Db.Layout.MapHeight;
            foreach (var boss in Db.Bosses)
            {
                maxH = System.Math.Max(maxH, boss.MapRows.Count);
                foreach (string row in boss.MapRows) maxW = System.Math.Max(maxW, row.Length);
            }
            LoadResult largest = Load(FloorShaped(maxW, maxH, new string('.', maxW), maxH));
            Assert.IsTrue(largest.Ok, "the largest content floor loads: " + largest.Message);
            AssertCorrupt(FloorShaped(maxW + 1, maxH, new string('.', maxW + 1), maxH), "one column too wide");
            AssertCorrupt(FloorShaped(maxW, maxH + 1, new string('.', maxW), maxH + 1), "one row too high");
        }

        [Test]
        public void R1_RememberedRowsAreCheckedLikeTheTiles()
        {
            AssertCorrupt(EditedSave(Rich(), "floor.remembered[5]", "'000000'"), "short remembered row");
            AssertCorrupt(RemovedSave(Rich(), "floor.remembered[5]"), "missing remembered row");
        }

        [Test]
        public void W02_NullWhereDs20AllowsNoneIsCorrupt()
        {
            foreach (string p in new[] { "run", "run.starter", "run.result", "now", "progress", "party", "bag", "identify", "gen", "gen.genDecks",
                         "dropDecks", "pending", "creatures", "log", "floor.tiles", "floor.arrival", "creatures[0].species", "creatures[0].moves",
                         "creatures[0].perm", "pending.item.candidates", "floor.diagnostics" })
            {
                AssertCorrupt(EditedSave(Rich(), p, "null"), p + " = null");
            }
        }

        [Test]
        public void W01_NullableValuesAreAccepted()
        {
            World w = Rich();
            foreach (string p in new[] { "run.cause", "gen.specialDeck", "gen.genDecks.category", "dropDecks.category",
                         "floor.diagnostics.rooms[0].type", "floor.stairsDown", "floor.bossStairs", "floor.spawnDeck", "lastHeroTarget",
                         "party.focus", "pending.item", "creatures[0].knot", "creatures[0].override", "creatures[2].aiGoal",
                         "creatures[2].forcedMove", "creatures[0].dazeImmuneFrom", "creatures[2].fleeUntil", "creatures[0].moves[2]", "bag[0]" })
            {
                LoadResult r = Load(EditedSave(w, p, "null"));
                Assert.IsTrue(r.Ok, p + " = null should load: " + r.Message);
            }
        }

        [Test]
        public void IC14b_UnknownExtraKeysAndGameVersionAreIgnored()
        {
            World w = Rich();
            string json = JsonEdit.Set(JsonEdit.Set(SaveCodec.Encode(w), "gameVersion", "'9.9.9'"), "world.extra", "{'a':1}");
            LoadResult r = Load(json);
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(WorldJson.Encode(w), WorldJson.Encode(r.World));
        }

        // ---- header and version (F-019 AC-04) ----

        [TestCase(2)]
        [TestCase(0)]
        [TestCase(-1)]
        public void F019_AC04_OtherVersionIsVersionWithoutWorld(int version)
        {
            string json = JsonEdit.Set(SaveCodec.Encode(Rich()), "saveVersion", version.ToString(System.Globalization.CultureInfo.InvariantCulture));
            LoadResult r = Load(json);
            Assert.IsFalse(r.Ok);
            Assert.AreEqual(LoadError.Version, r.Error);
            Assert.AreEqual(version, r.FoundVersion);
            Assert.IsNull(r.World);
            Assert.AreEqual(version, SaveCodec.PeekVersion(json));
        }

        [Test]
        public void F019_AC04_OtherVersionIsNotDecodedEvenWhenItsBodyIsGarbage()
        {
            LoadResult r = Load("{\"saveVersion\":2,\"world\":\"something new\"}");
            Assert.AreEqual(LoadError.Version, r.Error);
            Assert.AreEqual(2, r.FoundVersion);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("{")]
        [TestCase("not json")]
        [TestCase("[1]")]
        [TestCase("{}")]
        [TestCase("{\"saveVersion\":\"1\",\"world\":{}}")]
        [TestCase("{\"saveVersion\":1.5,\"world\":{}}")]
        [TestCase("{\"saveVersion\":99999999999,\"world\":{}}")]
        [TestCase("{\"saveVersion\":null,\"world\":{}}")]
        public void F019_UnreadableHeaderIsCorruptWithVersionZero(string json)
        {
            LoadResult r = Load(json);
            Assert.AreEqual(LoadError.Corrupt, r.Error);
            Assert.AreEqual(0, r.FoundVersion);
            Assert.IsNull(r.World);
            Assert.IsNull(SaveCodec.PeekVersion(json));
        }

        [TestCase("{\"saveVersion\":1}")]
        [TestCase("{\"saveVersion\":1,\"world\":null}")]
        [TestCase("{\"saveVersion\":1,\"world\":[]}")]
        [TestCase("{\"saveVersion\":1,\"world\":{}}")]
        public void F019_V1WithoutAWorldIsCorruptWithVersionOne(string json)
        {
            LoadResult r = Load(json);
            Assert.AreEqual(LoadError.Corrupt, r.Error);
            Assert.AreEqual(1, r.FoundVersion);
            Assert.AreEqual(1, SaveCodec.PeekVersion(json));
        }

        [Test]
        public void IC14b_HeaderOfTheEncodedSave()
        {
            World w = Rich();
            JsonValue j = JsonReader.Parse(SaveCodec.Encode(w));
            Assert.AreEqual(3, j.Members.Count);
            Assert.AreEqual("saveVersion", j.Members[0].Key);
            Assert.AreEqual("gameVersion", j.Members[1].Key);
            Assert.AreEqual("world", j.Members[2].Key);
            Assert.AreEqual(1, j["saveVersion"].AsInt);
            Assert.AreEqual(SpiritDepths.Core.GameInfo.Version, j["gameVersion"].AsString);
            Assert.AreEqual(WorldJson.Encode(w), JsonWriter.Write(j["world"]));
            Assert.AreEqual(1, SaveCodec.PeekVersion(SaveCodec.Encode(w)));
        }

        [Test]
        public void IC14b_NullArguments()
        {
            Assert.Throws<System.ArgumentNullException>(() => SaveCodec.Encode(null));
            Assert.Throws<System.ArgumentNullException>(() => SaveCodec.Decode("{}", null, DefaultRules));
            Assert.Throws<System.ArgumentNullException>(() => SaveCodec.Decode("{}", Db, null));
            Assert.Throws<System.FormatException>(() => WorldDecoder.Decode(null, Db, DefaultRules));
        }
    }
}
