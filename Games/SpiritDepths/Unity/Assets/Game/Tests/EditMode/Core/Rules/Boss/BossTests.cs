using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Boss.BossFixtures;

namespace SpiritDepths.Tests.Rules.Boss
{
    /// <summary>F-018 boss fight (R-026) and F-015 AC-08 (boss reward). AC-11·13 are P06's (brain only); AC-14 is Unity.</summary>
    public class BossTests
    {
        // ------------------------------------------------------------------ AC-01 arrival

        /// <summary>F-018 AC-01: arriving on floor 5 — the §10.1 map, the boss asleep at (10,7) with its next action at arrival
        /// + 1.0, no stairs down, no other wilds, no items, allies on (10,18)·(10,17).</summary>
        [Test]
        public void F018_AC01_Floor5ArrivalBuildsTheMoundmotherRoom()
        {
            GameSession s = GameSession.NewRun(Db, 3, "sparknut", DefaultRules);
            World w = s.World;
            // Internal API (AD-21): no public builder can add allies before a real descent; FloorTransition is the R-019 path.
            while (w.Floor.Number < 4) FloorTransition.Descend(w);
            w.TakeEvents();
            Pos stairs = w.Floor.StairsDown.Value;
            w.Hero.Pos = stairs;
            var free = new List<Pos>();
            foreach (Dir d in Dirs.All)
            {
                Pos p = stairs.Step(d);
                if (Tiles.Passable(w.Floor.Grid[p]) && w.CreatureAt(p) == null) free.Add(p);
            }
            Creature first = w.AddCreature(new CreatureInit("clodpup", 1, Side.Ally, free[0], w.Now));
            Creature second = w.AddCreature(new CreatureInit("frostcap", 1, Side.Ally, free[1], w.Now));

            StepResult r = s.Submit(Command.Descend());

            Assert.IsTrue(r.Accepted);
            FloorState f = w.Floor;
            Assert.AreEqual(5, f.Number);
            Assert.AreEqual(FloorKind.Boss, f.Kind);
            BossDef def = Db.BossForFloor(5);
            Assert.AreEqual(21, f.Grid.Height);
            for (int y = 0; y < f.Grid.Height; y++)
            {
                for (int x = 0; x < f.Grid.Width; x++)
                    Assert.AreEqual(MapTile(def.MapRows[y][x]), f.Grid[new Pos(x, y)], "(" + x + "," + y + ")");
            }
            Creature boss = w.Creatures.Single(c => c.Side == Side.Wild);
            Assert.AreEqual("moundmother", boss.SpeciesId);
            Assert.IsTrue(boss.IsBoss);
            Assert.AreEqual(new Pos(10, 7), boss.Pos);
            Assert.AreEqual(WildAiState.Sleeping, boss.Ai);
            Assert.AreEqual(f.ArrivalTime + T(1), boss.NextTime);
            Assert.IsNull(f.StairsDown);
            Assert.IsEmpty(f.Piles);
            Assert.AreEqual(new Pos(10, 19), w.Hero.Pos);
            Assert.AreEqual(new Pos(10, 18), w.Get(first.Id).Pos);
            Assert.AreEqual(new Pos(10, 17), w.Get(second.Id).Pos);
        }

        // ------------------------------------------------------------------ AC-02 / AC-03 / AC-10 / AC-15 phase 2 and summons

