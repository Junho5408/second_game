using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Items
{
    /// <summary>
    /// R-022 / R-024 item rules (IC-10g): `Throw`, `Equip` / `Unequip`, the drop roll and the blink-charm destination.
    /// Bag slots outside 0..15 or empty → InvalidItemTarget (DECISIONS 리뷰 010 W-3). A rejected command changes nothing.
    /// Stateless.
    /// </summary>
    public static class ItemRules
    {
        // =====================================================================================
        // Throw
        // =====================================================================================

        /// <summary>
        /// R-022 Throw: the slot holds an item, <paramref name="cell"/> is inside the grid, in party vision and at distance
        /// 1..balance.throwRange from the hero; otherwise InvalidItemTarget (the hero's own cell is distance 0).
        /// </summary>
        public static RejectReason ValidateThrow(World w, int bagSlot, Pos cell)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null || SlotOrNull(w, bagSlot) == null) return RejectReason.InvalidItemTarget;
            if (!w.Floor.Grid.InBounds(cell) || !w.IsPartyVisible(cell)) return RejectReason.InvalidItemTarget;
            int d = Pos.Chebyshev(hero.Pos, cell);
            return d >= 1 && d <= w.Content.Balance.Get("throwRange") ? RejectReason.None : RejectReason.InvalidItemTarget;
        }

        /// <summary>
        /// R-022 Throw (valid only — otherwise <see cref="InvalidOperationException"/>): one item leaves the bag and flies along
        /// <see cref="StraightLine"/> toward <paramref name="cell"/> (length = the distance). It stops on the first cell holding a
        /// creature (party members included), or on the cell before a wall / hidden secret door / closed door (a door nobody
        /// stands on) — the hero's cell when the first cell already blocks — otherwise it lands on <paramref name="cell"/>.
        /// ItemThrown(from, path = the cells flown over up to the landing cell, landing). A dew shatters: its kind is identified,
        /// then ItemShattered(landing, affected) — cinder / slumber dews affect every creature in the 3×3 around the landing
        /// cell ((y, x) order, the party included) with their params.shatterTurns status, other dews nothing (empty list).
        /// Anything else lands on top of the landing cell's pile (ItemPlaced Thrown, no damage). Then the hero spends 1.0.
        /// </summary>
        public static void Throw(World w, int bagSlot, Pos cell)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidateThrow(w, bagSlot, cell) != RejectReason.None) throw new InvalidOperationException("Throw(" + bagSlot + ", " + cell + ") is not valid now");
            Creature hero = w.Hero;
            string itemId = w.Bag[bagSlot].ItemId;
            ItemDef def = w.Content.Item(itemId);
            w.Bag.RemoveAt(bagSlot, 1);
            Pos from = hero.Pos;
            var path = new List<Pos>();
            Pos landing = Flight(w, from, cell, path);
            w.Emit(new ItemThrownEvent(w.Now, itemId, from, path, landing));
            if (def.Category == ItemCategory.Dew) Shatter(w, def, landing, hero);
            else
            {
                w.Floor.PutItem(landing, itemId, 1);
                w.UpdateMemory();
                w.Emit(new ItemPlacedEvent(w.Now, landing, itemId, 1, PlaceReason.Thrown));
            }
            ActionClock.Spend(w, hero, RuleCosts.Throw, ActionKind.Item);
        }

        // =====================================================================================
        // Knots
        // =====================================================================================

        /// <summary>
        /// R-022 Equip, checked in this order (SPIRITDEPTHS-035 / F-013 AC-29): ① the slot holds a knot, ② <paramref name="memberId"/>
        /// is a living party member (any distance), ③ the member does not already wear a knot of the same kind — each failure →
        /// InvalidItemTarget (an Equip that would change nothing is rejected, like Unequip without a knot) — then ④ when the
        /// member wears another knot it goes back to the bag: no room → BagFull (there is always room when the slot holds a
        /// single knot — it empties).
        /// </summary>
        public static RejectReason ValidateEquip(World w, int bagSlot, int memberId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            ItemStack s = SlotOrNull(w, bagSlot);
            if (s == null || w.Content.Item(s.ItemId).Category != ItemCategory.Knot) return RejectReason.InvalidItemTarget;
            Creature m = PartyMember(w, memberId);
            if (m == null) return RejectReason.InvalidItemTarget;
            string old = m.KnotId;
            if (string.Equals(old, s.ItemId, StringComparison.Ordinal)) return RejectReason.InvalidItemTarget;
            if (old == null || s.Count == 1) return RejectReason.None;
            return w.Bag.CanAccept(old, 1, StackMax(w, old)) == 0 ? RejectReason.BagFull : RejectReason.None;
        }

        /// <summary>Equip (valid only): one knot leaves the bag onto the member, the old knot (if any) goes to the bag,
        /// KnotChanged(member, new, old), the hero spends 1.0.</summary>
        public static void Equip(World w, int bagSlot, int memberId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidateEquip(w, bagSlot, memberId) != RejectReason.None) throw new InvalidOperationException("Equip(" + bagSlot + ", " + memberId + ") is not valid now");
            Creature m = w.Get(memberId);
            string knot = w.Bag[bagSlot].ItemId;
            string old = m.KnotId;
            w.Bag.RemoveAt(bagSlot, 1);
            m.KnotId = knot;
            if (old != null) w.Bag.Add(old, 1, StackMax(w, old));
            w.Emit(new KnotChangedEvent(w.Now, m.Id, knot, old));
            ActionClock.Spend(w, w.Hero, RuleCosts.Equip, ActionKind.Item);
        }

        /// <summary>Unequip (valid only — see <see cref="ValidateUnequip"/>): the knot goes to the bag, KnotChanged(member,
        /// null, old), the hero spends 1.0.</summary>
        public static void Unequip(World w, int memberId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidateUnequip(w, memberId) != RejectReason.None) throw new InvalidOperationException("Unequip(" + memberId + ") is not valid now");
            Creature m = w.Get(memberId);
            string old = m.KnotId;
            m.KnotId = null;
            w.Bag.Add(old, 1, StackMax(w, old));
            w.Emit(new KnotChangedEvent(w.Now, m.Id, null, old));
            ActionClock.Spend(w, w.Hero, RuleCosts.Equip, ActionKind.Item);
        }

        // =====================================================================================
        // Drops (R-024) and the blink charm (CONTENT §5.3)
        // =====================================================================================

        /// <summary>
        /// R-024 wild drop (KillReward Order 200, after experience): summons and bosses → nothing (no roll). Otherwise one
        /// Progress d100 ≤ item_decks.dropChancePct → category = drop category deck draw, kind = that category's drop kind deck
        /// draw (both Progress), the item lands on top of the wild's cell (ItemPlaced Loot). Drop decks not set up (a world
        /// without SetupRun) → the roll is still made but nothing drops.
        /// </summary>
        public static void RollDrop(World w, Creature wild)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (wild == null) throw new ArgumentNullException(nameof(wild));
            if (wild.IsBoss || wild.IsSummon || wild.Side != Side.Wild) return;
            if (!w.Progress.Chance(w.Content.ItemDecks.DropChancePct)) return;
            ItemDeckState decks = w.DropDecks;
            if (decks == null || decks.Category == null || w.Floor == null) return;
            string category = decks.Category.Draw(w.Progress);
            if (!decks.Kinds.TryGetValue(CategoryOf(category), out Deck kinds) || kinds == null) return;
            string itemId = kinds.Draw(w.Progress);
            Pos cell = wild.Pos;
            w.Floor.PutItem(cell, itemId, 1);
            w.UpdateMemory();
            w.Emit(new ItemPlacedEvent(w.Now, cell, itemId, 1, PlaceReason.Loot));
        }

        /// <summary>
        /// Blink charm destination (CONTENT §5.3, F-013 AC-24): the candidates are the floor-like cells without creature or trap
        /// at walking distance ≥ charm_blink.params.minWalk from the hero (a cell the hero cannot reach has walking distance ∞
        /// and counts, like R-021 / AD-40); one is picked with Progress <c>Below(count)</c> in (y, x) order. No candidate →
        /// among the floor-like cells without creature or trap with a finite walking distance, the farthest, smallest (y, x)
        /// first (no roll). Nothing at all → the hero's own cell. Uses <c>World.PathBuffer</c>.
        /// </summary>
        public static Pos BlinkDestination(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero ?? throw new InvalidOperationException("the world has no hero");
            if (w.Floor == null) throw new InvalidOperationException("the world has no floor");
            int minWalk = w.Content.Item(BlinkItemId).Params.TryGetValue(MinWalkParam, out int v) ? v : 0;
            TileGrid g = w.Floor.Grid;
            DistanceField walk = w.PathBuffer;
            walk.ComputeWalk(g, hero.Pos, null);
            var far = new List<Pos>();
            Pos? fallback = null;
            int fallbackDistance = -1;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (!Tiles.IsFloorLike(g[p]) || w.CreatureAt(p) != null || w.Floor.TrapAt(p) != null) continue;
                    int d = walk[p];
                    if (d >= minWalk) far.Add(p); // Unreachable (int.MaxValue) included
                    else if (d > fallbackDistance)
                    {
                        fallbackDistance = d;
                        fallback = p;
                    }
                }
            }
            if (far.Count > 0) return far[w.Progress.Below(far.Count)];
            return fallback ?? hero.Pos;
        }

        // =====================================================================================
        // internal (handlers, effects)
        // =====================================================================================

        internal const string BlinkItemId = "charm_blink";
        internal const string MinWalkParam = "minWalk";

        /// <summary>Unequip: <paramref name="memberId"/> is a living party member wearing a knot (otherwise InvalidItemTarget)
        /// and the bag can take it (otherwise BagFull).</summary>
        internal static RejectReason ValidateUnequip(World w, int memberId)
        {
            Creature m = PartyMember(w, memberId);
            if (m == null || m.KnotId == null) return RejectReason.InvalidItemTarget;
            return w.Bag.CanAccept(m.KnotId, 1, StackMax(w, m.KnotId)) == 0 ? RejectReason.BagFull : RejectReason.None;
        }

        /// <summary>The living party member (hero or ally) with this Id, or null.</summary>
        internal static Creature PartyMember(World w, int id)
        {
            Creature c = w.Get(id);
            if (c == null || c.Hp <= 0) return null;
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                if (party[i] == c) return c;
            }
            return null;
        }

        /// <summary>
        /// R-022 "마실 파티원": the hero (target none, the hero's Id or cell) or an ally at distance 1 from the hero (by Id or
        /// cell). Anything else → null.
        /// </summary>
        internal static Creature Drinker(World w, TargetRef target)
        {
            Creature hero = w.Hero;
            if (hero == null) return null;
            Creature c;
            switch (target.Kind)
            {
                case TargetKind.None: return hero;
                case TargetKind.Creature: c = w.Get(target.CreatureId); break;
                default: c = w.Floor != null ? w.CreatureAt(target.Cell) : null; break;
            }
            if (c == null || c.Hp <= 0) return null;
            if (c == hero) return hero;
            if (c.Side != Side.Ally || PartyMember(w, c.Id) == null) return null;
            return Pos.Chebyshev(c.Pos, hero.Pos) == 1 ? c : null;
        }

        /// <summary>Item category name (item_decks.json card) → enum, like the generator's mapping.</summary>
        internal static ItemCategory CategoryOf(string name)
        {
            IReadOnlyList<string> names = ContentLoader.CategoryNames;
            for (int i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], name, StringComparison.Ordinal)) return ContentLoader.CategoryValues[i];
            }
            throw new InvalidOperationException("unknown item category '" + name + "'");
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private static ItemStack SlotOrNull(World w, int bagSlot) =>
            bagSlot >= 0 && bagSlot < Bag.Slots ? w.Bag[bagSlot] : null;

        private static int StackMax(World w, string itemId) => w.Content.Item(itemId).StackMax;

        /// <summary>The landing cell of a throw from <paramref name="from"/> toward <paramref name="target"/>; fills
        /// <paramref name="path"/> with the cells flown over (landing included).</summary>
        private static Pos Flight(World w, Pos from, Pos target, List<Pos> path)
        {
            TileGrid g = w.Floor.Grid;
            IReadOnlyList<Pos> line = StraightLine.Cells(from, target, Pos.Chebyshev(from, target));
            Pos landing = from;
            for (int i = 0; i < line.Count; i++)
            {
                Pos p = line[i];
                if (!g.InBounds(p) || BlocksFlight(w, g, p)) break;
                path.Add(p);
                landing = p;
                if (w.CreatureAt(p) != null) break;
            }
            return landing;
        }

        /// <summary>Wall, hidden secret door, or a door nobody stands on (closed).</summary>
        private static bool BlocksFlight(World w, TileGrid g, Pos p)
        {
            Tile t = g[p];
            if (!Tiles.BlocksLineBase(t)) return false;
            return t != Tile.Door || w.CreatureAt(p) == null;
        }

        private static void Shatter(World w, ItemDef dew, Pos center, Creature thrower)
        {
            Identification.Identify(w, dew.Id);
            var affected = new List<Creature>();
            string status = null;
            int turns = 0;
            if (w.Rules.ItemEffects.TryGetValue(dew.Id, out IItemEffect fx) && fx is StatusDewEffect sd)
            {
                status = sd.StatusId;
                turns = dew.Params.TryGetValue(StatusDewEffect.ShatterTurnsParam, out int t) ? t : 0;
            }
            if (status != null && turns >= 1)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Creature c = w.CreatureAt(new Pos(center.X + dx, center.Y + dy));
                        if (c != null) affected.Add(c);
                    }
                }
            }
            var ids = new List<int>(affected.Count);
            for (int i = 0; i < affected.Count; i++) ids.Add(affected[i].Id);
            w.Emit(new ItemShatteredEvent(w.Now, center, dew.Id, ids));
            for (int i = 0; i < affected.Count; i++)
            {
                Creature c = affected[i];
                if (w.Get(c.Id) != c || c.Hp <= 0) continue;
                w.Rules.Status.Apply(w, c, status, turns, thrower);
            }
        }
    }
}
