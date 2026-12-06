using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Survival;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Survival
{
    /// <summary>Shrine spring (CONTENT §8 room_shrine, IC-10g ShrineListener 200). ScenarioBuilder has no spring setter: the
    /// tile is set through the grid (AD-21) after Build.</summary>
    public class ShrineTests
    {
        private static IMovementListener Shrine(GameSession s) =>
            s.World.Rules.MovementListeners.First(l => l is ShrineListener);

        private static void Spring(GameSession s, int x, int y) => s.World.Floor.Grid.SetTile(new Pos(x, y), Tile.Spring);

        [Test]
        public void HeroEnteringTheSpringHealsAndCleansTheWholePartyAndDriesIt()
        {
            var b = Builder().Room(9, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(4).Status("slowed", 4);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 8, 5).Hp(2).Status("burn", 3).Next(1000);
            GameSession s = b.Build();
            Spring(s, 2, 1);

            StepResult r = s.Submit(Command.Move(Dir.E));

            World w = s.World;
            Assert.AreEqual(Tile.SpringDry, w.Floor.Grid[new Pos(2, 1)]);
            Assert.IsTrue(w.Floor.ShrineUsed);
            Assert.AreEqual(w.Hero.MaxHp, w.Hero.Hp);
            Assert.AreEqual(w.Get(ally.Id).MaxHp, w.Get(ally.Id).Hp, "far away allies too");
            Assert.IsFalse(w.Hero.HasStatus("slowed"));
            Assert.IsFalse(w.Get(ally.Id).HasStatus("burn"));
            List<HpChangedEvent> heals = Of<HpChangedEvent>(r.Events);
            Assert.AreEqual(HpCause.Shrine, heals[0].Cause);
            Assert.AreEqual(w.Hero.Id, heals[0].Id, "party order: hero first");
            Assert.AreEqual(ally.Id, heals[1].Id);
            Assert.IsTrue(Of<StatusRemovedEvent>(r.Events).TrueForAll(e => e.Reason == RemoveReason.Shrine));
            TileChangedEvent dried = Of<TileChangedEvent>(r.Events)[0];
            Assert.AreEqual(Tile.SpringDry, dried.NewTile);
            Assert.AreEqual(GameTime.FromTurns(1), w.Now, "only the move's cost");
        }

        [Test]
        public void ADriedSpringDoesNothingAndAnAllyNeverUsesTheSpring()
        {
            var b = Builder().Room(9, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(4);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 1, 2).Hp(2);
            GameSession s = b.Build();
            Spring(s, 3, 3);
            Creature a = s.World.Get(ally.Id);

            // An ally standing on the spring after a swap does not use it.
            a.Pos = new Pos(3, 3);
            Shrine(s).OnEntered(s.World, a, new Pos(1, 2), new Pos(3, 3), MoveKind.Step);
            Assert.AreEqual(Tile.Spring, s.World.Floor.Grid[new Pos(3, 3)]);
            Assert.AreEqual(2, a.Hp);

            s.World.Floor.Grid.SetTile(new Pos(2, 1), Tile.SpringDry);
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(4, s.World.Hero.Hp);
            Assert.AreEqual(0, Of<HpChangedEvent>(r.Events).FindAll(e => e.Cause == HpCause.Shrine).Count);
        }

        [Test]
        public void ShrineRemovingDazeStartsTheDazeImmunity()
        {
            var b = Builder().Room(9, 5).Time(3);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 8, 5).Status("dazed", 2).Next(1000);
            GameSession s = b.Build();
            Spring(s, 2, 1);
            GameTime before = s.World.Now;

            s.Submit(Command.Move(Dir.E));

            Creature a = s.World.Get(ally.Id);
            Assert.IsFalse(a.HasStatus("dazed"));
            Assert.AreEqual(before, a.DazeImmuneFrom, "S = the removal time (the hero's move)");
        }
    }
}
