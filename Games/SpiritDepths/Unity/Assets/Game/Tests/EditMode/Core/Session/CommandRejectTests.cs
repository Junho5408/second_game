using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Session
{
    /// <summary>R-029: priority RunEnded → LearnPending → ItemChoicePending → command reason; a rejection changes nothing.</summary>
    public class CommandRejectTests
    {
        [Test]
        public void R029_PriorityRunEndedThenLearnThenItemThenCommand()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;
            // These states have no public construction API (run end, pending choices): internal API (AD-21).
            w.Run.Result = RunResult.Defeat;
            w.Pending.EnqueueLearn(new LearnRequest(1, "cinder_nip"));
            w.Pending.LearnWaiting = true;
            w.Pending.Item = new ItemChoice("charm_temper", new[] { ChoiceRef.Creature(1) }, w.Now);
            Command wallMove = Command.Move(Dir.N);

            AssertRejected(s, wallMove, RejectReason.RunEnded);
            AssertRejected(s, Command.LearnChoice(1, 1), RejectReason.RunEnded);
            w.Run.Result = RunResult.None;
            AssertRejected(s, wallMove, RejectReason.LearnPending);
            AssertRejected(s, Command.ChooseItemTarget(ChoiceRef.Creature(1)), RejectReason.LearnPending);
            w.Pending.ClearLearnQueue();
            AssertRejected(s, wallMove, RejectReason.ItemChoicePending);
            AssertRejected(s, Command.LearnChoice(1, 1), RejectReason.ItemChoicePending);
            w.Pending.Item = null;
            AssertRejected(s, wallMove, RejectReason.Blocked);
        }

        [Test]
        public void R029_TheAnswerToThePendingChoiceGoesToItsHandler()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;
            w.Pending.EnqueueLearn(new LearnRequest(1, "cinder_nip"));
            w.Pending.LearnWaiting = true;

            // Not LearnPending: the common check lets LearnChoice through; the handler is P08's (not installed here).
            AssertRejected(s, Command.LearnChoice(1, 1), RejectReason.NotSupported);
        }

        [TestCase(CommandKind.UseMove)]
        [TestCase(CommandKind.PickUp)]
        [TestCase(CommandKind.Search)]
        public void R029_CommandsWithoutAHandlerAreNotSupported(CommandKind kind)
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            Command c = kind == CommandKind.UseMove ? Command.UseMove(1) : kind == CommandKind.PickUp ? Command.PickUp() : Command.Search();

            AssertRejected(s, c, RejectReason.NotSupported);
        }

        [Test]
        public void R029_SessionCommandReasons()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(12, 3);
            b.Hero("sparknut", 1, 1, 2).Status("icebound", 3);
            b.Put("clodpup", 1, Side.Wild, 4, 2).Next(50);
            GameSession s = b.Build();

            AssertRejected(s, Command.Move(Dir.E), RejectReason.Icebound);
            AssertRejected(s, Command.Descend(), RejectReason.NotOnStairs);
            AssertRejected(s, Command.Travel(new Pos(12, 1)), RejectReason.NoPath); // not remembered (d² 122)
            AssertRejected(s, Command.Travel(new Pos(3, 1)), RejectReason.Icebound); // the first step's Move check
            AssertRejected(s, Command.Rest(), RejectReason.EnemyInSight);
            AssertRejected(s, Command.Travel(new Pos(1, 2)), RejectReason.NoPath); // own cell
        }

        [Test]
        public void R029_TheRejectLineIsInTheResultButNotInTheSavedLog()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            int lines = s.World.Log.Lines.Count;

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.AreEqual(2, r.Events.Count);
            var line = (LogLineEvent)r.Events[1];
            Assert.AreEqual(Texts.Reject(RejectReason.Blocked), line.Text);
            Assert.AreEqual(LogCategory.Reject, line.Category);
            Assert.AreEqual(lines, s.World.Log.Lines.Count);
            Assert.AreSame(r, s.LastResult);
        }

        private static void AssertRejected(GameSession s, Command c, RejectReason expected)
        {
            string before = s.Fingerprint();
            GameTime now = s.World.Now;
            SessionState state = s.State;

            StepResult r = s.Submit(c);

            Assert.IsFalse(r.Accepted, c.ToString());
            Assert.AreEqual(expected, r.Reject, c.ToString());
            Assert.AreEqual(before, s.Fingerprint(), "fingerprint unchanged: " + c);
            Assert.AreEqual(now, s.World.Now, "time unchanged: " + c);
            Assert.AreEqual(state, r.State);
            var kinds = new List<EventKind>();
            foreach (GameEvent e in r.Events) kinds.Add(e.Kind);
            CollectionAssert.AreEqual(new[] { EventKind.CommandRejected, EventKind.LogLine }, kinds);
            Assert.AreEqual(expected, ((CommandRejectedEvent)r.Events[0]).Reason);
        }
    }
}
