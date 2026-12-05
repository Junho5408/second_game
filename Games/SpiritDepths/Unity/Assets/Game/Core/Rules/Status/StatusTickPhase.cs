using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Status
{
    /// <summary>
    /// R-002 ① (a): status ticks and expiry (TimePhases, Order <see cref="RuleOrder.StatusTicks"/>). The turn engine calls
    /// <see cref="Run"/> at every event time — whole turns and the fractional times this phase announces (QA 006 OBS-2) —
    /// so the phase only acts on instances whose own tick or end time is exactly t.
    /// <para>Creatures in party order, then wilds in creation order; within one creature burn tick → regrowth tick (ticking
    /// statuses in statuses.json order) → expiry (application order). A tick at t0 + k for k = 1..d; the instance ends with
    /// its t0 + d tick (StatusRemoved Expired). Damage goes through <see cref="ICombatRules.ApplyDamage"/> (immediate faint);
    /// if the hero falls and the run ends, the rest is not processed (R-002, F-006 AC-12).</para>
    /// <para><see cref="NextTime"/> = the earliest tick time of a ticking status (burn, regrowth) or end time of another
    /// turns status after <c>after</c>; none → null.</para>
    /// </summary>
    internal sealed class StatusTickPhase : ITimePhase
    {
        private readonly StatusRules _rules;

        internal StatusTickPhase(StatusRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public int Order => RuleOrder.StatusTicks;

        public GameTime? NextTime(World w, GameTime after)
        {
            GameTime? best = null;
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                IReadOnlyList<StatusInstance> list = all[i].Statuses;
                for (int j = 0; j < list.Count; j++)
                {
                    StatusInstance s = list[j];
                    if (!IsTurns(w, s)) continue;
                    GameTime t;
                    if (Ticks(s.StatusId))
                    {
                        t = s.NextTickAt(after);
                        if (t > s.EndsAt) continue;
                    }
                    else
                    {
                        t = s.EndsAt;
                        if (t <= after) continue;
                    }
                    if (!best.HasValue || t < best.Value) best = t;
                }
            }
            return best;
        }

        public void Run(World w, GameTime t)
        {
            if (w.Run.Ended || !AnyDueAt(w, t)) return; // most event times have nothing to do: no allocation (review W-4)
            List<Creature> order = ProcessingOrder(w);
            IReadOnlyList<StatusDef> defs = w.Content.StatusList;
            for (int i = 0; i < order.Count; i++)
            {
                Creature c = order[i];
                if (!Alive(w, c)) continue;
                // ticks in statuses.json order (burn before regrowth — R-002)
                for (int d = 0; d < defs.Count && Alive(w, c); d++)
                {
                    if (defs[d].Timing != StatusTiming.Turns || !Ticks(defs[d].Id)) continue;
                    StatusInstance s = c.FindStatus(defs[d].Id);
                    if (s == null || !IsTickAt(s, t)) continue;
                    w.Emit(new StatusTickedEvent(t, c.Id, s.StatusId));
                    _rules.Behaviour(s.StatusId).OnTick(w, c, s);
                    if (w.Run.Ended) return; // the hero fell: nothing more at this time (R-002)
                }
                if (!Alive(w, c)) continue;
                // expiry in application order
                List<string> ending = null;
                for (int j = 0; j < c.Statuses.Count; j++)
                {
                    StatusInstance s = c.Statuses[j];
                    if (!IsTurns(w, s) || s.EndsAt > t) continue;
                    if (ending == null) ending = new List<string>();
                    ending.Add(s.StatusId);
                }
                if (ending == null) continue;
                for (int j = 0; j < ending.Count; j++) w.Rules.Status.Remove(w, c, ending[j], RemoveReason.Expired);
            }
        }

        /// <summary>Some creature has a turns status that ticks or ends at <paramref name="t"/> (or ended earlier).</summary>
        private bool AnyDueAt(World w, GameTime t)
        {
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                IReadOnlyList<StatusInstance> list = all[i].Statuses;
                for (int j = 0; j < list.Count; j++)
                {
                    StatusInstance s = list[j];
                    if (!IsTurns(w, s)) continue;
                    if (s.EndsAt <= t || (Ticks(s.StatusId) && IsTickAt(s, t))) return true;
                }
            }
            return false;
        }

        /// <summary>Party order (hero → allies in recruit order), then wilds in Id order (R-002 ① (a)).</summary>
        private static List<Creature> ProcessingOrder(World w)
        {
            var list = new List<Creature>(w.Creatures.Count);
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++) list.Add(party[i]);
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Side == Side.Wild) list.Add(all[i]);
            }
            return list;
        }

        private static bool Alive(World w, Creature c) => w.Get(c.Id) == c && c.Hp > 0;

        private static bool IsTurns(World w, StatusInstance s) =>
            w.Content.TryGetStatus(s.StatusId, out StatusDef def) && def.Timing == StatusTiming.Turns;

        /// <summary>t = t0 + k for a whole k ≥ 1 with t ≤ t0 + d.</summary>
        private static bool IsTickAt(StatusInstance s, GameTime t)
        {
            if (t <= s.AppliedAt || t > s.EndsAt) return false;
            return (t - s.AppliedAt).Quarters % GameTime.QuartersPerTurn == 0;
        }

        private bool Ticks(string statusId)
        {
            IStatusBehaviour b = _rules.Behaviour(statusId);
            if (b == null) return false;
            return !(b is StatusBehaviourBase known) || known.Ticks; // a foreign behaviour is ticked at every t0 + k
        }
    }
}
