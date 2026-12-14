using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// A Travel, Rest or Approach in progress (ARCHITECTURE §4.5, F-023, R-031 ③). Session-only state: never saved (DS-20 "저장하지
    /// 않는 것" — the Approach target id lives only here, AD-72). The stop conditions are judged from this step's events and the
    /// current vision only, so modules installed later (combat, traps, light, growth) stop the automation without changes here.
    /// </summary>
    internal sealed class Automation
    {
        private readonly HashSet<int> _seenWilds = new HashSet<int>();

        private Automation(Command c, GameTime startTime)
        {
            Kind = c.Kind;
            Destination = c.Cell ?? default(Pos);
            ThenDescend = c.Kind == CommandKind.Travel && c.ThenDescend;
            TargetId = c.Kind == CommandKind.Approach ? c.CreatureId : -1;
            StartTime = startTime;
        }

        /// <summary>Travel, Rest or Approach.</summary>
        internal CommandKind Kind { get; }

        /// <summary>Travel destination (unused for Rest and Approach).</summary>
        internal Pos Destination { get; }

        /// <summary>Travel(cell, thenDescend): descend after the arrival (R-031 ②).</summary>
        internal bool ThenDescend { get; }

        /// <summary>Approach: the wild followed (R-031 ③); −1 otherwise.</summary>
        internal int TargetId { get; }

        /// <summary>T0 of Rest (R-010).</summary>
        internal GameTime StartTime { get; }

        /// <summary>Starts before the first step: wilds already in party vision never trigger condition 1 (F-023).</summary>
        internal static Automation Begin(World w, Command c)
        {
            var a = new Automation(c, w.Now);
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature x = w.Creatures[i];
                if (x.Side == Side.Wild && w.IsPartyVisible(x.Pos)) a._seenWilds.Add(x.Id);
            }
            return a;
        }

        /// <summary>
        /// After a step, at the hero's next turn: F-023 conditions 1–6 (the lowest number wins; for Approach condition 2 ignores the
        /// target, R-031 ③), then Travel → Arrived / NoStep (7); Approach → TargetLost (condition A), the target next to the hero →
        /// null (the next <c>Continue</c> attacks it and ends the automation without a stop event), NoStep (7); Rest → AwakeWild
        /// (R-010) / RestFull / RestLimit. null = keep going.
        /// </summary>
        internal AutoStopReason? CheckStop(World w, IReadOnlyList<GameEvent> stepEvents)
        {
            Creature hero = w.Hero;
            bool newWild = false;
            bool adjacent = false;
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature x = w.Creatures[i];
                if (x.Side != Side.Wild) continue;
                if (w.IsPartyVisible(x.Pos) && _seenWilds.Add(x.Id)) newWild = true; // 1: never seen during this automation
                if (x.Id == TargetId) continue;                                          // 2 never counts the Approach target
                if (Pos.Chebyshev(x.Pos, hero.Pos) == 1) adjacent = true;               // 2 (a state, not "visible")
            }
            if (newWild) return AutoStopReason.NewWildSeen;
            if (adjacent) return AutoStopReason.WildAdjacent;

            AutoStopReason? byEvent = null;
            for (int i = 0; i < stepEvents.Count; i++)
            {
                AutoStopReason? r = EventReason(w, stepEvents[i], stepEvents);
                if (r.HasValue && (!byEvent.HasValue || r.Value < byEvent.Value)) byEvent = r;
            }
            if (byEvent.HasValue) return byEvent;

            switch (Kind)
            {
                case CommandKind.Travel:
                    if (hero.Pos == Destination) return AutoStopReason.Arrived;
                    if (!AutoRules.CanTravelStep(w, Destination)) return AutoStopReason.NoStep; // 7
                    return null;
                case CommandKind.Approach:
                {
                    Creature target = AutoRules.ApproachTarget(w, TargetId);
                    if (target == null) return AutoStopReason.TargetLost;                         // A
                    if (Pos.Chebyshev(target.Pos, hero.Pos) == 1) return null;                    // the attack (next Continue)
                    if (!AutoRules.CanApproachStep(w, target)) return AutoStopReason.NoStep;      // 7
                    return null;
                }
                default:
                    if (AutoRules.AnyAwakeVisibleWild(w)) return AutoStopReason.AwakeWild;        // R-010 "깨어난 야생"
                    if (AllPartyFull(w)) return AutoStopReason.RestFull;
                    if (w.Now >= StartTime + GameTime.FromTurns(w.Content.Balance.Get("restMaxTurns"))) return AutoStopReason.RestLimit;
                    return null;
            }
        }

        /// <summary>Conditions 3–6 from one event.</summary>
        private static AutoStopReason? EventReason(World w, GameEvent e, IReadOnlyList<GameEvent> stepEvents)
        {
            switch (e.Kind)
            {
                case EventKind.HpChanged:
                    var hp = (HpChangedEvent)e;
                    return hp.Delta < 0 && IsPartyMember(w, hp.Id, stepEvents) ? AutoStopReason.PartyHurt : (AutoStopReason?)null;
                case EventKind.StatusApplied:
                    var st = (StatusAppliedEvent)e;
                    return IsBad(w, st.StatusId) && IsPartyMember(w, st.Id, stepEvents) ? AutoStopReason.PartyHurt : (AutoStopReason?)null;
                case EventKind.LightChanged:
                    var light = (LightChangedEvent)e;
                    return light.Crossed && light.Band != LightBand.Normal ? AutoStopReason.LightBand : (AutoStopReason?)null;
                case EventKind.LearnChoiceRequired:
                case EventKind.ItemChoiceRequired:
                case EventKind.Evolved:
                case EventKind.LeveledUp:
                    return AutoStopReason.GrowthOrChoice;
                case EventKind.CreatureFainted:
                    return ((CreatureFaintedEvent)e).Side == Side.Ally ? AutoStopReason.GrowthOrChoice : (AutoStopReason?)null;
                case EventKind.TrapRevealed:
                case EventKind.TrapTriggered:
                    return AutoStopReason.TrapEvent;
                default:
                    return null;
            }
        }

        private static bool IsBad(World w, string statusId) =>
            w.Content.TryGetStatus(statusId, out StatusDef def) && def.IsBad;

        /// <summary>Hero or ally now, or a party member that fainted in this step.</summary>
        private static bool IsPartyMember(World w, int id, IReadOnlyList<GameEvent> stepEvents)
        {
            Creature c = w.Get(id);
            if (c != null) return c.Side != Side.Wild;
            for (int i = 0; i < stepEvents.Count; i++)
            {
                if (stepEvents[i] is CreatureFaintedEvent f && f.Id == id) return f.Side != Side.Wild;
            }
            return false;
        }

        private static bool AllPartyFull(World w)
        {
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                if (party[i].Hp < party[i].MaxHp) return false;
            }
            return true;
        }
    }
}
