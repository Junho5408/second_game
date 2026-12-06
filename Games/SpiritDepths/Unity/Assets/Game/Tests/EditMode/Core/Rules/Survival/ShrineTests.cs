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
    /// <summary>Shrine spring (CONTENT §8 room_shrine, IC-10g ShrineListener 200). The F-016 AC-11 tests use the
    /// <c>ScenarioBuilder.Spring</c> notation (AD-52, SPIRITDEPTHS-037); the older tests set the tile through the grid (AD-21)
    /// after Build, which is equivalent.</summary>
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

        // ---------------------------------------------------------------- F-016 AC-11 (R-010 "샘터 빛샘", design 034·035)

        /// <summary>F-016 AC-11 base: Room(5,5), <c>Spring((3,1))</c>, hero puddlit Lv1 HP=5 (2,1) burn 3 + slowed 3 (applied at
        /// 0), ally frostbun Lv1 HP=3 at <paramref name="allyX"/>,<paramref name="allyY"/> asleep 2.</summary>
        private static ScenarioBuilder Ac11(int allyX, int allyY, out PutSpec ally)
        {
            var b = Builder().Room(5, 5).Spring((3, 1));
            b.Hero("puddlit", 1, 2, 1).Hp(5).Status("burn", 3).Status("slowed", 3);
            ally = b.Put("frostbun", 1, Side.Ally, allyX, allyY).Hp(3).Status("asleep", 2);
            return b;
        }

        /// <summary>F-016 AC-11 (a): Move(동) → (3,1) dries; hero HP 23 (max), no burn / slowed; ally (5,5) HP 25 (max), no asleep
        /// (distance does not matter). Event order: spring dries (TileChanged) → hero heal → hero status removals → ally heal → ally
        /// removal; the log has only the heal / removal lines, in that order (no line for the drying). Next command at 1.0 (the
        /// slowed multiplier is gone when the cost is set, R-002). (b) Move(서), Move(동) → entering the dried spring again
        /// changes no HP, status or tile.</summary>
        [Test]
        public void F016_AC11_ab_TheHeroUsesTheSpringOnceForTheWholeParty()
        {
            GameSession s = Ac11(5, 5, out PutSpec ally).Build();
            World w = s.World;
            Creature a = w.Get(ally.Id);
            var spring = new Pos(3, 1);

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(Tile.SpringDry, w.Floor.Grid[spring]);
            Assert.AreEqual(23, w.Hero.Hp);
            Assert.AreEqual(23, w.Hero.MaxHp);
            Assert.IsFalse(w.Hero.HasStatus("burn"));
            Assert.IsFalse(w.Hero.HasStatus("slowed"));
            Assert.AreEqual(25, a.Hp);
            Assert.AreEqual(25, a.MaxHp);
            Assert.IsFalse(a.HasStatus("asleep"));
            var order = new List<string>();
            foreach (GameEvent e in r.Events)
            {
                if (e is TileChangedEvent t && t.Cell == spring) order.Add("dry");
                else if (e is HpChangedEvent h && h.Cause == HpCause.Shrine) order.Add("heal#" + h.Id);
                else if (e is StatusRemovedEvent x && x.Reason == RemoveReason.Shrine) order.Add("clear#" + x.Id + ":" + x.StatusId);
            }
            int hero = w.Hero.Id;
            CollectionAssert.AreEqual(new[]
            {
                "dry", "heal#" + hero, "clear#" + hero + ":burn", "clear#" + hero + ":slowed", "heal#" + a.Id, "clear#" + a.Id + ":asleep",
            }, order);
            CollectionAssert.AreEqual(new[]
            {
                "퐁당이가 샘터에서 HP를 18 회복했다.", "퐁당이의 그을음이 풀렸다.", "퐁당이의 둔화가 풀렸다.",
                "서리토가 샘터에서 HP를 22 회복했다.", "서리토의 꾸벅잠이 풀렸다.",
            }, Of<LogLineEvent>(r.Events).Select(l => l.Text).ToArray(), "only heal / removal lines, in party order");
            Assert.AreEqual(GameTime.FromTurns(1), w.Now, "next command at 1.0");

            s.Submit(Command.Move(Dir.W));
            int hp = w.Hero.Hp;
            r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(spring, w.Hero.Pos);
            Assert.AreEqual(hp, w.Hero.Hp);
            Assert.AreEqual(0, Of<TileChangedEvent>(r.Events).Count(e => e.Cell == spring));
            Assert.AreEqual(0, Of<HpChangedEvent>(r.Events).Count(e => e.Cause == HpCause.Shrine));
            Assert.AreEqual(0, Of<StatusRemovedEvent>(r.Events).Count(e => e.Reason == RemoveReason.Shrine));
        }

        /// <summary>F-016 AC-11 (c): the ally frostbun HP=3 stands on the spring (3,1), the hero (2,1) waits → the spring stays
        /// (an ally on it does nothing). Then Move(동) — the hero swaps onto (3,1) → the spring dries, ally HP 25, ally on (2,1).</summary>
        [Test]
        public void F016_AC11_c_AnAllyOnTheSpringDoesNothing_TheSwappingHeroUsesIt()
        {
            GameSession s = Ac11(3, 1, out PutSpec ally).Build();
            World w = s.World;
            Creature a = w.Get(ally.Id);
            var spring = new Pos(3, 1);

            s.Submit(Command.Wait());

            Assert.AreEqual(Tile.Spring, w.Floor.Grid[spring]);
            Assert.AreEqual(spring, a.Pos, "the follow-mode ally next to the hero stays");
            Assert.AreEqual(3, a.Hp);

            s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(spring, w.Hero.Pos);
            Assert.AreEqual(new Pos(2, 1), a.Pos);
            Assert.AreEqual(Tile.SpringDry, w.Floor.Grid[spring]);
            Assert.AreEqual(25, a.Hp);
        }

        /// <summary>F-016 AC-11 (d): with the whole party at full HP and no bad status the hero enters the spring → it dries anyway
        /// (no HP or status change).</summary>
        [Test]
        public void F016_AC11_d_ASpringUsedAtFullHealthStillDries()
        {
            var b = Builder().Room(5, 5).Spring((3, 1));
            b.Hero("puddlit", 1, 2, 1);
            b.Put("frostbun", 1, Side.Ally, 5, 5);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(Tile.SpringDry, s.World.Floor.Grid[new Pos(3, 1)]);
            Assert.AreEqual(0, Of<HpChangedEvent>(r.Events).Count(e => e.Cause == HpCause.Shrine));
            Assert.AreEqual(0, Of<StatusRemovedEvent>(r.Events).Count(e => e.Reason == RemoveReason.Shrine));
        }
    }
}
