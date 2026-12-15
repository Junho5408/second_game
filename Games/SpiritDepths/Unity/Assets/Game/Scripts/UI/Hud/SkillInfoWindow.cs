using System.Collections.Generic;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The skill info panel (F-027 6, P-53; review 067 F-2 / F-3): opened by a right click or a 0.5 s long press on a HUD skill slot
    /// (<see cref="HudLayer"/>), argument = the slot 1..3. It shows the F-026 learn-window columns one per line — name, element,
    /// "위력 n", "거리 n", "재사용 n턴", each effect — and "재사용까지 n턴" while the move cools down
    /// (<see cref="HudTexts.MoveInfoLines"/>), in a toast-chrome panel sized from its lines, 2 up above the slot, inside the screen.
    /// <para>A non-modal window (order 360: above the cell <see cref="InfoPanel"/> and the idle skill-key cursor, 350) so the router hands it the input before any command
    /// (IC-21d 3e before 3f/3i): <b>any key press only closes it</b> (Esc does not open the menu, Space does not wait, a skill key does
    /// not aim); a board click only closes it (the press is held until the release, as the cell panel does); a right click closes it
    /// (a right click on another skill slot then opens that slot's panel in the same frame through the HUD). It also closes itself when
    /// a step happens or the run changes (its numbers would be stale).</para>
    /// <para>No per-frame work (review 067 W-8): the lines and their text are made once per open (they can only change with a step or
    /// a new run, and either closes the panel), the slot rectangle once per screen size, and the items are rebuilt only when the
    /// <see cref="WindowBase"/> cache key changes (open / close, screen size, step, time, covered).</para>
    /// </summary>
    public sealed class SkillInfoWindow : WindowBase
    {
        /// <summary>Panel padding (up), line height (up), widest panel (up), smallest panel width (up).</summary>
        public const int PadUp = 3, LineUp = 9, MaxWidthUp = 180, MinWidthUp = 64;

        private object _openedStep, _openedWorld;
        private IReadOnlyList<string> _lines;
        private string _text;
        private IReadOnlyDictionary<string, Rect> _layout;
        private int _layoutW, _layoutH;

        public SkillInfoWindow(WindowContext ctx) : base(ctx)
        {
        }

        public override WindowId Id => WindowId.SkillInfo;

        public override int Order => 360;

        public override bool IsModal => false;

        /// <summary>Open, and still about the same run and step as when it opened.</summary>
        public override bool IsOpen => Opened && Ctx.Session != null && ReferenceEquals(Ctx.Session.LastResult, _openedStep) &&
                                       ReferenceEquals(Ctx.World, _openedWorld);

        public override bool Visible => base.Visible && Ctx.World != null && Lines != null;

        /// <summary>The slot shown (1..3; closed → 0).</summary>
        public int Slot => IsOpen ? _slot : 0;

        private int _slot;

        /// <summary>The panel lines of the open slot (closed or empty slot → null), made when it opened — the same list every frame.</summary>
        public IReadOnlyList<string> Lines => IsOpen ? _lines : null;

        protected override bool CanOpen(object arg) =>
            base.CanOpen(arg) && arg is int slot && slot >= 1 && slot <= 3 && HudTexts.MoveId(Ctx.World.Hero, slot) != null;

        protected override void OnOpen(object arg)
        {
            _slot = (int)arg;
            _openedStep = Ctx.Session != null ? Ctx.Session.LastResult : null;
            _openedWorld = Ctx.World;
            _lines = HudTexts.MoveInfoLines(Ctx.World, Ctx.World.Hero, _slot);
            _text = _lines != null ? string.Join("\n", _lines) : null;
        }

        protected override void OnClose()
        {
            _slot = 0;
            _lines = null;
            _text = null;
        }

        protected override bool HandleWindowInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (f.AnyPress && !f.LeftDown && !f.RightClick)
            {
                Close();   // a key only closes the panel (review 067 F-3)
                return true;
            }
            if (f.RightClick)
            {
                Close();
                return true;
            }
            if (f.ClickCell.HasValue)
            {
                Close();   // "다른 곳 클릭으로 닫힘": the board click only closes the panel
                return true;
            }
            return f.LeftDown;   // the click is reported when the button goes up (IC-21d): hold it until then
        }

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            IReadOnlyList<string> lines = Lines;
            if (lines == null) return;
            Rect slot = SlotRect(w, h);
            items.Add(UiItems.Panel(UiNames.HudMoveInfo, PanelRect(lines, slot, w, h, Ctx.S.Ui != null ? Ctx.S.Ui.Font : null), _text, UiStyles.Toast));
        }

        /// <summary>The open slot's HUD rectangle; the HUD layout is made once per screen size.</summary>
        private Rect SlotRect(int w, int h)
        {
            if (_layout == null || w != _layoutW || h != _layoutH)
            {
                _layout = UiLayout.Hud(w, h);
                _layoutW = w;
                _layoutH = h;
            }
            return _layout[UiNames.HudMove(_slot)];
        }

        /// <summary>
        /// The panel rectangle (screen pixels, whole up): width = the widest line (7 up text) + 2 × 3 up padding, at least 64 and at most
        /// 180 up; height = lines × 9 up + 2 × 3 up; 2 up above <paramref name="slot"/> (below it when there is no room), pushed inside the
        /// virtual screen with a 2 up margin.
        /// </summary>
        public static Rect PanelRect(IReadOnlyList<string> lines, Rect slot, int w, int h, Font font)
        {
            int u = UiZoom.U(w, h);
            int px = UiZoom.FontPx(UiFont.Small, u);
            int widest = 0;
            for (int i = 0; i < lines.Count; i++) widest = Mathf.Max(widest, TextMeasure.Width(lines[i], px, font));
            int wUp = Mathf.Clamp(Mathf.CeilToInt(widest / (float)u) + 2 * PadUp + 1, MinWidthUp, MaxWidthUp);
            int hUp = lines.Count * LineUp + 2 * PadUp;
            Vector2Int v = UiZoom.Virtual(w, h);
            int x = Mathf.FloorToInt(slot.x / u), y = Mathf.FloorToInt(slot.y / u) - 2 - hUp;
            if (y < 2) y = Mathf.CeilToInt(slot.yMax / u) + 2;
            x = Mathf.Clamp(x, 2, Mathf.Max(2, v.x - 2 - wUp));
            y = Mathf.Clamp(y, 2, Mathf.Max(2, v.y - 2 - hUp));
            return new Rect(x * u, y * u, wUp * u, hUp * u);
        }
    }
}
