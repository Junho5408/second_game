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

        protected override bool HandleWindowInput(InputFrame f)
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

        /// <summary>
        /// P-56: window chrome; 4×4 slots 24×24 up (slot chrome, the selected one with a 1 up #FFE9A8 border) holding the item picture
        /// 16×16 up and, for a count above 1, a pixel-font count at the lower right; the slot's name is its tooltip (its Text stays as
        /// data, transparent). On the right a 140 up description panel: name (title 10 up), description (body 8 up), what can be done
        /// (7 up dim). A slot click is <c>sfx_ui_soft</c>.
        /// </summary>
        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            World world = Ctx.World;
            WindowLayout.BagRects r = WindowLayout.Bag(w, h);
            int u = UiZoom.U(w, h);
            BagState bag = world.Bag;
            int used = BagState.Slots - bag.FreeSlots;
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, WindowTexts.BagTitle + "  (" + WindowTexts.Num(used) + "/" + WindowTexts.Num(BagState.Slots) + ")",
                UiStyles.Title));
            for (int i = 0; i < BagState.Slots; i++)
            {
                Rect cell = r.Slots[i];
                ItemStack s = bag[i];
                string name = s == null ? null : WindowTexts.ItemName(world, s.ItemId);
                string text = s == null ? WindowTexts.BagEmptySlot : name + "\n×" + WindowTexts.Num(s.Count);
                int slot = i;
                UiItem b = UiItems.Button(SlotName(i), cell, text, i == Selected ? UiStyles.SlotButtonSelected : UiStyles.SlotButton,
                    () => OpenMenu(slot), enabled).WithSound(UiSounds.Soft);
                b.TextColor = new Color32(0, 0, 0, 0);
                b.Tooltip = name;
                items.Add(b);
                if (s != null)
                {
                    // AD-62: the board's own picture (assigned dew colour, charm paper + glyph); the key stays as the fallback.
                    UiItem it = UiItems.Icon(null, new Rect(cell.x + 4 * u, cell.y + 4 * u, 16 * u, 16 * u), ItemIcons.Key(world, s.ItemId));
                    it.Sprite = Ctx.S.Board?.ItemSprite(world, s.ItemId);
                    it.ClickThrough = true;
                    items.Add(it);
                    if (s.Count > 1)
                    {
                        string n = WindowTexts.Num(s.Count);
                        Vector2Int sz = PixelTextCache.SizeUp(n);
                        UiItem num = UiItems.Icon(CountName(i), new Rect(cell.xMax - (sz.x + 1) * u, cell.yMax - (sz.y + 1) * u, sz.x * u, sz.y * u), null);
                        num.Sprite = Ctx.S.PixelText.Get(n, UiPalette.BodyText);
                        num.Text = n;
                        num.ClickThrough = true;
                        items.Add(num);
                    }
                }
            }
            ItemStack sel = bag[Selected];
            Rect d = r.Detail;
            items.Add(UiItems.Panel(null, d, null, UiStyles.Slot));
            string title = sel == null ? string.Empty : WindowTexts.ItemName(world, sel.ItemId) + " ×" + WindowTexts.Num(sel.Count);
            items.Add(UiItems.Label(TitleName, new Rect(d.x + 3 * u, d.y + 2 * u, d.width - 6 * u, 12 * u), title, UiStyles.Title));
            string detail = sel == null
                ? string.Empty
                : WindowTexts.ItemName(world, sel.ItemId) + " ×" + WindowTexts.Num(sel.Count) + "\n" + WindowTexts.ItemDescription(world, sel.ItemId);
            UiItem body = UiItems.Label(DetailName, new Rect(d.x + 3 * u, d.y + 15 * u, d.width - 6 * u, d.height - 18 * u),
                sel == null ? string.Empty : WindowTexts.ItemDescription(world, sel.ItemId), UiStyles.Body);
            body.Tooltip = null;
            items.Add(body);
            DetailText = detail;
            items.Add(UiItems.Label(HintName, r.Hint, WindowTexts.BagHint, UiStyles.Dim));
        }

        /// <summary>The selected slot's name, count and description (the description panel's whole text, tests).</summary>
        public string DetailText { get; private set; }

        /// <summary>Description panel title (name × count).</summary>
        public const string TitleName = "bag-detail-title";

        /// <summary>Slot i's pixel-font count.</summary>
        public static string CountName(int i) => SlotName(i) + "-n";
    }
}
