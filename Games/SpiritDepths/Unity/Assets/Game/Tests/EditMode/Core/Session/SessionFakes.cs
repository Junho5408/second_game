using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Session
{
    /// <summary>Session test helpers. Fakes go into <see cref="RuleSetFactory.CreateSessionOnly"/> rules (IC-08, AD-31):
    /// these tests check the engine's calls, never what later modules install.</summary>
    internal static class SessionFixtures
    {
        internal static ContentDb Db => TestContent.Db;

        internal static RuleSet Rules(Action<RuleSet> setup = null)
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            setup?.Invoke(r);
            r.Freeze();
            return r;
        }

        internal static ScenarioBuilder SessionOnly(Action<RuleSet> setup = null) => new ScenarioBuilder(Db, Rules(setup));

        internal static List<T> Events<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T t) list.Add(t);
            }
            return list;
        }

        /// <summary>Kinds of the events without LogLine.</summary>
        internal static List<EventKind> RuleKinds(IReadOnlyList<GameEvent> events)
        {
            var k = new List<EventKind>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != EventKind.LogLine) k.Add(events[i].Kind);
            }
            return k;
        }

        internal static string T(GameTime t) => t.ToString();
    }

    /// <summary>Brain that logs "name#id@now" and waits 1.0.</summary>
    internal sealed class RecordingBrain : IAiBrain
    {
        private readonly string _name;
        private readonly List<string> _log;
        private readonly Action<World, Creature> _before;

        internal RecordingBrain(string name, List<string> log, Action<World, Creature> before = null)
        {
            _name = name;
            _log = log;
            _before = before;
        }

        public void TakeTurn(World w, Creature self)
        {
            _log.Add(_name + "#" + self.Id + "@" + w.Now);
            _before?.Invoke(w, self);
            ActionClock.Wait(w, self);
        }
    }

    /// <summary>Brain that never spends time (a bug the engine must catch).</summary>
    internal sealed class IdleBrain : IAiBrain
    {
        public void TakeTurn(World w, Creature self)
        {
        }
    }

    /// <summary>Time phase that logs "name@t"; extra non-integer event times; optional action at each run.</summary>
    internal sealed class RecordingPhase : ITimePhase
    {
        private readonly string _name;
        private readonly List<string> _log;
        private readonly List<GameTime> _extra;
        private readonly Action<World, GameTime> _action;

        internal RecordingPhase(string name, int order, List<string> log, Action<World, GameTime> action = null, params double[] extraTimes)
        {
            _name = name;
            Order = order;
            _log = log;
            _action = action;
            _extra = new List<GameTime>();
            foreach (double t in extraTimes) _extra.Add(GameTime.FromDouble(t));
        }

        public int Order { get; }

        public GameTime? NextTime(World w, GameTime after)
        {
            GameTime? best = null;
            foreach (GameTime t in _extra)
            {
                if (t > after && (!best.HasValue || t < best.Value)) best = t;
            }
            return best;
        }

        public void Run(World w, GameTime t)
        {
            _log?.Add(_name + "@" + t);
            _action?.Invoke(w, t);
        }
    }

    /// <summary>Status slot fake: logs Apply ("apply:id@now"), forced waits per creature id (each = one 1.0 wait).</summary>
    internal sealed class ScriptedStatusRules : IStatusRules
    {
        private readonly List<string> _log;
        internal readonly Dictionary<int, int> ForcedWaits = new Dictionary<int, int>();

        internal ScriptedStatusRules(List<string> log)
        {
            _log = log;
        }

        public StatusApplyResult Apply(World w, Creature target, string statusId, int amount, Creature source)
        {
            _log.Add("apply:" + statusId + "#" + target.Id + "@" + w.Now);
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

        public bool ConsumeForcedWait(World w, Creature c)
        {
            if (!ForcedWaits.TryGetValue(c.Id, out int n) || n <= 0) return false;
            ForcedWaits[c.Id] = n - 1;
            _log.Add("forced#" + c.Id + "@" + w.Now);
            ActionClock.Wait(w, c);
            return true;
        }

        public int CostPercent(World w, Creature c, ActionKind kind) => 100;

        public bool IsImmune(World w, Creature c, string statusId) => false;
    }

    /// <summary>
    /// Growth slot fake (AD-31): GiveExp logs and emits ExpGained, optionally enqueuing <see cref="LearnMove"/>.
    /// ProcessLearnQueue logs, then for each request: <see cref="SlotsFull"/> → LearnWaiting + LearnChoiceRequired (stop),
    /// else dequeue + MoveLearned.
    /// </summary>
    internal sealed class FakeGrowth : IGrowthRules
    {
        private readonly List<string> _log;

        internal FakeGrowth(List<string> log)
        {
            _log = log;
        }

        internal string LearnMove { get; set; }

        internal bool SlotsFull { get; set; }

        /// <summary>GiveExp also emits LeveledUp (level + 1).</summary>
        internal bool LevelUp { get; set; }

        public void GiveExp(World w, Creature member, int amount)
        {
            _log.Add("give#" + member.Id + ":" + amount + "@" + w.Now);
            member.Exp += amount;
            w.Emit(new ExpGainedEvent(w.Now, member.Id, amount, member.Exp));
            if (LevelUp) w.Emit(new LeveledUpEvent(w.Now, member.Id, member.Level + 1, 4));
            if (LearnMove != null) w.Pending.EnqueueLearn(new LearnRequest(member.Id, LearnMove));
        }

        public void ProcessLearnQueue(World w)
        {
            _log.Add("process@" + w.Now + (w.Pending.LearnQueue.Count > 0 ? ":" + w.Pending.LearnQueue.Count : ""));
            while (w.Pending.LearnQueue.Count > 0 && !w.Pending.LearnWaiting)
            {
                LearnRequest r = w.Pending.LearnQueue[0];
                if (SlotsFull)
                {
                    w.Pending.LearnWaiting = true;
                    w.Emit(new LearnChoiceRequiredEvent(w.Now, r.MemberId, r.MoveId));
                    return;
                }
                w.Pending.DequeueLearn();
                w.Emit(new MoveLearnedEvent(w.Now, r.MemberId, r.MoveId, 2, null));
            }
        }
    }

    /// <summary>LearnChoice handler fake (P08 owns the real one): NoChoicePending without a wait; Execute resolves [0].</summary>
    internal sealed class FakeLearnChoiceHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) =>
            w.Pending.CurrentLearn == null ? RejectReason.NoChoicePending : RejectReason.None;

        public void Execute(World w, Command c)
        {
            LearnRequest r = w.Pending.DequeueLearn();
            w.Pending.LearnWaiting = false;
            w.Emit(new LearnSkippedEvent(w.Now, r.MemberId, r.MoveId, false));
        }
    }

    /// <summary>PickUp handler fake: takes the whole top stack, 1.0.</summary>
    internal sealed class FakePickUpHandler : ICommandHandler
    {
        internal int Calls { get; private set; }

        public RejectReason Validate(World w, Command c) =>
            w.Floor.PileAt(w.Hero.Pos) == null ? RejectReason.NothingHere : RejectReason.None;

        public void Execute(World w, Command c)
        {
            Calls++;
            ItemStack top = w.Floor.PileAt(w.Hero.Pos).Top;
            string id = top.ItemId;
            int n = top.Count;
            w.Floor.TakeTopItem(w.Hero.Pos, n);
            w.Bag.Add(id, n, w.Content.Item(id).StackMax);
            w.Emit(new ItemPickedUpEvent(w.Now, id, n, 0));
            ActionClock.Spend(w, w.Hero, RuleCosts.PickUp, ActionKind.Item);
        }
    }

    /// <summary>Floor builder fake: the fallback room plus one wild clodpup at (5,5) created at now with next time now + 1.0.</summary>
    internal sealed class OneWildFloorBuilder : IFloorBuilder
    {
        private readonly FallbackFloorBuilder _room = new FallbackFloorBuilder();

        public void SetupRun(World w)
        {
        }

        public FloorState Build(World w, int floor)
        {
            FloorState f = _room.Build(w, floor);
            w.AddCreature(new CreatureInit("clodpup", 1, Side.Wild, new Pos(5, 5), w.Now + GameTime.FromTurns(1)));
            return f;
        }
    }

    /// <summary>Persistence fake: records calls; run text "run@&lt;now&gt;"; Probe: "bad" → Incompatible, other non-empty →
    /// Resumable; DecodeRun gives <see cref="DecodedWorld"/>.</summary>
    internal sealed class FakePersistence : IRunPersistence
    {
        internal readonly List<string> Calls = new List<string>();

        internal World DecodedWorld { get; set; }

        /// <summary>Run.DeathCause at the last RecordRunEnd (AD-35: already filled by the Session's announcement).</summary>
        internal string RecordedCause { get; private set; }

        /// <summary>Run.FinalAllySpeciesIds at the last RecordRunEnd.</summary>
        internal List<string> RecordedAllies { get; private set; }

        public SaveSlotStatus Probe(string runJson)
        {
            if (string.IsNullOrEmpty(runJson)) return SaveSlotStatus.None;
            return runJson == "bad" ? SaveSlotStatus.Incompatible : SaveSlotStatus.Resumable;
        }

        public string EncodeRun(World w)
        {
            Calls.Add("encode@" + w.Now);
            return "run@" + w.Now;
        }

        public LoadResult DecodeRun(string runJson, ContentDb db, RuleSet rules)
        {
            Calls.Add("decode:" + runJson);
            return DecodedWorld != null ? LoadResult.Success(DecodedWorld, 1) : LoadResult.Failure(LoadError.Corrupt, 0, "fake");
        }

        public Profile DecodeProfile(string json)
        {
            Calls.Add("decodeProfile:" + (json ?? "null"));
            return new Profile();
        }

        public string EncodeProfile(Profile p)
        {
            Calls.Add("encodeProfile:" + p.TotalRuns);
            return "profile:" + p.TotalRuns;
        }

        public void RecordRunEnd(Profile p, World w)
        {
            Calls.Add("runEnd:" + w.Run.Result);
            RecordedCause = w.Run.DeathCause;
            RecordedAllies = new List<string>(w.Run.FinalAllySpeciesIds);
            p.TotalRuns++;
        }

        public void RecordAbandon(Profile p, World savedWorld)
        {
            Calls.Add("abandon");
            p.TotalRuns++;
        }
    }

    /// <summary>Observer that logs and appends a GuideTriggered event.</summary>
    internal sealed class RecordingObserver : IStepObserver
    {
        private readonly string _name;
        private readonly List<string> _log;

        internal RecordingObserver(string name, List<string> log)
        {
            _name = name;
            _log = log;
        }

        public void OnStep(GameHost host, GameSession s, StepResult r)
        {
            _log.Add(_name + ":" + r.Events.Count);
            r.Append(new GuideTriggeredEvent(s.World.Now, "G0" + _name));
        }
    }

    /// <summary>Release handler fake (P08 owns the real one): sends the ally away and dismisses <see cref="SummonId"/>.</summary>
    internal sealed class FakeReleaseHandler : ICommandHandler
    {
        internal int SummonId { get; set; }

        public RejectReason Validate(World w, Command c) => RejectReason.None;

        public void Execute(World w, Command c)
        {
            Creature ally = w.Get(c.CreatureId);
            w.RemoveCreature(ally, RemovalReason.Released);
            w.Emit(new AllyReleasedEvent(w.Now, ally.Id));
            w.Emit(new CreatureRemovedEvent(w.Now, ally.Id, RemovalReason.Released));
            Creature summon = w.Get(SummonId);
            w.RemoveCreature(summon, RemovalReason.SummonDispelled);
            w.Emit(new CreatureRemovedEvent(w.Now, summon.Id, RemovalReason.SummonDispelled));
        }
    }

    /// <summary>Growth fake that recruits <see cref="RecruitId"/> (fail, then success), gives it exp, then levels and evolves the
    /// hero — all state changes happen before the events are described (as in a real step).</summary>
    internal sealed class EvolvingGrowth : IGrowthRules
    {
        internal int RecruitId { get; set; }

        public void GiveExp(World w, Creature member, int amount)
        {
            Creature x = w.Get(RecruitId);
            w.Emit(new RecruitAttemptedEvent(w.Now, x.Id, 40, false, x.Level));
            w.SetSide(x, Side.Ally);
            w.Emit(new RecruitAttemptedEvent(w.Now, x.Id, 40, true, x.Level));
            w.Emit(new ExpGainedEvent(w.Now, x.Id, amount, amount));
            member.Level = 7;
            w.Emit(new LeveledUpEvent(w.Now, member.Id, 7, 4));
            member.SpeciesId = "hearthtail";
            w.Emit(new EvolvedEvent(w.Now, member.Id, "sparknut", "hearthtail"));
            w.Emit(new MoveLearnedEvent(w.Now, member.Id, "hearth_glow", 2, null));
        }

        public void ProcessLearnQueue(World w)
        {
        }
    }

    /// <summary>Command handler fake whose action ends the run (defeat, AD-35: through World.EndInDefeat like P05).</summary>
    internal sealed class EndRunHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => RejectReason.None;

        public void Execute(World w, Command c)
        {
            w.EndInDefeat(HpCause.Attack, "clodpup", "bump");
            ActionClock.Wait(w, w.Hero);
        }
    }
}
