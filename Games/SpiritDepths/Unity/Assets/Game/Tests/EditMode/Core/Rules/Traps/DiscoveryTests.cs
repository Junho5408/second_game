using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Traps;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Traps
{
    /// <summary>R-025 manual discovery (ManualDiscoveryListener 300), `Search`, secret doors, and the AD-26 warp nesting.</summary>
    public class DiscoveryTests
    {
        /// <summary>F-017 AC-04: Search → +2.0, hidden traps and secret doors at distance ≤ 3 revealed in (y, x) order, distance 4 stays hidden.</summary>
        [Test]
        public void F017_AC04_SearchRevealsEverythingWithinThreeAndCostsTwo()
        {
            var b = Builder().Room(9, 9)
                .Trap("trap_spike", 7, 4, true)   // distance 3
                .Trap("trap_bog", 8, 4, true)     // distance 4
                .Trap("trap_alarm", 1, 7, true)   // distance 3 (diagonal)
                .SecretDoor((4, 1))               // distance 3
                .SecretDoor((0, 4));              // distance 4
            b.Hero("sparknut", 1, 4, 4);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Search());

            World w = s.World;
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(GameTime.FromTurns(2), w.Now);
            Assert.IsFalse(w.Floor.TrapAt(new Pos(7, 4)).Hidden);
            Assert.IsFalse(w.Floor.TrapAt(new Pos(1, 7)).Hidden);
            Assert.IsTrue(w.Floor.TrapAt(new Pos(8, 4)).Hidden, "distance 4");
            Assert.AreEqual(Tile.Door, w.Floor.Grid[new Pos(4, 1)]);
            Assert.AreEqual(Tile.SecretDoor, w.Floor.Grid[new Pos(0, 4)], "distance 4");
            List<TrapRevealedEvent> traps = Of<TrapRevealedEvent>(r.Events);
            CollectionAssert.AreEqual(new[] { new Pos(7, 4), new Pos(1, 7) }, traps.Select(e => e.Cell).ToArray(), "(y, x) order");
            Assert.IsTrue(traps.All(e => e.Reason == RevealReason.Search));
            Assert.AreEqual(new Pos(4, 1), Of<SecretDoorRevealedEvent>(r.Events).Single().Cell);
            List<EventKind> kinds = RuleKinds(r.Events);
            Assert.Less(kinds.IndexOf(EventKind.SecretDoorRevealed), kinds.IndexOf(EventKind.TrapRevealed), "y = 1 before y = 4");
            Assert.Less(kinds.IndexOf(EventKind.TileChanged), kinds.IndexOf(EventKind.SecretDoorRevealed));
        }

        [Test]
        public void SearchUsesNoRolls()
        {
            var b = Builder().Room(9, 9).Trap("trap_spike", 5, 4, true).Roll(1);
            b.Hero("sparknut", 1, 4, 4);
            GameSession s = b.Build();

            s.Submit(Command.Search());

            Assert.AreEqual(1, s.World.Progress.ForcedRemaining);
        }

        /// <summary>F-017 AC-05: after a move next to a hidden trap, d100 25 reveals it, 26 does not.</summary>
        [TestCase(25, false)]
        [TestCase(26, true)]
        public void F017_AC05_ManualDiscoveryRollsTwentyFivePercent(int roll, bool stillHidden)
        {
            var b = Builder().Room(9, 9).Trap("trap_spike", 4, 2, true).Roll(roll);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
            Assert.AreEqual(stillHidden, s.World.Floor.TrapAt(new Pos(4, 2)).Hidden);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining, "one roll");
            if (!stillHidden) Assert.AreEqual(RevealReason.Manual, Of<TrapRevealedEvent>(r.Events).Single().Reason);
        }

        /// <summary>F-017 AC-06: a hidden secret door blocks a Move; once revealed it can be passed.</summary>
        [Test]
        public void F017_AC06_HiddenSecretDoorBlocksUntilRevealed()
        {
            var b = Builder().Room(5, 5).SecretDoor((6, 1));
            b.Hero("sparknut", 1, 5, 1);
            GameSession s = b.Build();

            AssertRejected(s, Command.Move(Dir.E), RejectReason.Blocked);
            s.Submit(Command.Search());
            Assert.AreEqual(Tile.Door, s.World.Floor.Grid[new Pos(6, 1)]);
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(6, 1), s.World.Hero.Pos);
        }

        /// <summary>F-017 AC-08: rolls go in (y, x) order — (4,2) with 25 (revealed), then (2,4) with 26 (hidden).</summary>
        [Test]
        public void F017_AC08_ManualDiscoveryRollOrderIsYThenX()
        {
            var b = Builder().Room(5, 5).Trap("trap_spike", 4, 2, true).Trap("trap_bog", 2, 4, true).Roll(25, 26);
            b.Hero("sparknut", 1, 3, 2);
            GameSession s = b.Build();

            s.Submit(Command.Move(Dir.S));

            Assert.AreEqual(new Pos(3, 3), s.World.Hero.Pos);
            Assert.IsFalse(s.World.Floor.TrapAt(new Pos(4, 2)).Hidden);
            Assert.IsTrue(s.World.Floor.TrapAt(new Pos(2, 4)).Hidden);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void ManualDiscoveryAlsoFindsSecretDoors()
        {
            var b = Builder().Room(5, 5).SecretDoor((6, 2)).Roll(1);
            b.Hero("sparknut", 1, 5, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.S));

            Assert.AreEqual(Tile.Door, s.World.Floor.Grid[new Pos(6, 2)]);
            Assert.AreEqual(new Pos(6, 2), Of<SecretDoorRevealedEvent>(r.Events).Single().Cell);
        }

        [Test]
        public void AlliesDoNotRollManualDiscovery()
        {
            var b = Builder().Room(5, 1).Trap("trap_spike", 1, 1, true).Roll(1);
            b.Hero("sparknut", 1, 5, 1);
            b.Put("puddlit", 1, Side.Ally, 3, 1).Next(1000);
            GameSession s = b.Build();

            // The ally steps next to the hidden trap through the full entering sequence (listeners included).
            Creature ally = s.World.Allies[0];
            Assert.IsTrue(SpiritDepths.Core.Rules.Movement.MovementRules.Step(s.World, ally, Dir.W));

            Assert.AreEqual(new Pos(2, 1), ally.Pos);
            Assert.IsTrue(s.World.Floor.TrapAt(new Pos(1, 1)).Hidden);
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no roll for an ally");
        }

        /// <summary>
        /// AD-26: a hidden warp trap at a spring cell → the nested entering sequence at the arrival cell runs the shrine and the
        /// manual discovery once there; the outer loop stops, so the original cell's spring and its neighbours are not touched.
        /// Corridor (1..9, 1): the hero starts on a door at (1,1), warp at (2,1) (a spring), hidden bog (3,1) and secret door
        /// (2,0) next to it; revealed traps on (4..7, 1) leave (8,1) as the only free floor cell; next to it a secret door (8,0)
        /// and a hidden spike (9,1). Roll(25, 26, 50) → (8,0) revealed, (9,1) not, exactly two rolls consumed.
        /// </summary>
        [Test]
        public void AD26_WarpTrapRunsShrineAndManualDiscoveryOnlyAtTheArrivalCell()
        {
            var b = Builder().Room(9, 1).Door((1, 1)).SecretDoor((2, 0), (8, 0))
                .Trap("trap_warp", 2, 1, true).Trap("trap_bog", 3, 1, true)
                .Trap("trap_alarm", 4, 1, false).Trap("trap_alarm", 5, 1, false).Trap("trap_alarm", 6, 1, false).Trap("trap_alarm", 7, 1, false)
                .Trap("trap_spike", 9, 1, true)
                .Roll(25, 26, 50);
            b.Hero("sparknut", 1, 1, 1).Hp(5);
            GameSession s = b.Build();
            World w = s.World;
            w.Floor.Grid.SetTile(new Pos(2, 1), Tile.Spring);

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(8, 1), w.Hero.Pos, "the only free floor-like cell");
            Assert.AreEqual(1, w.Progress.ForcedRemaining, "exactly two d100 (arrival cell neighbours), none at the original cell");
            Assert.AreEqual(Tile.Door, w.Floor.Grid[new Pos(8, 0)], "25 → revealed");
            Assert.IsTrue(w.Floor.TrapAt(new Pos(9, 1)).Hidden, "26 → hidden");
            Assert.AreEqual(Tile.SecretDoor, w.Floor.Grid[new Pos(2, 0)], "no discovery at the original cell");
            Assert.IsTrue(w.Floor.TrapAt(new Pos(3, 1)).Hidden);
            Assert.AreEqual(Tile.Spring, w.Floor.Grid[new Pos(2, 1)], "no shrine at the original cell");
            Assert.AreEqual(5, w.Hero.Hp);
            Assert.AreEqual(1, Of<TrapTriggeredEvent>(r.Events).Count);
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);
        }

        [Test]
        public void AD26_WarpOntoASpringUsesItOnce()
        {
            var b = Builder().Room(9, 1).Door((1, 1))
                .Trap("trap_warp", 2, 1, true)
                .Trap("trap_alarm", 3, 1, false).Trap("trap_alarm", 4, 1, false).Trap("trap_alarm", 5, 1, false)
                .Trap("trap_alarm", 6, 1, false).Trap("trap_alarm", 7, 1, false).Trap("trap_alarm", 9, 1, false);
            b.Hero("sparknut", 1, 1, 1).Hp(5);
            GameSession s = b.Build();
            s.World.Floor.Grid.SetTile(new Pos(8, 1), Tile.Spring);

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(8, 1), s.World.Hero.Pos);
            Assert.AreEqual(24, s.World.Hero.Hp, "the spring fills sparknut Lv1 to its max HP 24 (CONTENT §2)");
            Assert.AreEqual(Tile.SpringDry, s.World.Floor.Grid[new Pos(8, 1)]);
            Assert.AreEqual(1, Of<HpChangedEvent>(r.Events).Count(e => e.Cause == HpCause.Shrine));
        }

        [Test]
        public void WarpWithoutAnyFreeCellLeavesTheHeroWhereItIs()
        {
            var b = Builder().Room(2, 1).Door((1, 1)).Trap("trap_warp", 2, 1, true);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(1, Of<TrapTriggeredEvent>(r.Events).Count);
            Assert.AreEqual(0, Of<CreatureMovedEvent>(r.Events).Count(e => e.How == MoveKind.Teleport));
        }

        [Test]
        public void RevealOnACellWithNothingHiddenDoesNothing()
        {
            var b = Builder().Room(5, 5).Trap("trap_spike", 2, 2, false);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            string before = s.Fingerprint();

            TrapRules.Reveal(s.World, new Pos(2, 2), RevealReason.Search);
            TrapRules.Reveal(s.World, new Pos(3, 3), RevealReason.Search);
            TrapRules.Reveal(s.World, new Pos(-1, 3), RevealReason.Search);

            Assert.AreEqual(before, s.Fingerprint());
        }
    }
}
