using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Traps;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Traps
{
    /// <summary>R-025 trap triggers and the four trap behaviours (IC-10g TrapTriggerListener 100, CONTENT §5.4), with the
    /// F-009 / F-010 / F-017 / F-023 trap criteria.</summary>
    public class TrapTests
    {
        // ---------------------------------------------------------------- install / catalog

        [Test]
        public void AD23_DefaultRulesMarkTrapsAndRegisterListenersAndSearch()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            CollectionAssert.Contains(r.InstalledModules, "traps");
            IMovementListener trigger = r.MovementListeners.Single(l => l is TrapTriggerListener);
            IMovementListener manual = r.MovementListeners.Single(l => l is ManualDiscoveryListener);
            Assert.AreEqual(RuleOrder.Trap, trigger.Order);
            Assert.AreEqual(RuleOrder.ManualDiscovery, manual.Order);
            Assert.Less(r.MovementListeners.IndexOf(trigger), r.MovementListeners.IndexOf(manual), "trap → shrine → manual discovery");
            Assert.IsTrue(r.CommandHandlers[CommandKind.Search] is SearchHandler);
        }

        [Test]
        public void EveryTrapIdHasARegisteredBehaviour()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            foreach (TrapDef t in Db.TrapList) Assert.IsTrue(r.Has(BehaviourKind.TrapEffect, t.Id), t.Id);
            CollectionAssert.IsEmpty(ContentValidator.ValidateBehaviours(Db, r, BehaviourKind.TrapEffect));
            Assert.IsFalse(r.Has(BehaviourKind.TrapEffect, "trap_unknown"));
            Assert.IsFalse(r.Has(BehaviourKind.ItemEffect, "trap_spike"), "trap ids are TrapEffect only");
        }

        // ---------------------------------------------------------------- F-017

        /// <summary>F-017 AC-01: max HP 20 hero steps on a hidden spike trap → −3 (floor(20 × 15 / 100)), trap gone, log names it.</summary>
        [Test]
        public void F017_AC01_HiddenSpikeTrapHurtsAndDisappears()
        {
            var b = Builder().Room(5, 5).Trap("trap_spike", 2, 1, true);
            // AC-01 is written for max HP 20; sparknut Lv1 has 24 since SPIRITDEPTHS-043, so the HP is set by Stats.
            b.Hero("sparknut", 1, 1, 1).Stats(20, null, null, null);
            GameSession s = b.Build();
            Assert.AreEqual(20, s.World.Hero.MaxHp, "premise: max HP 20 (AC-01)");

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(17, s.World.Hero.Hp);
            Assert.IsNull(s.World.Floor.TrapAt(new Pos(2, 1)));
            List<EventKind> kinds = RuleKinds(r.Events);
            int revealed = kinds.IndexOf(EventKind.TrapRevealed);
            int triggered = kinds.IndexOf(EventKind.TrapTriggered);
            int hurt = kinds.IndexOf(EventKind.HpChanged);
            Assert.IsTrue(revealed >= 0 && triggered > revealed && hurt > triggered, string.Join(",", kinds));
            TrapRevealedEvent rev = Of<TrapRevealedEvent>(r.Events)[0];
            Assert.AreEqual(RevealReason.Trigger, rev.Reason);
            TrapTriggeredEvent trig = Of<TrapTriggeredEvent>(r.Events)[0];
            Assert.AreEqual("trap_spike", trig.TrapId);
            Assert.AreEqual(s.World.Hero.Id, trig.CreatureId);
            HpChangedEvent hp = Of<HpChangedEvent>(r.Events)[0];
            Assert.AreEqual(HpCause.Trap, hp.Cause);
            Assert.AreEqual(-3, hp.Delta);
            Assert.IsTrue(CountLines(r.Events, "가시 함정") >= 1);
        }

        [Test]
        public void ARevealedTrapTriggersWithoutARevealEventAndSpikeDealsAtLeastOne()
        {
            var b = Builder().Room(5, 5).Trap("trap_spike", 2, 1, false);
            b.Hero("sparknut", 1, 1, 1).Stats(5, null, null, null);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(0, Of<TrapRevealedEvent>(r.Events).Count);
            Assert.AreEqual(1, Of<TrapTriggeredEvent>(r.Events).Count);
            Assert.AreEqual(4, s.World.Hero.Hp, "floor(5 × 15 / 100) = 0 → at least 1");
        }

        /// <summary>AD-35: a spike trap that takes the hero's last HP ends the run through Combat; the Session writes "가시 함정".</summary>
        [Test]
        public void SpikeTrapDeath_CauseIsTheTrapName()
        {
            var b = Builder().Room(5, 5).Trap("trap_spike", 2, 1, true);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual("가시 함정", s.World.Run.DeathCause);
            Assert.AreEqual(1, Of<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(SessionState.RunEnded, s.State);
        }

        [Test]
        public void F017_AC02_BogTrapSlowsForFourTurns()
        {
            var b = Builder().Room(5, 5).Trap("trap_bog", 2, 1, true);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.IsTrue(s.World.Hero.HasStatus("slowed"));
            StatusAppliedEvent e = Of<StatusAppliedEvent>(r.Events)[0];
            Assert.AreEqual("slowed", e.StatusId);
            Assert.AreEqual(4, e.Amount);
        }

        /// <summary>F-017 AC-02 (alarm) / F-010 AC-14: sleeping, wandering and investigating wilds investigate the trap cell;
        /// hunting and fleeing wilds and the boss keep their state.</summary>
        [Test]
        public void F017_AC02_F010_AC14_AlarmTrapSendsCalmWildsToTheTrapCell()
        {
            var b = Builder().Room(30, 9).Trap("trap_alarm", 2, 1, true);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec sleeping = b.Put("clodpup", 1, Side.Wild, 20, 2).Ai(WildAiState.Sleeping).Next(1000);
            PutSpec wandering = b.Put("clodpup", 1, Side.Wild, 22, 2).Wandering(25, 2).Next(1000);
            PutSpec investigating = b.Put("clodpup", 1, Side.Wild, 24, 2).Investigating(28, 8).Next(1000);
            PutSpec hunting = b.Put("clodpup", 1, Side.Wild, 20, 8).Hunting(1, 1).Next(1000);
            PutSpec fleeing = b.Put("clodpup", 1, Side.Wild, 22, 8).Ai(WildAiState.Fleeing).Next(1000);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 27, 5).Ai(WildAiState.Sleeping).Next(1000);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            World w = s.World;
            var trapCell = new Pos(2, 1);
            foreach (PutSpec p in new[] { sleeping, wandering, investigating })
            {
                Assert.AreEqual(WildAiState.Investigating, w.Get(p.Id).Ai, "#" + p.Id);
                Assert.AreEqual(trapCell, w.Get(p.Id).AiGoal, "#" + p.Id);
            }
            Assert.AreEqual(WildAiState.Hunting, w.Get(hunting.Id).Ai);
            Assert.AreEqual(WildAiState.Fleeing, w.Get(fleeing.Id).Ai);
            Assert.AreEqual(WildAiState.Sleeping, w.Get(boss.Id).Ai);
            AlarmRaisedEvent alarm = Of<AlarmRaisedEvent>(r.Events).Single();
            Assert.AreEqual(trapCell, alarm.Cell);
            CollectionAssert.AreEqual(new[] { sleeping.Id, wandering.Id, investigating.Id }, alarm.AffectedIds);
        }

        [Test]
        public void F017_AC02_WarpTrapMovesTheHeroToAFreeFloorCell()
        {
            var b = Builder().Room(9, 9).Trap("trap_warp", 2, 1, true).Trap("trap_bog", 5, 5, false);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 1, 2);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            World w = s.World;
            Pos at = w.Hero.Pos;
            Assert.AreNotEqual(new Pos(2, 1), at);
            Assert.IsTrue(Tiles.IsFloorLike(w.Floor.Grid[at]));
            Assert.IsNull(w.Floor.TrapAt(at));
            Assert.AreNotEqual(new Pos(5, 5), at);
            Assert.AreEqual(1, Of<CreatureMovedEvent>(r.Events).Count(e => e.Id == w.Hero.Id && e.How == MoveKind.Teleport));
            Assert.AreEqual(GameTime.FromTurns(1), w.Hero.NextTime, "the move's 1.0");
        }

        /// <summary>F-017 AC-03 / F-010 AC-09: a wild entering a hidden or a revealed trap cell triggers nothing.</summary>
        [Test]
        public void F017_AC03_F010_AC09_WildsNeverTriggerTraps()
        {
            var b = Builder().Room(9, 3).Trap("trap_spike", 6, 2, true).Trap("trap_bog", 5, 2, false);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 7, 2).Hunting(1, 2);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = w.Get(wild.Id);
            int hp = c.Hp;
            w.TakeEvents();

            Assert.IsTrue(MovementRules.Step(w, c, Dir.W));
            Assert.IsTrue(MovementRules.Step(w, c, Dir.W));

            Assert.AreEqual(new Pos(5, 2), c.Pos);
            Assert.AreEqual(hp, c.Hp, "no damage");
            Assert.IsFalse(c.HasStatus("slowed"));
            Assert.IsNotNull(w.Floor.TrapAt(new Pos(6, 2)));
            Assert.IsTrue(w.Floor.TrapAt(new Pos(6, 2)).Hidden, "still hidden");
            Assert.IsNotNull(w.Floor.TrapAt(new Pos(5, 2)));
            Assert.AreEqual(0, Of<TrapTriggeredEvent>(w.TakeEvents()).Count);
        }

        /// <summary>F-009 AC-12 _Part (second sentence): an ally stepping on a hidden trap triggers it. The first sentence
        /// (revealed traps are walked around) is P06's AllyBrainTests.F009_AC12_AllyWalksAroundARevealedTrap_Part.</summary>
        [Test]
        public void F009_AC12_Part_AnAllyTriggersAHiddenTrap()
        {
            var b = Builder().Room(5, 1).Trap("trap_bog", 2, 1, true);
            b.Hero("sparknut", 1, 5, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 1, 1).Next(0.5); // not earth: earth is immune to slowed
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Creature a = s.World.Get(ally.Id);
            Assert.AreEqual(new Pos(2, 1), a.Pos);
            Assert.IsNull(s.World.Floor.TrapAt(new Pos(2, 1)));
            TrapTriggeredEvent t = Of<TrapTriggeredEvent>(r.Events).Single();
            Assert.AreEqual(ally.Id, t.CreatureId);
            Assert.IsTrue(a.HasStatus("slowed"));
        }

        /// <summary>F-017 AC-09 / 029: the bog trap's slow already applies to the Move that stepped on it (×2 → next request at
        /// 2.0); a fast species pays 50 % × 2 = 1.0.</summary>
        [TestCase("sparknut", 2.0)]
        [TestCase("staticfluff", 1.0)]
        public void F017_AC09_BogTrapStepCostsDoubleFromThatMove(string species, double next)
        {
            var b = Builder().Room(5, 5).Trap("trap_bog", 2, 1, true);
            b.Hero(species, 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.Move(Dir.E));

            Assert.IsTrue(s.World.Hero.HasStatus("slowed"));
            Assert.AreEqual(GameTime.FromDouble(next), s.World.Now, "next command request time");
            Assert.AreEqual(GameTime.FromDouble(next), s.World.Hero.NextTime);
        }

        // ---------------------------------------------------------------- F-023 (automation)

        /// <summary>F-023 AC-04: a hidden spike trap triggered during Travel stops it on that cell (condition 6).</summary>
        [Test]
        public void F023_AC04_TravelStopsOnATriggeredHiddenTrap()
        {
            var b = Builder().RoomKnown(15, 3).Trap("trap_spike", 4, 2, true).Roll(100); // manual discovery from (3,2) fails
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(10, 2)));

            Assert.AreEqual(new Pos(4, 2), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now);
            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.PartyHurt, stops[0].Reason, "condition 3 (damage) beats 6 (trap) — lowest number wins");
            Assert.AreEqual(1, Of<TrapTriggeredEvent>(events).Count);
        }

        [Test]
        public void F023_AC04_AnAlarmTrapStopsTravelAsATrapEvent()
        {
            var b = Builder().RoomKnown(15, 3).Trap("trap_alarm", 4, 2, true).Roll(100); // manual discovery from (3,2) fails
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(10, 2)));

            Assert.AreEqual(new Pos(4, 2), s.World.Hero.Pos);
            Assert.AreEqual(AutoStopReason.TrapEvent, Of<AutoStoppedEvent>(events).Single().Reason);
        }

        /// <summary>F-017 AC-07: Travel avoids a revealed trap when it can; when the only way crosses it → NoPath.</summary>
        [Test]
        public void F017_AC07_TravelWalksAroundRevealedTrapsOrHasNoPath()
        {
            var b = Builder().RoomKnown(7, 3).Trap("trap_spike", 4, 2, false);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(7, 2)));

            Assert.AreEqual(new Pos(7, 2), s.World.Hero.Pos);
            Assert.AreEqual(0, Of<TrapTriggeredEvent>(events).Count);
            Assert.IsNotNull(s.World.Floor.TrapAt(new Pos(4, 2)));

            var c = Builder().RoomKnown(7, 1).Trap("trap_spike", 4, 1, false);
            c.Hero("sparknut", 1, 1, 1);
            GameSession corridor = c.Build();
            AssertRejected(corridor, Command.Travel(new Pos(7, 1)), RejectReason.NoPath);
        }

        /// <summary>A Move into a revealed trap triggers it (no confirmation, R-025).</summary>
        [Test]
        public void MovingIntoARevealedTrapTriggersIt()
        {
            var b = Builder().Room(5, 5).Trap("trap_bog", 2, 1, false);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(1, Of<TrapTriggeredEvent>(r.Events).Count);
            Assert.IsNull(s.World.Floor.TrapAt(new Pos(2, 1)));
        }

        // ---------------------------------------------------------------- F-017 AC-10 … AC-12 (R-025 / R-019, design 034·035)

        /// <summary>F-017 AC-10 (R-025 "순간이동 도착 칸"): Room(3,1), <c>Grass((1,1))</c>, <c>Spring((3,1))</c>, hidden warp trap on
        /// (2,1), hero puddlit Lv1 HP=5 on the tall grass (1,1). Move(동) → the trap is gone; the candidates in (y, x) order are
        /// [(1,1) tall grass, (3,1) spring] (the hero's own (2,1) is not one); the draw is exactly one Progress Below(2). Landing on
        /// (1,1) turns it to short grass and leaves the spring; landing on (3,1) fires the shrine (the spring dries, HP 23).
        /// Progress seeds 1..30 give both cases.</summary>
        [Test]
        public void F017_AC10_TheWarpLandsOnGrassOrSpringAndEntersIt()
        {
            var seen = new HashSet<Pos>();
            for (uint seed = 1; seed <= 30; seed++)
            {
                var b = Builder().Room(3, 1).Grass((1, 1)).Spring((3, 1)).Trap("trap_warp", 2, 1, hidden: true).Seed(seed);
                b.Hero("puddlit", 1, 1, 1).Hp(5);
                GameSession s = b.Build();
                World w = s.World;
                Assert.AreEqual(Tile.TallGrass, w.Floor.Grid[new Pos(1, 1)], "Put is not entering");
                Pcg32 expected = w.Progress.Core.Clone();
                Pos predicted = new[] { new Pos(1, 1), new Pos(3, 1) }[expected.NextBelow(2)];

                s.Submit(Command.Move(Dir.E));

                Assert.IsNull(w.Floor.TrapAt(new Pos(2, 1)), "seed " + seed);
                Assert.AreEqual(predicted, w.Hero.Pos, "seed " + seed);
                Assert.AreEqual(expected.State, w.Progress.Core.State, "exactly one draw, seed " + seed);
                if (w.Hero.Pos == new Pos(1, 1))
                {
                    Assert.AreEqual(Tile.ShortGrass, w.Floor.Grid[new Pos(1, 1)]);
                    Assert.AreEqual(Tile.Spring, w.Floor.Grid[new Pos(3, 1)]);
                    Assert.AreEqual(5, w.Hero.Hp);
                }
                else
                {
                    Assert.AreEqual(Tile.SpringDry, w.Floor.Grid[new Pos(3, 1)]);
                    Assert.AreEqual(23, w.Hero.Hp);
                    Assert.AreEqual(Tile.TallGrass, w.Floor.Grid[new Pos(1, 1)]);
                }
                seen.Add(w.Hero.Pos);
            }
            Assert.AreEqual(2, seen.Count, "both landing cells occur");
        }

        /// <summary>F-017 AC-11 (the blink charm enters its landing cell like the warp trap): Room(11,1), <c>Spring((11,1))</c>,
        /// hidden spike trap on (10,1), hero puddlit Lv1 HP=5 (1,1) burn 3 (applied at 0), bag blink charm 1. (11,1) is the only
        /// trap-free cell at walking distance ≥ 10, so the landing is fixed and the forced rolls are only manual discovery
        /// d100s. Roll(25) → the hero on (11,1), the spring dries, HP 23, no burn, then one discovery roll at the landing cell
        /// reveals (10,1); time 1. Roll(26) → (10,1) stays hidden, same shrine result. Nothing is rolled around (1,1): of the
        /// forced values exactly one is used.</summary>
        [TestCase(25, false)]
        [TestCase(26, true)]
        public void F017_AC11_TheBlinkCharmFiresTheShrineThenDiscoversAroundTheLandingCell(int roll, bool stillHidden)
        {
            var b = Builder().Room(11, 1).Spring((11, 1)).Trap("trap_spike", 10, 1, hidden: true)
                .Bag("charm_blink", 1).Identified("charm_blink").Roll(roll, 1);
            b.Hero("puddlit", 1, 1, 1).Hp(5).Status("burn", 3);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.AreEqual(new Pos(11, 1), w.Hero.Pos);
            Assert.AreEqual(Tile.SpringDry, w.Floor.Grid[new Pos(11, 1)]);
            Assert.AreEqual(23, w.Hero.Hp);
            Assert.IsFalse(w.Hero.HasStatus("burn"));
            Assert.AreEqual(stillHidden, w.Floor.TrapAt(new Pos(10, 1)).Hidden);
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);
            Assert.AreEqual(1, w.Progress.ForcedRemaining, "exactly one forced roll used (the trailing 1 is left)");
            List<EventKind> kinds = RuleKinds(r.Events);
            if (!stillHidden)
            {
                Assert.Less(kinds.IndexOf(EventKind.HpChanged), kinds.IndexOf(EventKind.TrapRevealed), "shrine before discovery");
                Assert.AreEqual(RevealReason.Manual, Of<TrapRevealedEvent>(r.Events).Single().Reason);
            }
        }

        /// <summary>F-017 AC-12 (R-019 "도착 배치는 들어섬이 아니다"): Room(5,5) with the down stairs on (2,1), hero sparknut (2,1), ally
        /// clodpup (3,1), <c>Roll(1, 1, 1, 1, 1, 1, 1, 1)</c>. Descend → floor 2's entrance; right after the arrival all eight forced
        /// rolls are left and the Progress stream did not move (no discovery, trap or shrine). Run seeds 1..30. The traps (cell,
        /// kind, hidden) and the hidden secret doors of the arrived floor equal the generation result for (run seed, starter,
        /// floor 2): <c>rules.Floors.Build(w, 2)</c> called directly on a fresh copy of the scenario world — no Descend, no
        /// arrival (review 037 W-3: a reference that also went through the arrival path would hide an arrival-time change).
        /// The same scenario descended without forced rolls after three waits gives the same floor too (F-011 AC-02).</summary>
        [Test]
        public void F017_AC12_ArrivalIsNotEntering_NoProgressRoll()
        {
            int traps = 0, secretDoors = 0;
            for (uint seed = 1; seed <= 30; seed++)
            {
                GameSession s = Ac12(seed, true);
                World w = s.World;
                ulong before = w.Progress.Core.State;

                StepResult r = s.Submit(Command.Descend());

                Assert.IsTrue(r.Accepted, "seed " + seed);
                Assert.AreEqual(2, w.Floor.Number);
                Assert.AreEqual(w.Floor.Arrival, w.Hero.Pos);
                Assert.AreEqual(8, w.Progress.ForcedRemaining, "seed " + seed + ": no d100 at the arrival");
                Assert.AreEqual(before, w.Progress.Core.State, "seed " + seed + ": the Progress stream did not move");
                Assert.AreEqual(0, Of<TrapRevealedEvent>(r.Events).Count + Of<SecretDoorRevealedEvent>(r.Events).Count);

                World gen = Ac12(seed, false).World;
                FloorState reference = gen.Rules.Floors.Build(gen, 2);
                Assert.AreEqual(FloorSecrets(reference), FloorSecrets(w.Floor), "seed " + seed + ": the generation result");
                traps += reference.Traps.Count;
                secretDoors += FloorSecrets(reference).Split(';').Count(part => part.StartsWith("S"));

                GameSession other = Ac12(seed, false);
                other.Testing.Repeat(Command.Wait(), 3);
                Assert.IsTrue(other.Submit(Command.Descend()).Accepted);
                Assert.AreEqual(FloorSecrets(other.World.Floor), FloorSecrets(w.Floor), "seed " + seed);
            }
            Assert.Greater(traps, 0, "the seeds must place traps on floor 2");
            Assert.Greater(secretDoors, 0, "the seeds must place a secret door on floor 2");
        }

        private static GameSession Ac12(uint seed, bool forced)
        {
            var b = Builder().Room(5, 5).Stairs(2, 1).Seed(seed);
            if (forced) b.Roll(1, 1, 1, 1, 1, 1, 1, 1);
            b.Hero("sparknut", 1, 2, 1);
            b.Put("clodpup", 1, Side.Ally, 3, 1);
            return b.Build();
        }

        /// <summary>Traps (cell, kind, hidden) and hidden secret doors ("S" + cell) of a floor, as text.</summary>
        private static string FloorSecrets(FloorState f)
        {
            var parts = new List<string>();
            foreach (TrapState t in f.Traps) parts.Add(t.Cell + t.TrapId + (t.Hidden ? "H" : "R"));
            for (int y = 0; y < f.Grid.Height; y++)
            {
                for (int x = 0; x < f.Grid.Width; x++)
                {
                    if (f.Grid[new Pos(x, y)] == Tile.SecretDoor) parts.Add("S" + new Pos(x, y));
                }
            }
            return string.Join(";", parts);
        }
    }
}
