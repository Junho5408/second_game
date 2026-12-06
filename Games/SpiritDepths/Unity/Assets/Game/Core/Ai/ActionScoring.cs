using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// R-018 action choice for allies and wilds (IC-11). Integer scores × 100:
    /// <list type="bullet">
    /// <item>damage move (power &gt; 0): P × E × S / 100 (= P × E × S / 10000 × 100) — E = element multiplier against the target,
    /// S = <see cref="HitRules.Stab"/>; drain (<c>"drain"</c> effect, warmth_steal) × 12 / 10; burst and beam × the number of
    /// hostiles the move would hit. One floor at the end (AD-15).</item>
    /// <item>status-only move (power 0 with a bad <c>"status"</c> effect): 800 when the target does not have that status and is
    /// not immune to it (<see cref="IStatusRules.IsImmune"/>), else 0.</item>
    /// <item>anything else (self, ally, summon, power 0 without a bad status effect): 0.</item>
    /// </list>
    /// A move is a candidate only if it is in the user's own slots (QA 007 O-3 — <see cref="MoveUse.ValidateMove"/> does not
    /// check that the user knows the move), passes <see cref="MoveUse.ValidateMove"/> from the current cell (ready, shape and
    /// range) and would hit the target (the target is in <see cref="MoveUse.Targets"/>); the basic attack only when the target
    /// is adjacent. Score 0 is never a candidate. Ties: lower slot first, then the basic attack (strict &gt; keeps the earlier).
    /// </summary>
    public static class ActionScoring
    {
        /// <summary>R-018 "상태 전용 기술 … 8" (× 100).</summary>
        private const int StatusOnlyScoreX100 = 800;

        /// <summary>R-018 "흡수 … 피해 점수 × 1.2" = × 12 / 10.</summary>
        private const int DrainNumerator = 12;

        private const int DrainDenominator = 10;

        /// <summary>P × E × S / 10000 × 100 = P × E × S / 100.</summary>
        private const int ScoreDivisor = 100;

        private const string StatusEffect = "status";
        private const string DrainEffect = "drain";

        /// <summary>
        /// Score × 100 of <paramref name="move"/> against <paramref name="target"/> from the user's current cell (class summary).
        /// Does not check readiness or range — <see cref="Choose"/> does. Burst/beam count the hostiles hit when aimed at the
        /// target (burst: around the user).
        /// </summary>
        public static int ScoreX100(World w, Creature user, MoveDef move, Creature target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (move == null) throw new ArgumentNullException(nameof(move));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (move.Shape == MoveShape.Self || move.Shape == MoveShape.Ally || move.Shape == MoveShape.Summon) return 0;
            if (move.Power > 0)
            {
                long num = (long)move.Power * w.Content.Elements.Multiplier(move.ElementId, target.ElementId) * HitRules.Stab(w, user, move);
                long den = ScoreDivisor;
                if (HasEffect(move, DrainEffect))
                {
                    num *= DrainNumerator;
                    den *= DrainDenominator;
                }
                if (move.Shape == MoveShape.Burst || move.Shape == MoveShape.Beam)
                {
                    num *= MoveUse.Targets(w, user, move, CellFor(move, target)).Count;
                }
                return checked((int)(num / den));
            }
            string statusId = BadStatusOf(w, move);
            if (statusId == null) return 0;
            if (target.HasStatus(statusId) || w.Rules.Status.IsImmune(w, target, statusId)) return 0;
            return StatusOnlyScoreX100;
        }

        /// <summary>
        /// The best candidate against <paramref name="target"/> (class summary); no candidate → HasAction false.
        /// </summary>
        public static ActionChoice Choose(World w, Creature user, Creature target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (target == null) throw new ArgumentNullException(nameof(target));
            string bestId = null;
            Pos? bestCell = null;
            int bestScore = 0;
            IReadOnlyList<string> slots = user.MoveSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                string id = slots[i];
                if (id == null) continue;
                MoveDef move = w.Content.Move(id);
                if (move.IsBump || !IsAttackShape(move.Shape)) continue;
                Pos? cell = CellFor(move, target);
                if (!Hits(w, user, move, cell, target)) continue;
                int score = ScoreX100(w, user, move, target);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestId = move.Id;
                    bestCell = cell;
                }
            }
            if (Pos.Chebyshev(user.Pos, target.Pos) == 1 && MoveShapes.Hostile(user, target))
            {
                MoveDef bump = w.Content.Move(MoveDef.BumpId);
                int score = ScoreX100(w, user, bump, target);
                if (score > bestScore)
                {
                    bestId = bump.Id;
                    bestCell = target.Pos;
                }
            }
            return bestId == null ? ActionChoice.None : new ActionChoice(bestId, bestCell);
        }

        // =====================================================================================
        // internal (brains)
        // =====================================================================================

        /// <summary>Whether the user can hit <paramref name="target"/> without moving with a known move or the basic attack
        /// (R-016 기다려 candidates — reachability, whatever the score).</summary>
        internal static bool CanReach(World w, Creature user, Creature target)
        {
            if (Pos.Chebyshev(user.Pos, target.Pos) == 1 && MoveShapes.Hostile(user, target)) return true;
            IReadOnlyList<string> slots = user.MoveSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                MoveDef move = w.Content.Move(slots[i]);
                if (move.IsBump || !IsAttackShape(move.Shape)) continue;
                if (Hits(w, user, move, CellFor(move, target), target)) return true;
            }
            return false;
        }

        /// <summary>Uses the choice: the basic attack through <see cref="ICombatRules.Bump"/>, a move through
        /// <see cref="MoveUse.Execute"/>. Both spend the action time.</summary>
        internal static void Perform(World w, Creature user, Creature target, ActionChoice choice)
        {
            if (string.Equals(choice.MoveId, MoveDef.BumpId, StringComparison.Ordinal)) w.Rules.Combat.Bump(w, user, target);
            else MoveUse.Execute(w, user, choice.MoveId, choice.TargetCell);
        }

        /// <summary>Aim cell: melee/bolt/beam → the target's cell; burst/self/summon → null.</summary>
        internal static Pos? CellFor(MoveDef move, Creature target)
        {
            switch (move.Shape)
            {
                case MoveShape.Melee:
                case MoveShape.Bolt:
                case MoveShape.Beam:
                case MoveShape.Ally:
                    return target.Pos;
                default:
                    return null;
            }
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private static bool IsAttackShape(MoveShape s) =>
            s == MoveShape.Melee || s == MoveShape.Bolt || s == MoveShape.Beam || s == MoveShape.Burst;

        /// <summary>Ready, shape/range valid (<see cref="MoveUse.ValidateMove"/>) and the target among the move's targets.</summary>
        private static bool Hits(World w, Creature user, MoveDef move, Pos? cell, Creature target)
        {
            if (MoveUse.ValidateMove(w, user, move.Id, cell) != RejectReason.None) return false;
            IReadOnlyList<Creature> targets = MoveUse.Targets(w, user, move, cell);
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] == target) return true;
            }
            return false;
        }

        private static bool HasEffect(MoveDef move, string type)
        {
            for (int i = 0; i < move.Effects.Count; i++)
            {
                if (string.Equals(move.Effects[i].Type, type, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>The first "status" effect that applies a bad status; none → null.</summary>
        private static string BadStatusOf(World w, MoveDef move)
        {
            for (int i = 0; i < move.Effects.Count; i++)
            {
                MoveEffectDef fx = move.Effects[i];
                if (!string.Equals(fx.Type, StatusEffect, StringComparison.Ordinal) || fx.StatusId == null) continue;
                if (w.Content.Status(fx.StatusId).IsBad) return fx.StatusId;
            }
            return null;
        }
    }
}
