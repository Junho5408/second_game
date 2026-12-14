using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Buffer drops and hold-walk stops decided from a step result (F-027 2·3, IC-21d). Runtime judgement with the same meaning as the
    /// Core auto-stop conditions (F-023 1–6) — it never changes a result.
    /// </summary>
    public static class StepAlerts
    {
        /// <summary>The wild creatures the party sees in <paramref name="w"/> (ids).</summary>
        public static HashSet<int> VisibleWilds(World w)
        {
            var set = new HashSet<int>();
            if (w?.Floor == null) return set;
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && c.Hp > 0 && w.IsPartyVisible(c.Pos)) set.Add(c.Id);
            }
            return set;
        }

        /// <summary>
        /// F-027 2 drop: ① a wild the party did not see before the step now in party vision · ⑤ LearnChoiceRequired,
        /// ItemChoiceRequired, Evolved, LeveledUp, an ally fainted · ⑥ TrapRevealed / TrapTriggered → true. ②③④ only → false. Floor
        /// arrival, run end and choices are dropped by the router itself.
        /// </summary>
        public static bool DiscardsBuffer(StepResult r, IReadOnlyCollection<int> wildsVisibleBefore, World after)
        {
            if (r == null) return false;
            if (NewWildSeen(wildsVisibleBefore, after)) return true;
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (IsGrowthOrTrap(r.Events[i])) return true;
            }
            return false;
        }

        /// <summary>
        /// F-027 3 "반복이 멈추는 때" decided by the step: rejected (any reason), the hero's cell unchanged, stop events ①–⑥, the hero
        /// stepped onto down stairs, floor arrival, run end.
        /// </summary>
        public static bool StopsHoldWalk(StepResult r, IReadOnlyCollection<int> wildsVisibleBefore, World after, Pos heroBefore)
        {
            if (r == null) return true;
            if (!r.Accepted) return true;
            Creature hero = after?.Hero;
            if (hero == null || hero.Pos == heroBefore) return true;
            if (NewWildSeen(wildsVisibleBefore, after)) return true;
            for (int i = 0; i < after.Creatures.Count; i++)
            {
                Creature c = after.Creatures[i];
                if (c.Side == Side.Wild && c.Hp > 0 && Pos.Chebyshev(c.Pos, hero.Pos) == 1) return true;   // ②
            }
            for (int i = 0; i < r.Events.Count; i++)
            {
                GameEvent e = r.Events[i];
                if (IsGrowthOrTrap(e)) return true;   // ⑤ ⑥
                switch (e)
                {
                    case HpChangedEvent hp when hp.Delta < 0 && IsParty(after, hp.Id, r):   // ③
                        return true;
                    case StatusAppliedEvent st when IsBad(after, st.StatusId) && IsParty(after, st.Id, r):   // ③
                        return true;
                    case LightChangedEvent light when light.Crossed && light.Band != LightBand.Normal:   // ④
                        return true;
                    case CommandRejectedEvent _:   // e.g. a pick-up refused (BagFull)
                        return true;
                }
                if (e.Kind == EventKind.FloorEntered || e.Kind == EventKind.RunEnded) return true;
            }
            return InputMapper.OnStairs(after, hero.Pos);
        }

        /// <summary>F-027 3 / AC-08: a wild the party sees stands on the hero's cell + <paramref name="d"/>.</summary>
        public static bool WildAhead(World w, Dir d)
        {
            Creature hero = w?.Hero;
            if (hero == null || w.Floor == null) return false;
            Pos next = hero.Pos.Step(d);
            if (!w.Floor.Grid.InBounds(next) || !w.IsPartyVisible(next)) return false;
            Creature c = w.CreatureAt(next);
            return c != null && c.Side == Side.Wild && c.Hp > 0;
        }

        private static bool NewWildSeen(IReadOnlyCollection<int> before, World after)
        {
            if (after?.Floor == null) return false;
            HashSet<int> now = VisibleWilds(after);
            foreach (int id in now)
            {
                if (before == null || !Contains(before, id)) return true;
            }
            return false;
        }

        private static bool Contains(IReadOnlyCollection<int> set, int id)
        {
            if (set is HashSet<int> h) return h.Contains(id);
            foreach (int x in set)
            {
                if (x == id) return true;
            }
            return false;
        }

        private static bool IsGrowthOrTrap(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.LearnChoiceRequired:
                case EventKind.ItemChoiceRequired:
                case EventKind.Evolved:
                case EventKind.LeveledUp:
                case EventKind.TrapRevealed:
                case EventKind.TrapTriggered:
                    return true;
                case EventKind.CreatureFainted:
                    return ((CreatureFaintedEvent)e).Side == Side.Ally;
                default:
                    return false;
            }
        }

        private static bool IsBad(World w, string statusId) =>
            w?.Content != null && statusId != null && w.Content.TryGetStatus(statusId, out StatusDef def) && def.IsBad;

        private static bool IsParty(World w, int id, StepResult r)
        {
            Creature c = w?.Get(id);
            if (c != null) return c.Side != Side.Wild;
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is CreatureFaintedEvent f && f.Id == id) return f.Side != Side.Wild;
            }
            return false;
        }
    }
}
