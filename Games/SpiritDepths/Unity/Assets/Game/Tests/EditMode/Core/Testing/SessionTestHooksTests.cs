using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Testing
{
    /// <summary>IC-13 session.Testing hooks: Exp(파티원, n) (delegation only, AD-31), Roll, ApplyAt, WaitUntil, Repeat, Spawn,
    /// SetHp, Remove ("야생 하나가 이미 쓰러져 없음").</summary>
    public class SessionTestHooksTests
    {
        private static ContentDb Db => TestContent.Db;

        private static GameSession Room(Action<RuleSet> setup = null, Action<ScenarioBuilder> more = null)
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            setup?.Invoke(r);
            r.Freeze();
            var b = new ScenarioBuilder(Db, r);
            b.Room(5, 3);
            b.Hero("sparknut", 1, 1, 1);
            more?.Invoke(b);
            return b.Build();
        }

        [Test]
        public void IC13_ExpDelegatesToTheGrowthSlot()
        {
            var growth = new CountingGrowth();
            GameSession s = Room(r => r.Growth = growth);

            StepResult r1 = s.Testing.GiveExp(1, 12);

            CollectionAssert.AreEqual(new[] { "give#1:12", "process" }, growth.Calls);
            Assert.IsTrue(r1.Accepted);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
        }

        [Test]
        public void IC13_RollAddsForcedRollsWithoutChangingTheState()
        {
            GameSession s = Room();
            string before = s.Fingerprint();

            s.Testing.Roll(7, 100);

            Assert.AreEqual(before, s.Fingerprint(), "forced rolls are not saved");
            Assert.AreEqual(7, s.World.Progress.D100());
            Assert.AreEqual(100, s.World.Progress.D100());
        }

        [Test]
        public void IC13_ApplyAtDuringPlay()
        {
            GameSession s = Room();
            s.Submit(Command.Wait());

            s.Testing.ApplyAt(3, 1, "slowed", 2);
            s.Testing.ApplyAt(1, 1, "burn", 2); // already past: applied at once (now 1)
            s.Submit(Command.Wait());

            Assert.AreEqual(GameTime.FromTurns(1), s.World.Hero.FindStatus("burn").AppliedAt);
            Assert.IsNull(s.World.Hero.FindStatus("slowed"));
            s.Testing.WaitUntil(3);
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Hero.FindStatus("slowed").AppliedAt);
            Assert.Throws<KeyNotFoundException>(() => s.Testing.ApplyAt(5, 1, "no_such_status", 1));
        }

        [Test]
        public void IC13_WaitUntilWaitsToTheFirstHeroTurnAtOrAfterT()
        {
            GameSession s = Room();

            StepResult r = s.Testing.WaitUntil(3.5);

            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
            Assert.AreSame(s.LastResult, s.Testing.WaitUntil(2), "nothing to do → the last result");
        }

        [Test]
        public void IC13_RepeatStopsAtTheFirstRejection()
        {
            GameSession s = Room();

            StepResult ok = s.Testing.Repeat(Command.Move(Dir.E), 3);
            Assert.IsTrue(ok.Accepted);
            Assert.AreEqual(new Pos(4, 1), s.World.Hero.Pos);
            Assert.AreEqual(3, Count<CreatureMovedEvent>(ok.Events), "events of all three steps");

            StepResult blocked = s.Testing.Repeat(Command.Move(Dir.E), 5);
            Assert.IsFalse(blocked.Accepted);
            Assert.AreEqual(RejectReason.Blocked, blocked.Reject);
            Assert.AreEqual(new Pos(5, 1), s.World.Hero.Pos, "one step, then the wall");
        }

        [Test]
        public void IC13_SpawnAddsALiveCreature()
        {
            GameSession s = Room();
            s.Submit(Command.Wait());

            PutSpec spec = s.Testing.Spawn("clodpup", 2, Side.Wild, 5, 3).Hp(3).Ai(WildAiState.Sleeping);

            Creature c = s.World.Get(spec.Id);
            Assert.AreEqual(2, spec.Id);
            Assert.AreEqual(3, c.Hp, "a live spec applies at once");
            Assert.AreEqual(WildAiState.Sleeping, c.Ai);
            Assert.AreEqual(GameTime.FromTurns(2), c.NextTime, "now + 1.0");
            Assert.AreEqual(0, s.World.PendingEvents.Count, "silent: nothing emitted (review F3)");
            AssertNextStepSilent(s, EventKind.CreatureSpawned);
            Assert.Throws<InvalidOperationException>(() => s.Testing.Spawn("clodpup", 1, Side.Wild, 5, 3), "occupied");
            Assert.Throws<InvalidOperationException>(() => s.Testing.Spawn("clodpup", 1, Side.Wild, 0, 0), "wall");
            Assert.Throws<InvalidOperationException>(() => s.Testing.Spawn("puddlit", 1, Side.Hero, 3, 3), "second hero");
            Assert.Throws<InvalidOperationException>(() => spec.Next(0.5), "before now");
        }

        [Test]
        public void IC13_LiveStatsChecksTheHpRange()
        {
            // Review 023 X-1: a live Stats after Hp must check HP against the new maximum (IC-13 "진행 중 PutSpec").
            GameSession s = Room();
            PutSpec spec = s.Testing.Spawn("clodpup", 2, Side.Wild, 5, 3).Hp(15);
            Creature c = s.World.Get(spec.Id);

            spec.Stats(40, null, null, null);
            Assert.AreEqual(15, c.Hp, "HP set by Hp is kept while it fits");
            Assert.AreEqual(40, c.MaxHp);

            var ex = Assert.Throws<InvalidOperationException>(() => spec.Stats(10, null, null, null));
            StringAssert.Contains("outside 1..10", ex.Message);

            PutSpec other = s.Testing.Spawn("clodpup", 2, Side.Wild, 4, 3).Stats(12, null, null, null);
            Assert.AreEqual(12, s.World.Get(other.Id).Hp, "without Hp: the new maximum");
        }

        [Test]
        public void IC13_SetHpChangesOnlyHp()
        {
            GameSession s = Room(null, b => b.Put("clodpup", 1, Side.Wild, 5, 3));
            int lines = s.World.Log.Lines.Count;

            s.Testing.SetHp(2, 1);

            Assert.AreEqual(1, s.World.Get(2).Hp);
            Assert.AreEqual(0, s.World.PendingEvents.Count, "no event (review F3)");
            AssertNextStepSilent(s, EventKind.HpChanged);
            Assert.AreEqual(lines, s.World.Log.Lines.Count, "no log line either");
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Testing.SetHp(2, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Testing.SetHp(2, s.World.Get(2).MaxHp + 1));
        }

        [Test]
        public void IC13_RemoveTakesACreatureOutSilently()
        {
            GameSession s = Room(null, b =>
            {
                b.Put("clodpup", 1, Side.Wild, 5, 3);
                b.Put("frostcap", 1, Side.Ally, 2, 1).Knot("sturdy_knot");
            });
            s.World.Party.FocusId = 2; // focus has no public construction API (P06)

            s.Testing.Remove(2);
            s.Testing.Remove(3);
            Assert.AreEqual(0, s.World.PendingEvents.Count, "no event (review F3)");
            AssertNextStepSilent(s, EventKind.CreatureRemoved);

            Assert.IsNull(s.World.Get(2));
            Assert.IsNull(s.World.Get(3));
            CollectionAssert.IsEmpty(s.World.Party.AllyIds);
            Assert.IsNull(s.World.Party.FocusId);
            CollectionAssert.IsEmpty(s.World.Floor.Piles, "no knot is dropped");
            Assert.Throws<InvalidOperationException>(() => s.Testing.Remove(1), "the hero");
        }

        /// <summary>The next step carries no event of <paramref name="kind"/> left behind by a hook.</summary>
        private static void AssertNextStepSilent(GameSession s, EventKind kind)
        {
            StepResult r = s.Submit(Command.Wait());
            foreach (GameEvent e in r.Events) Assert.AreNotEqual(kind, e.Kind, "hook event leaked into the next step");
        }

        private static int Count<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            int n = 0;
            foreach (GameEvent e in events) if (e is T) n++;
            return n;
        }

        /// <summary>Growth slot fake that only records the call order.</summary>
        private sealed class CountingGrowth : IGrowthRules
        {
            internal readonly List<string> Calls = new List<string>();

            public void GiveExp(World w, Creature member, int amount) => Calls.Add("give#" + member.Id + ":" + amount);

            public void ProcessLearnQueue(World w) => Calls.Add("process");
        }
    }
}
