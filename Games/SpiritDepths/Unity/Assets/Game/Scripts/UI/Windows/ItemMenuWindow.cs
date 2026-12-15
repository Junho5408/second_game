using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The item action menu (F-026 행동 메뉴, <see cref="WindowId.ItemMenu"/>, IC-18 <c>win-item-menu</c>; rows
    /// <c>item-menu-1..n</c>). <see cref="Open"/>'s argument is the bag slot (int). Lines come from <see cref="ItemActions"/>
    /// and are numbered from 1: a number key, arrows + Enter or a click picks one, Esc goes back to the bag. A grey line shows
    /// its reason and sends nothing (AC-09). The knot "달기" line switches to the member page (1~3 keys), Esc back to the actions.
    /// A command line sends its command (same path as keys) and closes the menu and the bag; "던지기" and a ribbon with two or
    /// more neighbours close them and start the cursor (<see cref="CursorWindow"/>). Modal, order 400 (over the bag).
    /// </summary>
    public sealed class ItemMenuWindow : WindowBase
    {
        public const string PanelName = "win-item-menu";
        public const string HintName = "item-menu-hint";

        private IReadOnlyList<ItemAction> _entries = new List<ItemAction>().AsReadOnly();
        private bool _wearPage;
        private int _selected;
        private string _message;

        public ItemMenuWindow(WindowContext ctx) : base(ctx)
        {
        }

        public static string RowName(int number) => "item-menu-" + WindowTexts.Num(number);

        public override WindowId Id => WindowId.ItemMenu;

        public override int Order => 400;

        public override bool Visible => base.Visible && Ctx.World != null;

        /// <summary>The bag slot this menu is for; −1 when closed.</summary>
        public int Slot { get; private set; } = -1;

        /// <summary>True on the knot member page.</summary>
        public bool WearPage => _wearPage;

        /// <summary>The lines shown now (the member page lines on the knot page).</summary>
        public IReadOnlyList<ItemAction> Entries => _entries;

        /// <summary>Labels of the shown lines, in order (tests, F-026 AC-02).</summary>
        public IReadOnlyList<string> Labels
        {
            get
            {
                var l = new List<string>(_entries.Count);
                for (int i = 0; i < _entries.Count; i++) l.Add(_entries[i].Label);
                return l.AsReadOnly();
            }
        }

        protected override bool CanOpen(object arg) =>
            base.CanOpen(arg) && arg is int slot && slot >= 0 && slot < Core.State.Bag.Slots && Ctx.World.Bag[slot] != null;

        protected override void OnOpen(object arg)
        {
            Slot = (int)arg;
            _wearPage = false;
            _selected = 0;
            _message = null;
            Reload();
        }

        protected override void OnClose()
        {
            Slot = -1;
            _wearPage = false;
            _message = null;
        }

        private void Reload()
        {
            World w = Ctx.World;
            _entries = w == null || Slot < 0 ? new List<ItemAction>().AsReadOnly()
                : _wearPage ? ItemActions.WearOptions(w, Slot) : ItemActions.For(w, Slot);
            if (_selected >= _entries.Count) _selected = 0;
            Changed();
        }

        protected override bool HandleWindowInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (f.Pressed.Has(GameKey.Escape))
            {
                Back();
                return true;
            }
            int n = NumberKey(f);
            if (n > 0)
            {
                if (n <= _entries.Count) Choose(n);
                return true;
            }
            if (ConfirmKey(f))
            {
                if (_entries.Count > 0) Choose(_selected + 1);
                return true;
            }
            int next = MoveSelection(f, _selected, _entries.Count);
            if (next != _selected)
            {
                _selected = next;
                Changed();
            }
            return true;
        }

        /// <summary>Esc: member page → actions; actions → back to the bag (the bag stays open).</summary>
        public void Back()
        {
            if (_wearPage)
            {
                _wearPage = false;
                _selected = 0;
                _message = null;
                Reload();
                return;
            }
            Close();
        }

        /// <summary>Picks line <paramref name="number"/> (1-based). A grey line only shows its reason.</summary>
        public void Choose(int number)
        {
            if (!IsOpen || number < 1 || number > _entries.Count) return;
            ItemAction a = _entries[number - 1];
            _selected = number - 1;
            if (!a.Enabled)
            {
                _message = a.Reason;
                Changed();
                return;
            }
            int slot = Slot;
            switch (a.Kind)
            {
                case ItemActionKind.WearList:
                    _wearPage = true;
                    _selected = 0;
                    _message = null;
                    Reload();
                    return;
                case ItemActionKind.ThrowCursor:
                    CloseWithBag();
                    Ctx.Cursor?.BeginThrow(slot);
                    return;
                case ItemActionKind.RibbonCursor:
                    CloseWithBag();
                    Ctx.Cursor?.BeginRibbon(slot);
                    return;
                default:
                    Send(a.Command);
                    return;
            }
        }

        private void Send(Command c)
        {
            if (c == null) return;
            CloseWithBag();
            Ctx.Submit(c);
        }

        private void CloseWithBag()
        {
            Close();
            Ctx.Bag?.Close();
        }

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            World world = Ctx.World;
            ItemStack s = Slot >= 0 ? world.Bag[Slot] : null;
            if (s == null)
            {
                return;   // the slot emptied while open (should not happen: time stands still)
            }
            string name = WindowTexts.ItemName(world, s.ItemId);
            string title = _wearPage ? name + WindowTexts.WearTitleSuffix : name + " ×" + WindowTexts.Num(s.Count);
            string note = ItemActions.Note(world, Slot);
            string desc = WindowTexts.ItemDescription(world, s.ItemId);
            if (note != null) desc = desc + "\n" + note;
            WindowLayout.ListRects r = WindowLayout.List(w, h, _entries.Count, note != null ? 3 : 2, 480);
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, title, UiStyles.SubHeading));
            items.Add(UiItems.Label(null, r.Desc, desc, UiStyles.Body));
            for (int i = 0; i < _entries.Count; i++)
            {
                ItemAction a = _entries[i];
                string text = WindowTexts.Num(i + 1) + "  " + a.Label + (a.Enabled || a.Reason == null ? string.Empty : "  — " + a.Reason);
                int number = i + 1;
                // A grey line stays clickable as a disabled button: IMGUI draws it grey; the reason is part of its text.
                items.Add(UiItems.Button(RowName(number), r.Rows[i], text, i == _selected ? UiStyles.Primary : UiStyles.Default,
                    () => Choose(number), enabled && a.Enabled).WithSound(UiSounds.Soft));
            }
            items.Add(UiItems.Label(HintName, r.Hint, _message ?? WindowTexts.MenuHint, _message != null ? UiStyles.Warning : UiStyles.Subtle));
        }
    }
}
