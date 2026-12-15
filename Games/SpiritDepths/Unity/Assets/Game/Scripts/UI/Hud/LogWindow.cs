using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The full message log (F-024 "L로 전체 100줄", IC-18 <c>log-full</c>, <see cref="WindowId.Log"/>), registered by the screens
    /// install. Opened by the Log action key (default L, InputRouter → WindowHost) or a click on <c>hud-log</c>. Modal: while open it
    /// takes every input (no game command, time does not pass). Esc / the Log action key / Enter / keypad Enter / the close button
    /// close it (keys through <c>Services.Keys</c>, IC-21a R-7); the MoveN / MoveS keys, ↑ / ↓ and keypad 8 / 2 and the wheel
    /// scroll one line (wheel: 3 lines). Shows <c>World.Log</c> (Core keeps the last 100 lines, F-024 AC-05), newest at the
    /// bottom; <see cref="Scroll"/> = lines hidden below. The body is one lower-left anchored, non-wrapping label sized from a
    /// conservative line height (<see cref="UiLayout.LogLineHeight"/>), so the newest lines are never clipped (review 016 R-4).
    /// </summary>
    public sealed class LogWindow : IWindow
    {
        public const string TitleText = "메시지 기록 (최근 100줄)";
        public const string CloseText = "닫기 (L·Esc)";
        public const string HintText = "↑↓ 휠: 넘기기";

        private readonly AppServices _s;
        private readonly List<UiItem> _items = new List<UiItem>();
        private int _kW = -1, _kH, _kCount, _kScroll = -1;
        private object _kWorld, _kLast;

        public LogWindow(AppServices services)
        {
            _s = services;
        }

        public WindowId Id => WindowId.Log;

        public bool IsOpen { get; private set; }

        public bool IsModal => true;

        /// <summary>A modal: IC-18 order 400 (review 016 W-3).</summary>
        public int Order => 400;

        public bool Visible => IsOpen && _s.Host?.Session != null;

        /// <summary>Newest lines hidden below the visible page (0 = the newest line is visible).</summary>
        public int Scroll { get; private set; }

        /// <summary>Lines that fit at the last Build size (≥ 1).</summary>
        public int PageLines { get; private set; } = 1;

        /// <summary>Lines currently shown (tests).</summary>
        public int ShownLines { get; private set; }

        private readonly ModalChrome _modal = new ModalChrome();
        private Rect? _frame;

        public void Open(object arg)
        {
            IsOpen = true;
            _modal.Reset();
            Scroll = 0;
        }

        public void Close() => IsOpen = false;

        public bool HandleInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (_modal.OutsideClick(f, _frame)) f = InputFrame.Key(GameKey.Escape);   // 067 P-51: outside click = Esc
            KeyMap keys = _s.Keys ?? KeyMap.Default();
            if (f.Pressed.Has(GameKey.Escape) || keys.Pressed(f, KeyAction.Log) || f.Pressed.Has(GameKey.Enter) || f.Pressed.Has(GameKey.NumEnter))
            {
                Close();
                return true;
            }
            int delta = 0;
            if (keys.Pressed(f, KeyAction.MoveN) || f.Pressed.Has(GameKey.Up) || f.Pressed.Has(GameKey.Num8)) delta++;
            if (keys.Pressed(f, KeyAction.MoveS) || f.Pressed.Has(GameKey.Down) || f.Pressed.Has(GameKey.Num2)) delta--;
            if (f.WheelDelta > 0) delta += 3;
            else if (f.WheelDelta < 0) delta -= 3;
            if (delta != 0) ScrollBy(delta);
            return true;
        }

        /// <summary>Scrolls toward older (+) or newer (−) lines, clamped to the log.</summary>
        public void ScrollBy(int lines)
        {
            int count = _s.Host?.Session != null ? _s.Host.Session.World.Log.Lines.Count : 0;
            int max = Mathf.Max(0, count - PageLines);
            Scroll = Mathf.Clamp(Scroll + lines, 0, max);
        }

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = _s.Host.Session.World;
            IReadOnlyList<LogLine> lines = w.Log.Lines;
            object last = lines.Count > 0 ? lines[lines.Count - 1] : null;
            if (_kW != screenWidth || _kH != screenHeight || _kCount != lines.Count || _kScroll != Scroll ||
                !ReferenceEquals(_kWorld, w) || !ReferenceEquals(_kLast, last))
            {
                _kW = screenWidth;
                _kH = screenHeight;
                _kCount = lines.Count;
                _kScroll = Scroll;
                _kWorld = w;
                _kLast = last;
                _items.Clear();
                Make(lines, screenWidth, screenHeight);
            }
            UiItems.AddAll(into, _items);
        }

        private void Make(IReadOnlyList<LogLine> lines, int w, int h)
        {
            IReadOnlyDictionary<string, Rect> r = UiLayout.LogFull(w, h);
            Rect panel = r[UiNames.LogFull];
            Rect close = r[UiNames.BtnLogClose];
            int u = UiZoom.U(w, h);
            int inset = 8 * u, titleH = 14 * u, lineH = UiLayout.LogLineHeight(w, h);
            var body = new Rect(panel.x + inset, panel.y + inset + titleH, panel.width - 2 * inset, Mathf.Max(lineH, close.y - inset - (panel.y + inset + titleH)));
            PageLines = Mathf.Max(1, Mathf.FloorToInt((body.height - 2 * UiLayout.LogBodyPadding) / lineH));
            int max = Mathf.Max(0, lines.Count - PageLines);
            if (Scroll > max) Scroll = max;
            _kScroll = Scroll;
            int end = lines.Count - Scroll, start = Mathf.Max(0, end - PageLines);
            var sb = new StringBuilder();
            for (int i = start; i < end; i++)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(lines[i].Text);
            }
            ShownLines = end - start;
            string title = TitleText + "  " + (start + 1).ToString(CultureInfo.InvariantCulture) + "–" + end.ToString(CultureInfo.InvariantCulture) +
                           " / " + lines.Count.ToString(CultureInfo.InvariantCulture);
            if (lines.Count == 0) title = TitleText;
            _items.Add(UiItems.Panel(UiNames.LogFull, panel, null, UiStyles.Modal));
            _items.Add(UiItems.Label(null, new Rect(panel.x + inset, panel.y + inset, panel.width - 2 * inset, titleH), title, UiStyles.Title));
            _items.Add(UiItems.Label(null, body, sb.ToString(), UiStyles.LogBody));
            _items.Add(UiItems.Label(null, new Rect(panel.x + inset, close.y, close.x - panel.x - 2 * inset, close.height), HintText, UiStyles.Dim));
            _items.Add(UiItems.Button(UiNames.BtnLogClose, close, CloseText, UiStyles.Default, Close));
            _frame = panel;
            ModalChrome.AddUnder(_items, panel, w, h);   // 067 P-51
        }
    }
}
