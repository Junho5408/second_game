using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Session
{
    // The command handlers owned by the session (IC-08 "명령 처리기 소유": P04 Move·Wait·Rest·Descend·Travel; 059 Approach — IC-19c).
    // Internal and stateless; one file because they are tiny (CODING_CONVENTION §1.1 applies to public types).

    /// <summary>Move(dir) — R-003.</summary>
    internal sealed class MoveHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => MovementRules.ValidateHeroMove(w, c.Dir);

        public void Execute(World w, Command c) => MovementRules.HeroMove(w, c.Dir);
    }

    /// <summary>Wait — 1.0 × multipliers.</summary>
    internal sealed class WaitHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => RejectReason.None;

        public void Execute(World w, Command c) => ActionClock.Wait(w, w.Hero);
    }

    /// <summary>Rest (R-010, SPIRITDEPTHS-055): rejected with EnemyInSight when (a) a wild in party vision is awake (its AI is not
    /// Sleeping — dazed / drowsy hunters count as awake) or (b) a wild in party vision stands next to the hero (asleep or not);
    /// one wait per step. The repetition and its end conditions are the session's automation (GameSession.Continue).</summary>
    internal sealed class RestHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) =>
            AutoRules.AnyAwakeVisibleWild(w) || AutoRules.AnyVisibleWildNextToHero(w) ? RejectReason.EnemyInSight : RejectReason.None;

        public void Execute(World w, Command c) => ActionClock.Wait(w, w.Hero);
    }

    /// <summary>Descend (R-019): only on the down stairs; time 0. Builds and enters the next floor.</summary>
    internal sealed class DescendHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c)
        {
            if (w.Floor == null) return RejectReason.NotOnStairs;
            Pos p = w.Hero.Pos;
            return w.Floor.Grid.InBounds(p) && w.Floor.Grid[p] == Tile.StairsDown ? RejectReason.None : RejectReason.NotOnStairs;
        }

        public void Execute(World w, Command c) => FloorTransition.Descend(w);
    }

    /// <summary>Travel(cell[, thenDescend]) (R-019, R-031 ②, F-023): start checks, then one step per call. The session repeats it
    /// (automation). A stairs click while the hero already stands on those down stairs is Descend at once (no automation).</summary>
    internal sealed class TravelHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c)
        {
            if (!c.Cell.HasValue) return RejectReason.NoPath;
            if (AutoRules.IsImmediateDescend(w, c)) return RejectReason.None;
            return AutoRules.ValidateTravel(w, c.Cell.Value);
        }

        public void Execute(World w, Command c)
        {
            if (AutoRules.IsImmediateDescend(w, c)) FloorTransition.Descend(w);
            else AutoRules.TravelStep(w, c.Cell.Value);
        }
    }

    /// <summary>
    /// Approach(wild) (R-031 ③, IC-19c 3). Start checks in this order: not a living wild in party vision → NoTarget; next to the hero
    /// → the Move attack path toward it (same events, time and reasons — icebound does not stop a basic attack, R-003), no
    /// automation; hero icebound → Icebound (only the first walking step is refused); no step toward the target's cell (Travel
    /// policy) → NoPath; the first step's Move check otherwise. Execute = the attack, or the first step (the session then repeats
    /// it as an automation).
    /// </summary>
    internal sealed class ApproachHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c)
        {
            Creature target = AutoRules.ApproachTarget(w, c.CreatureId);
            if (target == null) return RejectReason.NoTarget;
            if (AutoRules.NextToHero(w, target, out Dir d)) return MovementRules.ValidateHeroMove(w, d);
            if (MovementRules.IsIcebound(w.Hero)) return RejectReason.Icebound;
            StepDecision step = AutoRules.PlanApproach(w, target);
            if (step.Kind != StepKind.Step) return RejectReason.NoPath;
            return MovementRules.ValidateHeroMove(w, step.Dir);
        }

        public void Execute(World w, Command c)
        {
            Creature target = AutoRules.ApproachTarget(w, c.CreatureId);
            if (AutoRules.NextToHero(w, target, out Dir d)) MovementRules.HeroMove(w, d);
            else AutoRules.ApproachStep(w, target);
        }
    }

    /// <summary>Travel/Rest/Approach helpers shared by the handlers and the session's automation.</summary>
    internal static class AutoRules
    {
        /// <summary>Some wild in party vision is awake: its AI is not Sleeping (R-010 rest (a) and the "깨어난 야생" end).</summary>
        internal static bool AnyAwakeVisibleWild(World w)
        {
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && c.Ai != WildAiState.Sleeping && w.IsPartyVisible(c.Pos)) return true;
            }
            return false;
        }

        /// <summary>Some wild in party vision stands at distance 1 from the hero, asleep or not (R-010 rest (b)).</summary>
        internal static bool AnyVisibleWildNextToHero(World w)
        {
            Pos hero = w.Hero.Pos;
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && Pos.Chebyshev(c.Pos, hero) == 1 && w.IsPartyVisible(c.Pos)) return true;
            }
            return false;
        }

        /// <summary>The session starts an automation for this accepted command: Rest; Travel unless it is an immediate descend;
        /// Approach unless the target is already next to the hero (then it is one attack).</summary>
        internal static bool StartsAutomation(World w, Command c)
        {
            switch (c.Kind)
            {
                case CommandKind.Rest: return true;
                case CommandKind.Travel: return !IsImmediateDescend(w, c);
                case CommandKind.Approach: return !NextToHero(w, ApproachTarget(w, c.CreatureId), out _);
                default: return false;
            }
        }

        /// <summary>A stairs click while the hero stands on that cell and it is the down stairs (R-031 ② "이미 계단 위").</summary>
        internal static bool IsImmediateDescend(World w, Command c) =>
            c.Kind == CommandKind.Travel && c.ThenDescend && c.Cell.HasValue && w.Hero.Pos == c.Cell.Value && OnDownStairs(w, c.Cell.Value);

        internal static bool OnDownStairs(World w, Pos p) =>
            w.Floor != null && w.Floor.Grid.InBounds(p) && w.Floor.Grid[p] == Tile.StairsDown;

        /// <summary>The Approach target while it is a living wild in party vision on this floor; otherwise null (NoTarget at the
        /// start, condition A "대상 놓침" afterwards).</summary>
        internal static Creature ApproachTarget(World w, int id)
        {
            Creature c = w.Get(id);
            if (c == null || c.Side != Side.Wild || c.Hp <= 0) return null;
            return w.IsPartyVisible(c.Pos) ? c : null;
        }

        /// <summary><paramref name="target"/> is at distance 1 from the hero; <paramref name="d"/> = the direction to it.</summary>
        internal static bool NextToHero(World w, Creature target, out Dir d)
        {
            d = Dir.N;
            if (target == null) return false;
            Pos hero = w.Hero.Pos;
            return Pos.Chebyshev(hero, target.Pos) == 1 && Dirs.TryBetween(hero, target.Pos, out d);
        }

        /// <summary>One "한 칸 다가가기" toward the target's current cell with the Travel policy (R-031 ③ "걸음", R-019).</summary>
        internal static StepDecision PlanApproach(World w, Creature target) =>
            MovementRules.Approach(w, w.Hero, target.Pos, MovePolicy.ForTravel(w, target.Pos));

        /// <summary>A next Approach step exists and passes the Move check (false → F-023 condition 7).</summary>
        internal static bool CanApproachStep(World w, Creature target)
        {
            StepDecision d = PlanApproach(w, target);
            return d.Kind == StepKind.Step && MovementRules.ValidateHeroMove(w, d.Dir) == RejectReason.None;
        }

        /// <summary>One Approach step = the hero's Move toward the target's cell (no pick-up — R-031 ③).</summary>
        internal static void ApproachStep(World w, Creature target)
        {
            StepDecision d = PlanApproach(w, target);
            if (d.Kind != StepKind.Step) throw new System.InvalidOperationException("no Approach step toward #" + target.Id);
            MovementRules.HeroMove(w, d.Dir);
        }

        /// <summary>Some wild (boss and summons included) stands in party vision.</summary>
        internal static bool AnyVisibleWild(World w)
        {
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && w.IsPartyVisible(c.Pos)) return true;
            }
            return false;
        }

        /// <summary>R-019: destination outside / impassable / not remembered / the hero's own cell / no first step → NoPath
        /// (the path avoids revealed traps and unused springs other than the destination — <see cref="MovePolicy.ForTravel"/>,
        /// so a destination reachable only over a spring is NoPath); the first step's Move check (Icebound, icebound ally →
        /// Blocked) otherwise.</summary>
        internal static RejectReason ValidateTravel(World w, Pos dest)
        {
            if (w.Floor == null) return RejectReason.NoPath;
            TileGrid g = w.Floor.Grid;
            if (!g.InBounds(dest) || !Tiles.Passable(g[dest]) || !w.IsRemembered(dest)) return RejectReason.NoPath;
            if (w.Hero.Pos == dest) return RejectReason.NoPath;
            StepDecision d = Plan(w, dest);
            if (d.Kind != StepKind.Step) return RejectReason.NoPath;
            return MovementRules.ValidateHeroMove(w, d.Dir);
        }

        /// <summary>A next Travel step exists and passes the Move check (false → F-023 stop condition 7, e.g. the rest of the
        /// way runs only over a visible wild or an unused spring that is not the destination).</summary>
        internal static bool CanTravelStep(World w, Pos dest)
        {
            StepDecision d = Plan(w, dest);
            return d.Kind == StepKind.Step && MovementRules.ValidateHeroMove(w, d.Dir) == RejectReason.None;
        }

        /// <summary>One Travel step = the hero's Move toward the destination (swaps with allies on the way).</summary>
        internal static void TravelStep(World w, Pos dest)
        {
            StepDecision d = Plan(w, dest);
            if (d.Kind != StepKind.Step) throw new System.InvalidOperationException("no Travel step toward " + dest);
            MovementRules.HeroMove(w, d.Dir);
        }

        private static StepDecision Plan(World w, Pos dest) =>
            MovementRules.Approach(w, w.Hero, dest, MovePolicy.ForTravel(w, dest));
    }
}
