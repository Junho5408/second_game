using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA pass SPIRITDEPTHS-006: R-029 priority for every command kind with fingerprint/time/log/forced-roll invariance,
    /// and R-001 determinism (same seed + same commands → same fingerprint and same step events in two sessions).
    /// </summary>
    public class QaRejectAndDeterminismTests
    {
        /// <summary>One command of every <see cref="CommandKind"/>.</summary>
        private static List<Command> EveryCommand() => new List<Command>
        {
            Command.Move(Dir.E), Command.UseMove(1), Command.Wait(), Command.Rest(), Command.Search(), Command.PickUp(),
            Command.UseItem(0), Command.ChooseItemTarget(ChoiceRef.Creature(1)), Command.Throw(0, new Pos(3, 2)),
            Command.Drop(0), Command.Equip(0, 1), Command.Unequip(1), Command.Descend(), Command.Travel(new Pos(4, 4)),
            Command.SetPartyMode(PartyMode.Hold), Command.Focus(2), Command.Release(2), Command.LearnChoice(1, 0),
            Command.Approach(2), // SPIRITDEPTHS-059 (IC-19a)
        };

        [Test]
        public void R029_TheCommandListCoversEveryCommandKind()
        {
            var kinds = new HashSet<CommandKind>();
            foreach (Command c in EveryCommand()) kinds.Add(c.Kind);
            Assert.AreEqual(Enum.GetValues(typeof(CommandKind)).Length, kinds.Count);
        }

        [TestCase("ended")]
        [TestCase("learn")]
        [TestCase("item")]
        public void R029_CommonRejectsForEveryCommandKindChangeNothing(string pending)
        {
            var b = QaFixtures.SessionOnly().Roll(7, 8, 9);
            b.RoomKnown(5, 5).Bag("glow_fruit", 1);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Ally, 3, 3).Next(100);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.E)); // some real progress first: log lines, time 1
            World w = s.World;
            if (pending == "ended") w.Run.Result = RunResult.Defeat;
            if (pending == "learn")
            {
                w.Pending.EnqueueLearn(new LearnRequest(1, "cinder_nip"));
                w.Pending.LearnWaiting = true;
            }
            if (pending == "item") w.Pending.Item = new ItemChoice("charm_temper", new[] { ChoiceRef.Creature(1) }, w.Now);

            foreach (Command c in EveryCommand())
            {
                RejectReason expected;
                if (pending == "ended") expected = RejectReason.RunEnded;
                else if (pending == "learn") expected = c.Kind == CommandKind.LearnChoice ? RejectReason.NotSupported : RejectReason.LearnPending;
                else expected = c.Kind == CommandKind.ChooseItemTarget ? RejectReason.NotSupported : RejectReason.ItemChoicePending;

                string fp = s.Fingerprint();
                GameTime now = w.Now;
                int lines = w.Log.Lines.Count;
                int forced = w.Progress.ForcedRemaining;

                StepResult r = s.Submit(c);

                Assert.IsFalse(r.Accepted, c.ToString());
                Assert.AreEqual(expected, r.Reject, c.ToString());
                Assert.AreEqual(fp, s.Fingerprint(), "fingerprint: " + c);
                Assert.AreEqual(now, w.Now, "time: " + c);
                Assert.AreEqual(lines, w.Log.Lines.Count, "saved log: " + c);
                Assert.AreEqual(forced, w.Progress.ForcedRemaining, "forced rolls untouched: " + c);
                Assert.AreEqual(2, r.Events.Count, c.ToString());
                Assert.AreEqual(EventKind.CommandRejected, r.Events[0].Kind);
                Assert.AreEqual(EventKind.LogLine, r.Events[1].Kind);
                Assert.AreEqual(Texts.Reject(expected), ((LogLineEvent)r.Events[1]).Text);
            }
        }

        [Test]
        public void R029_ARejectedCommandDuringTravelChangesNoWorldState()
        {
            var b = QaFixtures.SessionOnly();
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 1)));
            Assert.AreEqual(SessionState.AutoActive, s.State);
            string fp = s.Fingerprint();

            StepResult r = s.Submit(Command.Descend()); // not on the stairs

            Assert.AreEqual(RejectReason.NotOnStairs, r.Reject);
            Assert.AreEqual(fp, s.Fingerprint(), "stopping the automation is session-only state (DS-20)");
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.Throws<InvalidOperationException>(() => s.Continue());
        }

        // ---- determinism (R-001, F-001 AC-03 at P04 scale) ----

        // Session-only rules (IC-08, CODING_CONVENTION §1.3): the script walks the FallbackFloorBuilder layout
        // (entrance (1,1), stairs (9,9)), so it must not depend on which floor builder a later install puts in CreateDefault.
        private static List<string> PlayNewRun(uint seed, string starter, List<string> eventTrace)
        {
            GameSession s = GameSession.NewRun(TestContent.Db, seed, starter, QaFixtures.Rules());
            var prints = new List<string> { s.Fingerprint() };
            Command[] script =
            {
                Command.Move(Dir.SE), Command.Move(Dir.SE), Command.Move(Dir.SE), Command.Wait(), Command.Move(Dir.N),
                Command.Move(Dir.S), Command.Move(Dir.N), Command.Move(Dir.NW), Command.Move(Dir.NW), Command.Move(Dir.NW),
                Command.Move(Dir.NW), // (2,1): the last two NW moves hit the wall → Blocked
                Command.Move(Dir.SE), Command.Move(Dir.SE), Command.Move(Dir.SE),
                Command.Travel(new Pos(9, 9)), null, Command.Descend(), Command.Rest(), null,
                Command.Travel(new Pos(5, 5)), null, Command.Wait(), Command.Descend(),
            };
            foreach (Command c in script)
            {
                StepResult r = c == null ? s.RunAuto() : s.Submit(c);
                prints.Add(s.Fingerprint());
                var line = new StringBuilder();
                line.Append(r.Accepted).Append('/').Append(r.Reject).Append('/').Append(r.State).Append('/').Append(r.AutoStop);
                foreach (GameEvent e in r.Events) line.Append(' ').Append(e.Kind).Append('@').Append(e.Time);
                eventTrace.Add(line.ToString());
            }
            return prints;
        }

        [Test]
        public void R001_SameSeedSameStarterSameCommands_SameFingerprintAndEventsAtEveryStep()
        {
            var traceA = new List<string>();
            var traceB = new List<string>();
            List<string> a = PlayNewRun(42, "frostbun", traceA);
            List<string> c = PlayNewRun(42, "frostbun", traceB);

            Assert.AreEqual(a.Count, c.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i], c[i], "fingerprint after step " + i);
            CollectionAssert.AreEqual(traceA, traceB);
            StringAssert.Contains("Arrived", traceA[15], "the Travel to the stairs arrived");
            StringAssert.Contains("FloorEntered", traceA[16], "the script descended");

            var traceOther = new List<string>();
            List<string> other = PlayNewRun(43, "frostbun", traceOther);
            Assert.AreNotEqual(a[0], other[0], "another seed is another run");
        }

        [Test]
        public void R001_TwoIdenticalScenariosStayIdentical()
        {
            string Play()
            {
                var log = new List<string>();
                var b = QaFixtures.SessionOnly(r =>
                {
                    r.Brains["wild"] = new QaBrain("wild", log, (w, self) => w.Progress.D100());
                    r.TimePhases.Add(new QaPhase("ph", 100, log, (w, t) => w.Progress.D100(), 0.5));
                }).Roll(3, 4).Seed(77);
                b.RoomKnown(7, 7).Grass((4, 4)).Door((5, 2)).Water((2, 5)).Light(321);
                b.Hero("sparknut", 1, 1, 1);
                b.Put("clodpup", 1, Side.Wild, 7, 7).Next(0.25);
                GameSession s = b.Build();
                s.Submit(Command.Travel(new Pos(6, 6)));
                s.RunAuto();
                s.Testing.WaitUntil(12);
                return s.Fingerprint() + "|" + string.Join(",", log);
            }

            string first = Play();
            Assert.AreEqual(first, Play());
        }
    }
}
