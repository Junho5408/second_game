using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Session
{
    /// <summary>
    /// AD-35 / IC-09c "런 종료 알림": rules end the run with World.EndInDefeat/EndInVictory only; GameSession.Finish turns the
    /// structured record into Run.DeathCause (Texts.DeathCause) and emits exactly one RunEndedEvent as the step's last rule
    /// event, then clears the hand-over. Fakes stand in for the rule modules (P05 combat, P09 light/traps, P10 boss).
    /// </summary>
    public class RunEndAnnouncementTests
    {
        private const string BumpCause = "흙강아지 · 기본 공격";

        /// <summary>Hero alone in a 3×3 room; a time phase of order 100 runs <paramref name="atOne"/> at time 1.</summary>
        private static GameSession PhaseSession(Action<World> atOne, Action<RuleSet> more = null)
        {
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.TimePhases.Add(new RecordingPhase("end", 100, null, (w, t) =>
                {
                    if (t == GameTime.FromTurns(1)) atOne(w);
                }));
                more?.Invoke(r);
            });
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            return b.Build();
        }

        private static void AssertSingleRunEndedLast(StepResult r, RunResult result, string cause)
        {
            List<RunEndedEvent> ended = SessionFixtures.Events<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count, "exactly one RunEnded");
            Assert.AreEqual(result, ended[0].Result);
            Assert.AreEqual(cause, ended[0].Cause);
            List<EventKind> kinds = SessionFixtures.RuleKinds(r.Events);
            Assert.AreEqual(EventKind.RunEnded, kinds[kinds.Count - 1], "the last rule event");
            int at = IndexOf(r.Events, ended[0]);
            for (int i = at + 1; i < r.Events.Count; i++) Assert.AreEqual(EventKind.LogLine, r.Events[i].Kind, "only log lines follow");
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

        private static List<string> Lines(StepResult r)
        {
            var list = new List<string>();
            foreach (LogLineEvent l in SessionFixtures.Events<LogLineEvent>(r.Events)) list.Add(l.Text);
            return list;
        }

        private static void AssertHandOverCleared(World w)
        {
            Assert.IsFalse(w.Run.EndPending);
            Assert.IsNull(w.Run.PendingDeath);
        }

        // ---- defeat ----

        [Test]
        public void AD35_ADefeatInATimePhaseIsAnnouncedOnceAtTheEndOfTheStep()
        {
            GameSession s = PhaseSession(w =>
            {
                Creature hero = w.Hero;
                w.Emit(new HpChangedEvent(w.Now, hero.Id, -hero.Hp, 0, hero.MaxHp, HpCause.Attack));
                Assert.IsTrue(w.EndInDefeat(HpCause.Attack, "clodpup", "bump"));
                w.Emit(new CreatureFaintedEvent(w.Now, hero.Id, hero.SpeciesId, Side.Hero, hero.Pos, HpCause.Attack));
            });

            StepResult r = s.Submit(Command.Wait());

            AssertSingleRunEndedLast(r, RunResult.Defeat, BumpCause);
            Assert.AreEqual(BumpCause, s.World.Run.DeathCause);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            CollectionAssert.Contains(Lines(r), "쓰러지고 말았다… (" + BumpCause + ")");
            Assert.AreEqual("쓰러지고 말았다… (" + BumpCause + ")", s.World.Log.Lines[s.World.Log.Lines.Count - 1].Text, "in World.Log");
            Assert.AreEqual(SessionState.RunEnded, s.State);
            AssertHandOverCleared(s.World);
        }

        [Test]
        public void AD35_ADefeatInACommandIsAnnouncedOnce()
        {
            var b = SessionFixtures.SessionOnly(r => r.CommandHandlers[CommandKind.Search] =
                new ActionHandler(w => w.EndInDefeat(HpCause.Attack, "clodpup", "bump")));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Search());

            AssertSingleRunEndedLast(r, RunResult.Defeat, BumpCause);
            Assert.AreEqual(BumpCause, s.World.Run.DeathCause);
            CollectionAssert.Contains(Lines(r), "쓰러지고 말았다… (" + BumpCause + ")");
            AssertHandOverCleared(s.World);
        }

        [TestCase(HpCause.Light, null, null, "빛이 꺼짐")]
        [TestCase(HpCause.Trap, null, "trap_spike", "가시 함정")]
        [TestCase(HpCause.Burn, null, null, "그을음")]
        [TestCase(HpCause.Attack, null, null, "알 수 없음 · 알 수 없음")]
        [TestCase(HpCause.Attack, "nobody", "no_such_move", "알 수 없음 · 알 수 없음")]
        [TestCase(HpCause.Attack, "clodpup", null, "흙강아지 · 알 수 없음")]
        [TestCase(HpCause.Trap, null, null, "알 수 없음")]
        [TestCase(HpCause.Trap, null, "no_such_trap", "알 수 없음")]
        public void AD35_TheCauseSentenceComesFromTheStructuredRecord(HpCause cause, string source, string detail, string expected)
        {
            GameSession s = PhaseSession(w => w.EndInDefeat(cause, source, detail));

            StepResult r = s.Submit(Command.Wait());

            AssertSingleRunEndedLast(r, RunResult.Defeat, expected);
            Assert.AreEqual(expected, s.World.Run.DeathCause);
            CollectionAssert.Contains(Lines(r), "쓰러지고 말았다… (" + expected + ")");
        }

        [Test]
        public void AD35_ADefeatWithoutARecordIsUnknown()
        {
            GameSession s = PhaseSession(w => w.Run.SetEnded(RunResult.Defeat, null));

            StepResult r = s.Submit(Command.Wait());

            AssertSingleRunEndedLast(r, RunResult.Defeat, Texts.Unknown);
            Assert.AreEqual(Texts.Unknown, s.World.Run.DeathCause);
        }

        // ---- victory ----

        [Test]
        public void AD35_AVictoryIsAnnouncedWithoutACause()
        {
            GameSession s = PhaseSession(w => w.EndInVictory());

            StepResult r = s.Submit(Command.Wait());

            AssertSingleRunEndedLast(r, RunResult.Victory, null);
            Assert.AreEqual(RunResult.Victory, s.World.Run.Result);
            Assert.IsNull(s.World.Run.DeathCause);
            CollectionAssert.Contains(Lines(r), "빛샘이 다시 밝아졌다! 승리!");
            AssertHandOverCleared(s.World);
        }

        [Test]
        public void AD35_VictoryBeforeDefeatInTheSameStepWins()
        {
            GameSession s = PhaseSession(w =>
            {
                Assert.IsTrue(w.EndInVictory());
                Assert.IsFalse(w.EndInDefeat(HpCause.Attack, "clodpup", "bump"));
            });

            StepResult r = s.Submit(Command.Wait());

            AssertSingleRunEndedLast(r, RunResult.Victory, null);
            Assert.IsNull(s.World.Run.DeathCause);
        }

        // ---- after the end ----

        [Test]
        public void AD35_AfterTheEndCommandsAreRejectedAndNothingIsAnnouncedAgain()
        {
            GameSession s = PhaseSession(w => w.EndInDefeat(HpCause.Burn, null, null));
            s.Submit(Command.Wait());
            string fp = s.Fingerprint();
            int logCount = s.World.Log.Lines.Count;

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.IsFalse(r.Accepted);
            Assert.AreEqual(RejectReason.RunEnded, r.Reject);
            Assert.AreEqual(0, SessionFixtures.Events<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(fp, s.Fingerprint(), "fingerprint unchanged");
            Assert.AreEqual(logCount, s.World.Log.Lines.Count);
            Assert.AreEqual("그을음", s.World.Run.DeathCause);
            Assert.AreEqual(SessionState.RunEnded, s.State);
        }

        [Test]
        public void AD35_ARunEndedByWritingTheResultDirectlyIsNotAnnounced()
        {
            // Rules never write Result (AD-35); a test that does so gets no announcement (no hand-over).
            GameSession s = PhaseSession(w => w.Run.Result = RunResult.Defeat);

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(SessionState.RunEnded, r.State);
            Assert.AreEqual(0, SessionFixtures.Events<RunEndedEvent>(r.Events).Count);
        }

        // ---- every step path goes through Finish ----

        [Test]
        public void AD35_ADefeatDuringStartIsAnnounced()
        {
            var b = SessionFixtures.SessionOnly(r => r.Brains["wild"] =
                new RecordingBrain("wild", new List<string>(), (w, self) => w.EndInDefeat(HpCause.Attack, self.SpeciesId, "bump")));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1).Next(1);
            b.Put("clodpup", 1, Side.Wild, 3, 3);
            GameSession s = b.BuildWithoutStart();

            StepResult r = s.Start();

            AssertSingleRunEndedLast(r, RunResult.Defeat, BumpCause);
            AssertHandOverCleared(s.World);
        }

        [Test]
        public void AD35_ADefeatDuringRestContinueIsAnnounced()
        {
            var b = SessionFixtures.SessionOnly(r => r.TimePhases.Add(new RecordingPhase("end", 100, null, (w, t) =>
            {
                if (t == GameTime.FromTurns(3)) w.EndInDefeat(HpCause.Light, null, null);
            })));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1).Hp(5);
            GameSession s = b.Build();
            StepResult first = s.Submit(Command.Rest());
            Assert.AreEqual(SessionState.AutoActive, first.State);
            Assert.AreEqual(0, SessionFixtures.Events<RunEndedEvent>(first.Events).Count);

            StepResult r = s.RunAuto();

            AssertSingleRunEndedLast(r, RunResult.Defeat, Texts.LightOut);
            Assert.AreEqual(Texts.LightOut, s.World.Run.DeathCause);
            AssertHandOverCleared(s.World);
        }

        [Test]
        public void AD35_ADefeatOutsideACommandIsAnnounced()
        {
            var b = SessionFixtures.SessionOnly(r => r.Growth = new EndingGrowth());
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(1, 5);

            AssertSingleRunEndedLast(r, RunResult.Defeat, "그을음");
            AssertHandOverCleared(s.World);
        }

        // ---- host ----

        [Test]
        public void AD35_TheHostDeletesTheSaveAndRecordsTheAnnouncedEnd()
        {
            var store = new MemorySaveStore();
            store.WriteRun("old");
            var b = SessionFixtures.SessionOnly(r => r.TimePhases.Add(new RecordingPhase("end", 100, null,
                (w, t) => w.EndInDefeat(HpCause.Attack, "clodpup", "bump"))));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("frostcap", 1, Side.Ally, 2, 1);
            GameHost h = GameHost.Attach(b.Build(), store);
            var fake = new FakePersistence();
            h.Persistence = fake;

            StepResult r = h.Submit(Command.Wait());

            AssertSingleRunEndedLast(r, RunResult.Defeat, BumpCause);
            Assert.IsFalse(store.HasRun, "the save is deleted");
            CollectionAssert.Contains(fake.Calls, "runEnd:Defeat");
            Assert.AreEqual(BumpCause, fake.RecordedCause, "DeathCause is filled when the host records the end");
            CollectionAssert.AreEqual(new[] { "frostcap" }, fake.RecordedAllies);
            Assert.AreEqual(1, h.Profile.TotalRuns);
        }

        /// <summary>Command handler fake: Execute runs the action, then the hero waits.</summary>
        private sealed class ActionHandler : ICommandHandler
        {
            private readonly Action<World> _action;

            internal ActionHandler(Action<World> action)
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

        /// <summary>Growth fake whose GiveExp ends the run by burn (stands in for any rule ending the run outside a command).</summary>
        private sealed class EndingGrowth : IGrowthRules
        {
            public void GiveExp(World w, Creature member, int amount) => w.EndInDefeat(HpCause.Burn, null, null);

            public void ProcessLearnQueue(World w)
            {
            }
        }
    }
}
