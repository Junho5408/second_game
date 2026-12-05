using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Rules.Movement
{
    /// <summary>Movement test helpers: real content, session-only rules with fakes (IC-08 — no install results asserted).</summary>
    internal static class MovementFixtures
    {
        internal static ContentDb Db => TestContent.Db;

        /// <summary>Builder with the full default rules (M1 AC scenarios).</summary>
        internal static ScenarioBuilder Default() => new ScenarioBuilder(Db);

        /// <summary>Builder with frozen session-only rules after <paramref name="setup"/> added fakes.</summary>
        internal static ScenarioBuilder SessionOnly(System.Action<RuleSet> setup = null)
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            setup?.Invoke(r);
            r.Freeze();
            return new ScenarioBuilder(Db, r);
        }

        internal static List<T> Events<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T t) list.Add(t);
            }
            return list;
        }
    }

    /// <summary>Records every OnEntered call as "name:#id@to(how)" and runs an optional action.</summary>
    internal sealed class RecordingListener : IMovementListener
    {
        private readonly string _name;
        private readonly List<string> _log;
        private readonly System.Action<World, Creature, Pos> _action;

        internal RecordingListener(string name, int order, List<string> log, System.Action<World, Creature, Pos> action = null)
        {
            _name = name;
            Order = order;
            _log = log;
            _action = action;
        }

        public int Order { get; }

        public void OnEntered(World w, Creature c, Pos from, Pos to, MoveKind how)
        {
            _log.Add(_name + ":#" + c.Id + "@" + to + "(" + how + ")");
            _action?.Invoke(w, c, to);
        }
    }

    /// <summary>Status slot fake: records Remove calls; cost percent per creature id (default 100).</summary>
    internal sealed class FakeStatusRules : IStatusRules
    {
        internal readonly List<string> Removed = new List<string>();
        internal readonly Dictionary<int, int> CostPct = new Dictionary<int, int>();

        public StatusApplyResult Apply(World w, Creature target, string statusId, int amount, Creature source) => StatusApplyResult.Applied;

        public void Remove(World w, Creature target, string statusId, RemoveReason reason)
        {
            Removed.Add("#" + target.Id + ":" + statusId + ":" + reason);
            if (target.RemoveStatus(statusId)) w.Emit(new StatusRemovedEvent(w.Now, target.Id, statusId, reason));
        }

        public void RemoveAllBad(World w, Creature target, RemoveReason reason)
        {
        }

        public void RemoveAll(World w, Creature target, RemoveReason reason)
        {
        }

        public bool ConsumeForcedWait(World w, Creature c) => false;

        public int CostPercent(World w, Creature c, ActionKind kind) => CostPct.TryGetValue(c.Id, out int p) ? p : 100;

        public bool IsImmune(World w, Creature c, string statusId) => false;
    }
}
