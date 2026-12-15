using System;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Testing
{
    /// <summary>IC-13 <see cref="SessionTestHooks.StepOf"/> (review 064 R2-W1): a public, session-free StepResult for presentation
    /// tests — accepted, no rejection, no auto stop, the chosen state, the given events in order.</summary>
    public class StepOfTests
    {
        private static readonly GameTime T = GameTime.FromDouble(3.5);

        [TestCase(SessionState.AwaitingCommand)]
        [TestCase(SessionState.AwaitingLearnChoice)]
        [TestCase(SessionState.AwaitingItemChoice)]
        [TestCase(SessionState.AutoActive)]
        [TestCase(SessionState.RunEnded)]
        public void IC13_StepOf_BuildsAnAcceptedStepInTheChosenState(SessionState state)
        {
            var guide = new GuideTriggeredEvent(T, "guide_x");
            var log = new LogLineEvent(T, "x", LogCategory.Combat);

            StepResult r = SessionTestHooks.StepOf(state, guide, log);

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(RejectReason.None, r.Reject);
            Assert.IsNull(r.AutoStop);
            Assert.AreEqual(state, r.State);
            Assert.AreEqual(2, r.Events.Count);
            Assert.AreSame(guide, r.Events[0], "given order");
            Assert.AreSame(log, r.Events[1], "given order");
        }

        [Test]
        public void IC13_StepOf_NoEventsGivesAnEmptyStep()
        {
            StepResult r = SessionTestHooks.StepOf(SessionState.AwaitingCommand);

            Assert.IsTrue(r.Accepted);
            CollectionAssert.IsEmpty(r.Events);
        }

        [Test]
        public void IC13_StepOf_CopiesTheEvents()
        {
            var first = new GuideTriggeredEvent(T, "guide_a");
            var events = new GameEvent[] { first };

            StepResult r = SessionTestHooks.StepOf(SessionState.AwaitingCommand, events);
            events[0] = new GuideTriggeredEvent(T, "guide_b");

            Assert.AreEqual(1, r.Events.Count);
            Assert.AreSame(first, r.Events[0], "a later change to the caller's array does not reach the result");
        }

        [Test]
        public void IC13_StepOf_RejectsInvalidInput()
        {
            Assert.Throws<ArgumentNullException>(() => SessionTestHooks.StepOf(SessionState.AwaitingCommand, (GameEvent[])null));
            Assert.Throws<ArgumentException>(
                () => SessionTestHooks.StepOf(SessionState.AwaitingCommand, new GuideTriggeredEvent(T, "guide_x"), null), "a null event");
            Assert.Throws<ArgumentOutOfRangeException>(
                () => SessionTestHooks.StepOf((SessionState)99, new GuideTriggeredEvent(T, "guide_x")), "an undefined state");
        }
    }
}
