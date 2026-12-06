using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>What an item action entry does (F-026 행동 메뉴 table).</summary>
    public enum ItemActionKind
    {
        /// <summary>Sends <see cref="ItemAction.Command"/>.</summary>
        Command,
        /// <summary>Opens the throw cursor (F-022 cursor reused).</summary>
        ThrowCursor,
        /// <summary>Ribbon with two or more recruitable neighbours: the cursor picks the wild.</summary>
        RibbonCursor,
        /// <summary>Knot: the member list (1~3 keys) → Equip.</summary>
        WearList,
    }

    /// <summary>One line of the item action menu. Disabled lines are grey with <see cref="Reason"/> and never send anything.</summary>
    public sealed class ItemAction
    {
        public ItemAction(string label, ItemActionKind kind, Command command, bool enabled, string reason)
        {
            Label = label;
            Kind = kind;
            Command = command;
            Enabled = enabled;
            Reason = reason;
        }

        public string Label { get; }

        public ItemActionKind Kind { get; }

        /// <summary>The Core command of a <see cref="ItemActionKind.Command"/> line; otherwise null.</summary>
        public Command Command { get; }

        public bool Enabled { get; }

        /// <summary>Why the line is grey (one line); null when enabled.</summary>
        public string Reason { get; }

        /// <summary>For an Equip line: the member it equips; otherwise 0.</summary>
        public int MemberId { get; internal set; }
    }

    /// <summary>
    /// The F-026 item action menu as data (pure: reads the world, changes nothing). Lines in table order:
    /// <list type="table">
    /// <item>dew: 마시기 (<c>UseItem(slot, hero)</c>), 먹이기: &lt;name&gt; per adjacent living ally (party order), 던지기, 버리기.</item>
    /// <item>charm: 읽기 (<c>UseItem(slot)</c> — a choice may follow), 던지기, 버리기.</item>
    /// <item>fruit: 먹기 (<c>UseItem(slot)</c>), 던지기, 버리기.</item>
    /// <item>ribbon: 건네기 — one recruitable neighbour (Targeting.ForRibbon) → <c>UseItem(slot, that wild)</c>, two or more → the
    /// cursor, none → grey "곁에 건넬 정령이 없어요"; 던지기, 버리기.</item>
    /// <item>knot: 달기 → the member list (<see cref="WearOptions"/>), 던지기, 버리기.</item>
    /// <item>special (revival lamp): 던지기, 버리기 (the menu shows "가방에 있으면 쓰러질 때 저절로 켜져요").</item>
    /// </list>
    /// </summary>
    public static class ItemActions
    {
        /// <summary>Lines for bag slot <paramref name="slot"/>; empty slot / no hero → empty list.</summary>
        public static IReadOnlyList<ItemAction> For(World w, int slot)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            var list = new List<ItemAction>();
            Creature hero = w.Hero;
            ItemStack stack = slot >= 0 && slot < Core.State.Bag.Slots ? w.Bag[slot] : null;
            if (hero == null || stack == null || !w.Content.TryGetItem(stack.ItemId, out ItemDef def)) return list.AsReadOnly();
            switch (def.Category)
            {
                case ItemCategory.Dew:
                    list.Add(Cmd(WindowTexts.Drink, Command.UseItem(slot, TargetRef.Creature(hero.Id))));
                    IReadOnlyList<Creature> allies = w.Allies;
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Creature a = allies[i];
                        if (a.Hp > 0 && Pos.Chebyshev(a.Pos, hero.Pos) == 1)
                            list.Add(Cmd(WindowTexts.FeedPrefix + WindowTexts.CreatureName(a), Command.UseItem(slot, TargetRef.Creature(a.Id))));
                    }
                    break;
                case ItemCategory.Charm:
                    list.Add(Cmd(WindowTexts.Read, Command.UseItem(slot)));
                    break;
                case ItemCategory.Fruit:
                    list.Add(Cmd(WindowTexts.Eat, Command.UseItem(slot)));
                    break;
                case ItemCategory.Ribbon:
                {
                    TargetList near = Targeting.ForRibbon(w);
                    if (near.Ordered.Count == 1)
                        list.Add(Cmd(WindowTexts.Give, Command.UseItem(slot, TargetRef.Creature(near.Ordered[0].CreatureId))));
                    else if (near.Ordered.Count > 1)
                        list.Add(new ItemAction(WindowTexts.Give, ItemActionKind.RibbonCursor, null, true, null));
                    else
                        list.Add(new ItemAction(WindowTexts.Give, ItemActionKind.Command, null, false, WindowTexts.NoRibbonTarget));
                    break;
                }
                case ItemCategory.Knot:
                    list.Add(new ItemAction(WindowTexts.Wear, ItemActionKind.WearList, null, true, null));
                    break;
            }
            list.Add(new ItemAction(WindowTexts.ThrowText, ItemActionKind.ThrowCursor, null, true, null));
            list.Add(Cmd(WindowTexts.DropText, Command.Drop(slot)));
            return list.AsReadOnly();
        }

        /// <summary>
        /// Knot "달기" member list: hero and allies (party order, living). A member already wearing this knot kind is grey with
        /// "이미 같은 매듭을 지녔어요" (R-022, F-026 AC-09) and sends nothing; the others send <c>Equip(slot, member)</c>.
        /// </summary>
        public static IReadOnlyList<ItemAction> WearOptions(World w, int slot)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            var list = new List<ItemAction>();
            ItemStack stack = slot >= 0 && slot < Core.State.Bag.Slots ? w.Bag[slot] : null;
            if (stack == null) return list.AsReadOnly();
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                Creature m = party[i];
                if (m.Hp <= 0) continue;
                string label = WindowTexts.Wear + ": " + WindowTexts.CreatureName(m) + (m.Side == Side.Hero ? " (주인공)" : string.Empty);
                bool same = string.Equals(m.KnotId, stack.ItemId, StringComparison.Ordinal);
                var a = same
                    ? new ItemAction(label, ItemActionKind.Command, null, false, WindowTexts.SameKnot)
                    : new ItemAction(label, ItemActionKind.Command, Command.Equip(slot, m.Id), true, null);
                a.MemberId = m.Id;
                list.Add(a);
            }
            return list.AsReadOnly();
        }

        /// <summary>Extra note shown in the menu for items that cannot be used (revival lamp); none → null.</summary>
        public static string Note(World w, int slot)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            ItemStack stack = slot >= 0 && slot < Core.State.Bag.Slots ? w.Bag[slot] : null;
            if (stack == null || !w.Content.TryGetItem(stack.ItemId, out ItemDef def)) return null;
            return def.Category == ItemCategory.Special ? WindowTexts.LampNote : null;
        }

        private static ItemAction Cmd(string label, Command c) => new ItemAction(label, ItemActionKind.Command, c, true, null);
    }
}
