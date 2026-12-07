using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Items;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Items
{
    /// <summary>Reading charms (CONTENT §5.3, R-022 target choice) through UseItem / ChooseItemTarget.</summary>
    public class CharmTests
    {
        private static int Stat(GameSession s, int id, StatKind k) => StatCalculator.Get(s.World, s.World.Get(id), k);

        // ---------------------------------------------------------------- temper

        /// <summary>F-013 AC-13: identified temper charm, no ally at distance 1 → no pending choice, hero ATK +1 / DEF +1 for
        /// good, time +1.</summary>
        [Test]
        public void F013_AC13_TemperWithASingleCandidateAppliesAtOnce()
        {
            var b = Builder().Room(9, 9).Bag("charm_temper", 1).Identified("charm_temper");
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.Put("puddlit", 1, Side.Ally, 3, 1).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.IsTrue(r.Accepted);
            Assert.IsNull(s.World.Pending.Item);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(0, Of<ItemChoiceRequiredEvent>(r.Events).Count);
            Assert.AreEqual(1, s.World.Hero.PermAtk);
            Assert.AreEqual(1, s.World.Hero.PermDef);
            Assert.AreEqual(8, Stat(s, hero.Id, StatKind.Atk));
            Assert.AreEqual(6, Stat(s, hero.Id, StatKind.Def), "sparknut Lv1 DEF 5 + 1");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
        }

        /// <summary>
        /// F-013 AC-18: an unidentified temper charm, ally A at distance 1, ally B at distance 2 → UseItem → charm −1, temper
        /// identified, pending [hero, A], time unchanged; Move → ItemChoicePending; Choose(B) → InvalidItemTarget (still pending);
        /// Choose(A) → A ATK +1 / DEF +1, no more pending, the hero's next action = read time + 1.0.
        /// </summary>
        [Test]
        public void F013_AC18_TemperChoiceBetweenTheHeroAndTheAdjacentAlly()
        {
            var b = Builder().Room(9, 9).Bag("charm_temper", 2).Time(5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec a = b.Put("puddlit", 1, Side.Ally, 2, 1).Next(100);
            PutSpec far = b.Put("frostbun", 1, Side.Ally, 3, 1).Next(100);
            GameSession s = b.Build();
            GameTime readAt = s.World.Now;
            string shown = Shown(s, "charm_temper");
            Assert.AreNotEqual("단련 부적", shown, "unidentified before reading");

            StepResult r = s.Submit(Command.UseItem(0));

            World w = s.World;
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(1, w.Bag.Count("charm_temper"));
            Assert.IsTrue(w.Identify.IsIdentified("charm_temper"));
            Assert.AreEqual(SessionState.AwaitingItemChoice, s.State);
            Assert.AreEqual(readAt, w.Now, "no time while the choice is pending");
            ItemChoiceRequiredEvent req = Of<ItemChoiceRequiredEvent>(r.Events).Single();
            CollectionAssert.AreEqual(new[] { ChoiceRef.Creature(hero.Id), ChoiceRef.Creature(a.Id) }, req.Candidates);
            CollectionAssert.AreEqual(req.Candidates, w.Pending.Item.Candidates);

            AssertRejected(s, Command.Move(Dir.S), RejectReason.ItemChoicePending);
            AssertRejected(s, Command.ChooseItemTarget(ChoiceRef.Creature(far.Id)), RejectReason.InvalidItemTarget);
            Assert.IsNotNull(w.Pending.Item);

            StepResult chosen = s.Submit(Command.ChooseItemTarget(ChoiceRef.Creature(a.Id)));
            Assert.IsTrue(chosen.Accepted);
            Assert.IsNull(w.Pending.Item);
            Assert.AreEqual(1, w.Get(a.Id).PermAtk);
            Assert.AreEqual(1, w.Get(a.Id).PermDef);
            Assert.AreEqual(0, w.Hero.PermAtk);
            Assert.AreEqual(readAt + GameTime.FromTurns(1), w.Now, "next hero action = read time + 1.0");
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        private static string Shown(GameSession s, string itemId) =>
            SpiritDepths.Core.Rules.Inventory.Identification.DisplayName(s.World, itemId);

        /// <summary>F-007 AC-08: a sparknut that read one temper charm (ATK +1, DEF +1) evolves like F-007 AC-06 → ATK 19, DEF 12.</summary>
        [Test]
        public void F007_AC08_TemperBonusSurvivesEvolution()
        {
            var b = Builder().Room(5, 5).Bag("charm_temper", 1).Identified("charm_temper");
            PutSpec hero = b.Hero("sparknut", 6, 1, 1).Hp(30);
            GameSession s = b.Build();

            s.Submit(Command.UseItem(0));
            s.Testing.GiveExp(hero.Id, 35);

            Creature h = s.World.Hero;
            Assert.AreEqual(7, h.Level);
            Assert.AreEqual("hearthtail", h.SpeciesId);
            Assert.AreEqual(19, Stat(s, hero.Id, StatKind.Atk));
            Assert.AreEqual(12, Stat(s, hero.Id, StatKind.Def));
        }

        // ---------------------------------------------------------------- identify (F-014)

        /// <summary>F-013 AC-17: no unidentified kind in the bag → the identify charm is used up, nothing else, no pending, +1.</summary>
        [Test]
        public void F013_AC17_IdentifyWithNothingToIdentify()
        {
            var b = Builder().Room(9, 9).Bag("charm_identify", 1).Bag("glow_fruit", 1).Bag("dew_heal", 1).Identified("dew_heal");
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.AreEqual(0, s.World.Bag.Count("charm_identify"));
            Assert.IsNull(s.World.Pending.Item);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(1, Of<ItemIdentifiedEvent>(r.Events).Count, "only the charm itself");
        }

        /// <summary>F-014 AC-03: before identification a dew shows "&lt;colour&gt; 이슬"; after drinking one, every healing dew (bag,
        /// floor, later ones) shows "회복 이슬".</summary>
        [Test]
        public void F014_AC03_DrinkingIdentifiesTheKindEverywhere()
        {
            var b = Builder().Room(9, 9).Bag("dew_heal", 2).Item(3, 3, "dew_heal");
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            string before = Shown(s, "dew_heal");
            Assert.IsTrue(before.EndsWith(" 이슬", StringComparison.Ordinal));
            Assert.AreNotEqual("회복 이슬", before);

            s.Submit(Command.UseItem(0));

            Assert.AreEqual("회복 이슬", Shown(s, "dew_heal"));
            Assert.IsTrue(s.World.Identify.IsIdentified("dew_heal"));
        }

        /// <summary>F-014 AC-04: unidentified dews X, Y (bag order) + an unidentified identify charm → reading identifies the
        /// charm and waits on [X, Y]; choosing Y identifies only Y.</summary>
        [Test]
        public void F014_AC04_IdentifyChoiceBetweenTwoUnknownKinds()
        {
            var b = Builder().Room(9, 9).Bag("dew_haste", 1).Bag("dew_slumber", 1).Bag("charm_identify", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(2));

            World w = s.World;
            Assert.IsTrue(w.Identify.IsIdentified("charm_identify"));
            CollectionAssert.AreEqual(new[] { ChoiceRef.ItemKind("dew_haste"), ChoiceRef.ItemKind("dew_slumber") },
                Of<ItemChoiceRequiredEvent>(r.Events).Single().Candidates);
            s.Submit(Command.ChooseItemTarget(ChoiceRef.ItemKind("dew_slumber")));
            Assert.IsTrue(w.Identify.IsIdentified("dew_slumber"));
            Assert.IsFalse(w.Identify.IsIdentified("dew_haste"));
        }

        /// <summary>F-014 AC-05: with six dews identified, identifying… the seventh is identified automatically.</summary>
        [Test]
        public void F014_AC05_TheLastUnknownDewIsIdentifiedByElimination()
        {
            var b = Builder().Room(9, 9).Bag("dew_haste", 1)
                .Identified("dew_heal", "dew_sturdy", "dew_cleanse", "dew_insight", "dew_cinder");
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.Identify.IsIdentified("dew_slumber"));

            StepResult r = s.Submit(Command.UseItem(0)); // the sixth

            Assert.IsTrue(s.World.Identify.IsIdentified("dew_slumber"));
            Assert.IsTrue(Of<ItemIdentifiedEvent>(r.Events).Any(e => e.ItemId == "dew_slumber" && e.ByElimination));
        }

        /// <summary>F-014 AC-06: identification lasts across floors; a new run starts with everything unidentified.</summary>
        [Test]
        public void F014_AC06_IdentificationPersistsAcrossFloorsNotRuns()
        {
            GameSession s = GameSession.NewRun(Db, 3, "sparknut", RuleSetFactory.CreateDefault());
            SpiritDepths.Core.Rules.Inventory.Identification.Identify(s.World, "dew_heal");
            s.World.Hero.Pos = s.World.Floor.StairsDown.Value;
            Assert.IsTrue(s.Submit(Command.Descend()).Accepted);
            Assert.AreEqual(2, s.World.Floor.Number);
            Assert.IsTrue(s.World.Identify.IsIdentified("dew_heal"));

            GameSession next = GameSession.NewRun(Db, 3, "sparknut", RuleSetFactory.CreateDefault());
            foreach (ItemDef d in Db.ItemList.Where(i => i.Unidentified)) Assert.IsFalse(next.World.Identify.IsIdentified(d.Id), d.Id);
        }

        /// <summary>F-014 AC-07: a single unknown kind in the bag → identified at once, no pending, time +1.</summary>
        [Test]
        public void F014_AC07_ASingleUnknownKindIsIdentifiedWithoutChoice()
        {
            var b = Builder().Room(9, 9).Bag("dew_cleanse", 3).Bag("charm_identify", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.UseItem(1));

            Assert.IsTrue(s.World.Identify.IsIdentified("dew_cleanse"));
            Assert.IsNull(s.World.Pending.Item);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
        }

        /// <summary>F-014 AC-08: the only unknown kind in the bag is the identify charm itself (two of them) → reading identifies
        /// it, no candidate left → no effect; the remaining one shows "감정 부적".</summary>
        [Test]
        public void F014_AC08_TwoIdentifyCharmsOnly()
        {
            var b = Builder().Room(9, 9).Bag("charm_identify", 2);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.IsNull(s.World.Pending.Item);
            Assert.AreEqual(0, Of<ItemChoiceRequiredEvent>(r.Events).Count);
            Assert.AreEqual(1, s.World.Bag.Count("charm_identify"));
            Assert.AreEqual("감정 부적", Shown(s, "charm_identify"));
        }

        // ---------------------------------------------------------------- map

        /// <summary>F-013 AC-14: the map charm remembers every floor and wall cell, reveals secret doors, leaves hidden traps
        /// hidden, and puts every floor item of this moment into memory.</summary>
        [Test]
        public void F013_AC14_MapCharmRevealsTheFloorButNotHiddenTraps()
        {
            var b = Builder().Room(15, 9).Bag("charm_map", 1).SecretDoor((16, 5)).Trap("trap_spike", 12, 7, true)
                .Item(14, 8, "glow_fruit").Wall((5, 1), (5, 2), (5, 3), (5, 4), (5, 5), (5, 6), (5, 7), (5, 8), (5, 9));
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;
            Assert.IsFalse(w.Floor.IsRemembered(new Pos(14, 8)));

            StepResult r = s.Submit(Command.UseItem(0));

            TileGrid g = w.Floor.Grid;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++) Assert.IsTrue(w.Floor.IsRemembered(new Pos(x, y)), x + "," + y);
            }
            Assert.AreEqual(Tile.Door, g[new Pos(16, 5)]);
            Assert.AreEqual(new Pos(16, 5), Of<SecretDoorRevealedEvent>(r.Events).Single().Cell);
            // AD-49 "비밀 문 드러냄 순서": SetTile(Door) → TileChanged(cell, Door) → SecretDoorRevealed(cell), the reveal right after.
            List<GameEvent> rule = r.Events.Where(e => e.Kind != EventKind.LogLine).ToList();
            int changed = rule.FindIndex(e => e is TileChangedEvent t && t.Cell == new Pos(16, 5));
            Assert.GreaterOrEqual(changed, 0, "TileChanged for the secret door");
            Assert.AreEqual(Tile.Door, ((TileChangedEvent)rule[changed]).NewTile);
            Assert.Less(changed + 1, rule.Count);
            var revealed = rule[changed + 1] as SecretDoorRevealedEvent;
            Assert.IsNotNull(revealed, "SecretDoorRevealed right after its TileChanged");
            Assert.AreEqual(new Pos(16, 5), revealed.Cell);
            Assert.IsTrue(w.Floor.TrapAt(new Pos(12, 7)).Hidden);
            Assert.AreEqual("glow_fruit", w.Floor.RememberedTopItem[g.Index(new Pos(14, 8))]);
            Assert.AreEqual(1, Of<MapRevealedEvent>(r.Events).Count);
        }

        // ---------------------------------------------------------------- blink

        /// <summary>F-013 AC-15: Room(15,15), hero (1,1), ally (2,1) → blink → a cell at walking distance ≥ 10 without creature
        /// or trap; the ally stays.</summary>
        [Test]
        public void F013_AC15_BlinkGoesAtLeastTenStepsAwayAndLeavesTheAlly()
        {
            var b = Builder().Room(15, 15).Bag("charm_blink", 1).Trap("trap_bog", 14, 14, false);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            World w = s.World;
            Pos at = w.Hero.Pos;
            Assert.GreaterOrEqual(Pos.Chebyshev(at, new Pos(1, 1)), 10, "in an open room walking distance = Chebyshev");
            Assert.IsNull(w.Floor.TrapAt(at));
            Assert.AreEqual(new Pos(2, 1), w.Get(ally.Id).Pos);
            Assert.AreEqual(MoveKind.Teleport, Of<CreatureMovedEvent>(r.Events).Single(e => e.Id == w.Hero.Id).How);
        }

        /// <summary>F-013 AC-24: Room(9,9) from (1,1) — no cell at walking distance ≥ 10 → the smallest (y, x) among the farthest
        /// (8 steps): (9,1).</summary>
        [Test]
        public void F013_AC24_BlinkFallbackIsTheFarthestSmallestYxCell()
        {
            var b = Builder().Room(9, 9).Bag("charm_blink", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.UseItem(0));

            Assert.AreEqual(new Pos(9, 1), s.World.Hero.Pos);
        }

        [Test]
        public void BlinkDestinationCountsUnreachableCellsAsFar()
        {
            var b = Builder().Room(9, 3).Wall((3, 1), (3, 2), (3, 3));
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            Pos p = ItemRules.BlinkDestination(s.World);

            Assert.GreaterOrEqual(p.X, 4, "only the walled-off part is ≥ 10 (∞) away");
        }

        // ---------------------------------------------------------------- dread / lure

        /// <summary>F-013 AC-16 (dread) / F-010 AC-07: visible wilds are scared for 8 turns and flee; a visible boss is immune
        /// ("면역"); an unseen wild is untouched.</summary>
        [Test]
        public void F013_AC16_F010_AC07_DreadScaresVisibleWildsBossesAreImmune()
        {
            var b = Builder().Room(30, 5).Bag("charm_dread", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 3).Hunting(1, 1).Next(100);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 6, 1).Ai(WildAiState.Sleeping).Next(100);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 28, 5).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            World w = s.World;
            Creature c = w.Get(wild.Id);
            Assert.IsTrue(c.HasStatus("scared"));
            Assert.AreEqual(WildAiState.Fleeing, c.Ai);
            StatusAppliedEvent scared = Of<StatusAppliedEvent>(r.Events).Single(e => e.Id == wild.Id);
            Assert.AreEqual(8, scared.Amount);
            Assert.IsFalse(w.Get(boss.Id).HasStatus("scared"));
            Assert.AreEqual(ResistReason.Immune, Of<StatusResistedEvent>(r.Events).Single(e => e.Id == boss.Id).Reason);
            Assert.IsTrue(CountLines(r.Events, "면역") >= 1);
            Assert.IsFalse(w.Get(far.Id).HasStatus("scared"));
        }

        /// <summary>F-013 AC-16 (lure): non-boss wilds that sleep, wander or investigate investigate the hero's cell; hunting,
        /// fleeing and the boss keep their state.</summary>
        [Test]
        public void F013_AC16_LureCallsCalmWildsToTheHero()
        {
            var b = Builder().Room(40, 9).Bag("charm_lure", 1);
            b.Hero("sparknut", 1, 2, 2);
            PutSpec sleeping = b.Put("clodpup", 1, Side.Wild, 30, 2).Ai(WildAiState.Sleeping).Next(100);
            PutSpec wandering = b.Put("clodpup", 1, Side.Wild, 32, 2).Wandering(35, 2).Next(100);
            PutSpec investigating = b.Put("clodpup", 1, Side.Wild, 34, 2).Investigating(38, 8).Next(100);
            PutSpec hunting = b.Put("clodpup", 1, Side.Wild, 30, 8).Hunting(2, 2).Next(100);
            PutSpec fleeing = b.Put("clodpup", 1, Side.Wild, 32, 8).Ai(WildAiState.Fleeing).Next(100);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 37, 5).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            s.Submit(Command.UseItem(0));

            World w = s.World;
            foreach (PutSpec p in new[] { sleeping, wandering, investigating })
            {
                Assert.AreEqual(WildAiState.Investigating, w.Get(p.Id).Ai);
                Assert.AreEqual(new Pos(2, 2), w.Get(p.Id).AiGoal);
            }
            Assert.AreEqual(WildAiState.Hunting, w.Get(hunting.Id).Ai);
            Assert.AreEqual(WildAiState.Fleeing, w.Get(fleeing.Id).Ai);
            Assert.AreEqual(WildAiState.Sleeping, w.Get(boss.Id).Ai);
        }

        /// <summary>F-013 AC-19: a charm with a target → InvalidItemTarget.</summary>
        [Test]
        public void F013_AC19_ACharmWithATargetIsRejected()
        {
            var b = Builder().Room(9, 9).Bag("charm_map", 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            AssertRejected(s, Command.UseItem(0, TargetRef.Creature(hero.Id)), RejectReason.InvalidItemTarget);
            AssertRejected(s, Command.UseItem(0, TargetRef.At(new Pos(2, 2))), RejectReason.InvalidItemTarget);
        }

        // ---------------------------------------------------------------- F-013 AC-27 / AC-28 (design 034·035)

        /// <summary>F-013 AC-27 (CONTENT §5.3 order): Room(9,9), hero sparknut (1,1), wild clodpup A (5,5) put first, wild frostcap
        /// B (3,3) put second (creation order A → B), wild frostcap C (9,9) (d² 128 &gt; 72, outside party vision). An identified
        /// dread charm → scared 8 on A then B (events and log lines A → B — creation order, although B is nearer and earlier in
        /// (y, x)), C untouched, time +1.</summary>
        [Test]
        public void F013_AC27_DreadScaresInCreationOrder()
        {
            var b = Builder().Room(9, 9).Bag("charm_dread", 1).Identified("charm_dread");
            b.Hero("sparknut", 1, 1, 1);
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 5, 5).Ai(WildAiState.Sleeping).Next(100);
            PutSpec bb = b.Put("frostcap", 1, Side.Wild, 3, 3).Ai(WildAiState.Sleeping).Next(100);
            PutSpec c = b.Put("frostcap", 1, Side.Wild, 9, 9).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.IsFalse(w.IsPartyVisible(new Pos(9, 9)), "precondition: C is outside party vision");

            StepResult r = s.Submit(Command.UseItem(0));

            List<StatusAppliedEvent> scared = Of<StatusAppliedEvent>(r.Events).Where(e => e.StatusId == "scared").ToList();
            CollectionAssert.AreEqual(new[] { a.Id, bb.Id }, scared.Select(e => e.Id).ToArray());
            Assert.IsTrue(scared.All(e => e.Amount == 8));
            Assert.IsFalse(w.Get(c.Id).HasStatus("scared"));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);
            // Log lines (written after the rule events): A's scare line comes before B's.
            List<string> lines = Of<LogLineEvent>(r.Events).Select(e => e.Text).ToList();
            int lineA = lines.FindIndex(t => t.Contains("흙강아지") && t.Contains("겁먹음"));
            int lineB = lines.FindIndex(t => t.Contains("서리갓") && t.Contains("겁먹음"));
            Assert.GreaterOrEqual(lineA, 0);
            Assert.Greater(lineB, lineA);
            Assert.AreEqual(1, lines.Count(t => t.Contains("서리갓") && t.Contains("겁먹음")), "no line for C");
        }

        /// <summary>F-013 AC-28 (R-020 / R-025 — blink into a sealed secret room and out): Room(15,3), Wall((10,1), (10,3)),
        /// SecretDoor((10,2)), hero sparknut (1,2), ally clodpup (1,1). Reachable cells (x ≤ 9) are at most 8 steps away, so the
        /// "≥ 10" candidates are the 15 sealed cells x = 11..15 (walking distance ∞). An identified blink charm → the hero lands
        /// on x ≥ 11, the ally stays on (1,1), time +1. Then the hero walks to (11,2), <c>Search</c> reveals (10,2) (manual
        /// discovery may reveal it first), <c>Move(서)</c> twice → (9,2).</summary>
        [Test]
        public void F013_AC28_BlinkIntoTheSealedSecretRoomAndWalkOut()
        {
            GameSession s = Ac28(1, out PutSpec ally);
            World w = s.World;

            s.Submit(Command.UseItem(0));

            Assert.GreaterOrEqual(w.Hero.Pos.X, 11, "a sealed cell");
            Assert.AreEqual(new Pos(1, 1), w.Get(ally.Id).Pos);
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);

            var inside = new Pos(11, 2);
            if (w.Hero.Pos != inside)
            {
                s.Submit(Command.Travel(inside));
                if (s.State == SessionState.AutoActive) s.RunAuto();
            }
            Assert.AreEqual(inside, w.Hero.Pos);
            Assert.IsTrue(s.Submit(Command.Search()).Accepted);
            Assert.AreEqual(Tile.Door, w.Floor.Grid[new Pos(10, 2)], "the secret door is revealed");
            Assert.IsTrue(s.Submit(Command.Move(Dir.W)).Accepted);
            Assert.IsTrue(s.Submit(Command.Move(Dir.W)).Accepted);
            Assert.AreEqual(new Pos(9, 2), w.Hero.Pos);
        }

        /// <summary>F-013 AC-28: only the progress seed changes (1..20) → at least two different landing cells, every one sealed
        /// (a uniform draw, not the fallback rule).</summary>
        [Test]
        public void F013_AC28_TheSealedLandingCellIsADraw()
        {
            var landings = new HashSet<Pos>();
            for (uint seed = 1; seed <= 20; seed++)
            {
                GameSession s = Ac28(seed, out _);
                s.Submit(Command.UseItem(0));
                Pos p = s.World.Hero.Pos;
                Assert.GreaterOrEqual(p.X, 11, "seed " + seed);
                landings.Add(p);
            }
            Assert.GreaterOrEqual(landings.Count, 2);
        }

        private static GameSession Ac28(uint seed, out PutSpec ally)
        {
            var b = Builder().Room(15, 3).Wall((10, 1), (10, 3)).SecretDoor((10, 2)).Seed(seed)
                .Bag("charm_blink", 1).Identified("charm_blink");
            b.Hero("sparknut", 1, 1, 2);
            ally = b.Put("clodpup", 1, Side.Ally, 1, 1).Next(100);
            return b.Build();
        }
    }
}
