using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Status
{
    /// <summary>
    /// R-009 status rules (IC-10b) — the <see cref="RuleSet.Status"/> slot — and the registry of the eleven
    /// <see cref="IStatusBehaviour"/>s (an <see cref="IBehaviourCatalog"/> for <see cref="BehaviourKind.StatusBehaviour"/>,
    /// added to <see cref="RuleSet.SubCatalogs"/>). Stateless: the registry is fixed at construction.
    /// <para>Apply order: immunity (current element, boss, wild-only) → daze immunity [S, S + immuneTurns) → boss halving
    /// (floor(d/2), at least 1) → re-application (turns: restart only when the new duration exceeds the remaining one;
    /// actions: keep the larger count) or a new instance at Now. Events: StatusApplied / StatusResisted (Immune, DazeImmune,
    /// Weaker) / StatusRemoved, emitted after the change.</para>
    /// </summary>
    public sealed class StatusRules : IStatusRules, IBehaviourCatalog
    {
        private const int PercentBase = 100;

        private readonly Dictionary<string, IStatusBehaviour> _behaviours = new Dictionary<string, IStatusBehaviour>(StringComparer.Ordinal);

        /// <summary>The eleven R-009 behaviours.</summary>
        public StatusRules() : this(DefaultBehaviours())
        {
        }

        /// <summary>Custom registry (tests). Duplicate IDs → <see cref="ArgumentException"/>.</summary>
        public StatusRules(IEnumerable<IStatusBehaviour> behaviours)
        {
            if (behaviours == null) throw new ArgumentNullException(nameof(behaviours));
            foreach (IStatusBehaviour b in behaviours)
            {
                if (b == null) throw new ArgumentException("null behaviour", nameof(behaviours));
                if (_behaviours.ContainsKey(b.Id)) throw new ArgumentException("status behaviour '" + b.Id + "' registered twice", nameof(behaviours));
                _behaviours.Add(b.Id, b);
            }
        }

        /// <summary>The behaviour of <paramref name="statusId"/>; none → null.</summary>
        public IStatusBehaviour Behaviour(string statusId) =>
            statusId != null && _behaviours.TryGetValue(statusId, out IStatusBehaviour b) ? b : null;

        /// <summary>IBehaviourCatalog: StatusBehaviour IDs only.</summary>
        public bool Has(BehaviourKind kind, string id) => kind == BehaviourKind.StatusBehaviour && id != null && _behaviours.ContainsKey(id);

        // =====================================================================================
        // IStatusRules
        // =====================================================================================

        /// <summary>R-009 application (class summary). <paramref name="amount"/> = turns (turns statuses) or actions (dazed,
        /// asleep), ≥ 1 (otherwise <see cref="ArgumentOutOfRangeException"/>). <paramref name="source"/> may be null.</summary>
        public StatusApplyResult Apply(World w, Creature target, string statusId, int amount, Creature source)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (amount < 1) throw new ArgumentOutOfRangeException(nameof(amount), "status amount must be >= 1");
            StatusDef def = w.Content.Status(statusId); // unknown → KeyNotFoundException
            if (IsElementOrBossImmune(target, def))
            {
                w.Emit(new StatusResistedEvent(w.Now, target.Id, def.Id, ResistReason.Immune));
                return StatusApplyResult.Immune;
            }
            if (InDazeImmunity(w, target, def))
            {
                w.Emit(new StatusResistedEvent(w.Now, target.Id, def.Id, ResistReason.DazeImmune));
                return StatusApplyResult.DazeImmune;
            }
            int n = amount;
            if (target.IsBoss && def.BossHalvedDuration) n = Math.Max(1, n / 2); // R-009 boss: floor(d/2), at least 1
            bool actions = def.Timing == StatusTiming.Actions;
            IStatusBehaviour behaviour = Behaviour(def.Id);
            StatusInstance current = target.FindStatus(def.Id);
            if (current != null)
            {
                if (actions)
                {
                    if (n <= current.ActionsLeft) return Weaker(w, target, def);
                    current.ActionsLeft = n; // R-009: max(remaining, new)
                }
                else
                {
                    GameTime remaining = current.EndsAt - w.Now;
                    if (GameTime.FromTurns(n) <= remaining) return Weaker(w, target, def);
                    current.AppliedAt = w.Now; // R-009: restart — new t0, new tick phase
                    current.Duration = n;
                }
                w.Emit(new StatusAppliedEvent(w.Now, target.Id, def.Id, n, true));
                behaviour?.OnApplied(w, target, current);
                return StatusApplyResult.Restarted;
            }
            var inst = new StatusInstance(def.Id, w.Now, actions ? 0 : n, actions ? n : 0);
            target.AddStatus(inst);
            w.Emit(new StatusAppliedEvent(w.Now, target.Id, def.Id, n, false));
            behaviour?.OnApplied(w, target, inst);
            return StatusApplyResult.Applied;
        }

        /// <summary>Removes <paramref name="statusId"/> if present (StatusRemoved). Removing dazed starts the daze immunity at
        /// Now (R-009 S = the moment daze disappeared, whatever the reason).</summary>
        public void Remove(World w, Creature target, string statusId, RemoveReason reason)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (statusId == null) throw new ArgumentNullException(nameof(statusId));
            if (!target.RemoveStatus(statusId)) return;
            if (string.Equals(statusId, StatusIds.Dazed, StringComparison.Ordinal)) target.DazeImmuneFrom = w.Now;
            w.Emit(new StatusRemovedEvent(w.Now, target.Id, statusId, reason));
        }

        /// <summary>Every bad status (application order).</summary>
        public void RemoveAllBad(World w, Creature target, RemoveReason reason)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null) throw new ArgumentNullException(nameof(target));
            List<string> ids = StatusIdsOf(target);
            for (int i = 0; i < ids.Count; i++)
            {
                if (w.Content.TryGetStatus(ids[i], out StatusDef def) && def.IsBad) Remove(w, target, ids[i], reason);
            }
        }

        /// <summary>Every status (application order).</summary>
        public void RemoveAll(World w, Creature target, RemoveReason reason)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null) throw new ArgumentNullException(nameof(target));
            List<string> ids = StatusIdsOf(target);
            for (int i = 0; i < ids.Count; i++) Remove(w, target, ids[i], reason);
        }

        /// <summary>
        /// Turn start (R-009, R-002): if <paramref name="c"/> has forced-wait statuses (dazed, asleep), each loses one action
        /// (at 0 it is removed — Expired; dazed starts its immunity now), the turn is a wait (1.0 × cost multipliers) and the
        /// result is true. Otherwise false and nothing changes.
        /// </summary>
        public bool ConsumeForcedWait(World w, Creature c)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            List<string> forced = null;
            for (int i = 0; i < c.Statuses.Count; i++)
            {
                IStatusBehaviour b = Behaviour(c.Statuses[i].StatusId);
                if (b == null || !b.ForcesWait) continue;
                if (forced == null) forced = new List<string>();
                forced.Add(c.Statuses[i].StatusId);
            }
            if (forced == null) return false;
            for (int i = 0; i < forced.Count; i++)
            {
                StatusInstance s = c.FindStatus(forced[i]);
                if (s == null) continue;
                s.ActionsLeft = Math.Max(0, s.ActionsLeft - 1);
                if (s.ActionsLeft == 0) Remove(w, c, forced[i], RemoveReason.Expired);
            }
            ActionClock.Wait(w, c);
            return true;
        }

        /// <summary>Product of the statuses' cost percents (hasted 50 × slowed 200 / 100 = 100), floored once (AD-18).</summary>
        public int CostPercent(World w, Creature c, ActionKind kind)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            long num = PercentBase;
            long den = 1;
            for (int i = 0; i < c.Statuses.Count; i++)
            {
                IStatusBehaviour b = Behaviour(c.Statuses[i].StatusId);
                if (b == null) continue;
                int p = b.CostPercent(w, c, kind);
                if (p == PercentBase) continue;
                num = checked(num * p);
                den = checked(den * PercentBase);
            }
            return checked((int)(num / den));
        }

        /// <summary>Element/boss/wild-only immunity, or dazed inside the daze-immunity window (R-009).</summary>
        public bool IsImmune(World w, Creature c, string statusId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            StatusDef def = w.Content.Status(statusId);
            return IsElementOrBossImmune(c, def) || InDazeImmunity(w, c, def);
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private static StatusApplyResult Weaker(World w, Creature target, StatusDef def)
        {
            w.Emit(new StatusResistedEvent(w.Now, target.Id, def.Id, ResistReason.Weaker));
            return StatusApplyResult.IgnoredWeaker;
        }

        /// <summary>R-009 immunity column (current element), boss immunity, and scared on a non-wild.</summary>
        private static bool IsElementOrBossImmune(Creature c, StatusDef def)
        {
            if (def.ImmuneElementId != null && string.Equals(def.ImmuneElementId, c.ElementId, StringComparison.Ordinal)) return true;
            if (c.IsBoss && def.BossImmune) return true;
            return def.WildOnly && c.Side != Side.Wild;
        }

        /// <summary>Dazed during [S, S + immuneTurns).</summary>
        private static bool InDazeImmunity(World w, Creature c, StatusDef def)
        {
            if (!c.DazeImmuneFrom.HasValue) return false;
            if (!def.Params.TryGetValue(StatusParams.ImmuneTurns, out int turns)) return false;
            GameTime s = c.DazeImmuneFrom.Value;
            return w.Now >= s && w.Now < s + GameTime.FromTurns(turns);
        }

        private static List<string> StatusIdsOf(Creature c)
        {
            var ids = new List<string>(c.Statuses.Count);
            for (int i = 0; i < c.Statuses.Count; i++) ids.Add(c.Statuses[i].StatusId);
            return ids;
        }

        private static IEnumerable<IStatusBehaviour> DefaultBehaviours()
        {
            return new IStatusBehaviour[]
            {
                new BurnBehaviour(),
                new IceboundBehaviour(),
                new SoakedBehaviour(),
                new ForcedWaitBehaviour(StatusIds.Dazed, false),
                new CostBehaviour(StatusIds.Slowed),
                new ForcedWaitBehaviour(StatusIds.Asleep, true),
                new StatPercentBehaviour(StatusIds.Empowered, StatKind.Atk, StatusParams.AtkPct),
                new StatPercentBehaviour(StatusIds.Guarded, StatKind.Def, StatusParams.DefPct),
                new CostBehaviour(StatusIds.Hasted),
                new RegrowthBehaviour(),
                new MarkerBehaviour(StatusIds.Scared),
            };
        }
    }
}
