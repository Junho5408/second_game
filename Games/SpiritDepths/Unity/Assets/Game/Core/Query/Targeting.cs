using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Query
{
    /// <summary>
    /// F-022 자동 조준 (IC-15). Read-only: nothing here changes the world.
    /// <list type="bullet">
    /// <item>Wild order (F-022 AC-04): distance from the hero (Chebyshev) ascending → hp% ascending → creation order (Id).
    /// A move's default target is the hero's last aimed wild (<see cref="World.LastHeroTargetId"/>, AD-27) when it is a
    /// candidate now (F-022 AC-02), moved to the front; otherwise the first of that order (AC-01).</item>
    /// <item>Move candidates (melee, bolt, beam) = wilds in party vision that the move hits from the hero's cell when aimed at
    /// the wild's cell, <b>as the party knows the line</b> (QA 013 BUG-1, same principle as the throw preview, DECISIONS
    /// 2026-12-06): the R-008 line stops before a wall, a hidden secret door or a closed door, where a door counts as open only
    /// when a creature the party can see stands on it, and a bolt stops at the first hostile the party can see (AC-03).
    /// Creatures outside party vision never change the list; the real move still hits true positions (<c>MoveUse</c>), so an
    /// unseen wild on the line can take the hit. Cooldown is ignored (the key is rejected OnCooldown by the rules and the UI
    /// shows the turns left).</item>
    /// <item>Ally move (spring_mend): party members the move can target (<c>MoveShapes.AllyTarget</c> — within range and in the
    /// hero's sight, the hero itself included), hp% ascending → party order (AC-05).</item>
    /// <item>Burst: <see cref="TargetList.AreaOnly"/>, no candidates. Self / summon / empty slot: no candidates.</item>
    /// <item>Fallback (no candidate): the nearest wild in party vision (same order), else the hero's cell.</item>
    /// </list>
    /// </summary>
    public static class Targeting
    {
        private const int PercentBase = 100;

        /// <summary>Default target and Tab order of the hero's move in <paramref name="slot"/> (1..3, the UseMove numbering).
        /// Slot outside the hero's slots → <see cref="ArgumentOutOfRangeException"/>. No hero or floor → empty, Fallback null.</summary>
        public static TargetList ForMove(World w, int slot)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null) return Empty(null);
            if (slot < 1 || slot > hero.MoveSlots.Count) throw new ArgumentOutOfRangeException(nameof(slot));
            string moveId = hero.MoveSlots[slot - 1];
            if (moveId == null) return Empty(hero.Pos);
            MoveDef move = w.Content.Move(moveId);
            switch (move.Shape)
            {
                case MoveShape.Melee:
                case MoveShape.Bolt:
                case MoveShape.Beam:
                {
                    List<Creature> wilds = VisibleWilds(w);
                    var hits = new List<Creature>();
                    var line = new List<Pos>();
                    for (int i = 0; i < wilds.Count; i++)
                    {
                        Creature c = wilds[i];
                        if (!MoveShapes.InRange(w, hero, move, c.Pos)) continue;
                        if (KnownHit(w, hero, move, c, line)) hits.Add(c);
                    }
                    if (hits.Count == 0) return Empty(NearestWildOrHero(w, wilds, hero));
                    SortWilds(hero, hits);
                    PreferLastTarget(w, hits);
                    return List(hero, hits);
                }
                case MoveShape.Ally:
                {
                    var members = new List<Creature>();
                    IReadOnlyList<Creature> party = w.PartyOrder;
                    for (int i = 0; i < party.Count; i++)
                    {
                        Creature m = party[i];
                        if (m.Hp > 0 && MoveShapes.AllyTarget(w, hero, move, m.Pos) == m) members.Add(m);
                    }
                    // Stable: equal hp% keeps the party order (F-022 "동률: 파티 순서").
                    var ordered = new List<Creature>(members.Count);
                    for (int i = 0; i < members.Count; i++)
                    {
                        int k = ordered.Count;
                        while (k > 0 && HpPct(ordered[k - 1]) > HpPct(members[i])) k--;
                        ordered.Insert(k, members[i]);
                    }
                    if (ordered.Count == 0) return Empty(hero.Pos);
                    return List(hero, ordered);
                }
                case MoveShape.Burst:
                    return new TargetList(new List<TargetCandidate>().AsReadOnly(), hero.Pos, true);
                default:
                    return Empty(hero.Pos);
            }
        }

        /// <summary>
        /// The attack-target order (IC-19g, F-028 "공격 대상"): every living wild in party vision (bosses and summons included) in
        /// the F-022 wild order — distance from the hero (Chebyshev) → hp% ascending → creation order (Id). The same
        /// <c>VisibleWilds</c> + <c>SortWilds</c> as the aim lists (no second ordering rule). No hero or floor → empty. Read-only.
        /// Runtime <c>AttackTarget</c> takes its default target and its Tab order from this one list.
        /// </summary>
        public static IReadOnlyList<TargetCandidate> Wilds(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null) return new List<TargetCandidate>().AsReadOnly();
            List<Creature> wilds = VisibleWilds(w);
            SortWilds(hero, wilds);
            return List(hero, wilds).Ordered;
        }

        /// <summary>Throw cursor (F-026, R-022): wilds in party vision at distance 1..balance.throwRange, wild order; none → the
        /// hero's cell as fallback (the cursor starts there).</summary>
        public static TargetList ForThrow(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null) return Empty(null);
            int range = w.Content.Balance.Get("throwRange");
            List<Creature> wilds = VisibleWilds(w);
            var near = new List<Creature>();
            for (int i = 0; i < wilds.Count; i++)
            {
                int d = Pos.Chebyshev(hero.Pos, wilds[i].Pos);
                if (d >= 1 && d <= range) near.Add(wilds[i]);
            }
            if (near.Count == 0) return Empty(hero.Pos);
            SortWilds(hero, near);
            return List(hero, near);
        }

        /// <summary>Ribbon cursor (R-015): recruitable wilds (not boss/summon) in party vision adjacent to the hero, wild order;
        /// none → the hero's cell as fallback. Party size is not checked here (the rules reject PartyFull).</summary>
        public static TargetList ForRibbon(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null) return Empty(null);
            List<Creature> wilds = VisibleWilds(w);
            var adj = new List<Creature>();
            for (int i = 0; i < wilds.Count; i++)
            {
                if (Pos.Chebyshev(hero.Pos, wilds[i].Pos) == 1 && RecruitRules.IsRecruitable(wilds[i])) adj.Add(wilds[i]);
            }
            if (adj.Count == 0) return Empty(hero.Pos);
            SortWilds(hero, adj);
            return List(hero, adj);
        }

        /// <summary>
        /// Throw preview (the flight of <c>ItemRules.Throw</c>, R-022, as the party knows it): the cells flown over toward
        /// <paramref name="cell"/> along the straight line of length = distance; it stops on the first cell holding a creature
        /// <b>the party can see</b>, or before a wall / hidden secret door / closed door (a door with no creature the party can
        /// see on it); <paramref name="landing"/> = the last cell flown over, the hero's cell when the first cell already blocks.
        /// The hero's own cell → empty path, landing = the hero's cell. No hero or floor → <see cref="InvalidOperationException"/>.
        /// <para>No information leak (R-023, CONTENT §14, review 013 R-1, QA 013 BUG-2): a creature outside party vision never
        /// shortens the preview, and a cell the party has never seen (neither visible nor remembered) counts as open whatever
        /// its terrain. So the preview is the real flight whenever every cell on the line is known and every creature on it
        /// visible; otherwise it may be longer than the real flight (the throw stops there — the player learns it by throwing).
        /// A remembered cell uses its current terrain (DECISIONS 2026-12-06, review 013 W-3).</para>
        /// </summary>
        public static IReadOnlyList<Pos> ThrowPath(World w, Pos cell, out Pos landing)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null) throw new InvalidOperationException("no hero or floor to throw from");
            TileGrid g = w.Floor.Grid;
            var path = new List<Pos>();
            landing = hero.Pos;
            IReadOnlyList<Pos> line = StraightLine.Cells(hero.Pos, cell, Pos.Chebyshev(hero.Pos, cell));
            for (int i = 0; i < line.Count; i++)
            {
                Pos p = line[i];
                if (!g.InBounds(p) || (Known(w, p) && BlocksKnownLine(w, g, p))) break;
                path.Add(p);
                landing = p;
                if (SeenCreatureAt(w, p)) break;
            }
            return path.AsReadOnly();
        }

        /// <summary>
        /// The line of the hero's bolt / beam <paramref name="move"/> aimed at <paramref name="cell"/> <b>as the party knows it</b>
        /// (AD-63, IC-15 "KnownLine") — the aim cursor's preview (P15 <c>CursorWindow.Path</c>): the R-008
        /// <c>StraightLine.Cells</c> line from the hero's cell of length min(Chebyshev(hero, cell), Range) for a bolt (it flies only
        /// to the aimed cell) and Range for a beam. Walking it cell by cell, it stops <b>before</b> a cell outside the grid or a
        /// cell the party knows to block it (visible or remembered, and its current terrain is a wall, a hidden secret door or a
        /// door no creature the party sees stands on); a bolt also stops <b>on</b> (including) the first cell in party vision
        /// holding a creature hostile to the hero (a wild — allies are passed).
        /// <para>No information leak (same principle as <see cref="ThrowPath"/>, review 013 R-1, QA 013 BUG-2): a cell the party has
        /// never seen counts as open whatever its terrain, and creatures outside party vision change nothing. So the real move may
        /// stop earlier. <see cref="ForMove"/> keeps the real terrain (review 013 W-7); when every cell up to a visible wild is
        /// known, that wild is a candidate exactly when it is in range and on this line.</para>
        /// <para>Read-only (time, fingerprint and state unchanged). <paramref name="w"/> or <paramref name="move"/> null →
        /// <see cref="ArgumentNullException"/>; no hero or floor → <see cref="InvalidOperationException"/>. A shape other than bolt
        /// or beam, or <paramref name="cell"/> = the hero's cell → empty.</para>
        /// </summary>
        public static IReadOnlyList<Pos> KnownLine(World w, MoveDef move, Pos cell)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (move == null) throw new ArgumentNullException(nameof(move));
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null) throw new InvalidOperationException("no hero or floor to aim from");
            var path = new List<Pos>();
            if (move.Shape == MoveShape.Bolt || move.Shape == MoveShape.Beam) WalkLine(w, hero, move, cell, true, path);
            return path.AsReadOnly();
        }

        // ---- helpers ----

        /// <summary>floor(HP × 100 / max HP), computed in long and capped at int.MaxValue (review 041 W-5: an edited HP up to
        /// World.HpLimit far above max HP); max HP ≤ 0 → 0. Every legal value gives the int result.</summary>
        internal static int HpPct(Creature c)
        {
            int max = c.MaxHp;
            return max <= 0 ? 0 : (int)Math.Min(int.MaxValue, (long)c.Hp * PercentBase / max);
        }

        /// <summary>Wilds (boss and summons included) standing in party vision, creation order.</summary>
        internal static List<Creature> VisibleWilds(World w)
        {
            var list = new List<Creature>();
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && c.Hp > 0 && w.IsPartyVisible(c.Pos)) list.Add(c);
            }
            return list;
        }

        /// <summary>F-022 wild order: distance → hp% → Id (all keys together are unique, so the sort is total).</summary>
        internal static void SortWilds(Creature hero, List<Creature> wilds)
        {
            wilds.Sort((a, b) =>
            {
                int c = Pos.Chebyshev(hero.Pos, a.Pos).CompareTo(Pos.Chebyshev(hero.Pos, b.Pos));
                if (c != 0) return c;
                c = HpPct(a).CompareTo(HpPct(b));
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
        }

        private static void PreferLastTarget(World w, List<Creature> ordered)
        {
            int? last = w.LastHeroTargetId;
            if (!last.HasValue) return;
            for (int i = 1; i < ordered.Count; i++)
            {
                if (ordered[i].Id != last.Value) continue;
                Creature c = ordered[i];
                ordered.RemoveAt(i);
                ordered.Insert(0, c);
                return;
            }
        }

        private static Pos NearestWildOrHero(World w, List<Creature> wilds, Creature hero)
        {
            if (wilds.Count == 0) return hero.Pos;
            var copy = new List<Creature>(wilds);
            SortWilds(hero, copy);
            return copy[0].Pos;
        }

        private static TargetList List(Creature hero, List<Creature> ordered)
        {
            var list = new List<TargetCandidate>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                Creature c = ordered[i];
                list.Add(new TargetCandidate(c.Id, c.Pos, Pos.Chebyshev(hero.Pos, c.Pos), HpPct(c)));
            }
            return new TargetList(list.AsReadOnly(), null, false);
        }

        private static TargetList Empty(Pos? fallback) => new TargetList(new List<TargetCandidate>().AsReadOnly(), fallback, false);

        /// <summary>The throw-flight blockers (R-022) as the party knows them: wall, hidden secret door, a door with no creature
        /// the party can see on it.</summary>
        private static bool BlocksKnownLine(World w, TileGrid g, Pos p)
        {
            Tile t = g[p];
            if (!Tiles.BlocksLineBase(t)) return false;
            return t != Tile.Door || !SeenCreatureAt(w, p);
        }

        /// <summary>The party has seen <paramref name="p"/> (now or remembered).</summary>
        private static bool Known(World w, Pos p) => w.IsPartyVisible(p) || w.IsRemembered(p);

        /// <summary>
        /// The hero's melee/bolt/beam <paramref name="move"/> aimed at <paramref name="wild"/>'s cell hits it as the party knows
        /// the line (class summary): melee → adjacent; bolt / beam → the wild's cell is on the line <see cref="WalkLine"/> walks
        /// with the <b>real</b> terrain (review 013 W-7 — as <c>MoveShapes</c> walks it, a door being open only under a seen
        /// creature; never-seen cells included), i.e. a bolt meets no seen hostile first and a beam reaches it before a blocker.
        /// Unseen creatures are ignored. <paramref name="buffer"/> is the caller's scratch list (cleared here).
        /// Same answer as before SPIRITDEPTHS-047 (it walked the same line inline): InRange gives Chebyshev ≤ Range, so the bolt
        /// length is unchanged, and the walk stops on the first seen hostile exactly where the inline loop returned.
        /// </summary>
        private static bool KnownHit(World w, Creature hero, MoveDef move, Creature wild, List<Pos> buffer)
        {
            if (!MoveShapes.InRange(w, hero, move, wild.Pos)) return false;
            if (move.Shape == MoveShape.Melee) return true;
            buffer.Clear();
            WalkLine(w, hero, move, wild.Pos, false, buffer);
            return buffer.Contains(wild.Pos);
        }

        /// <summary>
        /// The bolt / beam line walk shared by <see cref="KnownLine"/> (<paramref name="unseenOpen"/> true: a never-seen cell is
        /// open) and <see cref="KnownHit"/> (false: the real terrain of every cell). Appends to <paramref name="into"/> the cells of
        /// <c>StraightLine.Cells(hero, cell, length)</c> — length = min(Chebyshev, Range) for a bolt, Range for a beam — up to
        /// (excluding) the first cell outside the grid or blocking (<see cref="BlocksKnownLine"/>), and for a bolt up to (including)
        /// the first cell in party vision holding a creature hostile to the hero (R-008). The hero's own cell → nothing.
        /// </summary>
        private static void WalkLine(World w, Creature hero, MoveDef move, Pos cell, bool unseenOpen, List<Pos> into)
        {
            Pos o = hero.Pos;
            if (cell == o) return;
            TileGrid g = w.Floor.Grid;
            bool bolt = move.Shape == MoveShape.Bolt;
            int length = bolt ? Math.Min(Pos.Chebyshev(o, cell), move.Range) : move.Range;
            IReadOnlyList<Pos> line = StraightLine.Cells(o, cell, length);
            for (int k = 0; k < line.Count; k++)
            {
                Pos p = line[k];
                if (!g.InBounds(p) || ((!unseenOpen || Known(w, p)) && BlocksKnownLine(w, g, p))) return;
                into.Add(p);
                if (bolt && SeenCreatureAt(w, p) && MoveShapes.Hostile(hero, w.CreatureAt(p))) return; // a seen hostile takes the bolt
            }
        }

        /// <summary>A creature stands on <paramref name="p"/> and the cell is in party vision.</summary>
        private static bool SeenCreatureAt(World w, Pos p) => w.IsPartyVisible(p) && w.CreatureAt(p) != null;
    }
}
