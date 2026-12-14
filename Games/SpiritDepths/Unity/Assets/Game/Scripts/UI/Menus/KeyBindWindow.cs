using System;
using System.Collections.Generic;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using SessionSettings = SpiritDepths.Core.Session.Settings;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The key settings screen (P-67, F-027 5, IC-21h — SPIRITDEPTHS-067; <see cref="WindowId.KeyBind"/>, order 460 over the settings
    /// window, modal). Opened by the settings window's "키 설정" (title and in-run). 29 rows (the F-024 key table order,
    /// <see cref="KeyAction"/>) × two key cells, 15 rows visible (wheel / ↑↓ scroll).
    /// <list type="bullet">
    /// <item>A cell click starts capturing that cell (<see cref="Capturing"/>; one at a time — a click on another cell ends the old one
    /// unchanged) — <c>sfx_ui_soft</c>; its row is scrolled into view.</item>
    /// <item>While capturing: a bindable key (<see cref="KeyMap.IsBindable"/>) goes into the cell with the F-027 5 swap
    /// (<see cref="KeyMap.Assign"/>) — <c>sfx_ui_select</c>, the cell (and a swapped cell, same frame) white 0.15 s, a swap shows
    /// "{동작 이름}의 키와 맞바꿨어요." (in 0.15 s, 2.50 s, out 0.30 s); Backspace / Delete empty it (<c>sfx_ui_soft</c>); Esc ends the
    /// capture unchanged (<c>sfx_ui_close</c>, the window stays); other fixed keys, modifiers alone and mouse buttons are ignored silently.</item>
    /// <item>Not capturing: Esc closes ("뒤로"); "기본값으로" resets the whole table (<c>sfx_ui_click</c>, changed cells white).</item>
    /// <item>Every change: <c>GameHost.UpdateSettings(Profile.Settings.WithKeys(map.ToSettings()))</c> then <see cref="AppSettings.Apply"/>
    /// (IC-21k) — every key text (tooltips, tags, guides) shows the new key from the next frame drawn.</item>
    /// </list>
    /// </summary>
    public sealed class KeyBindWindow : WindowBase
    {
        public const int Rows = KeyMap.ActionCount, VisibleRows = 15;
        public const int WidthUp = 360, HeightUp = 300, RowUp = 14, CellWidthUp = 72, CellHeightUp = 12;
        public const float PulseSeconds = 0.8f, FlashSeconds = 0.15f, NoticeIn = 0.15f, NoticeStay = 2.50f, NoticeOut = 0.30f;

        public const string Title = "키 설정", HeaderAction = "동작", HeaderKey1 = "키 1", HeaderKey2 = "키 2", Empty = "—",
                            CaptureText = "키를 누르세요", Help1 = "칸을 클릭하고 바꿀 키를 누르세요.", Help2 = "Backspace: 비우기 · Esc: 취소",
                            DefaultsText = "기본값으로", BackText = "뒤로";

        // CODING_CONVENTION §1.4: no static readonly arrays — one instance array of every GameKey.
        private readonly GameKey[] _allKeys = (GameKey[])Enum.GetValues(typeof(GameKey));

        private float _captureAt;
        private readonly Dictionary<int, float> _flashAt = new Dictionary<int, float>();
        private float _noticeAt = -99f;

        public KeyBindWindow(WindowContext ctx) : base(ctx)
        {
        }

        public override WindowId Id => WindowId.KeyBind;

        public override int Order => 460;

        public override bool Visible => IsOpen && Ctx.S.ContentErrors.Count == 0 && Ctx.Host != null;

        /// <summary>The cell being captured (action, slot 0/1); null = none.</summary>
        public (KeyAction Action, int Slot)? Capturing { get; private set; }

        /// <summary>First visible row (0..Rows − VisibleRows).</summary>
        public int Scroll { get; private set; }

        /// <summary>The swap notice text (null = none yet).</summary>
        public string Notice { get; private set; }

        /// <summary>The notice alpha now (P-67: 0.15 s in, 2.50 s, 0.30 s out).</summary>
        public float NoticeAlpha
        {
            get
            {
                float t = Now - _noticeAt;
                if (Notice == null || t < 0f || t >= NoticeIn + NoticeStay + NoticeOut) return 0f;
                if (t < NoticeIn) return t / NoticeIn;
                if (t < NoticeIn + NoticeStay) return 1f;
                return 1f - (t - NoticeIn - NoticeStay) / NoticeOut;
            }
        }

        private float Now => (float)Ctx.S.FxTime;

        /// <summary>No run needed (the title's settings).</summary>
        protected override bool CanOpen(object arg) => Ctx.Host != null && Ctx.S.ContentErrors.Count == 0;

        protected override bool AlwaysRebuild => true;   // pulse, flashes and the notice fade

        protected override void OnOpen(object arg)
        {
            Capturing = null;
            Scroll = 0;
            Notice = null;
            _flashAt.Clear();
        }

        protected override void OnClose() => Capturing = null;

        /// <summary>The key cell name of (action, slot).</summary>
        public static string CellName(KeyAction a, int slot) => UiNames.KeyBindCell((int)a, slot);

        /// <summary>Starts capturing (action, slot) — a cell click (ends any other capture unchanged).</summary>
        public void BeginCapture(KeyAction action, int slot)
        {
            Capturing = (action, slot);
            _captureAt = Now;
            int row = (int)action;
            if (row < Scroll) Scroll = row;
            else if (row >= Scroll + VisibleRows) Scroll = row - VisibleRows + 1;
            Changed();
        }

        protected override bool HandleWindowInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (Capturing.HasValue)
            {
                (KeyAction a, int slot) = Capturing.Value;
                if (f.Pressed.Has(GameKey.Escape))
                {
                    Capturing = null;
                    Play(UiSounds.Close);
                    Changed();
                    return true;
                }
                if (f.Pressed.Has(GameKey.Backspace) || f.Pressed.Has(GameKey.Delete))
                {
                    Store(Keys.Assign(a, slot, null), a, slot);
                    Capturing = null;
                    Play(UiSounds.Soft);
                    return true;
                }
                GameKey? k = FirstBindable(f);
                if (k.HasValue)
                {
                    KeyMap before = Keys;
                    KeyMap after = before.Assign(a, slot, k.Value);
                    Capturing = null;
                    Store(after, a, slot);
                    // the swap: the slot that held the key now holds this slot's old key (or is empty)
                    for (int i = 0; i < KeyMap.ActionCount; i++)
                    {
                        for (int s = 0; s < KeyMap.Slots; s++)
                        {
                            if ((KeyAction)i == a && s == slot) continue;
                            if (before.Get((KeyAction)i, s) != after.Get((KeyAction)i, s))
                            {
                                _flashAt[i * KeyMap.Slots + s] = Now;
                                Notice = KeyMap.DisplayName((KeyAction)i) + "의 키와 맞바꿨어요.";
                                _noticeAt = Now;
                            }
                        }
                    }
                    Play(UiSounds.Select);
                    return true;
                }
                Wheel(f);
                return true;   // fixed keys, modifiers alone, mouse: ignored, still capturing
            }
            if (f.Pressed.Has(GameKey.Escape))
            {
                Close();
                return true;
            }
            if (Up(f)) ScrollBy(-1);
            else if (Down(f)) ScrollBy(+1);
            Wheel(f);
            return true;
        }

        private void Wheel(InputFrame f)
        {
            if (f.WheelDelta > 0f) ScrollBy(-3);
            else if (f.WheelDelta < 0f) ScrollBy(+3);
        }

        public void ScrollBy(int rows)
        {
            int next = Mathf.Clamp(Scroll + rows, 0, Rows - VisibleRows);
            if (next == Scroll) return;
            Scroll = next;
            Changed();
        }

        /// <summary>"기본값으로": the F-024 table; changed cells flash.</summary>
        public void ResetDefaults()
        {
            KeyMap before = Keys, after = KeyMap.Default();
            Capturing = null;
            for (int i = 0; i < KeyMap.ActionCount; i++)
            {
                for (int s = 0; s < KeyMap.Slots; s++)
                {
                    if (before.Get((KeyAction)i, s) != after.Get((KeyAction)i, s)) _flashAt[i * KeyMap.Slots + s] = Now;
                }
            }
            Store(after, null, 0);
        }

        private GameKey? FirstBindable(InputFrame f)
        {
            if (f.Pressed.IsEmpty) return null;
            foreach (GameKey k in _allKeys)
            {
                if (k != GameKey.None && f.Pressed.Has(k) && KeyMap.IsBindable(k)) return k;
            }
            return null;
        }

        /// <summary>Saves the table in the profile and applies it (IC-21k); the stored cell flashes.</summary>
        private void Store(KeyMap map, KeyAction? action, int slot)
        {
            GameHost host = Ctx.Host;
            if (action.HasValue) _flashAt[(int)action.Value * KeyMap.Slots + slot] = Now;
            if (host != null)
            {
                SessionSettings next = (host.Profile.Settings ?? SessionSettings.Default).WithKeys(map.ToSettings());
                host.UpdateSettings(next);
                AppSettings.Apply(Ctx.S, next);
            }
            else Ctx.S.Keys = map;
            Changed();
        }

        private void Play(string id) => Ctx.S.Sound?.Play(new SfxCue(id, SfxGrade.Ui), 0);

        /// <summary>P-67 capture border alpha at <paramref name="t"/> s: 0.4 ↔ 1.0, period 0.8 s (0 → 0.4, 0.4 s → 1.0).</summary>
        public static float CaptureBorderAlpha(float t) => 0.4f + 0.6f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * t / PulseSeconds));

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            int u = UiZoom.U(w, h);
            Vector2Int v = UiZoom.Virtual(w, h);
            int px = (v.x - WidthUp) / 2, py = (v.y - HeightUp) / 2;
            Rect R(int x, int y, int rw, int rh) => UiLayout.Up(px + x, py + y, rw, rh, u);
            KeyMap keys = Keys;
            float now = Now;

            items.Add(UiItems.Panel(UiNames.KeyBindPanel, R(0, 0, WidthUp, HeightUp), null, UiStyles.Modal));
            items.Add(UiItems.Label(UiNames.KeyBindTitle, R(12, 8, WidthUp - 24, 12), Title, UiStyles.Title));
            items.Add(UiItems.Label(UiNames.KeyBindHeader, R(12, 24, 150, 10), HeaderAction, UiStyles.Dim));
            items.Add(UiItems.Label(null, R(172, 24, CellWidthUp, 10), HeaderKey1, UiStyles.Dim));
            items.Add(UiItems.Label(null, R(252, 24, CellWidthUp, 10), HeaderKey2, UiStyles.Dim));

            const int top = 36;
            for (int i = 0; i < VisibleRows && Scroll + i < Rows; i++)
            {
                int row = Scroll + i;
                var a = (KeyAction)row;
                int y = top + RowUp * i;
                items.Add(UiItems.Label(UiNames.KeyBindRow(row), R(12, y, 156, RowUp), KeyMap.DisplayName(a), UiStyles.Body));
                for (int slot = 0; slot < KeyMap.Slots; slot++)
                {
                    Rect cell = R(slot == 0 ? 172 : 252, y + 1, CellWidthUp, CellHeightUp);
                    bool capture = Capturing.HasValue && Capturing.Value.Action == a && Capturing.Value.Slot == slot;
                    GameKey? k = keys.Get(a, slot);
                    string text = capture ? CaptureText : k.HasValue ? KeyMap.KeyName(k.Value) : Empty;
                    int s = slot;
                    UiItem b = UiItems.Button(CellName(a, slot), cell, text, UiStyles.KeyCell, () => BeginCapture(a, s), enabled).WithSound(UiSounds.Soft);
                    b.TextColor = capture ? UiPalette.TitleText : k.HasValue ? UiPalette.BodyText : UiPalette.DimText;
                    items.Add(b);
                    string name = CellName(a, slot);
                    if (capture)
                    {
                        UiItem fill = Solid(name + "-fill", cell, UiPalette.TitleText);
                        fill.Alpha = 0.25f;
                        items.Add(fill);
                        float ba = CaptureBorderAlpha(now - _captureAt);
                        AddBorder(items, name + "-border", cell, u, ba);
                    }
                    if (_flashAt.TryGetValue(row * KeyMap.Slots + slot, out float at) && now - at < FlashSeconds)
                    {
                        UiItem flash = Solid(name + "-flash", cell, new Color32(255, 255, 255, 255));
                        flash.Alpha = 0.6f * (1f - (now - at) / FlashSeconds);
                        items.Add(flash);
                    }
                }
            }
            // scroll bar: 4 up wide, #2F2940 track, #B5A47E thumb
            Rect track = R(WidthUp - 12, top, 4, RowUp * VisibleRows);
            items.Add(Solid(UiNames.KeyBindScroll, track, UiPalette.InnerLine));
            float thumbH = track.height * VisibleRows / Rows;
            float thumbY = track.y + (track.height - thumbH) * Scroll / Mathf.Max(1, Rows - VisibleRows);
            items.Add(Solid(null, new Rect(track.x, Mathf.Round(thumbY / u) * u, track.width, Mathf.Round(thumbH / u) * u), UiPalette.Bevel1));

            float na = NoticeAlpha;
            UiItem help1 = UiItems.Label(UiNames.KeyBindHelp1, R(12, 250, WidthUp - 24, 9), Help1, UiStyles.Dim);
            help1.Alpha = 1f - na;
            items.Add(help1);
            if (na > 0f)
            {
                UiItem notice = UiItems.Label(UiNames.KeyBindNotice, R(12, 250, WidthUp - 24, 9), Notice, UiStyles.Small);
                notice.TextColor = UiPalette.TitleText;
                notice.Alpha = na;
                items.Add(notice);
            }
            items.Add(UiItems.Label(UiNames.KeyBindHelp2, R(12, 259, WidthUp - 24, 9), Help2, UiStyles.Dim));
            items.Add(UiItems.Button(UiNames.BtnKeyBindDefaults, R(96, 272, 80, 18), DefaultsText, UiStyles.Default, ResetDefaults, enabled));
            items.Add(UiItems.Button(UiNames.BtnKeyBindBack, R(184, 272, 80, 18), BackText, UiStyles.Default, Close, enabled));
        }

        private UiItem Solid(string name, Rect r, Color32 c)
        {
            UiItem it = UiItems.Icon(name, r, null);
            it.Sprite = Ctx.S.Swatches.Solid(c);
            it.ClickThrough = true;
            return it;
        }

        /// <summary>A 1 up border as four thin rects; the first (top edge) carries the name (tests read its alpha).</summary>
        private void AddBorder(List<UiItem> items, string name, Rect r, int u, float alpha)
        {
            var edges = new[]
            {
                Solid(name, new Rect(r.x, r.y, r.width, u), UiPalette.TitleText),
                Solid(null, new Rect(r.x, r.yMax - u, r.width, u), UiPalette.TitleText),
                Solid(null, new Rect(r.x, r.y, u, r.height), UiPalette.TitleText),
                Solid(null, new Rect(r.xMax - u, r.y, u, r.height), UiPalette.TitleText),
            };
            foreach (UiItem e in edges)
            {
                e.Alpha = alpha;
                items.Add(e);
            }
        }
    }
}
