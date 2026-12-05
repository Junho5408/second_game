using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// One run in progress (IC-09c, ARCHITECTURE §4.1). <see cref="Submit"/> runs synchronously until the hero needs the
    /// next input: common rejects (RunEnded → LearnPending → ItemChoicePending, R-029) → handler Validate (a rejection changes
    /// nothing: same state, time and fingerprint) → Execute → Growth.ProcessLearnQueue → <see cref="TurnEngine"/> →
    /// Travel/Rest stop check → run-end announcement (AD-35: death-cause sentence + the step's single RunEndedEvent) →
    /// <see cref="LogWriter"/> lines (added to World.Log only for accepted steps).
    /// <para>Session-only data (never saved, DS-20): the Travel/Rest automation and the test ApplyAt hooks.</para>
    /// <para>The only Session → Testing reference is <see cref="Testing"/> (its type and the internal SessionTestHooks
    /// constructor — CODING_CONVENTION §1.2 exception, W2-01, W3-07). Hook data lives here, not in Testing.</para>
    /// </summary>
    public sealed class GameSession
    {
        private readonly List<TimedStatus> _hooks = new List<TimedStatus>();
        private Automation _auto;
        private bool _started;
        private SessionTestHooks _testing;
        private AutoStoppedEvent _interrupted; // Submit during Travel/Rest: reported at the head of that Submit's result (review L2)
        private CreatureNames _names; // creatures at the start of the current step (log names, review F2)

        private GameSession(World world)
        {
            World = world;
            State = SessionState.AwaitingCommand;
        }

        /// <summary>A new run: setup, floor 1, arrival, then <see cref="Start"/> (the result is <see cref="LastResult"/>).
        /// rules null → <see cref="RuleSetFactory.CreateDefault"/>. A species that is not a starter → ArgumentException.</summary>
        public static GameSession NewRun(ContentDb db, uint seed, string starterId, RuleSet rules = null)
        {
            World w = FloorTransition.CreateNewRun(db, seed, starterId, rules ?? RuleSetFactory.CreateDefault());
            var s = new GameSession(w);
            s.Start();
            return s;
        }

        /// <summary>Wraps a restored or test-built world. Not started: call <see cref="Start"/>.</summary>
        public static GameSession FromWorld(World w) => new GameSession(w ?? throw new ArgumentNullException(nameof(w)));

        public World World { get; }

        public SessionState State { get; private set; }

        /// <summary>The result of the latest Start / Submit / Continue (also StopAuto and test hooks); null before Start.</summary>
        public StepResult LastResult { get; private set; }

        /// <summary>IC-13 test hooks (created on first use).</summary>
        public SessionTestHooks Testing => _testing ?? (_testing = new SessionTestHooks(this));

        /// <summary>First progress up to the hero's input. Twice → <see cref="InvalidOperationException"/>.</summary>
        public StepResult Start()
        {
            if (_started) throw new InvalidOperationException("the session has already started");
            _started = true;
            _names = CreatureNames.Take(World);
            return Proceed(false);
        }

        /// <summary>Processes one command. An automation in progress is stopped first: the result then starts with
        /// AutoStopped(Interrupted) and its AutoStop is Interrupted unless the command itself stopped a new automation
        /// (the interrupt line, like a reject line, is not added to World.Log). Not started → InvalidOperationException.</summary>
        public StepResult Submit(Command c)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            EnsureStarted();
            _interrupted = null;
            if (State == SessionState.AutoActive)
            {
                StopAuto();
                _interrupted = (AutoStoppedEvent)LastResult.Events[0];
            }
            RejectReason reject = Check(c, out ICommandHandler handler);
            if (reject != RejectReason.None) return Rejected(c, reject);
            _names = CreatureNames.Take(World);
            if (c.Kind == CommandKind.Travel || c.Kind == CommandKind.Rest) _auto = Automation.Begin(World, c);
            handler.Execute(World, c);
            return Proceed(true);
        }

        /// <summary>The next Travel/Rest step. Not <see cref="SessionState.AutoActive"/> → <see cref="InvalidOperationException"/>.</summary>
        public StepResult Continue()
        {
            EnsureStarted();
            if (State != SessionState.AutoActive || _auto == null) throw new InvalidOperationException("no Travel/Rest in progress");
            _names = CreatureNames.Take(World);
            if (_auto.Kind == CommandKind.Travel)
            {
                if (!AutoRules.CanTravelStep(World, _auto.Destination))
                {
                    AutoStopReason stopped = StopAutomation(AutoStopReason.NoStep);
                    return Finish(AdvanceStop.HeroTurn, stopped);
                }
                AutoRules.TravelStep(World, _auto.Destination);
            }
            else
            {
                ActionClock.Wait(World, World.Hero);
            }
            return Proceed(true);
        }

        /// <summary>Continue until the automation stops or <paramref name="maxSteps"/> steps ran (bots, tests). Returns the
        /// combined result of those steps (events concatenated); nothing to do → <see cref="LastResult"/>.</summary>
        public StepResult RunAuto(int maxSteps = 10000)
        {
            if (maxSteps < 0) throw new ArgumentOutOfRangeException(nameof(maxSteps));
            EnsureStarted();
            var parts = new List<StepResult>();
            while (State == SessionState.AutoActive && parts.Count < maxSteps) parts.Add(Continue());
            return parts.Count == 0 ? LastResult : StepResult.Combine(parts);
        }

        /// <summary>Cancels Travel/Rest: no state change; <see cref="LastResult"/> = [AutoStopped(Interrupted), LogLine]
        /// (the line is not added to World.Log). No automation → nothing happens.</summary>
        public void StopAuto()
        {
            if (State != SessionState.AutoActive) return;
            _auto = null;
            State = SessionState.AwaitingCommand;
            var events = new List<GameEvent> { new AutoStoppedEvent(World.Now, AutoStopReason.Interrupted) };
            IReadOnlyList<LogLineEvent> lines = LogWriter.Describe(World, events);
            events.AddRange(lines);
            LastResult = new StepResult(true, RejectReason.None, events, State, AutoStopReason.Interrupted);
        }

        /// <summary>= WorldJson.Encode(World): equal strings ⇔ equal states.</summary>
        public string Fingerprint() => WorldJson.Encode(World);

        // =====================================================================================
        // internal: test hooks (SessionTestHooks) and the turn engine
        // =====================================================================================

        internal bool Started => _started;

        /// <summary>ApplyAt (C-06): R-009 apply of <paramref name="statusId"/> right before the time events of <paramref name="at"/>.
        /// Before Start, a time at or before the start time applies at the start; after Start, a time at or before Now applies
        /// at once (its events join the next step). Not saved, not in the fingerprint.</summary>
        internal void AddApplyAt(GameTime at, int creatureId, string statusId, int amount)
        {
            if (statusId == null) throw new ArgumentNullException(nameof(statusId));
            World.Content.Status(statusId); // unknown status → KeyNotFoundException
            var hook = new TimedStatus(at, creatureId, statusId, amount);
            if (_started && at <= World.Now) ApplyHook(hook);
            else _hooks.Add(hook);
        }

        /// <summary>Hooks due at or before Now are applied at Now (insertion order). True if any was applied.</summary>
        internal bool ApplyOverdueHooks()
        {
            bool any = false;
            for (int i = 0; i < _hooks.Count;)
            {
                if (_hooks[i].At <= World.Now)
                {
                    TimedStatus h = _hooks[i];
                    _hooks.RemoveAt(i);
                    ApplyHook(h);
                    any = true;
                }
                else
                {
                    i++;
                }
            }
            return any;
        }

        /// <summary>Hooks of exactly <paramref name="t"/> (insertion order), before the TimePhases of t.</summary>
        internal void ApplyHooksAt(GameTime t)
        {
            for (int i = 0; i < _hooks.Count;)
            {
                if (_hooks[i].At == t)
                {
                    TimedStatus h = _hooks[i];
                    _hooks.RemoveAt(i);
                    ApplyHook(h);
                }
                else
                {
                    i++;
                }
            }
        }

        /// <summary>Earliest pending hook time; none → null.</summary>
        internal GameTime? EarliestHook()
        {
            GameTime? best = null;
            for (int i = 0; i < _hooks.Count; i++)
            {
                if (!best.HasValue || _hooks[i].At < best.Value) best = _hooks[i].At;
            }
            return best;
        }

        /// <summary>
        /// Runs a test action outside any command (Exp(파티원, n)): no time passes. The events it emitted (+ log lines, added to
        /// World.Log) become <see cref="LastResult"/>; a pending choice it created switches the state.
        /// </summary>
        internal StepResult RunOutsideCommand(Action<World> body)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            _names = CreatureNames.Take(World);
            body(World);
            AdvanceStop stop;
            if (World.Run.Ended) stop = AdvanceStop.RunEnded;
            else if (World.Pending.CurrentLearn != null) stop = AdvanceStop.LearnChoice;
            else if (World.Pending.Item != null) stop = AdvanceStop.ItemChoice;
            else stop = AdvanceStop.HeroTurn;
            // Review L3: a Travel/Rest in progress is judged like after a step (F-023 condition 5 for growth events).
            AutoStopReason? autoStop = _auto != null ? EvaluateAutomation(ref stop) : null;
            return Finish(stop, autoStop);
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private void EnsureStarted()
        {
            if (!_started) throw new InvalidOperationException("call Start() first");
        }

        /// <summary>R-029 priority: RunEnded → LearnPending → ItemChoicePending → no handler (NotSupported) → handler.</summary>
        private RejectReason Check(Command c, out ICommandHandler handler)
        {
            handler = null;
            World w = World;
            if (w.Run.Ended) return RejectReason.RunEnded;
            if (w.Pending.CurrentLearn != null && c.Kind != CommandKind.LearnChoice) return RejectReason.LearnPending;
            if (w.Pending.Item != null && c.Kind != CommandKind.ChooseItemTarget) return RejectReason.ItemChoicePending;
            if (!w.Rules.CommandHandlers.TryGetValue(c.Kind, out handler)) return RejectReason.NotSupported;
            return handler.Validate(w, c);
        }

        /// <summary>Nothing changes: [CommandRejected, LogLine] only in the result (World.Log untouched — R-029 fingerprint).</summary>
        private StepResult Rejected(Command c, RejectReason reason)
        {
            var events = new List<GameEvent>();
            AutoStopReason? interrupted = TakeInterrupted(events);
            events.Add(new CommandRejectedEvent(World.Now, c, reason));
            IReadOnlyList<LogLineEvent> lines = LogWriter.Describe(World, events);
            events.AddRange(lines);
            LastResult = new StepResult(false, reason, events, State, interrupted);
            return LastResult;
        }

        private StepResult Proceed(bool processLearnQueue)
        {
            if (processLearnQueue && !World.Run.Ended) World.Rules.Growth.ProcessLearnQueue(World); // §4.1 step 4; R-027: not after the end
            AdvanceStop stop = TurnEngine.Advance(this);
            AutoStopReason? autoStop = _auto != null ? EvaluateAutomation(ref stop) : null;
            return Finish(stop, autoStop);
        }

        private AutoStopReason? EvaluateAutomation(ref AdvanceStop stop)
        {
            if (stop == AdvanceStop.RunEnded)
            {
                _auto = null;
                return null;
            }
            if (stop != AdvanceStop.HeroTurn) return StopAutomation(AutoStopReason.GrowthOrChoice); // 5: a choice is pending
            AutoStopReason? reason = _auto.CheckStop(World, World.PendingEvents);
            if (!reason.HasValue) return null;
            if (reason.Value == AutoStopReason.Arrived && _auto.Kind == CommandKind.Travel) stop = AutoPickUp();
            return StopAutomation(reason.Value);
        }

        /// <summary>R-019: arriving on an item cell picks it up (PickUp handler, P08). Not installed → nothing; rejected (bag
        /// full) → a CommandRejected event in this step.</summary>
        private AdvanceStop AutoPickUp()
        {
            World w = World;
            if (w.Floor.PileAt(w.Hero.Pos) == null) return AdvanceStop.HeroTurn;
            if (!w.Rules.CommandHandlers.TryGetValue(CommandKind.PickUp, out ICommandHandler h)) return AdvanceStop.HeroTurn;
            Command pick = Command.PickUp();
            RejectReason r = h.Validate(w, pick);
            if (r != RejectReason.None)
            {
                w.Emit(new CommandRejectedEvent(w.Now, pick, r));
                return AdvanceStop.HeroTurn;
            }
            h.Execute(w, pick);
            if (!w.Run.Ended) w.Rules.Growth.ProcessLearnQueue(w);
            return TurnEngine.Advance(this);
        }

        private AutoStopReason StopAutomation(AutoStopReason reason)
        {
            _auto = null;
            World.Emit(new AutoStoppedEvent(World.Now, reason));
            return reason;
        }

        /// <summary>Announces a run end of this step, takes the step's events, appends the log lines (also to World.Log), sets
        /// State and LastResult. Every accepted step (Start, Submit, Continue, RunOutsideCommand) ends here.</summary>
        private StepResult Finish(AdvanceStop stop, AutoStopReason? autoStop)
        {
            World w = World;
            AnnounceRunEnd(w);
            List<GameEvent> stepEvents = w.TakeEvents();
            var events = new List<GameEvent>();
            AutoStopReason? interrupted = TakeInterrupted(events);
            IReadOnlyList<LogLineEvent> interruptLines = LogWriter.Describe(w, events);
            events.AddRange(stepEvents);
            events.AddRange(interruptLines); // result only, like StopAuto
            IReadOnlyList<LogLineEvent> lines = LogWriter.Describe(w, stepEvents, _names);
            for (int i = 0; i < lines.Count; i++)
            {
                w.Log.Add(new LogLine(lines[i].Time, lines[i].Text, lines[i].Category));
                events.Add(lines[i]);
            }
            State = ToState(stop);
            LastResult = new StepResult(true, RejectReason.None, events, State, autoStop ?? interrupted);
            return LastResult;
        }

        /// <summary>
        /// IC-09c "런 종료 알림" (AD-35, ARCHITECTURE §4.1 step 5a) — the only path that makes the death-cause sentence and the
        /// RunEndedEvent. If a rule ended the run in this step (Run.EndPending): a defeat gets Run.DeathCause =
        /// Texts.DeathCause(record) (no record → <see cref="Texts.Unknown"/>), a victory keeps it null; then one
        /// RunEndedEvent(Now, Result, DeathCause) is emitted — the step's last rule event — and the hand-over is cleared.
        /// Rejected steps never get here (nothing changes, R-029).
        /// </summary>
        private static void AnnounceRunEnd(World w)
        {
            RunInfo run = w.Run;
            if (!run.EndPending) return;
            if (run.Result == RunResult.Defeat)
            {
                DeathRecord d = run.PendingDeath;
                run.DeathCause = d != null ? Texts.DeathCause(w, d.Cause, d.SourceSpeciesId, d.DetailId) : Texts.Unknown;
            }
            w.Emit(new RunEndedEvent(w.Now, run.Result, run.DeathCause));
            run.ClearEndPending();
        }

        /// <summary>Moves a pending Submit interruption (if any) into <paramref name="events"/>; returns its reason or null.</summary>
        private AutoStopReason? TakeInterrupted(List<GameEvent> events)
        {
            if (_interrupted == null) return null;
            events.Add(_interrupted);
            _interrupted = null;
            return AutoStopReason.Interrupted;
        }

        private SessionState ToState(AdvanceStop stop)
        {
            switch (stop)
            {
                case AdvanceStop.RunEnded: return SessionState.RunEnded;
                case AdvanceStop.LearnChoice: return SessionState.AwaitingLearnChoice;
                case AdvanceStop.ItemChoice: return SessionState.AwaitingItemChoice;
                default: return _auto != null ? SessionState.AutoActive : SessionState.AwaitingCommand;
            }
        }

        private void ApplyHook(TimedStatus h)
        {
            Creature c = World.Get(h.CreatureId);
            if (c == null || c.Hp <= 0) return; // the creature is gone: nothing to apply
            World.Rules.Status.Apply(World, c, h.StatusId, h.Amount, null);
        }

        /// <summary>One pending ApplyAt.</summary>
        private sealed class TimedStatus
        {
            internal TimedStatus(GameTime at, int creatureId, string statusId, int amount)
            {
                At = at;
                CreatureId = creatureId;
                StatusId = statusId;
                Amount = amount;
            }

            internal GameTime At { get; }
            internal int CreatureId { get; }
            internal string StatusId { get; }
            internal int Amount { get; }
        }
    }
}
