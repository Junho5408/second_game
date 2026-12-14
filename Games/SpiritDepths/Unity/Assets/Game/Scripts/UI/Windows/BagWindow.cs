using System.Collections.Generic;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using BagState = SpiritDepths.Core.State.Bag;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The bag (F-026 가방, <see cref="WindowId.Bag"/>, IC-18 <c>win-bag</c>, <c>bag-slot-0..15</c>): 16 slots in a 4×4 grid
    /// with the item icon (the board's picture <c>BoardView.ItemSprite</c> — unidentified kinds: template in the assigned colour /
    /// charm paper with the assigned glyph only, AD-62; key fallback <see cref="ItemIcons"/>), the shown name
    /// (R-023 — never an unidentified kind's id) and the count. Opened by I or the HUD "가방" button.
    /// Arrows/WASD move the selection, Enter or a click opens the slot's action menu (<see cref="ItemMenuWindow"/>), Esc or I
    /// closes. Modal, order 300: no command while it is open, the time does not pass (AC-01).
    /// </summary>
    public sealed class BagWindow : WindowBase
    {
        public const string PanelName = "win-bag";
        public const string DetailName = "bag-detail";
        public const string HintName = "bag-hint";

        public BagWindow(WindowContext ctx) : base(ctx)
        {
        }

        public static string SlotName(int i) => "bag-slot-" + WindowTexts.Num(i);

        public override WindowId Id => WindowId.Bag;

        public override int Order => 300;

        public override bool Visible => base.Visible && Ctx.World != null;

        /// <summary>The selected slot (0..15).</summary>
        public int Selected { get; private set; }

        protected override void OnOpen(object arg)
        {
            Selected = arg is int i && i >= 0 && i < BagState.Slots ? i : 0;
        }

        public override bool HandleInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (f.Pressed.Has(GameKey.Escape) || Keys.Pressed(f, KeyAction.Bag))
            {
                Close();
                return true;
            }
            int col = Selected % WindowLayout.BagColumns, row = Selected / WindowLayout.BagColumns;
            int n = WindowLayout.BagColumns;
            if (Left(f)) col = (col + n - 1) % n;
            else if (Right(f)) col = (col + 1) % n;
            else if (Up(f)) row = (row + n - 1) % n;
            else if (Down(f)) row = (row + 1) % n;
            else if (ConfirmKey(f)) OpenMenu(Selected);
            int next = row * n + col;
            if (next != Selected)
            {
                Selected = next;
                Changed();
            }
            return true;
        }

        /// <summary>Selects the slot and opens its action menu (empty slot → only selects).</summary>
        public void OpenMenu(int slot)
        {
            if (slot < 0 || slot >= BagState.Slots) return;
            Selected = slot;
            Changed();
            World w = Ctx.World;
            if (w == null || w.Bag[slot] == null) return;
            Ctx.ItemMenu?.Open(slot);
        }

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            World world = Ctx.World;
            WindowLayout.BagRects r = WindowLayout.Bag(w, h);
            BagState bag = world.Bag;
            int used = BagState.Slots - bag.FreeSlots;
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, WindowTexts.BagTitle + "  (" + WindowTexts.Num(used) + "/" + WindowTexts.Num(BagState.Slots) + ")",
                UiStyles.SubHeading));
            int icon = WindowLayout.Px(32, w, h), inset = WindowLayout.Px(6, w, h);
            for (int i = 0; i < BagState.Slots; i++)
            {
                Rect cell = r.Slots[i];
                ItemStack s = bag[i];
                string text = s == null ? WindowTexts.BagEmptySlot : WindowTexts.ItemName(world, s.ItemId) + "\n×" + WindowTexts.Num(s.Count);
                int slot = i;
                items.Add(UiItems.Button(SlotName(i), cell, text, i == Selected ? UiStyles.Primary : UiStyles.Default,
                    () => OpenMenu(slot), enabled).WithSound(UiSounds.Soft));
                if (s != null)
                {
                    // AD-62: the board's own picture (assigned dew colour, charm paper + glyph); the key stays as the fallback.
                    UiItem it = UiItems.Icon(null, new Rect(cell.x + inset, cell.y + inset, icon, icon), ItemIcons.Key(world, s.ItemId));
                    it.Sprite = Ctx.S.Board?.ItemSprite(world, s.ItemId);
                    items.Add(it);
                }
            }
            ItemStack sel = bag[Selected];
            string detail = sel == null
                ? string.Empty
                : WindowTexts.ItemName(world, sel.ItemId) + " ×" + WindowTexts.Num(sel.Count) + "\n" + WindowTexts.ItemDescription(world, sel.ItemId);
            items.Add(UiItems.Label(DetailName, r.Detail, detail, UiStyles.Body));
            items.Add(UiItems.Label(HintName, r.Hint, WindowTexts.BagHint, UiStyles.Subtle));
        }
    }
}
