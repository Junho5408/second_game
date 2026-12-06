using System;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Inventory
{
    /// <summary>
    /// Bag commands (IC-10f, R-022): PickUp, Drop, the UseItem dispatch to <see cref="RuleSet.ItemEffects"/> and the answer
    /// to a pending item target choice. Stateless. Validate methods change nothing (R-029); the other methods are called only
    /// after their check passed. Bag slot rejections (outside 0..15 or empty) use InvalidItemTarget — R-029 has no
    /// dedicated code for a missing item.
    /// </summary>
    public static class InventoryRules
    {
        /// <summary>No item pile under the hero → NothingHere; not even one of the top stack fits in the bag → BagFull.</summary>
        public static RejectReason ValidatePickUp(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            ItemStack top = TopUnderHero(w);
            if (top == null) return RejectReason.NothingHere;
            return w.Bag.CanAccept(top.ItemId, top.Count, StackMax(w, top.ItemId)) == 0 ? RejectReason.BagFull : RejectReason.None;
        }

        /// <summary>
        /// R-022: picks up the top stack of the hero's cell — same-kind slots first (up to stackMax), then empty slots; what
        /// does not fit stays on the floor. ItemPickedUp(item, count taken, left on the floor), memory of the cell updated,
        /// time 1.0.
        /// </summary>
        public static void PickUp(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidatePickUp(w) != RejectReason.None) throw new InvalidOperationException("PickUp is not valid now");
            Creature hero = w.Hero;
            ItemStack top = TopUnderHero(w);
            string itemId = top.ItemId;
            int count = top.Count;
            int put = w.Bag.Add(itemId, count, StackMax(w, itemId));
            w.Floor.TakeTopItem(hero.Pos, put);
            w.UpdateMemory();
            w.Emit(new ItemPickedUpEvent(w.Now, itemId, put, count - put));
            ActionClock.Spend(w, hero, RuleCosts.PickUp, ActionKind.Item);
        }

        /// <summary>
        /// R-022 Drop: the whole slot goes on top of the hero's cell (a same-kind top stack absorbs it). ItemPlaced(Drop),
        /// memory of the cell updated, time 1.0.
        /// </summary>
        public static void Drop(World w, int bagSlot)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidateDrop(w, bagSlot) != RejectReason.None) throw new InvalidOperationException("Drop(" + bagSlot + ") is not valid now");
            Creature hero = w.Hero;
            ItemStack s = w.Bag[bagSlot];
            string itemId = s.ItemId;
            int count = s.Count;
            w.Bag.RemoveAt(bagSlot, count);
            w.Floor.PutItem(hero.Pos, itemId, count);
            w.UpdateMemory();
            w.Emit(new ItemPlacedEvent(w.Now, hero.Pos, itemId, count, PlaceReason.Drop));
            ActionClock.Spend(w, hero, RuleCosts.Drop, ActionKind.Item);
        }

        /// <summary>
        /// UseItem check: bag slot outside 0..15 or empty → InvalidItemTarget; knots and the revival lamp can never be used
        /// (R-022 table) → InvalidItemTarget; no item effect registered for the item → NotSupported; otherwise the effect's
        /// <see cref="IItemEffect.ValidateTarget"/> (the R-022 target table — the ribbon answers with the R-015 codes).
        /// </summary>
        public static RejectReason ValidateUse(World w, int bagSlot, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            ItemStack s = SlotOrNull(w, bagSlot);
            if (s == null || w.Hero == null) return RejectReason.InvalidItemTarget;
            ItemDef def = w.Content.Item(s.ItemId);
            if (def.Category == ItemCategory.Knot || def.Category == ItemCategory.Special) return RejectReason.InvalidItemTarget;
            if (!w.Rules.ItemEffects.TryGetValue(def.Id, out IItemEffect effect)) return RejectReason.NotSupported;
            return effect.ValidateTarget(w, def, target);
        }

        /// <summary>
        /// R-022 UseItem: one item leaves the bag → ItemUsed(hero, item, the target creature or null) → a dew or charm kind is
        /// identified (R-023, with the last-one rule) → the effect's <see cref="IItemEffect.Apply"/> (it may create
        /// <see cref="PendingState.Item"/>) → the hero spends 1.0 × multipliers (ActionKind.Item). The hero's next action time
        /// is therefore read time + 1.0 whether a choice is pending or not.
        /// </summary>
        public static void Use(World w, int bagSlot, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidateUse(w, bagSlot, target) != RejectReason.None) throw new InvalidOperationException("UseItem(" + bagSlot + ") is not valid now");
            Creature hero = w.Hero;
            string itemId = w.Bag[bagSlot].ItemId;
            ItemDef def = w.Content.Item(itemId);
            IItemEffect effect = w.Rules.ItemEffects[itemId];
            w.Bag.RemoveAt(bagSlot, 1);
            w.Emit(new ItemUsedEvent(w.Now, hero.Id, itemId, TargetId(w, target)));
            if (def.Category == ItemCategory.Dew || def.Category == ItemCategory.Charm) Identification.Identify(w, itemId);
            effect.Apply(w, def, target);
            ActionClock.Spend(w, hero, RuleCosts.UseItem, ActionKind.Item);
        }

        /// <summary>
        /// ChooseItemTarget (R-022, time 0 — the cost was paid by UseItem): the pending choice ends, then the effect's
        /// <see cref="IItemEffect.ApplyChoice"/> runs with <paramref name="choice"/>. Call after the check
        /// (no choice pending → NoChoicePending, not a candidate → InvalidItemTarget with the choice kept).
        /// </summary>
        public static void ResolveItemChoice(World w, ChoiceRef choice)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidateItemChoice(w, choice) != RejectReason.None) throw new InvalidOperationException("ChooseItemTarget(" + choice + ") is not valid now");
            ItemChoice pending = w.Pending.Item;
            ItemDef def = w.Content.Item(pending.ItemId);
            IItemEffect effect = w.Rules.ItemEffects[pending.ItemId];
            w.Pending.Item = null;
            effect.ApplyChoice(w, def, choice);
        }

        // =====================================================================================
        // internal (command handlers)
        // =====================================================================================

        /// <summary>Bag slot outside 0..15 or empty (or no floor / hero) → InvalidItemTarget.</summary>
        internal static RejectReason ValidateDrop(World w, int bagSlot)
        {
            if (w.Floor == null || w.Hero == null) return RejectReason.InvalidItemTarget;
            return SlotOrNull(w, bagSlot) == null ? RejectReason.InvalidItemTarget : RejectReason.None;
        }

        /// <summary>No pending item choice → NoChoicePending; <paramref name="choice"/> not among the candidates →
        /// InvalidItemTarget (R-022); the item's effect is not registered → NotSupported.</summary>
        internal static RejectReason ValidateItemChoice(World w, ChoiceRef choice)
        {
            ItemChoice pending = w.Pending.Item;
            if (pending == null) return RejectReason.NoChoicePending;
            bool candidate = false;
            for (int i = 0; i < pending.Candidates.Count; i++)
            {
                if (pending.Candidates[i] == choice)
                {
                    candidate = true;
                    break;
                }
            }
            if (!candidate) return RejectReason.InvalidItemTarget;
            return w.Rules.ItemEffects.ContainsKey(pending.ItemId) ? RejectReason.None : RejectReason.NotSupported;
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private static ItemStack TopUnderHero(World w)
        {
            Creature hero = w.Hero;
            if (w.Floor == null || hero == null) return null;
            return w.Floor.PileAt(hero.Pos)?.Top;
        }

        private static ItemStack SlotOrNull(World w, int bagSlot) =>
            bagSlot >= 0 && bagSlot < Bag.Slots ? w.Bag[bagSlot] : null;

        private static int StackMax(World w, string itemId) => w.Content.Item(itemId).StackMax;

        /// <summary>ItemUsed target: a creature target's Id, the creature on a cell target, otherwise null.</summary>
        private static int? TargetId(World w, TargetRef target)
        {
            switch (target.Kind)
            {
                case TargetKind.Creature: return target.CreatureId;
                case TargetKind.Cell:
                    Creature c = w.Floor != null ? w.CreatureAt(target.Cell) : null;
                    return c?.Id;
                default: return null;
            }
        }
    }
}
