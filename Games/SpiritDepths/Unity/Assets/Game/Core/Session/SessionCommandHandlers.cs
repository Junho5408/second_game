using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Session
{
    // The five command handlers owned by the session (IC-08 "명령 처리기 소유": P04 Move·Wait·Rest·Descend·Travel).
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

    /// <summary>Rest (R-010): rejected with EnemyInSight while a wild is in party vision; one wait per step. The repetition and
    /// its end conditions are the session's automation (GameSession.Continue).</summary>
    internal sealed class RestHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) =>
            AutoRules.AnyVisibleWild(w) ? RejectReason.EnemyInSight : RejectReason.None;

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

    /// <summary>Travel(cell) (R-019, F-023): start checks, then one step per call. The session repeats it (automation).</summary>
    internal sealed class TravelHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c)
        {
            if (!c.Cell.HasValue) return RejectReason.NoPath;
            return AutoRules.ValidateTravel(w, c.Cell.Value);
        }

        public void Execute(World w, Command c) => AutoRules.TravelStep(w, c.Cell.Value);
    }

    /// <summary>Travel/Rest helpers shared by the handlers and the session's automation.</summary>
    internal static class AutoRules
    {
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