        /// <summary>F-018 AC-02: HP 91 → 1 damage → 90 = 50 % → phase 2: guarded 10; at the boss's next turn (time t) burrow_call
        /// puts two clodpups Lv 5 (HP 30) on (10,6)·(11,6) whose next action is t + 1.0 (no action at t).</summary>
        [Test]
        public void F018_AC02_HalfHpEntersPhase2AndTheForcedBurrowCallSummonsTwo()
        {
            var b = Builder().Room(15, 12);
            // ATK 1 bump against DEF 13 with V 90: floor(5 × 10 × 90 × 100 × 100 / (23 × 10^6)) = 1 (R-007).
            PutSpec hero = b.Hero("sparknut", 1, 10, 8).Stats(null, 1, null, null);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Hp(91).Hunting(10, 8);
            b.Roll(1, 90);
            GameSession s = b.Build();
            Creature m = C(s, boss);

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.AreEqual(90, m.Hp);
            Assert.AreEqual(2, m.BossPhase);
            BossPhaseChangedEvent phase = Of<BossPhaseChangedEvent>(r.Events).Single();
            Assert.AreEqual(m.Id, phase.BossId);
            Assert.AreEqual(2, phase.Phase);
            Assert.AreEqual("earth", phase.ElementId);
            Assert.AreEqual(10, m.FindStatus("guarded").Duration);
            CollectionAssert.AreEqual(new[] { "mud_toss", "sludge_snare", "mound_quake", "burrow_call" }, MoveIds(m));

            MoveUsedEvent call = Of<MoveUsedEvent>(r.Events).Single(e => e.UserId == m.Id);
            Assert.AreEqual("burrow_call", call.MoveId);
            Assert.IsNull(m.ForcedMoveId, "the forced move is consumed");
            List<Creature> summons = Summons(s.World);
            Assert.AreEqual(2, summons.Count);
            CollectionAssert.AreEqual(new[] { new Pos(10, 6), new Pos(11, 6) }, summons.Select(c => c.Pos).ToArray());
            foreach (Creature c in summons)
            {
                Assert.AreEqual("clodpup", c.SpeciesId);
                Assert.AreEqual(5, c.Level);
                Assert.AreEqual(30, c.Hp);
                Assert.AreEqual(Side.Wild, c.Side);
                Assert.AreEqual(WildAiState.Hunting, c.Ai);
                Assert.AreEqual(call.Time + T(1), c.NextTime);
                Assert.IsFalse(Of<CreatureMovedEvent>(r.Events).Any(e => e.Id == c.Id), "no action at t");
                Assert.IsFalse(Of<MoveUsedEvent>(r.Events).Any(e => e.UserId == c.Id), "no action at t");
            }
            List<CreatureSpawnedEvent> spawned = Of<CreatureSpawnedEvent>(r.Events);
            Assert.AreEqual(2, spawned.Count);
            Assert.IsTrue(spawned.All(e => e.Reason == SpawnReason.Summon));
            Assert.AreEqual(s.World.Now, call.Time + T(1), "the hero's next input comes at t + 1.0");
            Assert.AreEqual(1, CountLines(r.Events, "모습을 바꾸었다"));
        }

        /// <summary>F-018 AC-03: three summons alive → burrow_call adds only one (total 4); four → burrow_call is not used.</summary>
        [Test]
        public void F018_AC03_SummonCapIsFour()
        {
            var b = Builder().Room(20, 12);
            b.Hero("sparknut", 1, 2, 2);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Phase(2).Hp(80).Hunting(2, 2);
            for (int i = 0; i < 3; i++) b.Put("clodpup", 5, Side.Wild, 18, 2 + 3 * i).Summon().Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual("burrow_call", Of<MoveUsedEvent>(r.Events).Single(e => e.UserId == boss.Id).MoveId);
            Assert.AreEqual(1, Of<CreatureSpawnedEvent>(r.Events).Count);
            Assert.AreEqual(4, Summons(s.World).Count);
            Assert.AreEqual(new Pos(10, 6), Of<CreatureSpawnedEvent>(r.Events)[0].Cell);

            b = Builder().Room(20, 12);
            b.Hero("sparknut", 1, 2, 2);
            boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Phase(2).Hp(80).Hunting(2, 2);
            for (int i = 0; i < 4; i++) b.Put("clodpup", 5, Side.Wild, 18, 2 + 3 * i).Summon().Ai(WildAiState.Sleeping).Next(100);
            s = b.Build();

            r = s.Submit(Command.Wait());

            Assert.IsFalse(Of<MoveUsedEvent>(r.Events).Any(e => e.MoveId == "burrow_call"));
            Assert.AreEqual(0, Of<CreatureSpawnedEvent>(r.Events).Count);
            Assert.AreEqual(4, Summons(s.World).Count);
            Assert.AreEqual(GameTime.Zero, s.World.Get(boss.Id).CooldownReadyAt("burrow_call"));
        }

        /// <summary>After a used burrow_call the priority waits for its cooldown (15) — then R-018 acts.</summary>
        [Test]
        public void R026_BurrowCallPriorityRespectsItsCooldown()
        {
            var b = Builder().Room(20, 12);
            b.Hero("sparknut", 1, 2, 2);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Phase(2).Hp(80).Hunting(2, 2).Cooldown("burrow_call", 5);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.IsFalse(Of<MoveUsedEvent>(r.Events).Any(e => e.MoveId == "burrow_call"));
            Assert.AreEqual(0, Summons(s.World).Count);
        }

