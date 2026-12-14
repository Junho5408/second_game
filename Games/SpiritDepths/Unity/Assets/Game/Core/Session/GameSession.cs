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
    /// <para>Session-only data (never saved, DS-20): the Travel/Rest/Approach automation, the R-031 ① step pick-up cell (one
    /// Submit only) and the test ApplyAt hooks.</para>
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
        private Pos? _pendingStepPickup; // R-031 ①: the cell a Move(d, pickup) entered — lives only inside one Submit (never saved)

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
            _pendingStepPickup = null;
            RejectReason reject = Check(c, out ICommandHandler handler);
            if (reject != RejectReason.None) return Rejected(c, reject);
            _names = CreatureNames.Take(World);
            if (AutoRules.StartsAutomation(World, c)) _auto = Automation.Begin(World, c);
            if (c.Kind == CommandKind.Move && c.Pickup) _pendingStepPickup = EnteredCell(World, c.Dir);
            handler.Execute(World, c);
            return Proceed(true);
        }

        /// <summary>The next Travel/Rest/Approach step (an Approach whose target stands next to the hero attacks it once and ends
        /// without an AutoStopped event — R-031 ③). Not <see cref="SessionState.AutoActive"/> → <see cref="InvalidOperationException"/>.</summary>
        public StepResult Continue()
        {
            EnsureStarted();
            if (State != SessionState.AutoActive || _auto == null) throw new InvalidOperationException("no Travel/Rest/Approach in progress");
            _names = CreatureNames.Take(World);
            _pendingStepPickup = null;
            switch (_auto.Kind)
            {
                case CommandKind.Travel:
                    if (!AutoRules.CanTravelStep(World, _auto.Destination))
                    {
                        AutoStopReason stopped = StopAutomation(AutoStopReason.NoStep);
                        return Finish(AdvanceStop.HeroTurn, stopped);
                    }
                    AutoRules.TravelStep(World, _auto.Destination);
                    break;
                case CommandKind.Approach:
                {
                    Creature target = AutoRules.ApproachTarget(World, _auto.TargetId);
                    if (target == null) return Finish(AdvanceStop.HeroTurn, StopAutomation(AutoStopReason.TargetLost));
                    if (AutoRules.NextToHero(World, target, out Dir toTarget))
                    {
                        _auto = null; // R-031 ③ "공격": one basic attack ends the automation — no AutoStopped event
                        MovementRules.HeroMove(World, toTarget);
                        break;
                    }
                    if (!AutoRules.CanApproachStep(World, target)) return Finish(AdvanceStop.HeroTurn, StopAutomation(AutoStopReason.NoStep));
                    AutoRules.ApproachStep(World, target);
                    break;
                }
                default:
                    ActionClock.Wait(World, World.Hero);
                    break;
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
            if (_pendingStepPickup.HasValue)
            {
                Pos cell = _pendingStepPickup.Value;
                _pendingStepPickup = null;
                if (stop == AdvanceStop.HeroTurn && _auto == null) stop = StepPickUp(cell);
            }
            return Finish(stop, autoStop);
        }

        /// <summary>The cell the hero's Move(d) will enter: an empty cell or an ally to swap with (R-031 ① — a basic attack enters
        /// nothing). Called after the Move was validated.</summary>
        private static Pos? EnteredCell(World w, Dir d)
        {
            Pos to = w.Hero.Pos.Step(d);
            Creature other = w.CreatureAt(to);
            return other == null || other.Side != Side.Wild ? to : (Pos?)null;
        }

        /// <summary>
        /// R-031 ① at the hero's next command request after a <c>Move(d, pickup)</c> that entered <paramref name="cell"/>: (a) the
        /// hero still stands there (no teleport), (b) an item pile lies there, (c) no wild in party vision, (d) no pending choice and
        /// the run goes on (the caller passes only HeroTurn). All true → the PickUp handler as is (1.0, then progress — its events join
        /// this step; bag full → its CommandRejected event in this step). Any false → nothing at all.
        /// </summary>
        private AdvanceStop StepPickUp(Pos cell)
        {
            World w = World;
            if (w.Run.Ended || w.Pending.CurrentLearn != null || w.Pending.Item != null) return AdvanceStop.HeroTurn;
            if (w.Hero.Pos != cell || w.Floor.PileAt(cell) == null || AutoRules.AnyVisibleWild(w)) return AdvanceStop.HeroTurn;
            return AutoPickUp();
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
            if (reason.Value != AutoStopReason.Arrived || _auto.Kind != CommandKind.Travel) return StopAutomation(reason.Value);
            // R-019 / R-031 ② arrival order: ① AutoStopped(Arrived) → ② the arrival pick-up → ③ a stairs click descends.
            bool descend = _auto.ThenDescend;
            StopAutomation(AutoStopReason.Arrived);
            stop = AutoPickUp();
            if (descend && stop == AdvanceStop.HeroTurn) stop = ArrivalDescend();
            return AutoStopReason.Arrived;
        }

        /// <summary>R-031 ② 3: after the arrival (and its pick-up) a stairs click descends when the hero stands on the down stairs,
        /// no wild is in party vision, the run goes on and no choice is pending (= <see cref="Command.Descend"/>, time 0).</summary>
        private AdvanceStop ArrivalDescend()
        {
            World w = World;
            if (w.Run.Ended || w.Pending.CurrentLearn != null || w.Pending.Item != null) return AdvanceStop.HeroTurn;
            if (!AutoRules.OnDownStairs(w, w.Hero.Pos) || AutoRules.AnyVisibleWild(w)) return AdvanceStop.HeroTurn;
            if (!w.Rules.CommandHandlers.TryGetValue(CommandKind.Descend, out ICommandHandler h)) return AdvanceStop.HeroTurn;
            Command descend = Command.Descend();
            if (h.Validate(w, descend) != RejectReason.None) return AdvanceStop.HeroTurn;
            h.Execute(w, descend);
            if (!w.Run.Ended) w.Rules.Growth.ProcessLearnQueue(w);
            return TurnEngine.Advance(this);
        }

        /// <summary>R-019: arriving on an item cell picks it up (PickUp handler, P08) — also the R-031 ① step pick-up. Not
        /// installed → nothing; rejected (bag full) → a CommandRejected event in this step.</summary>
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
