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

namespace SpiritDepths.Tests.Qa
{
    /// <summary>QA helpers (independent of the developer's fakes). Fakes go into
    /// <see cref="RuleSetFactory.CreateSessionOnly"/> rules (IC-08, AD-31) — no install result is asserted.</summary>
    internal static class QaFixtures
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

        /// <summary>Event kinds without LogLine.</summary>
        internal static List<EventKind> RuleKinds(IReadOnlyList<GameEvent> events)
        {
            var k = new List<EventKind>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != EventKind.LogLine) k.Add(events[i].Kind);
            }
            return k;
        }
    }

    /// <summary>Brain: logs "name#id@now", runs an optional action, waits 1.0.</summary>
    internal sealed class QaBrain : IAiBrain
    {
        private readonly string _name;
        private readonly List<string> _log;
        private readonly Action<World, Creature> _before;

        internal QaBrain(string name, List<string> log, Action<World, Creature> before = null)
        {
            _name = name;
            _log = log;
            _before = before;
        }

        public void TakeTurn(World w, Creature self)
        {
            _log?.Add(_name + "#" + self.Id + "@" + w.Now);
            _before?.Invoke(w, self);
            ActionClock.Wait(w, self);
        }
    }

    /// <summary>Time phase: logs "name@t" (log may be null), optional extra non-integer times, optional action.</summary>
    internal sealed class QaPhase : ITimePhase
    {
        private readonly string _name;
        private readonly List<string> _log;
        private readonly Action<World, GameTime> _action;
        private readonly List<GameTime> _extra = new List<GameTime>();

        internal QaPhase(string name, int order, List<string> log, Action<World, GameTime> action = null, params double[] extraTimes)
        {
            _name = name;
            Order = order;
            _log = log;
            _action = action;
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

    /// <summary>Status slot: logs Apply ("apply:id#creature@now"); forced waits per creature id (each one = a 1.0 wait).</summary>
    internal sealed class QaStatusRules : IStatusRules
    {
        private readonly List<string> _log;
        internal readonly Dictionary<int, int> ForcedWaits = new Dictionary<int, int>();

        internal QaStatusRules(List<string> log)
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

    /// <summary>Growth slot: GiveExp logs "give#id:n@now"; ProcessLearnQueue logs "process@now" and learns everything queued.</summary>
    internal sealed class QaGrowth : IGrowthRules
    {
        private readonly List<string> _log;

        internal QaGrowth(List<string> log)
        {
            _log = log;
        }

        public void GiveExp(World w, Creature member, int amount)
        {
            _log.Add("give#" + member.Id + ":" + amount + "@" + w.Now);
            member.Exp += amount;
            w.Emit(new ExpGainedEvent(w.Now, member.Id, amount, member.Exp));
        }

        public void ProcessLearnQueue(World w)
        {
            _log.Add("process@" + w.Now);
            while (w.Pending.LearnQueue.Count > 0 && !w.Pending.LearnWaiting) w.Pending.DequeueLearn();
        }
    }

    /// <summary>PickUp handler whose action ends the run (review W1) — through World.EndInDefeat like P05 (AD-35).</summary>
    internal sealed class QaRunEndingPickUpHandler : ICommandHandler
    {
        internal int Calls { get; private set; }

        public RejectReason Validate(World w, Command c) =>
            w.Floor.PileAt(w.Hero.Pos) == null ? RejectReason.NothingHere : RejectReason.None;

        public void Execute(World w, Command c)
        {
            Calls++;
            w.EndInDefeat(HpCause.Trap, null, "trap_spike");
            ActionClock.Spend(w, w.Hero, RuleCosts.PickUp, ActionKind.Item);
        }
    }

    /// <summary>Movement listener running an action on every entering.</summary>
    internal sealed class QaEnterAction : IMovementListener
    {
        private readonly Action<World, Creature, Pos> _action;

        internal QaEnterAction(int order, Action<World, Creature, Pos> action)
        {
            Order = order;
            _action = action;
        }

        public int Order { get; }

        public void OnEntered(World w, Creature c, Pos from, Pos to, MoveKind how) => _action(w, c, to);
    }

    /// <summary>Fallback room plus a hidden spike trap at (2,1) and a wild at (1,2) (created at now, next now + 1).</summary>
    internal sealed class QaTrapAndWildFloorBuilder : IFloorBuilder
    {
        private readonly FallbackFloorBuilder _room = new FallbackFloorBuilder();

        public void SetupRun(World w)
        {
        }

        public FloorState Build(World w, int floor)
        {
            FloorState f = _room.Build(w, floor);
            f.AddTrap(new Pos(2, 1), "trap_spike", true);
            w.AddCreature(new CreatureInit("clodpup", 1, Side.Wild, new Pos(1, 2), w.Now + GameTime.FromTurns(1)));
            return f;
        }
    }
}