        /// <summary>F-018 AC-10: no free neighbour — Room(2,1), the boss (1,1) HP 91, the hero (2,1). The hero's attack brings
        /// phase 2; at the boss's turn burrow_call is not used (no summons, no burrow_call cooldown) and R-018 attacks the hero.</summary>
        [Test]
        public void F018_AC10_NoFreeCellCancelsTheForcedSummonAndR018Acts()
        {
            var b = Builder().Room(2, 1);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 1, 1).Hp(91).Hunting(2, 1);
            b.Hero("sparknut", 1, 2, 1);
            // Hero bump: hit 1, V 100 → 4 damage (HP 87 ≤ 90). The boss's attack roll 100 misses (no move has accuracy 100).
            b.Roll(1, 100, 100);
            GameSession s = b.Build();
            Creature m = C(s, boss);

            StepResult r = s.Submit(Command.Move(Dir.W));

            Assert.AreEqual(2, m.BossPhase);
            Assert.AreEqual(0, Summons(s.World).Count);
            Assert.AreEqual(0, Of<CreatureSpawnedEvent>(r.Events).Count);
            Assert.AreEqual(GameTime.Zero, m.CooldownReadyAt("burrow_call"), "no cooldown starts");
            Assert.IsNull(m.ForcedMoveId, "the forced use is cancelled");
            MoveUsedEvent used = Of<MoveUsedEvent>(r.Events).Single(e => e.UserId == m.Id);
            Assert.AreNotEqual("burrow_call", used.MoveId);
            Assert.IsTrue(used.Area.Contains(new Pos(2, 1)) || used.TargetCell == new Pos(2, 1), "R-018 attacks the hero");
        }

        /// <summary>F-018 AC-15: summons that cannot see the party remember their own cell and then investigate it in place.</summary>
        [Test]
        public void F018_AC15_SummonsThatCannotSeeThePartyInvestigateTheirOwnCell()
        {
            var b = Builder().Room(3, 11);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 2, 2).Hp(91).Hunting(2, 10).Next(1).Status("burn", 3);
            b.Hero("sparknut", 1, 2, 10);
            GameSession s = b.Build();
            Creature m = C(s, boss);

            s.Submit(Command.Wait()); // time 1: burn tick → HP 88 → phase 2; the hero acts first at 1
            Assert.AreEqual(88, m.Hp);
            Assert.AreEqual(2, m.BossPhase);
            Assert.AreEqual(0, Summons(s.World).Count);

            StepResult r = s.Submit(Command.Wait()); // the boss's turn at 1: burrow_call
            Assert.AreEqual("burrow_call", Of<MoveUsedEvent>(r.Events).Single(e => e.UserId == m.Id).MoveId);
            List<Creature> summons = Summons(s.World);
            CollectionAssert.AreEqual(new[] { new Pos(2, 1), new Pos(3, 1) }, summons.Select(c => c.Pos).ToArray());
            foreach (Creature c in summons)
            {
                Assert.IsFalse(s.World.Sees(c, s.World.Hero), "d² 81 / 82 > 72");
                Assert.AreEqual(c.Pos, c.LastSeen, "R-017 ③: own cell");
            }

