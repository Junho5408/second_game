using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Session;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA pass SPIRITDEPTHS-025 (AD-35, IC-07, IC-09c "런 종료 알림", R-002, R-027): the run-end announcement on the
    /// Travel / AutoPickUp path (review W-2), a Submit that interrupts an automation and ends the run, two ends from two
    /// phases of one time step, a defeat during Start (an ApplyAt hook at t0 and the first time events), RunEnded never in a
    /// rejected result, the hand-over and the deferred-faint list empty between steps, and determinism of the announced text.
    /// </summary>
    public class QaRunEndAnnouncementTests
    {
        private const string BumpCause = "흙강아지 · 기본 공격";

        // ---- helpers ----

        private static void AssertSingleRunEndedLast(StepResult r, RunResult result, string cause)
        {
            List<RunEndedEvent> ended = QaFixtures.Events<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count, "exactly one RunEnded");
            Assert.AreEqual(result, ended[0].Result);
            Assert.AreEqual(cause, ended[0].Cause);
            List<EventKind> kinds = QaFixtures.RuleKinds(r.Events);
            Assert.AreEqual(EventKind.RunEnded, kinds[kinds.Count - 1], "RunEnded is the last rule event");
            int at = IndexOf(r.Events, ended[0]);
            for (int i = at + 1; i < r.Events.Count; i++) Assert.AreEqual(EventKind.LogLine, r.Events[i].Kind, "only log lines follow RunEnded");
            Assert.AreEqual(SessionState.RunEnded, r.State);
        }

        private static int IndexOf(IReadOnlyList<GameEvent> events, GameEvent e)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (ReferenceEquals(events[i], e)) return i;
            }
            return -1;
        }

        private static void AssertBetweenSteps(World w)
        {
            Assert.IsFalse(w.Run.EndPending, "EndPending is false between steps (DS-20)");
            Assert.IsNull(w.Run.PendingDeath, "no structured record between steps");
            Assert.AreEqual(0, w.PendingFaints.Count, "the deferred-faint list is empty between steps (AD-35 ⑥)");
        }

        private static List<string> LineTexts(StepResult r)
        {
            var list = new List<string>();
            foreach (LogLineEvent l in QaFixtures.Events<LogLineEvent>(r.Events)) list.Add(l.Text);
            return list;
        }

        // ---- review W-2: Travel / AutoPickUp ----

        [Test]
        public void AD35_ADefeatDuringTravelPickUpIsAnnounced()
        {
            // (1,1) → (4,1): three steps, arrival at 3 → AutoPickUp spends 1.0 → the time events of 4 end the run (Light).
            var pick = new FakePickUpHandler();
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.CommandHandlers[CommandKind.PickUp] = pick;
                r.TimePhases.Add(new QaPhase("light", 100, log, (w, t) =>
                {
                    if (t == GameTime.FromTurns(4)) Assert.IsTrue(w.EndInDefeat(HpCause.Light, null, null));
                }));
            });
            b.RoomKnown(5, 1).Item(4, 1, "glow_fruit");
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult first = s.Submit(Command.Travel(new Pos(4, 1)));
            Assert.AreEqual(SessionState.AutoActive, first.State);
            Assert.AreEqual(0, QaFixtures.Events<RunEndedEvent>(first.Events).Count);
            AssertBetweenSteps(s.World);
            StepResult r = s.RunAuto();

            Assert.AreEqual(1, pick.Calls, "R-019: arrival picks up");
            Assert.AreEqual(1, s.World.Bag.Count("glow_fruit"));
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now);
            Assert.AreEqual(AutoStopReason.Arrived, r.AutoStop);
            AssertSingleRunEndedLast(r, RunResult.Defeat, Texts.LightOut);
            RunEndedEvent ended = QaFixtures.Events<RunEndedEvent>(r.Events)[0];
            Assert.AreEqual(GameTime.FromTurns(4), ended.Time);
            List<EventKind> kinds = QaFixtures.RuleKinds(r.Events);
            // SPIRITDEPTHS-059 (IC-19c 2, R-031 ②, F-028 AC-24): the arrival order is AutoStopped(Arrived) → the arrival pick-up →
            // (a stairs click) Descend, so the stop now comes before the pick-up; RunEnded stays the last rule event (F-023 AC-13).
            Assert.AreEqual(EventKind.RunEnded, kinds[kinds.Count - 1], "RunEnded is the last rule event");
            List<AutoStoppedEvent> stops = QaFixtures.Events<AutoStoppedEvent>(r.Events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.Arrived, stops[0].Reason);
            Assert.Less(kinds.IndexOf(EventKind.AutoStopped), kinds.IndexOf(EventKind.ItemPickedUp), "the stop precedes the arrival pick-up");
            Assert.Less(kinds.IndexOf(EventKind.ItemPickedUp), kinds.IndexOf(EventKind.RunEnded), "the pick-up precedes the run end");
            Assert.AreEqual(Texts.LightOut, s.World.Run.DeathCause);
            CollectionAssert.Contains(LineTexts(r), "쓰러지고 말았다… (" + Texts.LightOut + ")");
            Assert.AreEqual(SessionState.RunEnded, s.State);
            AssertBetweenSteps(s.World);
            Assert.Throws<InvalidOperationException>(() => s.Continue());
        }

        [Test]
        public void AD35_ADefeatMidRouteDuringTravelIsAnnounced()
        {
            // (1,1) → (9,1): Submit steps to (2,1) at 1; the first Continue steps to (3,1) and the time events of 2 end the run.
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r => r.TimePhases.Add(new QaPhase("trap", 100, log, (w, t) =>
            {
                if (t == GameTime.FromTurns(2)) w.EndInDefeat(HpCause.Trap, null, "trap_spike");
            })));
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult first = s.Submit(Command.Travel(new Pos(9, 1)));
            Assert.AreEqual(SessionState.AutoActive, first.State);
            StepResult r = s.RunAuto();

            AssertSingleRunEndedLast(r, RunResult.Defeat, "가시 함정");
            Assert.AreEqual(new Pos(3, 1), s.World.Hero.Pos, "the automation stopped mid-route");
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
            Assert.AreEqual("가시 함정", s.World.Run.DeathCause);
            CollectionAssert.AreEqual(new[] { "trap@1", "trap@2" }, log);
            AssertBetweenSteps(s.World);
            Assert.AreSame(s.LastResult, s.RunAuto(), "nothing left to run");
        }

        [Test]
        public void AD35_ASubmitThatInterruptsTravelAndEndsTheRunIsAnnouncedLast()
        {
            var b = QaFixtures.SessionOnly(r => r.CommandHandlers[CommandKind.Search] = new QaEndingHandler(
                w => w.EndInDefeat(HpCause.Attack, "clodpup", "bump")));
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 1)));
            Assert.AreEqual(SessionState.AutoActive, s.State);

            StepResult r = s.Submit(Command.Search());

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(EventKind.AutoStopped, r.Events[0].Kind, "the interruption heads the result");
            Assert.AreEqual(AutoStopReason.Interrupted, ((AutoStoppedEvent)r.Events[0]).Reason);
            Assert.AreEqual(AutoStopReason.Interrupted, r.AutoStop);
            AssertSingleRunEndedLast(r, RunResult.Defeat, BumpCause);
            AssertBetweenSteps(s.World);
        }

        // ---- two ends in one time step (first wins, R-002) ----

        [TestCase(true)]
        [TestCase(false)]
        public void AD35_TwoPhasesOfOneTimeStepTheFirstEndWins(bool defeatFirst)
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.TimePhases.Add(new QaPhase("a", 100, log, (w, t) =>
                {
                    if (t != GameTime.FromTurns(1)) return;
                    if (defeatFirst) w.EndInDefeat(HpCause.Burn, null, null);
                    else w.EndInVictory();
                }));
                r.TimePhases.Add(new QaPhase("b", 200, log, (w, t) =>
                {
                    if (t != GameTime.FromTurns(1)) return;
                    if (defeatFirst) w.EndInVictory();
                    else w.EndInDefeat(HpCause.Burn, null, null);
                }));
            });
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 2, 1).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            CollectionAssert.AreEqual(new[] { "a@1" }, log, "R-002: the later phase of that time is not processed");
            if (defeatFirst)
            {
                AssertSingleRunEndedLast(r, RunResult.Defeat, "그을음");
                Assert.AreEqual("그을음", s.World.Run.DeathCause);
            }
            else
            {
                AssertSingleRunEndedLast(r, RunResult.Victory, null);
                Assert.IsNull(s.World.Run.DeathCause);
            }
            CollectionAssert.AreEqual(new[] { "clodpup" }, s.World.Run.FinalAllySpeciesIds);
            AssertBetweenSteps(s.World);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AD35_TwoEndsWithinOneRuleActionTheFirstWinsAndTheRecordIsKept(bool defeatFirst)
        {
            // One phase that (wrongly) tries both: the second call returns false and changes nothing (incl. the record).
            var b = QaFixtures.SessionOnly(r => r.TimePhases.Add(new QaPhase("both", 100, null, (w, t) =>
            {
                if (t != GameTime.FromTurns(1)) return;
                if (defeatFirst)
                {
                    Assert.IsTrue(w.EndInDefeat(HpCause.Attack, "clodpup", "bump"));
                    Assert.IsFalse(w.EndInVictory());
                    Assert.IsFalse(w.EndInDefeat(HpCause.Light, null, null), "a second defeat does not replace the record");
                }
                else
                {
                    Assert.IsTrue(w.EndInVictory());
                    Assert.IsFalse(w.EndInDefeat(HpCause.Light, null, null));
                }
            })));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            if (defeatFirst) AssertSingleRunEndedLast(r, RunResult.Defeat, BumpCause);
            else AssertSingleRunEndedLast(r, RunResult.Victory, null);
            AssertBetweenSteps(s.World);
        }

        // ---- defeat during Start ----

        [Test]
        public void AD35_ADefeatFromAnApplyAtHookAtTheStartTimeIsAnnouncedByStart()
        {
            var status = new QaEndingStatusRules();
            var b = QaFixtures.SessionOnly(r => r.Status = status);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.BuildWithoutStart();
            s.Testing.ApplyAt(0, s.World.Hero.Id, "burn", 1); // ≤ start time → applied at the start (IC-13 ApplyAt)

            StepResult r = s.Start();

            Assert.AreEqual(1, status.Applies);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            AssertSingleRunEndedLast(r, RunResult.Defeat, "그을음");
            Assert.AreEqual(GameTime.Zero, QaFixtures.Events<RunEndedEvent>(r.Events)[0].Time);
            Assert.AreEqual(SessionState.RunEnded, s.State);
            AssertBetweenSteps(s.World);
            Assert.AreEqual(RejectReason.RunEnded, s.Submit(Command.Wait()).Reject);
        }

        [Test]
        public void AD35_ADefeatInTheFirstTimeEventsOfStartIsAnnouncedAndT0EventsDoNotRun()
        {
            // AD-19: the start time's events count as done; the hero acts at 1, so Start processes the time events of 1.
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r => r.TimePhases.Add(new QaPhase("p", 100, log,
                (w, t) => w.EndInDefeat(HpCause.Light, null, null))));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1).Next(1);
            GameSession s = b.BuildWithoutStart();

            StepResult r = s.Start();

            CollectionAssert.AreEqual(new[] { "p@1" }, log, "no phase at the start time 0");
            AssertSingleRunEndedLast(r, RunResult.Defeat, Texts.LightOut);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            AssertBetweenSteps(s.World);
        }

        // ---- rejected results ----

        [Test]
        public void AD35_ARejectedResultNeverCarriesRunEnded()
        {
            var pick = new FakePickUpHandler();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.CommandHandlers[CommandKind.PickUp] = pick;
                r.CommandHandlers[CommandKind.Search] = new QaEndingHandler(w => w.EndInDefeat(HpCause.Burn, null, null));
            });
            b.RoomKnown(5, 5);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();

            // before the end: a handler reject (nothing here)
            StepResult before = s.Submit(Command.PickUp());
            Assert.IsFalse(before.Accepted);
            Assert.AreEqual(RejectReason.NothingHere, before.Reject);
            Assert.AreEqual(0, QaFixtures.Events<RunEndedEvent>(before.Events).Count);
            Assert.IsFalse(s.World.Run.Ended);
            AssertBetweenSteps(s.World);

            StepResult end = s.Submit(Command.Search());
            AssertSingleRunEndedLast(end, RunResult.Defeat, "그을음");
            string fp = s.Fingerprint();
            int lines = s.World.Log.Lines.Count;

            // after the end: every command kind is rejected with RunEnded and announces nothing
            foreach (Command c in EveryCommand())
            {
                StepResult r = s.Submit(c);
                Assert.IsFalse(r.Accepted, c.Kind.ToString());
                Assert.AreEqual(RejectReason.RunEnded, r.Reject, c.Kind.ToString());
                Assert.AreEqual(0, QaFixtures.Events<RunEndedEvent>(r.Events).Count, c.Kind + ": no RunEnded in a rejected result");
                Assert.AreEqual(SessionState.RunEnded, r.State);
                Assert.AreEqual(fp, s.Fingerprint(), c.Kind + ": fingerprint unchanged");
                Assert.AreEqual(lines, s.World.Log.Lines.Count, c.Kind + ": World.Log unchanged");
                AssertBetweenSteps(s.World);
            }
            Assert.AreEqual("그을음", s.World.Run.DeathCause, "the cause stays");
        }

        [Test]
        public void AD35_AfterTheEndNoTestHookAnnouncesAgain()
        {
            var b = QaFixtures.SessionOnly(r =>
            {
                r.Growth = new QaGrowth(new List<string>());
                r.CommandHandlers[CommandKind.Search] = new QaEndingHandler(w => w.EndInDefeat(HpCause.Burn, null, null));
            });
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Search());

            StepResult r = s.Testing.GiveExp(s.World.Hero.Id, 5); // RunOutsideCommand after the end: EndIn… returns false

            Assert.AreEqual(0, QaFixtures.Events<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(SessionState.RunEnded, r.State);
            AssertBetweenSteps(s.World);
        }

        // ---- deferred-faint list (AD-35 ⑥) ----

        [Test]
        public void AD35_AResolvedDeferredHeroFaintEndsTheRunWithItsRecordAndLeavesTheListEmpty()
        {
            // Stand-in for P05: an attack defers two faints (wild first, then the hero; the hero twice — the first one is the
            // cause), then ResolvePendingFaints takes the list and ends the run from the hero's entry.
            int wildId = 0;
            var b = QaFixtures.SessionOnly(r => r.CommandHandlers[CommandKind.Search] = new QaEndingHandler(w =>
            {
                int heroId = w.Hero.Id;
                w.AddPendingFaint(new PendingFaint(wildId, HpCause.Attack, "sparknut", "bump"));
                w.AddPendingFaint(new PendingFaint(heroId, HpCause.Attack, "clodpup", "bump"));
                w.AddPendingFaint(new PendingFaint(heroId, HpCause.Burn, null, null));
                Assert.AreEqual(2, w.PendingFaints.Count);
                foreach (PendingFaint f in w.TakePendingFaints())
                {
                    if (f.TargetId == heroId) w.EndInDefeat(f.Cause, f.SourceSpeciesId, f.DetailId);
                }
            }));
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            wildId = b.Put("clodpup", 1, Side.Wild, 4, 4).Next(100).Id;
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Search());

            AssertSingleRunEndedLast(r, RunResult.Defeat, BumpCause);
            AssertBetweenSteps(s.World);
        }

        [Test]
        public void AD35_AnEndWithEntriesStillListedEmptiesTheList()
        {
            var b = QaFixtures.SessionOnly(r => r.CommandHandlers[CommandKind.Search] = new QaEndingHandler(w =>
            {
                w.AddPendingFaint(new PendingFaint(w.Hero.Id, HpCause.Attack, "clodpup", "bump"));
                w.EndInVictory(); // e.g. the boss fell in the same action
            }));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Search());

            AssertSingleRunEndedLast(r, RunResult.Victory, null);
            AssertBetweenSteps(s.World);
        }

        [Test]
        public void AD35_TheHandOverAndTheListAreEmptyAfterEveryStepOfANewRun()
        {
            GameSession s = GameSession.NewRun(TestContent.Db, 42, "frostbun", RuleSetFactory.CreateDefault());
            AssertBetweenSteps(s.World);
            Command[] script =
            {
                Command.Move(Dir.SE), Command.Move(Dir.SE), Command.Wait(), Command.Move(Dir.N), Command.Search(),
                Command.Travel(new Pos(9, 9)), null, Command.Descend(), Command.Rest(), null, Command.Wait(), Command.Descend(),
            };
            foreach (Command c in script)
            {
                StepResult r = c == null ? s.RunAuto() : s.Submit(c);
                AssertBetweenSteps(s.World);
                Assert.AreEqual(0, QaFixtures.Events<RunEndedEvent>(r.Events).Count, "no announcement without an end");
                Assert.IsFalse(s.World.Run.Ended);
            }
        }

        // ---- determinism (R-001) ----

        [Test]
        public void AD35_SameSeedSameCommandsGiveTheSameFingerprintsAndTheSameRunEndedText()
        {
            var traceA = new List<string>();
            var traceB = new List<string>();
            List<string> a = PlayToDefeat(traceA);
            List<string> b = PlayToDefeat(traceB);

            CollectionAssert.AreEqual(a, b, "fingerprints");
            CollectionAssert.AreEqual(traceA, traceB, "events");
            StringAssert.Contains("RunEnded@" + GameTime.FromDouble(3.5) + ":Defeat:" + BumpCause, traceA[traceA.Count - 1]);
            StringAssert.Contains("쓰러지고 말았다… (" + BumpCause + ")", traceA[traceA.Count - 1]);
        }

        private static List<string> PlayToDefeat(List<string> trace)
        {
            var b = QaFixtures.SessionOnly(r =>
            {
                r.Brains["wild"] = new QaBrain("wild", null, (w, self) =>
                {
                    if (w.Now >= GameTime.FromTurns(3)) w.EndInDefeat(HpCause.Attack, self.SpeciesId, "bump");
                });
                r.TimePhases.Add(new QaPhase("p", 100, null, null, 0.5, 1.5));
            }).Seed(77).Roll(3, 4);
            b.RoomKnown(7, 7);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Wild, 6, 6).Next(0.5);
            GameSession s = b.Build();
            var prints = new List<string> { s.Fingerprint() };
            Command[] script = { Command.Move(Dir.E), Command.Wait(), Command.Move(Dir.S), Command.Wait() };
            foreach (Command c in script)
            {
                StepResult r = s.Submit(c);
                prints.Add(s.Fingerprint());
                var line = new StringBuilder();
                line.Append(r.Accepted).Append('/').Append(r.Reject).Append('/').Append(r.State);
                foreach (GameEvent e in r.Events)
                {
                    line.Append(' ').Append(e.Kind).Append('@').Append(e.Time);
                    if (e is RunEndedEvent re) line.Append(':').Append(re.Result).Append(':').Append(re.Cause);
                    if (e is LogLineEvent l) line.Append(':').Append(l.Text);
                }
                trace.Add(line.ToString());
                if (r.State == SessionState.RunEnded) break;
            }
            Assert.IsTrue(s.World.Run.Ended, "the scenario reaches the defeat");
            return prints;
        }

        private static List<Command> EveryCommand() => new List<Command>
        {
            Command.Move(Dir.E), Command.UseMove(1), Command.Wait(), Command.Rest(), Command.Search(), Command.PickUp(),
            Command.UseItem(0), Command.ChooseItemTarget(ChoiceRef.Creature(1)), Command.Throw(0, new Pos(3, 2)),
            Command.Drop(0), Command.Equip(0, 1), Command.Unequip(1), Command.Descend(), Command.Travel(new Pos(4, 4)),
            Command.SetPartyMode(PartyMode.Hold), Command.Focus(2), Command.Release(2), Command.LearnChoice(1, 0),
        };

        // ---- fakes ----

        /// <summary>Command handler: Execute runs the action, then the hero waits 1.0.</summary>
        private sealed class QaEndingHandler : ICommandHandler
        {
            private readonly Action<World> _action;

            internal QaEndingHandler(Action<World> action)
            {
                _action = action;
            }

            public RejectReason Validate(World w, Command c) => RejectReason.None;

            public void Execute(World w, Command c)
            {
                _action(w);
                ActionClock.Wait(w, w.Hero);
            }
        }

        /// <summary>Status slot whose Apply ends the run by burn (stands in for a status that kills at once).</summary>
        private sealed class QaEndingStatusRules : IStatusRules
        {
            internal int Applies { get; private set; }

            public StatusApplyResult Apply(World w, Creature target, string statusId, int amount, Creature source)
            {
                Applies++;
                w.EndInDefeat(HpCause.Burn, null, null);
                return StatusApplyResult.Applied;
            }

            public void Remove(World w, Creature target, string statusId, RemoveReason reason)
            {
            }

            public void RemoveAllBad(World w, Creature target, RemoveReason reason)
            {
            }

            public void RemoveAll(World w, Creature target, RemoveReason reason)
            {
            }

            public bool ConsumeForcedWait(World w, Creature c) => false;

            public int CostPercent(World w, Creature c, ActionKind kind) => 100;

            public bool IsImmune(World w, Creature c, string statusId) => false;
        }
    }
}
