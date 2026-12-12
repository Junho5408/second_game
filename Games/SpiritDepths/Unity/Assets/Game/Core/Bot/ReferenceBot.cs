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
    /// The reference bot of CONTENT §13.2 (IC-16, F-025): the first rule that applies gives the command. Deterministic — a
    /// function of the saved world only (review 013 R-2): its only memory is the floor arrival time together with the current
    /// time (time on the floor = <see cref="World.Now"/> − <see cref="FloorState.ArrivalTime"/>), both of which the world
    /// already keeps and saves, so nothing needs saving and a loaded run decides exactly like the unsaved one. Every command
    /// it returns passes its handler's <c>Validate</c> at the time of the decision (a rule whose command would be rejected is
    /// skipped).
    /// <list type="number">
    /// <item>0. Item choice pending → the first candidate (party order: the hero for tempering; bag order for appraisal).</item>
    /// <item>1. Learn choice pending → replace the lowest "bot score" slot (first such slot) when the new move scores higher,
    /// else skip. Bot score × 100 = power × S (S = balance.stabPct when the move's element is the learner's, else 100) for a
    /// damage move; 800 for any move without power (status, self, ally).</item>
    /// <item>Party mode is always 싸워: SetPartyMode(Fight) (time 0) whenever there is an ally and the mode is something else
    /// (without allies the mode has no effect, so F-025 AC-04's first command is the Travel itself).</item>
    /// <item>2. hp% ≤ 35: drink an identified healing dew; none and no wild in sight → rest (spring rule, dim rule).</item>
    /// <item>3. light ≤ balance.lightDim: eat a small glow fruit, else a glow fruit.</item>
    /// <item>4. Drink an identified sturdy dew; read an identified tempering charm.</item>
    /// <item>Knots (§13.2 note "매듭은 주으면 주인공에게, 같은 종류는 달지 않음"), decided from the bag (review 013 R-2): the hero
    /// wears none → equip the bag's most preferred knot; the hero wears one → equip a bag knot of another kind only when that
    /// kind is preferred to the worn one. Preference = content order of the knot kinds (items.json: sturdy → nimble →
    /// resonance). A memoryless "the last picked-up knot goes on" is impossible — after a swap the old knot is back in the
    /// bag and the state equals "the old kind was just picked up" — so a fixed order is what keeps the swap from repeating.
    /// The same kind is never equipped (R-022 rejects it).</item>
    /// <item>5. A wild in sight: ribbon (one in the bag, fewer than 2 allies, an adjacent recruitable wild with hp% ≤ 40 —
    /// the lowest hp% first); otherwise the nearest visible wild (distance → hp% → Id) gets the R-018 choice
    /// (<see cref="ActionScoring.Choose"/>; the basic attack is a Move into it), or one step toward it (Travel policy), or a wait.</item>
    /// <item>6. No wild in sight: an unidentified dew/charm (bag order) is used when hp% &gt; 60; hp% &lt; 70 → rest (spring rule, dim rule).</item>
    /// <item>7. A visible item pile whose top kind fits the bag: pick it up when standing on it, else Travel there (nearest by
    /// Travel distance, ties (y, x)).</item>
    /// <item>8. Travel to the nearest remembered cell touching an unremembered one (Travel distance, ties (y, x)); none, or
    /// 500 turns after the floor arrival → Travel to the down stairs (if remembered) and Descend on them.</item>
    /// <item>9. Fallback (DECISIONS 2026-12-06, review 013 W-1): rules 1–8 gave nothing (no frontier or stairs Travel can
    /// reach) → one <c>Move</c> along the shortest walking path that may cross revealed traps (and unused springs) toward the
    /// walking-nearest frontier cell (ties (y, x)), else toward the remembered down stairs; a target without a valid first
    /// step → <c>Search</c> (rejected → <c>Wait</c>); no target (sealed, e.g. teleported into a sealed secret room) → the
    /// 봉인 탐색 of §13.2 9번 (SPIRITDEPTHS-049, F-025 AC-07): walk the search spots that cover the walls around the sealed area
    /// in a fixed order, the current spot chosen from the time since the floor arrival (<c>SealedSearch</c>).</item>
    /// </list>
    /// <para>Spring rule (쉬기 대신 샘, F-025 AC-04): when rule 2 or 6 rests and the floor has a remembered unused spring,
    /// Travel to it instead (rejected → rest). "Travel distance" = steps over cells Travel may use (passable, remembered or
    /// visible, no revealed trap, no unused spring, no visible wild) — the bot's reading of §13.2 "걸음 거리" for cells it can
    /// actually Travel to.</para>
    /// <para>Dim rule (희미할 때 쉬지 않음, SPIRITDEPTHS-043, F-025 AC-05): when rule 2 or 6 would rest (no spring Travel), light
    /// ≤ balance.lightDim and the bag holds no small glow fruit or glow fruit, the rule does not apply and the next rule
    /// decides (a fruit in the bag keeps the rest — AC-05 (f)).</para>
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

        /// <summary>§13.2 9번 봉인 탐색 4: P = D + 3 turns.</summary>
        private const int SealedPhaseExtraTurns = 3;

        // Scratch BFS buffers (not decision state: rebuilt from the world on every use).
        private DistanceField _field;
        private DistanceField _walkField;
        private DistanceField _spotField;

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
            if ((c = KnotDecision(w, hero)) != null) return c;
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
            // 9. fallback: walk (across revealed traps) toward a frontier or the stairs; no first step → search; no target →
            // sealed search
            return FallbackDecision(w, hero);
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

        private static Command KnotDecision(World w, Creature hero)
        {
            int wornRank = hero.KnotId == null ? int.MaxValue : KnotRank(w, hero.KnotId);
            int bestSlot = -1, bestRank = wornRank;
            for (int i = 0; i < Bag.Slots; i++)
            {
                ItemStack st = w.Bag[i];
                if (st == null || w.Content.Item(st.ItemId).Category != ItemCategory.Knot) continue;
                int rank = KnotRank(w, st.ItemId);
                if (rank < bestRank)
                {
                    bestRank = rank;
                    bestSlot = i;
                }
            }
            return bestSlot < 0 ? null : Valid(w, Command.Equip(bestSlot, hero.Id));
        }

        /// <summary>Knot preference: the kind's index in the content item list (lower = preferred).</summary>
        internal static int KnotRank(World w, string itemId)
        {
            IReadOnlyList<ItemDef> items = w.Content.ItemList;
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Id, itemId, StringComparison.Ordinal)) return i;
            }
            return int.MaxValue - 1;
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

        /// <summary>Rule 9 (class summary): one Move toward the walking-nearest frontier (else the remembered stairs) over cells
        /// a hero may walk — passable, remembered or visible, no visible wild; revealed traps and unused springs allowed. A target
        /// without a valid first step (none, or the Move would be rejected) → <c>Search</c> (rejected → <c>Wait</c>). No target →
        /// <see cref="SealedSearch"/>.</summary>
        private Command FallbackDecision(World w, Creature hero)
        {
            FloorState f = w.Floor;
            TileGrid g = f.Grid;
            DistanceField walk = Field(ref _walkField, g);
            walk.Compute(hero.Pos, p => p == hero.Pos || WalkPassable(w, g, p));
            Pos? target = null;
            int bestDist = DistanceField.Unreachable;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    int d = walk[p];
                    if (d == DistanceField.Unreachable || d == 0 || d >= bestDist) continue;
                    if (!w.IsRemembered(p) || !TouchesUnremembered(w, g, p)) continue;
                    target = p; // (y, x) scan order keeps the smallest (y, x) among equal distances
                    bestDist = d;
                }
            }
            if (!target.HasValue)
            {
                Pos? stairs = f.StairsDown;
                if (stairs.HasValue && stairs.Value != hero.Pos && w.IsRemembered(stairs.Value) && walk[stairs.Value] != DistanceField.Unreachable)
                    target = stairs.Value;
            }
            if (!target.HasValue) return SealedSearch(w, hero, walk);
            return StepOrSearch(w, hero, target.Value);
        }

        /// <summary>
        /// §13.2 rule 9 "봉인 탐색" (SPIRITDEPTHS-049, F-025 AC-07), recomputed from the world on every decision (nothing is
        /// kept between decisions — the bot stays memoryless):
        /// A = the hero's cell and every cell the rule-9 walk reaches (<paramref name="walk"/>); B = cells outside A at
        /// Chebyshev distance 1 from a cell of A that are remembered or visible and look like a wall (wall or hidden secret
        /// door); search spots = greedy cover of B by cells of A (most uncovered B cells within balance.searchRadius, ties
        /// (y, x) first), numbered in (y, x) order S_0 … S_{k−1}; D = the largest rule-9 walking distance from a cell of A to a
        /// spot, P = D + 3 turns; the goal spot is S_m, m = floor(τ / P) mod k, τ = whole turns since the floor arrival
        /// (<see cref="FloorState.ArrivalTime"/>). On the goal spot (or k = 0) → <c>Search</c>; else one Move toward it (no
        /// valid first step → <c>Search</c>); <c>Search</c> rejected → <c>Wait</c>.
        /// </summary>
        private Command SealedSearch(World w, Creature hero, DistanceField walk)
        {
            TileGrid g = w.Floor.Grid;
            int width = g.Width, height = g.Height;
            var inA = new bool[width * height];
            var area = new List<Pos>();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var p = new Pos(x, y);
                    if (walk[p] == DistanceField.Unreachable) continue;
                    inA[g.Index(p)] = true;
                    area.Add(p); // (y, x) order
                }
            }
            var toCover = new List<Pos>();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var p = new Pos(x, y);
                    if (inA[g.Index(p)] || !LooksLikeWall(w, g, p) || !NextToArea(g, inA, p)) continue;
                    toCover.Add(p);
                }
            }
            List<Pos> spots = CoverSpots(area, toCover, w.Content.Balance.Get("searchRadius"));
            if (spots.Count == 0) return SearchOrWait(w);
            int d = 0;
            DistanceField spotField = Field(ref _spotField, g);
            for (int i = 0; i < spots.Count; i++)
            {
                spotField.Compute(spots[i], p => g.InBounds(p) && inA[g.Index(p)]);
                for (int j = 0; j < area.Count; j++) d = Math.Max(d, spotField[area[j]]);
            }
            int period = d + SealedPhaseExtraTurns;
            int tau = (w.Now - w.Floor.ArrivalTime).FloorTurns;
            int m = FloorMod(FloorDiv(tau, period), spots.Count);
            Pos goal = spots[m];
            if (goal == hero.Pos) return SearchOrWait(w);
            return StepOrSearch(w, hero, goal);
        }

        /// <summary>One rule-9 Move toward <paramref name="goal"/> ("한 칸 다가가기" first-step rule, blocked = not rule-9
        /// walkable); no first step or a Move that would be rejected → <see cref="SearchOrWait"/>.</summary>
        private static Command StepOrSearch(World w, Creature hero, Pos goal)
        {
            TileGrid g = w.Floor.Grid;
            StepDecision step = MovementRules.Approach(w, hero, goal, p => p != hero.Pos && !WalkPassable(w, g, p));
            Command move = step.Kind == StepKind.Step ? Valid(w, Command.Move(step.Dir)) : null;
            return move ?? SearchOrWait(w);
        }

        private static Command SearchOrWait(World w) => Valid(w, Command.Search()) ?? Command.Wait();

        /// <summary>Greedy cover (§13.2 9번 봉인 탐색 3): repeatedly the cell of <paramref name="area"/> (in (y, x) order) with the
        /// most uncovered cells of <paramref name="toCover"/> within Chebyshev <paramref name="radius"/>, the first on ties; the
        /// chosen spots in (y, x) order.</summary>
        internal static List<Pos> CoverSpots(IReadOnlyList<Pos> area, IReadOnlyList<Pos> toCover, int radius)
        {
            var covered = new bool[toCover.Count];
            int left = toCover.Count;
            var spots = new List<Pos>();
            while (left > 0)
            {
                int best = 0;
                Pos bestCell = default(Pos);
                for (int i = 0; i < area.Count; i++)
                {
                    int n = 0;
                    for (int j = 0; j < toCover.Count; j++)
                    {
                        if (!covered[j] && Pos.Chebyshev(area[i], toCover[j]) <= radius) n++;
                    }
                    if (n > best)
                    {
                        best = n;
                        bestCell = area[i];
                    }
                }
                if (best == 0) break; // cannot happen for B (every cell touches A); guards an endless loop
                spots.Add(bestCell);
                for (int j = 0; j < toCover.Count; j++)
                {
                    if (!covered[j] && Pos.Chebyshev(bestCell, toCover[j]) <= radius)
                    {
                        covered[j] = true;
                        left--;
                    }
                }
            }
            spots.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            return spots;
        }

        /// <summary>§13.2 봉인 탐색 B: remembered or visible, and a wall to the party's eyes (a wall or a hidden secret door).</summary>
        private static bool LooksLikeWall(World w, TileGrid g, Pos p)
        {
            Tile t = g[p];
            if (t != Tile.Wall && t != Tile.SecretDoor) return false;
            return w.IsRemembered(p) || w.IsPartyVisible(p);
        }

        private static bool NextToArea(TileGrid g, bool[] inA, Pos p)
        {
            IReadOnlyList<Dir> dirs = Dirs.All;
            for (int i = 0; i < dirs.Count; i++)
            {
                Pos n = p.Step(dirs[i]);
                if (g.InBounds(n) && inA[g.Index(n)]) return true;
            }
            return false;
        }

        private static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);

        private static int FloorMod(int a, int b)
        {
            int r = a % b;
            return r < 0 ? r + b : r;
        }

        /// <summary>Rule 9 walking: passable terrain, remembered or visible, no visible wild (revealed traps and springs allowed).</summary>
        private static bool WalkPassable(World w, TileGrid g, Pos p)
        {
            if (!g.InBounds(p) || !Tiles.Passable(g[p])) return false;
            bool visible = w.IsPartyVisible(p);
            if (!visible && !w.IsRemembered(p)) return false;
            Creature c = w.CreatureAt(p);
            return c == null || c.Side != Side.Wild || !visible;
        }

        // =====================================================================================
        // helpers
        // =====================================================================================

        /// <summary>Rest — or, with a remembered unused spring on this floor, Travel to it (rejected → rest). §13.2 "희미할 때
        /// 쉬지 않음" (SPIRITDEPTHS-043/045, F-025 AC-05): when no spring Travel is possible, light ≤ balance.lightDim and the
        /// bag holds no fruit (small glow fruit or glow fruit) → null, so the caller falls through to the next rule instead of
        /// resting (resting then only burns light, and at light 0 there is no regen — R-010). The spring still comes first.</summary>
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
            if (DimWithoutFruit(w)) return null;
            return Valid(w, Command.Rest());
        }

        /// <summary>§13.2 "희미할 때 쉬지 않음" condition: light ≤ balance.lightDim and no small glow fruit / glow fruit in the bag.</summary>
        private static bool DimWithoutFruit(World w)
        {
            if (w.Light > w.Content.Balance.Get("lightDim")) return false;
            return FirstSlot(w, SmallFruit) < 0 && FirstSlot(w, Fruit) < 0;
        }

        /// <summary>Distances from the hero over cells Travel may use (class summary).</summary>
        private DistanceField TravelDistances(World w, Creature hero)
        {
            TileGrid g = w.Floor.Grid;
            DistanceField field = Field(ref _field, g);
            field.Compute(hero.Pos, p => TravelPassable(w, g, p));
            return field;
        }

        private static DistanceField Field(ref DistanceField buffer, TileGrid g)
        {
            if (buffer == null || buffer.Width != g.Width || buffer.Height != g.Height) buffer = new DistanceField(g.Width, g.Height);
            return buffer;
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