            s.Submit(Command.Wait()); // time 2: both summons act
            foreach (Creature c in summons)
            {
                Assert.AreEqual(WildAiState.Investigating, c.Ai);
                Assert.AreEqual(c.Pos, c.AiGoal);
            }
            CollectionAssert.AreEqual(new[] { new Pos(2, 1), new Pos(3, 1) }, summons.Select(c => c.Pos).ToArray());
        }

        // ------------------------------------------------------------------ AC-04 / AC-06 / F-015 AC-08 defeat

        /// <summary>F-018 AC-04 + F-015 AC-08: killing the moundmother — summons vanish without experience, the reward lies on the
        /// defeat cell (sturdy dew, bond ribbon, glow fruit on top), stairs down on (10,4), every party member gets 40 exp.</summary>
        [Test]
        public void F018_AC04_F015_AC08_MoundmotherDefeatDispelsSummonsRewardsStairsAndExp()
        {
            ScenarioBuilder b = ScenarioBuilder.FromNewRun(Db, 1, "sparknut", 5, DefaultRules);
            PutSpec boss = b.FindFirst("moundmother").Hp(1).Hunting(10, 8); // awake: the bump rolls hit + V
            b.MoveHero(10, 8);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 9, 9);
            PutSpec s1 = b.Put("clodpup", 5, Side.Wild, 13, 7).Summon().Ai(WildAiState.Sleeping).Next(100);
            PutSpec s2 = b.Put("clodpup", 5, Side.Wild, 7, 7).Summon().Ai(WildAiState.Sleeping).Next(100);
            b.Roll(1, 100);
            GameSession s = b.Build();
            World w = s.World;
            int heroId = w.Hero.Id;

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.IsNull(w.Get(boss.Id));
            Assert.AreEqual(boss.Id, Of<BossDefeatedEvent>(r.Events).Single().BossId);
            Assert.IsNull(w.Get(s1.Id));
            Assert.IsNull(w.Get(s2.Id));
            CollectionAssert.AreEquivalent(new[] { s1.Id, s2.Id },
                Of<CreatureRemovedEvent>(r.Events).Where(e => e.Reason == RemovalReason.SummonDispelled).Select(e => e.Id).ToArray());
            ItemPile pile = w.Floor.PileAt(new Pos(10, 7));
            CollectionAssert.AreEqual(new[] { "dew_sturdy", "bond_ribbon", "glow_fruit" }, pile.Stacks.Select(t => t.ItemId).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, pile.Stacks.Select(t => t.Count).ToArray());
            Assert.AreEqual("glow_fruit", pile.Top.ItemId);
            Assert.AreEqual(3, Of<ItemPlacedEvent>(r.Events).Count(e => e.Reason == PlaceReason.Reward));
            Assert.AreEqual(Tile.StairsDown, w.Floor.Grid[new Pos(10, 4)]);
            Assert.AreEqual(new Pos(10, 4), w.Floor.StairsDown);
            Assert.AreEqual(new Pos(10, 4), Of<TileChangedEvent>(r.Events).Single(e => e.NewTile == Tile.StairsDown).Cell);
            List<ExpGainedEvent> exp = Of<ExpGainedEvent>(r.Events);
            CollectionAssert.AreEqual(new[] { heroId, ally.Id }, exp.Select(e => e.Id).ToArray(), "party order, no summon exp");
            CollectionAssert.AreEqual(new[] { 40, 40 }, exp.Select(e => e.Amount).ToArray());
            Assert.IsFalse(w.Run.Ended);

            // R-026 order (review 012 R-4): BossDefeated → summons vanish → reward → stairs → experience.
            List<GameEvent> ev = r.Events.ToList();
            int defeated = ev.FindIndex(e => e is BossDefeatedEvent);
            int firstDispel = ev.FindIndex(e => e is CreatureRemovedEvent c && c.Reason == RemovalReason.SummonDispelled);
            int lastDispel = ev.FindLastIndex(e => e is CreatureRemovedEvent c && c.Reason == RemovalReason.SummonDispelled);
            int firstReward = ev.FindIndex(e => e is ItemPlacedEvent p && p.Reason == PlaceReason.Reward);
            int lastReward = ev.FindLastIndex(e => e is ItemPlacedEvent p && p.Reason == PlaceReason.Reward);
            int stairs = ev.FindIndex(e => e is TileChangedEvent t && t.NewTile == Tile.StairsDown);
            int firstExp = ev.FindIndex(e => e is ExpGainedEvent);
            Assert.IsTrue(defeated >= 0 && defeated < firstDispel, "BossDefeated before the summons vanish");
            Assert.IsTrue(lastDispel < firstReward, "summons vanish before the reward");
            Assert.IsTrue(lastReward < stairs, "reward before the stairs");
            Assert.IsTrue(stairs < firstExp, "stairs before the experience");
        }

        /// <summary>R-016 (review 012 R-4): a focused summon dispelled by the boss's defeat releases the focus once.</summary>
        [Test]
        public void R016_DispelledFocusedSummonReleasesTheFocus()
        {
            ScenarioBuilder b = ScenarioBuilder.FromNewRun(Db, 1, "sparknut", 5, DefaultRules);
            b.FindFirst("moundmother").Hp(1).Hunting(10, 8);
            b.MoveHero(10, 8);
            PutSpec s1 = b.Put("clodpup", 5, Side.Wild, 13, 7).Summon().Ai(WildAiState.Sleeping).Next(100);
            b.Put("clodpup", 5, Side.Wild, 7, 7).Summon().Ai(WildAiState.Sleeping).Next(100);
            b.Roll(1, 100);
            GameSession s = b.Build();
            World w = s.World;
            w.Party.FocusId = s1.Id; // internal (AD-21): Focus command checks would need the summon in sight first
            w.Party.FocusUnseenTurns = 2;

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.IsNull(w.Party.FocusId);
            Assert.AreEqual(0, w.Party.FocusUnseenTurns);
            List<FocusChangedEvent> focus = Of<FocusChangedEvent>(r.Events);
            Assert.AreEqual(1, focus.Count, "released once");
            Assert.IsNull(focus[0].TargetId);
            List<GameEvent> ev = r.Events.ToList();
            int dispel = ev.FindIndex(e => e is CreatureRemovedEvent c && c.Id == s1.Id);
            Assert.AreEqual(dispel + 1, ev.IndexOf(focus[0]), "right after that summon vanished");
        }

        /// <summary>F-018 AC-06: a 100-HP moundmother taking 100 damage faints at once — no phase change, no summons.</summary>
        [Test]
        public void F018_AC06_OneHitFromAboveHalfToZeroSkipsPhase2()
        {
            var b = Builder().Room(15, 12);
            b.Hero("sparknut", 1, 10, 8).Stats(null, 999, null, null);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Hp(100).Hunting(10, 8);
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.N));

            HpChangedEvent hit = Of<HpChangedEvent>(r.Events).Single(e => e.Id == boss.Id);
            Assert.AreEqual(-100, hit.Delta);
            Assert.IsNull(s.World.Get(boss.Id));
            Assert.AreEqual(0, Of<BossPhaseChangedEvent>(r.Events).Count);
            Assert.AreEqual(0, Of<CreatureSpawnedEvent>(r.Events).Count);
            Assert.AreEqual(0, Of<StatusAppliedEvent>(r.Events).Count(e => e.Id == boss.Id));
            Assert.AreEqual(1, Of<BossDefeatedEvent>(r.Events).Count);
        }

        // ------------------------------------------------------------------ AC-05 / AC-12 immunities

        /// <summary>F-018 AC-05: a bond ribbon on the boss → NotRecruitable.</summary>
        [Test]
        public void F018_AC05_RibbonOnTheBossIsRejected()
        {
            var b = Builder().Room(5, 5).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            AssertRejected(s, Command.UseItem(0, TargetRef.Creature(boss.Id)), RejectReason.NotRecruitable);
        }

        /// <summary>F-018 AC-12: a visible boss is immune to the dread charm (log "면역"); the lure charm and an alarm trap leave a
        /// sleeping boss asleep.</summary>
        [Test]
        public void F018_AC12_DreadLureAndAlarmDoNotAffectTheBoss()
        {
            var b = Builder().Room(30, 5).Bag("charm_dread", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 6, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.World.Sees(s.World.Hero, C(s, boss)));
            StepResult r = s.Submit(Command.UseItem(0));
            Assert.IsFalse(C(s, boss).HasStatus("scared"));
            Assert.AreEqual(ResistReason.Immune, Of<StatusResistedEvent>(r.Events).Single(e => e.Id == boss.Id).Reason);
            Assert.IsTrue(CountLines(r.Events, "면역") >= 1);
            Assert.AreEqual(WildAiState.Sleeping, C(s, boss).Ai);

            b = Builder().Room(30, 5).Bag("charm_lure", 1);
            b.Hero("sparknut", 1, 1, 1);
            boss = b.Put("moundmother", 1, Side.Wild, 25, 4).Ai(WildAiState.Sleeping).Next(100);
            s = b.Build();
            s.Submit(Command.UseItem(0));
            Assert.AreEqual(WildAiState.Sleeping, C(s, boss).Ai);
            Assert.IsNull(C(s, boss).AiGoal);

            b = Builder().Room(30, 5).Trap("trap_alarm", 2, 1, true);
            b.Hero("sparknut", 1, 1, 1);
            boss = b.Put("moundmother", 1, Side.Wild, 25, 4).Ai(WildAiState.Sleeping).Next(100);
            s = b.Build();
            r = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(1, Of<AlarmRaisedEvent>(r.Events).Count);
            Assert.AreEqual(WildAiState.Sleeping, C(s, boss).Ai);
        }

        // ------------------------------------------------------------------ AC-07 / AC-08 / AC-09 bellcrab

        /// <summary>F-018 AC-07: bellcrab HP 181 → 1 damage → phase 2: element fire, no statuses, ATK 43 (= floor(36 × 120 / 100)), moves [molten_rain,
        /// ash_wave, cinder_nip] without cooldowns.</summary>
        [Test]
        public void F018_AC07_BellcrabPhase2ChangesElementClearsStatusesAndRaisesAtk()
        {
            var b = Builder().Room(15, 12);
            // ATK 1 bump against DEF 20, V 100: max(1, floor(5 × 10 × 100 × 100 × 100 / (30 × 10^6))) = 1.
            b.Hero("sparknut", 1, 10, 8).Stats(null, 1, null, null);
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 10, 7).Hp(181).Hunting(10, 8).Next(100)
                .Status("slowed", 4).Status("guarded", 5).Cooldown("cinder_nip", 50);
            b.Roll(1, 100);
            GameSession s = b.Build();
            Creature c = C(s, boss);
            Assert.AreEqual(36, StatCalculator.Get(s.World, c, StatKind.Atk));

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.AreEqual(180, c.Hp);
            Assert.AreEqual(2, c.BossPhase);
            Assert.AreEqual("fire", c.ElementId);
            Assert.IsEmpty(c.Statuses);
            Assert.AreEqual(2, Of<StatusRemovedEvent>(r.Events).Count(e => e.Id == c.Id && e.Reason == RemoveReason.Phase));
            Assert.AreEqual(43, StatCalculator.Get(s.World, c, StatKind.Atk));
            CollectionAssert.AreEqual(new[] { "molten_rain", "ash_wave", "cinder_nip" }, MoveIds(c));
            Assert.AreEqual(GameTime.Zero, c.CooldownReadyAt("cinder_nip"));
            Assert.AreEqual("fire", Of<BossPhaseChangedEvent>(r.Events).Single().ElementId);
        }

        /// <summary>F-018 AC-08: an earth creature ATK 20 throws mud_toss at the phase-1 bellcrab (electric, DEF 20) with
        /// Roll(1, 100, 100) → 16 (earth → electric 150); at phase 2 (fire) → 10.</summary>
        [TestCase(1, 16)]
        [TestCase(2, 10)]
        public void F018_AC08_PhaseElementDecidesTheMultiplier(int phase, int damage)
        {
            var b = Builder().Room(10, 5);
            b.Put("clodpup", 1, Side.Hero, 2, 2).Stats(null, 20, null, null).Moves("mud_toss");
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 5, 2).Hunting(2, 2).Next(100);
            if (phase == 2) boss.Phase(2);
            b.Roll(1, 100, 100);
            GameSession s = b.Build();
            int before = C(s, boss).Hp;

            s.Submit(Command.UseMove(1, new Pos(5, 2)));

            Assert.AreEqual(before - damage, C(s, boss).Hp);
        }

        /// <summary>F-018 AC-09 (= R-027 victory): killing the bellcrab ends the run in victory; RunEnded comes from the Session
        /// once (AD-35).</summary>
        [Test]
        public void F018_AC09_BellcrabDefeatIsVictory()
        {
            var b = Builder().Room(15, 12);
            b.Hero("sparknut", 1, 10, 8);
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 10, 7).Phase(2).Hp(1).Hunting(10, 8);
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.IsNull(s.World.Get(boss.Id));
            Assert.AreEqual(RunResult.Victory, s.World.Run.Result);
            Assert.IsNull(s.World.Run.DeathCause);
            RunEndedEvent end = Of<RunEndedEvent>(r.Events).Single();
            Assert.AreEqual(RunResult.Victory, end.Result);
            Assert.AreEqual(SessionState.RunEnded, s.State);
            Assert.IsTrue(Of<BossDefeatedEvent>(r.Events).Single().Time == end.Time);
            List<GameEvent> ev = r.Events.ToList();
            Assert.Less(ev.FindIndex(e => e is BossDefeatedEvent), ev.FindIndex(e => e is RunEndedEvent), "BossDefeated before RunEnded");
            AssertRejected(s, Command.Move(Dir.S), RejectReason.RunEnded);
        }

        /// <summary>R-026: phase 2 happens once — a later hit at ≤ 50 % changes nothing; the phase ATK source only touches a
        /// boss's ATK.</summary>
        [Test]
        public void R026_Phase2HappensOnceAndOnlyTheBossAtkIsScaled()
        {
            var b = Builder().Room(15, 12);
            b.Hero("sparknut", 1, 10, 8).Stats(null, 1, null, null);
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 10, 7).Hp(100).Phase(2).Hunting(10, 8).Next(100);
            b.Roll(1, 100);
            GameSession s = b.Build();
            Creature c = C(s, boss);

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.AreEqual(99, c.Hp);
            Assert.AreEqual(0, Of<BossPhaseChangedEvent>(r.Events).Count);
            Assert.AreEqual(1, StatCalculator.Get(s.World, s.World.Hero, StatKind.Atk));
            Assert.AreEqual(20, StatCalculator.Get(s.World, c, StatKind.Def), "only ATK");
        }
    }
}
