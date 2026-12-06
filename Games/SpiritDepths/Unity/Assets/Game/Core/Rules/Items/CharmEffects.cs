using System;
using System.Collections.Generic;
using SpiritDepths.Core.Ai;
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
    // The six charm effects of CONTENT §5.3 (reading). Internal and stateless; one file because they are tiny
    // (CODING_CONVENTION §1.1 applies to public types). Every charm takes no target (R-022: a target → InvalidItemTarget);
    // InventoryRules.Use has already consumed and identified the charm and spends the 1.0 afterwards (a pending choice does not
    // change that time, R-022). Values come from items.json params.

    /// <summary>Base of the charm effects: target none only, and no target choice unless overridden.</summary>
    internal abstract class CharmEffect : IItemEffect
    {
        public RejectReason ValidateTarget(World w, ItemDef item, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            return target.Kind == TargetKind.None && w.Hero != null ? RejectReason.None : RejectReason.InvalidItemTarget;
        }

        public void Apply(World w, ItemDef item, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (item == null) throw new ArgumentNullException(nameof(item));
            Read(w, item);
        }

        public virtual void ApplyChoice(World w, ItemDef item, ChoiceRef choice) =>
            throw new InvalidOperationException("charm '" + item?.Id + "' has no target choice");

        protected abstract void Read(World w, ItemDef item);

        /// <summary>R-022 candidates: 0 → nothing, 1 → <paramref name="applyOne"/> at once, ≥ 2 → pending choice
        /// (World.Pending.Item, then ItemChoiceRequired).</summary>
        protected static void Choose(World w, ItemDef item, List<ChoiceRef> candidates, Action<ChoiceRef> applyOne)
        {
            if (candidates.Count == 0) return;
            if (candidates.Count == 1)
            {
                applyOne(candidates[0]);
                return;
            }
            w.Pending.Item = new ItemChoice(item.Id, candidates, w.Now);
            w.Emit(new ItemChoiceRequiredEvent(w.Now, item.Id, candidates));
        }
    }

    /// <summary>"charm_temper": ATK + params.atk, DEF + params.def permanently on the hero or an ally at distance 1 from the
    /// hero (candidates in party order, R-022 choice).</summary>
    internal sealed class TemperCharmEffect : CharmEffect
    {
        protected override void Read(World w, ItemDef item)
        {
            Creature hero = w.Hero;
            var candidates = new List<ChoiceRef>();
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                Creature c = party[i];
                if (c.Hp <= 0) continue;
                if (c == hero || Pos.Chebyshev(c.Pos, hero.Pos) == 1) candidates.Add(ChoiceRef.Creature(c.Id));
            }
            Choose(w, item, candidates, choice => Temper(w, item, choice));
        }

        public override void ApplyChoice(World w, ItemDef item, ChoiceRef choice)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (item == null) throw new ArgumentNullException(nameof(item));
            Temper(w, item, choice);
        }

        private static void Temper(World w, ItemDef item, ChoiceRef choice)
        {
            if (choice.Kind != ChoiceKind.Creature) throw new ArgumentException("temper needs a creature choice", nameof(choice));
            Creature c = w.Get(choice.CreatureId) ?? throw new ArgumentException("no creature #" + choice.CreatureId, nameof(choice));
            // Stops at the engine limit (SPIRITDEPTHS-041: only an edited save gets there).
            c.PermAtk = World.SaturatingAdd(c.PermAtk, item.Params.TryGetValue("atk", out int atk) ? atk : 0, World.MaxStatBoost);
            c.PermDef = World.SaturatingAdd(c.PermDef, item.Params.TryGetValue("def", out int def) ? def : 0, World.MaxStatBoost);
        }
    }

    /// <summary>"charm_identify": one unidentified kind in the bag (bag-slot order, each kind once; floor items are not
    /// candidates) is identified (R-022 choice). None → no effect.</summary>
    internal sealed class IdentifyCharmEffect : CharmEffect
    {
        protected override void Read(World w, ItemDef item)
        {
            var candidates = new List<ChoiceRef>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Bag.Slots; i++)
            {
                ItemStack s = w.Bag[i];
                if (s == null || !seen.Add(s.ItemId)) continue;
                if (!w.Content.TryGetItem(s.ItemId, out ItemDef d) || !d.Unidentified || w.Identify.IsIdentified(d.Id)) continue;
                candidates.Add(ChoiceRef.ItemKind(d.Id));
            }
            Choose(w, item, candidates, choice => Identification.Identify(w, choice.ItemId));
        }

        public override void ApplyChoice(World w, ItemDef item, ChoiceRef choice)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (choice.Kind != ChoiceKind.ItemKind) throw new ArgumentException("identify needs an item-kind choice", nameof(choice));
            Identification.Identify(w, choice.ItemId);
        }
    }

    /// <summary>
    /// "charm_map": every cell of the floor becomes remembered, every secret door is revealed (Door, TileChanged +
    /// SecretDoorRevealed, (y, x) order), every cell's remembered top item = its pile's top at this moment (none → none);
    /// hidden traps stay hidden. Then MapRevealed.
    /// </summary>
    internal sealed class MapCharmEffect : CharmEffect
    {
        protected override void Read(World w, ItemDef item)
        {
            FloorState f = w.Floor;
            if (f == null) return;
            TileGrid g = f.Grid;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (g[p] != Tile.SecretDoor) continue;
                    // Same door branch as TrapRules.Reveal — Items may not depend on Rules/Traps (ARCHITECTURE §2.1).
                    g.SetTile(p, Tile.Door);
                    w.Emit(new TileChangedEvent(w.Now, p, Tile.Door));
                    w.Emit(new SecretDoorRevealedEvent(w.Now, p));
                }
            }
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    f.SetRemembered(p, true);
                    f.SetRememberedTopItem(p, f.PileAt(p)?.Top?.ItemId);
                }
            }
            w.Emit(new MapRevealedEvent(w.Now));
        }
    }

    /// <summary>"charm_blink": the hero is teleported to <see cref="ItemRules.BlinkDestination"/> (allies stay). The
    /// destination being the hero's own cell (no other cell at all) → nothing.</summary>
    internal sealed class BlinkCharmEffect : CharmEffect
    {
        protected override void Read(World w, ItemDef item)
        {
            Creature hero = w.Hero;
            if (w.Floor == null) return;
            Pos to = ItemRules.BlinkDestination(w);
            if (to == hero.Pos) return;
            MovementRules.Teleport(w, hero, to);
        }
    }

    /// <summary>"charm_dread": every wild in party vision is scared for params.turns turns (Id order;
    /// <see cref="AlarmRules.Scare"/> — bosses are immune, StatusResisted).</summary>
    internal sealed class DreadCharmEffect : CharmEffect
    {
        protected override void Read(World w, ItemDef item)
        {
            int turns = item.Params.TryGetValue("turns", out int v) ? v : 0;
            if (turns < 1 || w.Floor == null) return;
            var wilds = new List<Creature>();
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                if (c.Side == Side.Wild && c.Hp > 0 && w.IsPartyVisible(c.Pos)) wilds.Add(c);
            }
            wilds.Sort((a, b) => a.Id.CompareTo(b.Id));
            for (int i = 0; i < wilds.Count; i++) AlarmRules.Scare(w, wilds[i], turns);
        }
    }

    /// <summary>"charm_lure": R-017 call — non-boss wilds that are 자는 중 / 돌아다님 / 살핌 become 살핌 with the hero's cell as
    /// goal (<see cref="AlarmRules.Raise"/>).</summary>
    internal sealed class LureCharmEffect : CharmEffect
    {
        protected override void Read(World w, ItemDef item)
        {
            Pos at = w.Hero.Pos;
            AlarmRules.Raise(w, at, at);
        }
    }
}
