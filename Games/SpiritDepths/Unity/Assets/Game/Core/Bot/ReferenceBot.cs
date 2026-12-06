using System;
using System.Collections.Generic;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Bot
{
    /// <summary>
    /// The reference bot of CONTENT §13.2 (IC-16, F-025): the first rule that applies gives the command. Deterministic — it
    /// reads only the world (and, for the knot rule, the session's last result); its only memory is the floor arrival time,
    /// which the world already keeps (<see cref="FloorState.ArrivalTime"/>), so nothing needs saving. Every command it returns
    /// passes its handler's <c>Validate</c> at the time of the decision (a rule whose command would be rejected is skipped);
    /// when nothing applies it waits.
    /// <list type="number">
    /// <item>0. Item choice pending → the first candidate (party order: the hero for tempering; bag order for appraisal).</item>
    /// <item>1. Learn choice pending → replace the lowest "bot score" slot (first such slot) when the new move scores higher,
    /// else skip. Bot score × 100 = power × S (S = balance.stabPct when the move's element is the learner's, else 100) for a
    /// damage move; 800 for any move without power (status, self, ally).</item>
    /// <item>Party mode is always 싸워: SetPartyMode(Fight) (time 0) whenever there is an ally and the mode is something else
    /// (without allies the mode has no effect, so F-025 AC-04's first command is the Travel itself).</item>
    /// <item>2. hp% ≤ 35: drink an identified healing dew; none and no wild in sight → rest (spring rule).</item>
    /// <item>3. light ≤ balance.lightDim: eat a small glow fruit, else a glow fruit.</item>
    /// <item>4. Drink an identified sturdy dew; read an identified tempering charm.</item>
    /// <item>Knots (§13.2 note): the hero wears none → equip the first knot in the bag; a knot of another kind picked up in the
    /// last step → equip it (never the same kind, R-022; an old knot that went back to the bag is not re-equipped).</item>
    /// <item>5. A wild in sight: ribbon (one in the bag, fewer than 2 allies, an adjacent recruitable wild with hp% ≤ 40 —
    /// the lowest hp% first); otherwise the nearest visible wild (distance → hp% → Id) gets the R-018 choice
    /// (<see cref="ActionScoring.Choose"/>; the basic attack is a Move into it), or one step toward it (Travel policy), or a wait.</item>
    /// <item>6. No wild in sight: an unidentified dew/charm (bag order) is used when hp% &gt; 60; hp% &lt; 70 → rest (spring rule).</item>
    /// <item>7. A visible item pile whose top kind fits the bag: pick it up when standing on it, else Travel there (nearest by
    /// Travel distance, ties (y, x)).</item>
    /// <item>8. Travel to the nearest remembered cell touching an unremembered one (Travel distance, ties (y, x)); none, or
    /// 500 turns after the floor arrival → Travel to the down stairs (if remembered) and Descend on them.</item>
    /// </list>
    /// <para>Spring rule (쉬기 대신 샘, F-025 AC-04): when rule 2 or 6 rests and the floor has a remembered unused spring,
    /// Travel to it instead (rejected → rest). "Travel distance" = steps over cells Travel may use (passable, remembered or
    /// visible, no revealed trap, no unused spring, no visible wild) — the bot's reading of §13.2 "걸음 거리" for cells it can
    /// actually Travel to.</para>
    /// </summary>
    public sealed class ReferenceBot
    {
        /// <summary>§13.2 rule 2 "hp% ≤ 35".</summary>
        private const int HealHpPct = 35;

        /// <summary>§13.2 rule 5 "hp% ≤ 40".</summary>
        private const int RibbonHpPct = 40;

        /// <summary>§13.2 rule 6 "hp% &gt; 60".</summary>
        private const int TryUnknownAboveHpPct = 60;

        /// <summary>§13.2 rule 6 "hp% &lt; 70".</summary>
        private const int RestBelowHpPct = 70;

        /// <summary>§13.2 rule 8 "층 도착 후 500턴".</summary>
        private const int FloorTurnLimit = 500;

        /// <summary>§13.2 rule 1: "상태·자신·아군 기술은 8" (× 100).</summary>
        private const int NonDamageScoreX100 = 800;

        private const int PercentBase = 100;

        private const string HealDew = "dew_heal";
        private const string SturdyDew = "dew_sturdy";
        private const string TemperCharm = "charm_temper";
        private const string SmallFruit = "small_glow_fruit";
        private const string Fruit = "glow_fruit";
        private const string Ribbon = "bond_ribbon";

        // Scratch BFS buffer (not decision state: rebuilt from the world on every use).
        private DistanceField _field;

        /// <summary>
        /// The command for session <paramref name="s"/> now (class summary). The run has ended or there is no hero →
        /// <see cref="InvalidOperationException"/>. Does not change the session.
        /// </summary>
        public Command Decide(GameSession s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            World w = s.World;
            if (w.Run.Ended) throw new InvalidOperationException("the run has ended");
            Creature hero = w.Hero ?? throw new InvalidOperationException("no hero");

            // 0. item choice
            ItemChoice choice = w.Pending.Item;
            if (choice != null && choice.Candidates.Count > 0) return Command.ChooseItemTarget(choice.Candidates[0]);
            // 1. learn choice
            LearnRequest learn = w.Pending.CurrentLearn;
            if (learn != null) return LearnDecision(w, learn);

            Command c;
            if (w.Allies.Count > 0 && w.Party.Mode != PartyMode.Fight && (c = Valid(w, Command.SetPartyMode(PartyMode.Fight))) != null) return c;

            int hpPct = Targeting.HpPct(hero);
            List<Creature> wilds = w.Floor != null ? Targeting.VisibleWilds(w) : new List<Creature>();
            bool enemy = wilds.Count > 0;

            // 2. low HP
            if (hpPct <= HealHpPct)
            {
                if ((c = UseIdentified(w, HealDew)) != null) return c;
                if (!enemy && (c = RestOrSpring(w)) != null) return c;
            }
            // 3. light
            if (w.Light <= w.Content.Balance.Get("lightDim"))
            {
                if ((c = Valid(w, UseFirst(w, SmallFruit))) != null) return c;
                if ((c = Valid(w, UseFirst(w, Fruit))) != null) return c;
            }
            // 4. growth items
            if ((c = UseIdentified(w, SturdyDew)) != null) return c;
            if ((c = UseIdentified(w, TemperCharm)) != null) return c;
            // knots
            if ((c = KnotDecision(s, w, hero)) != null) return c;
            // 5. fight
            if (enemy && (c = FightDecision(w, hero, wilds)) != null) return c;
            // 6. no wild in sight
            if (!enemy)
            {
                if (hpPct > TryUnknownAboveHpPct && (c = Valid(w, UseFirstUnidentified(w))) != null) return c;
                if (hpPct < RestBelowHpPct && (c = RestOrSpring(w)) != null) return c;
            }
            if (w.Floor == null) return Command.Wait();
            DistanceField field = TravelDistances(w, hero);
            // 7. visible items
            if ((c = ItemDecision(w, hero, field)) != null) return c;
            // 8. explore / stairs
            if ((c = ExploreDecision(w, hero, field)) != null) return c;
            return Command.Wait();
        }

        /// <summary>§13.2 rule 1 bot score × 100 of <paramref name="moveId"/> for <paramref name="learner"/>: power × S (stab% or
        /// 100); a status (power 0), Self or Ally move scores 8 (= 800).</summary>
        internal static int BotScoreX100(World w, Creature learner, string moveId)
        {
            MoveDef m = w.Content.Move(moveId);
            if (m.Power <= 0 || m.Shape == MoveShape.Self || m.Shape == MoveShape.Ally) return NonDamageScoreX100;
            int s = string.Equals(m.ElementId, learner.ElementId, StringComparison.Ordinal) ? w.Content.Balance.Get("stabPct") : PercentBase;
            return m.Power * s;
        }

        // =====================================================================================
        // rules
        // =====================================================================================

        private static Command LearnDecision(World w, LearnRequest learn)
        {
            Creature m = w.Get(learn.MemberId);
            if (m == null) return Command.LearnChoice(learn.MemberId, Command.LearnSkip);
            int worstSlot = 0;
            int worst = int.MaxValue;
            for (int i = 0; i < m.MoveSlots.Count; i++)
            {
                string id = m.MoveSlots[i];
                int score = id == null ? -1 : BotScoreX100(w, m, id);
                if (score < worst)
                {
                    worst = score;
                    worstSlot = i + 1;
                }
            }
            bool take = worstSlot > 0 && BotScoreX100(w, m, learn.MoveId) > worst;
            return Command.LearnChoice(m.Id, take ? worstSlot : Command.LearnSkip);
        }

        private static Command KnotDecision(GameSession s, World w, Creature hero)
        {
            if (hero.KnotId == null)
            {
                for (int i = 0; i < Bag.Slots; i++)
                {
                    ItemStack st = w.Bag[i];
                    if (st != null && w.Content.Item(st.ItemId).Category == ItemCategory.Knot)
                    {
                        Command c = Valid(w, Command.Equip(i, hero.Id));
                        if (c != null) return c;
                    }
                }
                return null;
            }
            StepResult last = s.LastResult;
            if (last == null) return null;
            for (int i = 0; i < last.Events.Count; i++)
            {
                if (!(last.Events[i] is ItemPickedUpEvent p)) continue;
                if (!w.Content.TryGetItem(p.ItemId, out ItemDef def) || def.Category != ItemCategory.Knot) continue;
                if (string.Equals(p.ItemId, hero.KnotId, StringComparison.Ordinal)) continue;
                int slot = FirstSlot(w, p.ItemId);
                if (slot >= 0) return Valid(w, Command.Equip(slot, hero.Id));
            }
            return null;
        }

        private static Command FightDecision(World w, Creature hero, List<Creature> wilds)
        {
            var order = new List<Creature>(wilds);
            Targeting.SortWilds(hero, order);
            int ribbon = FirstSlot(w, Ribbon);
            if (ribbon >= 0 && w.Allies.Count < RecruitRules.MaxAllies)
            {
                for (int i = 0; i < order.Count; i++)
                {
                    Creature c = order[i];
                    if (Pos.Chebyshev(hero.Pos, c.Pos) != 1 || !RecruitRules.IsRecruitable(c) || Targeting.HpPct(c) > RibbonHpPct) continue;
                    Command give = Valid(w, Command.UseItem(ribbon, TargetRef.Creature(c.Id)));
                    if (give != null) return give;
                }
            }
            // Nearest: distance first; equal distance → lower hp% → creation order (the F-022 order).
            Creature target = order[0];
            ActionChoice act = ActionScoring.Choose(w, hero, target);
            if (act.HasAction)
            {
                Command cmd = null;
                if (string.Equals(act.MoveId, MoveDef.BumpId, StringComparison.Ordinal))
                {
                    if (Dirs.TryBetween(hero.Pos, target.Pos, out Dir d)) cmd = Command.Move(d);
                }
                else
                {
                    for (int i = 0; i < hero.MoveSlots.Count; i++)
                    {
                        if (string.Equals(hero.MoveSlots[i], act.MoveId, StringComparison.Ordinal))
                        {
                            cmd = Command.UseMove(i + 1, act.TargetCell);
                            break;
                        }
                    }
                }
                if ((cmd = Valid(w, cmd)) != null) return cmd;
            }
            StepDecision step = MovementRules.Approach(w, hero, target.Pos, MovePolicy.ForTravel(w, target.Pos));
            if (step.Kind == StepKind.Step)
            {
                Command move = Valid(w, Command.Move(step.Dir));
                if (move != null) return move;
            }
            return Valid(w, Command.Wait());
        }

        private Command ItemDecision(World w, Creature hero, DistanceField field)
        {
            IReadOnlyList<ItemPile> piles = w.Floor.Piles;
            ItemPile best = null;
            int bestDist = DistanceField.Unreachable;
            for (int i = 0; i < piles.Count; i++)
            {
                ItemPile p = piles[i];
                ItemStack top = p.Top;
                if (top == null || !w.IsPartyVisible(p.Cell)) continue;
                if (w.Bag.CanAccept(top.ItemId, 1, w.Content.Item(top.ItemId).StackMax) == 0) continue; // 가방 가득 → 무시
                int d = p.Cell == hero.Pos ? 0 : field[p.Cell];
                if (d == DistanceField.Unreachable) continue;
                if (best == null || d < bestDist || (d == bestDist && Pos.CompareYX(p.Cell, best.Cell) < 0))
                {
                    best = p;
                    bestDist = d;
                }
            }
            if (best == null) return null;
            return best.Cell == hero.Pos ? Valid(w, Command.PickUp()) : Valid(w, Command.Travel(best.Cell));
        }

        private Command ExploreDecision(World w, Creature hero, DistanceField field)
        {
            FloorState f = w.Floor;
            TileGrid g = f.Grid;
            Pos? frontier = null;
            int bestDist = DistanceField.Unreachable;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    int d = field[p];
                    if (d == DistanceField.Unreachable || d == 0 || d >= bestDist) continue;
                    if (!w.IsRemembered(p) || !TouchesUnremembered(w, g, p)) continue;
                    frontier = p; // (y, x) scan order keeps the smallest (y, x) among equal distances
                    bestDist = d;
                }
            }
            bool late = w.Now - f.ArrivalTime >= GameTime.FromTurns(FloorTurnLimit);
            if (!frontier.HasValue || late)
            {
                Pos? stairs = f.StairsDown;
                if (stairs.HasValue)
                {
                    if (stairs.Value == hero.Pos)
                    {
                        Command down = Valid(w, Command.Descend());
                        if (down != null) return down;
                    }
                    else if (w.IsRemembered(stairs.Value))
                    {
                        Command go = Valid(w, Command.Travel(stairs.Value));
                        if (go != null) return go;
                    }
                }
            }
            return frontier.HasValue ? Valid(w, Command.Travel(frontier.Value)) : null;
        }

        // =====================================================================================
        // helpers
        // =====================================================================================

        /// <summary>Rest — or, with a remembered unused spring on this floor, Travel to it (rejected → rest).</summary>
        private static Command RestOrSpring(World w)
        {
            FloorState f = w.Floor;
            if (f != null)
            {
                TileGrid g = f.Grid;
                for (int y = 0; y < g.Height; y++)
                {
                    for (int x = 0; x < g.Width; x++)
                    {
                        var p = new Pos(x, y);
                        if (g[p] != Tile.Spring || !w.IsRemembered(p)) continue;
                        Command go = Valid(w, Command.Travel(p));
                        if (go != null) return go;
                    }
                }
            }
            return Valid(w, Command.Rest());
        }

        /// <summary>Distances from the hero over cells Travel may use (class summary).</summary>
        private DistanceField TravelDistances(World w, Creature hero)
        {
            TileGrid g = w.Floor.Grid;
            if (_field == null || _field.Width != g.Width || _field.Height != g.Height) _field = new DistanceField(g.Width, g.Height);
            _field.Compute(hero.Pos, p => TravelPassable(w, g, p));
            return _field;
        }

        private static bool TravelPassable(World w, TileGrid g, Pos p)
        {
            if (!g.InBounds(p)) return false;
            Tile t = g[p];
            if (!Tiles.Passable(t) || t == Tile.Spring) return false;
            bool visible = w.IsPartyVisible(p);
            if (!visible && !w.IsRemembered(p)) return false;
            TrapState trap = w.Floor.TrapAt(p);
            if (trap != null && !trap.Hidden) return false;
            Creature c = w.CreatureAt(p);
            return c == null || c.Side != Side.Wild || !visible;
        }

        private static bool TouchesUnremembered(World w, TileGrid g, Pos p)
        {
            IReadOnlyList<Dir> dirs = Dirs.All;
            for (int i = 0; i < dirs.Count; i++)
            {
                Pos n = p.Step(dirs[i]);
                if (g.InBounds(n) && !w.IsRemembered(n)) return true;
            }
            return false;
        }

        private static Command UseIdentified(World w, string itemId)
        {
            if (!w.Identify.IsIdentified(itemId)) return null;
            return Valid(w, UseFirst(w, itemId));
        }

        private static Command UseFirst(World w, string itemId)
        {
            int slot = FirstSlot(w, itemId);
            return slot < 0 ? null : Command.UseItem(slot);
        }

        /// <summary>The first unidentified dew or charm kind in bag order (§13.2 rule 6): a dew is drunk by the hero, a charm read.</summary>
        private static Command UseFirstUnidentified(World w)
        {
            for (int i = 0; i < Bag.Slots; i++)
            {
                ItemStack st = w.Bag[i];
                if (st == null) continue;
                ItemDef def = w.Content.Item(st.ItemId);
                if (!def.Unidentified || w.Identify.IsIdentified(def.Id)) continue;
                if (def.Category == ItemCategory.Dew || def.Category == ItemCategory.Charm) return Command.UseItem(i);
            }
            return null;
        }

        private static int FirstSlot(World w, string itemId)
        {
            for (int i = 0; i < Bag.Slots; i++)
            {
                ItemStack st = w.Bag[i];
                if (st != null && string.Equals(st.ItemId, itemId, StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        /// <summary><paramref name="c"/> when its handler accepts it now (Validate never changes state); otherwise null.</summary>
        private static Command Valid(World w, Command c)
        {
            if (c == null) return null;
            if (!w.Rules.CommandHandlers.TryGetValue(c.Kind, out ICommandHandler h)) return null;
            return h.Validate(w, c) == RejectReason.None ? c : null;
        }
    }
}
