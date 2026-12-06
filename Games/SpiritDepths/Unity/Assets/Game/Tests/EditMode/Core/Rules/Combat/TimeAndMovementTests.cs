using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Combat
{
    /// <summary>F-002 AC-03·04·07·08 (status cost multipliers and forced waits) and F-003 AC-04·08·11 (statuses meeting
    /// movement — C-03: the burn test uses a non-fire species).</summary>
    public class TimeAndMovementTests
    {
        [Test]
        public void F002_AC03_HastedHeroMovesTwiceWhileANormalWildActsOnce()
        {
            var brain = new CountingBrain();
            ScenarioBuilder b = BattleFixtures.Builder(r => r.Brains["wild"] = brain);
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Status("hasted", 10);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 9, 9).Ai(WildAiState.Hunting);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(GameTime.FromDouble(0.5), s.World.Get(hero.Id).NextTime);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime);
            Assert.AreEqual(1, brain.Turns.Count, "the wild acted once (at 0)");
            Assert.AreEqual(wild.Id, brain.Turns[0]);
        }

        [Test]
        public void F002_AC04_HastedPlusSlowedCostsOneTurn()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Status("hasted", 10).Status("slowed", 10);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime);
        }

        [Test]
        public void F002_AC04_FastHastedHeroMovesForAQuarterAndBumpsForAHalf()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(9, 9);
            PutSpec hero = b.Hero("staticfluff", 1, 1, 1).Status("hasted", 10);
            b.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Hunting).Stats(50, null, null, null);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(GameTime.FromDouble(0.25), s.World.Get(hero.Id).NextTime);
            s.Testing.Roll(1, 100);
            StepResult r = s.Submit(Command.Move(Dir.E)); // the wild is on (3,1): basic attack
            Assert.AreEqual(1, BattleFixtures.Events<AttackResolvedEvent>(r.Events).Count);
            Assert.AreEqual(GameTime.FromDouble(0.75), s.World.Get(hero.Id).NextTime);
        }

        [Test]
        public void F002_AC07_DazedHeroWaitsTwiceAndIsAskedAtTwo()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Status("dazed", 2);
            GameSession s = b.Build();
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
            Creature h = s.World.Get(hero.Id);
            Assert.IsFalse(h.HasStatus("dazed"));
            Assert.AreEqual(GameTime.FromTurns(1), h.DazeImmuneFrom, "S = start of the last dazed action");
            Assert.AreEqual(new Pos(1, 1), h.Pos);
        }

        [Test]
        public void F002_AC08_SlowedFourFromTimeZeroDoublesCostsUntilFour()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Next(1).Status("slowed", 4);
            GameSession s = b.Build();
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Get(hero.Id).NextTime);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Get(hero.Id).NextTime);
            Assert.IsFalse(s.World.Get(hero.Id).HasStatus("slowed"), "ended at 4");
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(GameTime.FromTurns(6), s.World.Get(hero.Id).NextTime);
        }

        [Test]
        public void F003_AC04_IceboundHeroMayOnlyBump()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 2, 2).Status("icebound", 3);
            b.Put("clodpup", 1, Side.Ally, 3, 2).Next(50);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 3).Ai(WildAiState.Hunting);
            GameSession s = b.Build();
            BattleFixtures.AssertRejected(s, Command.Move(Dir.W), RejectReason.Icebound);
            BattleFixtures.AssertRejected(s, Command.Move(Dir.E), RejectReason.Icebound);
            s.Testing.Roll(1, 100);
            StepResult r = s.Submit(Command.Move(Dir.S));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(1, BattleFixtures.Events<AttackResolvedEvent>(r.Events).Count);
            Assert.AreEqual(10, s.World.Get(wild.Id).Hp);
        }

        [Test]
        public void F003_AC08_WaterRemovesBurnAndRaisesAWaterSpeciesAgi()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Water((2, 1));
            PutSpec hero = b.Hero("puddlit", 1, 1, 1).Status("burn", 3); // C-03: not fire
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual(5, StatCalculator.Get(w, w.Get(hero.Id), StatKind.Agi));
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.IsFalse(w.Get(hero.Id).HasStatus("burn"));
            StatusRemovedEvent removed = BattleFixtures.Events<StatusRemovedEvent>(r.Events)[0];
            Assert.AreEqual("burn", removed.StatusId);
            Assert.AreEqual(RemoveReason.Water, removed.Reason);
            Assert.AreEqual(23, w.Get(hero.Id).Hp, "no burn tick at 1");
            Assert.AreEqual(8, StatCalculator.Get(w, w.Get(hero.Id), StatKind.Agi));
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(5, StatCalculator.Get(w, w.Get(hero.Id), StatKind.Agi));
        }

        [Test]
        public void F003_AC11_IceboundAllyBlocksTheSwapAnAsleepAllySwaps()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Ally, 3, 2).Next(50).Status("icebound", 3);
            PutSpec sleeper = b.Put("clodpup", 1, Side.Ally, 1, 2).Next(50).Status("asleep", 2);
            GameSession s = b.Build();
            BattleFixtures.AssertRejected(s, Command.Move(Dir.E), RejectReason.Blocked);
            Assert.IsTrue(s.Submit(Command.Move(Dir.W)).Accepted);
            Assert.AreEqual(new Pos(1, 2), s.World.Get(hero.Id).Pos);
            Assert.AreEqual(new Pos(2, 2), s.World.Get(sleeper.Id).Pos);
            Assert.AreEqual(GameTime.FromTurns(50), s.World.Get(sleeper.Id).NextTime);
        }
    }
}
