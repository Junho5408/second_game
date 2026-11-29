using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Core.Texts;
using Origami.Runtime.Gameplay;
using UnityEngine;

namespace Origami.Runtime.UI
{
    /// <summary>
    /// The only <c>OnGUI</c> of the game (C-194, IMGUI A-2): HUD, seated buttons, the book (<c>BookPanel.Draw</c>), the cursor
    /// layer label, the 2-second toast and the overlays (counter, sleep confirm, settlement, result, pause, new-run confirm).
    /// <para>
    /// <see cref="Refresh"/> (called at the end of <c>OrigamiApp.ProcessFrame</c>) builds every string and the button list;
    /// <c>OnGUI</c> only draws them. Buttons call the same <see cref="ScreenFlow"/> methods as the keys (C-171). Texts come from
    /// Core <c>GameTexts</c>; fixed dialog texts from <see cref="WorkshopTexts"/>. Korean font: <c>KoreanFont.Get</c>.
    /// Layout in a 1280×720 reference space scaled with <c>GUI.matrix</c> (positions are not part of the contract).
    /// </para>
    /// Toast: a new non-empty <c>Flow.Message</c> (rejections, recognition results) or a released drag whose fold was invalid
    /// (<c>Table.LastError</c>) shows for 2 s; a new run (<c>SheetChangeKind.Reset</c>) clears it (review ORIGAMI-011 N-2).
    /// <para>
    /// First person (ORIGAMI-027, C-194): the centre dot while <c>app.CrosshairVisible</c> — diameter 4 × Screen.height / 1080 px,
    /// <c>#E9E7E1</c> at opacity 0.8; 8 × Screen.height / 1080 px <c>#F9CA20</c> while <c>app.CrosshairOnTarget</c> — drawn at the
    /// exact screen centre in screen pixels (outside the GUI.matrix scaling), right after the HUD. The walk hint gets the second
    /// line <see cref="WorkshopTexts.LookHint"/>.
    /// </para>
    /// <para>
    /// ORIGAMI-029 (C-194, F-013 AC-03): the HUD is a coin icon + the money number at the bottom left (gold <c>#F9CA20</c>, dark
    /// shadow) — walking and seated, no overlay (<see cref="HudMoneyText"/>). Day, sheets left and the popular model are not on the
    /// screen any more (the calendar, the paper stack, the chalkboard and the price tags show them, C-195); the seated
    /// "접은 횟수 N · 자국 N" line stays at the top right. Panels, buttons and the toast use the code-built
    /// <see cref="WorkshopSkin"/> (walnut, brass border, off-white text, Korean font). Juice (values in <c>Scripts/UI/README.md</c>):
    /// the money pops (and the coin spins once when it grew) when it changed since the HUD last showed it; while the settlement is
    /// open the room behind it fades to black (<see cref="NightFadeSeconds"/>), and after "다음 날" the new morning fades in from
    /// black (<see cref="WakeFadeSeconds"/>). The fades start only from a settlement a frame refresh actually showed, so the CI
    /// shot hook (which sleeps inside one call) never darkens a shot. Review ORIGAMI-027 W-3: each frame refresh re-applies the
    /// app's cursor lock when <c>Cursor.lockState</c> no longer matches it (Unity released the lock behind our back).
    /// </para>
    /// </summary>
    public sealed class OrigamiGui : MonoBehaviour, IAppView
    {
        internal const float ToastSeconds = 2f;
        internal const float RefWidth = 1280f, RefHeight = 720f;
        internal const float SeatedBookWidth = RefWidth * 0.45f;

        private const int FontSize = 20, SmallFontSize = 18, TitleFontSize = 26, MoneyFontSize = 30;
        private const float Margin = 16f, LineHeight = 26f, ButtonHeight = 38f, ButtonGap = 6f;
        private const float HudWidth = 330f, SideButtonWidth = 200f;
        private const float PanelWidth = 640f, PanelMinHeight = 220f;
        private const float ToastWidth = 680f, ToastHeight = 44f, ToastY = 560f;
        private const float CoinSize = 34f, MoneyHeight = 44f;

        /// <summary>Money pop (s), its extra scale at the peak, and the coin turns while the money grows (juice, not in the design docs).</summary>
        internal const float MoneyPopSeconds = 0.35f, MoneyPopScale = 0.25f;

        /// <summary>Settlement: the room behind the panel darkens from the normal backdrop to black in this time (s).</summary>
        internal const float NightFadeSeconds = 0.6f;

        /// <summary>After the settlement closes: the new morning fades in from black in this time (s).</summary>
        internal const float WakeFadeSeconds = 1.0f;

        /// <summary>Centre dot diameters at 1080 px screen height, and its colours (F-003 AC-05).</summary>
        internal const float CrosshairDiameter1080 = 4f, CrosshairTargetDiameter1080 = 8f;
        internal static readonly Color CrosshairColor = new Color(0xE9 / 255f, 0xE7 / 255f, 0xE1 / 255f, 0.8f);
        internal static readonly Color CrosshairTargetColor = new Color(0xF9 / 255f, 0xCA / 255f, 0x20 / 255f, 1f);
        private const int DotTextureSize = 32;

        private static readonly IReadOnlyList<string> NoLines = new ReadOnlyCollection<string>(new string[0]);
        private static readonly Color Backdrop = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color MoneyShadow = new Color(0f, 0f, 0f, 0.75f);

        /// <summary>Where the screen currently shows the book.</summary>
        internal enum BookPlacement { None, Left, Full }

        /// <summary>A button of the current screen; <see cref="Click"/> calls the ScreenFlow method (same as the key).</summary>
        internal sealed class GuiButton
        {
            public GuiButton(string label, Action click)
            {
                Label = label;
                Click = click;
            }

            public string Label { get; }
            public Action Click { get; }
        }

        private OrigamiApp _app;
        private IReadOnlyList<string> _visible = NoLines;
        private readonly List<string> _hudLines = new List<string>();
        private readonly List<string> _cornerLines = new List<string>();
        private readonly List<string> _hintLines = new List<string>();
        private readonly List<string> _panelLines = new List<string>();
        private readonly List<GuiButton> _sideButtons = new List<GuiButton>();
        private readonly List<GuiButton> _panelButtons = new List<GuiButton>();
        private readonly List<Rect> _hits = new List<Rect>();
        private string _panelTitle = "";
        private string _toast = "";
        private float _toastLeft;
        private int _seenMessage;
        private int _seenChange;
        private bool _wasDragging;
        private BookPlacement _book;
        private float _scale = 1f;
        private bool _crosshair, _crosshairOnTarget;
        private Texture2D _dot, _coin;
        private string _money = "";
        private int _moneyShown;
        private float _popLeft;
        private bool _popUp;
        private float _night, _wake;
        private bool _sawSettlement;

        private GUIStyle _label, _small, _title, _button, _toastStyle, _box, _moneyStyle;

        /// <summary>
        /// The number next to the coin at the bottom left (C-194): walking or seated with no overlay → the money (e.g. "20"),
        /// otherwise "".
        /// </summary>
        public string HudMoneyText => _money;

        /// <summary>The money pop is playing (0..1 progress), −1 when idle.</summary>
        internal float MoneyPopProgress => _popLeft > 0f ? 1f - _popLeft / MoneyPopSeconds : -1f;

        /// <summary>The coin spins with the pop (the money grew).</summary>
        internal bool CoinSpinning => _popLeft > 0f && _popUp;

        /// <summary>
        /// Black drawn over the room now: during the settlement the backdrop alpha (0.55 → 1 over <see cref="NightFadeSeconds"/>),
        /// after it the morning fade (1 → 0 over <see cref="WakeFadeSeconds"/>), otherwise 0.
        /// </summary>
        internal float SleepFadeAlpha
        {
            get
            {
                if (_app != null && _app.Flow.Overlay == Overlay.Settlement) return Mathf.Lerp(Backdrop.a, 1f, Smooth(_night));
                return _wake > 0f ? Smooth(_wake / WakeFadeSeconds) : 0f;
            }
        }

        /// <summary>The cursor lock was re-applied by the GUI (review 027 W-3) this many times (tests).</summary>
        internal int CursorReapplyCount { get; private set; }

        /// <summary>Review ORIGAMI-027 W-3: the real cursor no longer matches the wanted lock.</summary>
        internal static bool CursorDrifted(bool wantLocked, CursorLockMode actual) => wantLocked != (actual == CursorLockMode.Locked);

        private static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        /// <summary>Screen texts of the last <see cref="Refresh"/> (HUD, prompt, hints, toast, overlay) — for tests.</summary>
        public IReadOnlyList<string> VisibleLines => _visible;

        /// <summary>Current toast text, "" when none.</summary>
        internal string Toast => _toast;

        /// <summary>Title of the open overlay panel, "" when none.</summary>
        internal string PanelTitle => _panelTitle;

        internal IReadOnlyList<GuiButton> SideButtons => _sideButtons;
        internal IReadOnlyList<GuiButton> PanelButtons => _panelButtons;
        internal BookPlacement Book => _book;

        /// <summary>Number of OnGUI passes that drew a frame (tests: OnGUI really ran).</summary>
        internal int DrawCount { get; private set; }

        /// <summary>The book was drawn with BookPanel.Draw in the last OnGUI pass.</summary>
        internal bool BookDrawn { get; private set; }

        /// <summary>The centre dot is drawn (last <see cref="Refresh"/>: <c>app.CrosshairVisible</c>).</summary>
        internal bool CrosshairShown => _crosshair;

        /// <summary>The dot is in its gold "on target" form (last <see cref="Refresh"/>).</summary>
        internal bool CrosshairGold => _crosshair && _crosshairOnTarget;

        /// <summary>Colour of the dot as drawn now.</summary>
        internal Color CrosshairDrawColor => CrosshairGold ? CrosshairTargetColor : CrosshairColor;

        /// <summary>Screen rect (GUI pixels, y down) of the dot for a screen of <paramref name="width"/>×<paramref name="height"/>: centred, diameter × height / 1080.</summary>
        internal static Rect CrosshairRect(float width, float height, bool onTarget)
        {
            float d = (onTarget ? CrosshairTargetDiameter1080 : CrosshairDiameter1080) * height / 1080f;
            return new Rect(width * 0.5f - d * 0.5f, height * 0.5f - d * 0.5f, d, d);
        }

        /// <summary>Number of OnGUI repaints that drew the dot (tests).</summary>
        internal int CrosshairDrawCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            var app = OrigamiApp.EnsureInstance();
            var gui = app.GetComponent<OrigamiGui>();
            if (gui == null) gui = app.gameObject.AddComponent<OrigamiGui>();
            gui.Bind(app);
        }

        /// <summary>Connects to <paramref name="app"/> (null = disconnect) and registers as its screen layer. Old messages are not shown.</summary>
        public void Bind(OrigamiApp app)
        {
            if (_app != null && ReferenceEquals(_app.View, this)) _app.View = null;
            _app = app;
            _toast = "";
            _toastLeft = 0f;
            _wasDragging = false;
            if (app == null)
            {
                _visible = NoLines;
                return;
            }
            app.View = this;
            _seenMessage = app.Flow.Message.Serial;
            _seenChange = app.Flow.LastSheetChange.Serial;
            _moneyShown = app.Flow.Snapshot.Money;
            _popLeft = 0f;
            _night = _wake = 0f;
            _sawSettlement = false;
            Rebuild(0f, false);
        }

        /// <summary>
        /// Rebuilds texts and buttons and advances the toast, money-pop and fade timers by dt (NaN/negative → 0). Called once per frame
        /// at the end of <c>OrigamiApp.ProcessFrame</c>.
        /// </summary>
        public void Refresh(float dt) => Rebuild(dt, true);

        /// <summary>
        /// The model rebuild. <paramref name="frame"/> = the once-per-frame refresh (timers, settlement → morning detection, cursor
        /// guard); false for the extra rebuilds after Bind and button clicks.
        /// </summary>
        private void Rebuild(float dt, bool frame)
        {
            if (_app == null) return;
            if (float.IsNaN(dt) || dt < 0f || float.IsInfinity(dt)) dt = 0f;
            var flow = _app.Flow;
            var s = flow.Snapshot;
            UpdateToast(flow, dt);

            var overlay = flow.Overlay;
            var mode = s.Mode;
            var lines = new List<string>();

            // HUD (C-194): the money number only; the seated fold/crease line stays (top right). No day / sheets / popular lines.
            _hudLines.Clear();
            _cornerLines.Clear();
            bool hud = overlay == Overlay.None && (mode == WorkshopMode.Walking || mode == WorkshopMode.Seated);
            _money = hud ? s.Money.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
            if (hud)
            {
                _hudLines.Add(_money);
                if (mode == WorkshopMode.Seated && s.Sheet != null)
                    foreach (var line in GameTexts.Hud(s).Lines)
                        if (line.StartsWith(FoldCountPrefix, StringComparison.Ordinal)) _cornerLines.Add(line);
                _hudLines.AddRange(_cornerLines);
            }
            lines.AddRange(_hudLines);
            if (frame) UpdateJuice(flow, s, hud, dt);

            _hintLines.Clear();
            if (overlay == Overlay.None)
            {
                string prompt = GameTexts.InteractPrompt(_app.InteractCandidate);
                if (prompt.Length > 0) _hintLines.Add(prompt);
                if (flow.WalkHintVisible)
                {
                    _hintLines.Add(GameTexts.WalkHint);
                    _hintLines.Add(WorkshopTexts.LookHint);
                }
                if (flow.TakeSheetHintVisible) _hintLines.Add(GameTexts.TakeSheetHint);
                if (flow.PostTutorialHintVisible) _hintLines.Add(GameTexts.PostTutorialHint);
                var sheet = s.Sheet;
                if (mode == WorkshopMode.Seated && sheet != null && sheet.GuideVisible && sheet.Guide != null)
                {
                    _hintLines.Add(GameTexts.GuideTitle(sheet.Guide));
                    if (!string.IsNullOrEmpty(sheet.Guide.Text)) _hintLines.Add(sheet.Guide.Text);
                }
            }
            lines.AddRange(_hintLines);
            if (_toast.Length > 0) lines.Add(_toast);

            BuildPanel(flow, s);
            if (_panelTitle.Length > 0) lines.Add(_panelTitle);
            lines.AddRange(_panelLines);

            BuildSideButtons(flow, s);
            _book = overlay != Overlay.None ? BookPlacement.None
                : mode == WorkshopMode.Bookshelf ? BookPlacement.Full
                : mode == WorkshopMode.Seated && s.BookOpen ? BookPlacement.Left
                : BookPlacement.None;
            _crosshair = _app.CrosshairVisible;
            _crosshairOnTarget = _app.CrosshairOnTarget;

            _visible = new ReadOnlyCollection<string>(lines.ToArray());
            if (frame) GuardCursor();
        }

        /// <summary>Start of the seated fold/crease HUD line of Core <c>GameTexts.Hud</c> ("접은 횟수 N · 자국 N").</summary>
        private const string FoldCountPrefix = "접은 횟수";

        /// <summary>Money pop and the sleep fades (frame refresh only).</summary>
        private void UpdateJuice(ScreenFlow flow, GameSnapshot s, bool hud, float dt)
        {
            if (_popLeft > 0f) _popLeft = Mathf.Max(0f, _popLeft - dt);
            if (hud && s.Money != _moneyShown)
            {
                _popUp = s.Money > _moneyShown;
                _popLeft = MoneyPopSeconds;
                _moneyShown = s.Money;
            }

            bool settlement = flow.Overlay == Overlay.Settlement;
            if (_wake > 0f) _wake = Mathf.Max(0f, _wake - dt);
            if (settlement)
            {
                _night = Mathf.Min(1f, _night + dt / NightFadeSeconds);
                _wake = 0f;
            }
            else
            {
                if (_sawSettlement && flow.Overlay == Overlay.None) _wake = WakeFadeSeconds;
                _night = 0f;
            }
            _sawSettlement = settlement;
        }

        /// <summary>Review ORIGAMI-027 W-3: re-applies the app's lock when Unity changed <c>Cursor.lockState</c> behind our back.</summary>
        private void GuardCursor()
        {
            bool want = _app.CursorLocked;
            if (!CursorDrifted(want, Cursor.lockState)) return;
            CursorPolicy.Apply(want);
            CursorReapplyCount++;
        }

        /// <summary>
        /// The screen position (pixels, y up like <c>Input.mousePosition</c>) is over a button, the book, the HUD or an overlay
        /// of the last repaint.
        /// </summary>
        public bool PointerOverGui(Vector2 screenPosition)
        {
            if (_hits.Count == 0) return false;
            float scale = _scale > 0f ? _scale : 1f;
            var p = new Vector2(screenPosition.x / scale, (Screen.height - screenPosition.y) / scale);
            foreach (var r in _hits)
                if (r.Contains(p)) return true;
            return false;
        }

        /// <summary>Clicks the visible button with this label (side or panel buttons; tests — same action as the real click).</summary>
        internal bool Press(string label)
        {
            foreach (var b in _panelButtons)
                if (b.Label == label) return Click(b);
            foreach (var b in _sideButtons)
                if (b.Label == label) return Click(b);
            return false;
        }

        private bool Click(GuiButton b)
        {
            b.Click();
            Rebuild(0f, false);
            return true;
        }

        private void OnDestroy()
        {
            if (_app != null && ReferenceEquals(_app.View, this)) _app.View = null;
            if (_dot != null) Destroy(_dot);
            if (_coin != null) Destroy(_coin);
            _dot = null;
            _coin = null;
        }

        // ------------------------------------------------------------------ model

        private void UpdateToast(ScreenFlow flow, float dt)
        {
            if (_toastLeft > 0f)
            {
                _toastLeft -= dt;
                if (_toastLeft <= 0f)
                {
                    _toastLeft = 0f;
                    _toast = "";
                }
            }

            var msg = flow.Message;
            bool newMessage = msg.Serial != _seenMessage;
            if (newMessage)
            {
                _seenMessage = msg.Serial;
                if (msg.Text.Length > 0) ShowToast(msg.Text);
            }

            var table = _app.Table;
            bool dragging = table != null && table.IsDragging;
            if (_wasDragging && !dragging && !newMessage && table.LastError != FoldError.None)
            {
                string text = FoldTexts.ErrorMessage(table.LastError);
                if (!string.IsNullOrEmpty(text)) ShowToast(text);
            }
            _wasDragging = dragging;

            var change = flow.LastSheetChange;
            if (change.Serial != _seenChange)
            {
                _seenChange = change.Serial;
                if (change.Kind == SheetChangeKind.Reset)
                {
                    _toast = "";
                    _toastLeft = 0f;
                }
            }
        }

        private void ShowToast(string text)
        {
            _toast = text;
            _toastLeft = ToastSeconds;
        }

        private void BuildPanel(ScreenFlow flow, GameSnapshot s)
        {
            _panelTitle = "";
            _panelLines.Clear();
            _panelButtons.Clear();
            switch (flow.Overlay)
            {
                case Overlay.Settlement:
                    if (flow.PendingSettlement != null) _panelLines.AddRange(GameTexts.SettlementLines(flow.PendingSettlement));
                    _panelButtons.Add(new GuiButton(s.IsEnded ? WorkshopTexts.ShowResult : WorkshopTexts.NextDay, flow.AcknowledgeSettlement));
                    return;
                case Overlay.Result:
                    AddResult(flow, s);
                    return;
                case Overlay.PauseMenu:
                    _panelTitle = WorkshopTexts.PauseTitle;
                    _panelLines.Add(WorkshopTexts.PauseKeys);
                    _panelButtons.Add(new GuiButton(WorkshopTexts.Continue, flow.ClosePause));
                    _panelButtons.Add(new GuiButton(WorkshopTexts.NewRun, flow.RequestNewRun));
                    return;
                case Overlay.ConfirmNewRun:
                    _panelTitle = WorkshopTexts.ConfirmNewRunQuestion;
                    _panelLines.Add(WorkshopTexts.YesNoKeys);
                    _panelButtons.Add(new GuiButton(WorkshopTexts.Yes, flow.ConfirmNewRun));
                    _panelButtons.Add(new GuiButton(WorkshopTexts.No, flow.ClosePause));
                    return;
            }
            switch (s.Mode)
            {
                case WorkshopMode.Counter:
                    _panelLines.AddRange(GameTexts.CounterLines(s));
                    _panelButtons.Add(new GuiButton(WorkshopTexts.Close, () => flow.CloseCounter()));
                    return;
                case WorkshopMode.SleepConfirm:
                    _panelTitle = WorkshopTexts.SleepTitle;
                    _panelLines.Add(WorkshopTexts.YesNoKeys);
                    _panelButtons.Add(new GuiButton(WorkshopTexts.Yes, () => flow.Sleep(true)));
                    _panelButtons.Add(new GuiButton(WorkshopTexts.No, () => flow.Sleep(false)));
                    return;
                case WorkshopMode.Ended:
                    AddResult(flow, s);
                    return;
            }
        }

        private void AddResult(ScreenFlow flow, GameSnapshot s)
        {
            _panelLines.AddRange(GameTexts.ResultLines(s));
            _panelButtons.Add(new GuiButton(WorkshopTexts.NewRun, flow.ConfirmNewRun));
        }

        private void BuildSideButtons(ScreenFlow flow, GameSnapshot s)
        {
            _sideButtons.Clear();
            if (flow.Overlay != Overlay.None) return;
            if (s.Mode == WorkshopMode.Bookshelf)
            {
                _sideButtons.Add(new GuiButton(WorkshopTexts.Close, () => flow.CloseBook()));
                return;
            }
            if (s.Mode != WorkshopMode.Seated) return;
            var sheet = s.Sheet;
            if (sheet == null)
            {
                _sideButtons.Add(new GuiButton(WorkshopTexts.TakeSheet, () => flow.TakeSheet()));
            }
            else
            {
                _sideButtons.Add(new GuiButton(WorkshopTexts.Finish, () => flow.Finish()));
                _sideButtons.Add(new GuiButton(WorkshopTexts.Discard, () => flow.Discard()));
                _sideButtons.Add(new GuiButton(WorkshopTexts.Undo, () => flow.Undo()));
                _sideButtons.Add(new GuiButton(WorkshopTexts.Unfold, () => flow.Unfold()));
                _sideButtons.Add(new GuiButton(WorkshopTexts.Flip, () => flow.Flip()));
            }
            _sideButtons.Add(new GuiButton(WorkshopTexts.Book, () => flow.ToggleBook()));
            _sideButtons.Add(new GuiButton(WorkshopTexts.StandUp, () => flow.StandUp()));
            if (sheet != null && sheet.GuideVisible) _sideButtons.Add(new GuiButton(WorkshopTexts.SkipGuide, () => flow.SkipGuide()));
        }

        // ------------------------------------------------------------------ drawing

        private void OnGUI()
        {
            if (_app == null) return;
            var oldSkin = GUI.skin;
            var skin = WorkshopSkin.Get();
            GUI.skin = skin;
            EnsureStyles(skin);
            var e = Event.current;
            bool repaint = e != null && e.type == EventType.Repaint;
            if (repaint)
            {
                _hits.Clear();
                BookDrawn = false;
            }

            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            float scale = Mathf.Min(Screen.width / RefWidth, Screen.height / RefHeight);
            if (scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale)) scale = 1f;
            if (repaint) _scale = scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            try
            {
                if (DrawAll(repaint)) Rebuild(0f, false);
            }
            finally
            {
                GUI.color = oldColor;
                GUI.matrix = oldMatrix;
                GUI.skin = oldSkin;
            }
            if (repaint) DrawCount++;
        }

        /// <summary>Draws in the C-194 order. Returns true after a button click (the lists are stale → refresh, stop drawing).</summary>
        private bool DrawAll(bool repaint)
        {
            var flow = _app.Flow;
            var s = flow.Snapshot;
            bool bookLeft = _book == BookPlacement.Left;

            // 0. Morning fade from black (after the settlement), under every text.
            if (flow.Overlay == Overlay.None && _wake > 0f) DrawFill(new Rect(0f, 0f, RefWidth, RefHeight), new Color(0f, 0f, 0f, SleepFadeAlpha));

            // 1. HUD: coin + money at the bottom left; the seated fold line at the top right. Then the hints.
            if (_money.Length > 0) DrawMoney(bookLeft ? SeatedBookWidth + Margin : Margin);
            if (_cornerLines.Count > 0) DrawBoxLines(new Rect(RefWidth - Margin - HudWidth, Margin, HudWidth, 0f), _cornerLines, _label, repaint);
            if (_hintLines.Count > 0)
            {
                float x = s.Mode == WorkshopMode.Seated ? (bookLeft ? SeatedBookWidth + Margin : Margin) : (RefWidth - 640f) * 0.5f;
                float w = s.Mode == WorkshopMode.Seated ? RefWidth - Margin * 3f - HudWidth - x : 640f;
                float y = s.Mode == WorkshopMode.Seated ? Margin : RefHeight - Margin - (LineHeight + 4f) * _hintLines.Count - 16f;
                DrawBoxLines(new Rect(x, y, Mathf.Max(200f, w), 0f), _hintLines, _label, false);
            }

            // 1b. Centre dot (screen pixels, independent of the GUI.matrix scale).
            if (_crosshair) DrawCrosshair(repaint);

            // 2. Side buttons (seated column under the HUD corner; bookshelf: close at the top right over the book).
            if (_sideButtons.Count > 0)
            {
                float x = RefWidth - Margin - SideButtonWidth;
                float y = s.Mode == WorkshopMode.Seated ? Margin + (LineHeight + 2f) * _cornerLines.Count + 30f : Margin;
                for (int i = 0; i < _sideButtons.Count; i++)
                {
                    var r = new Rect(x, y + i * (ButtonHeight + ButtonGap), SideButtonWidth, ButtonHeight);
                    if (repaint) _hits.Add(r);
                    if (GUI.Button(r, _sideButtons[i].Label, _button))
                    {
                        _sideButtons[i].Click();
                        return true;
                    }
                }
            }

            // 3. Book.
            if (_book != BookPlacement.None && _app.Book != null)
            {
                var area = _book == BookPlacement.Full
                    ? new Rect(Margin, Margin + ButtonHeight + ButtonGap, RefWidth - Margin * 2f, RefHeight - Margin * 2f - ButtonHeight - ButtonGap)
                    : new Rect(0f, 0f, SeatedBookWidth, RefHeight);
                if (repaint)
                {
                    _hits.Add(area);
                    BookDrawn = true;
                }
                _app.Book.Draw(area);
            }

            // 4. Cursor label while dragging.
            var table = _app.Table;
            string cursor = table != null ? table.CursorLabel : "";
            if (!string.IsNullOrEmpty(cursor) && Event.current != null)
            {
                var m = Event.current.mousePosition;
                var r = new Rect(m.x + 18f, m.y + 12f, 220f, LineHeight + 4f);
                GUI.Box(r, GUIContent.none, _box);
                GUI.Label(r, cursor, _small);
            }

            // 5. Toast.
            if (_toast.Length > 0)
            {
                var r = new Rect((RefWidth - ToastWidth) * 0.5f, ToastY, ToastWidth, ToastHeight);
                GUI.Box(r, GUIContent.none, _box);
                GUI.Label(r, _toast, _toastStyle);
            }

            // 6. Overlay panel (the settlement backdrop fades to black, F-011 juice).
            if (_panelButtons.Count > 0 || _panelLines.Count > 0)
            {
                var full = new Rect(0f, 0f, RefWidth, RefHeight);
                if (repaint) _hits.Add(full);
                float backdrop = flow.Overlay == Overlay.Settlement ? SleepFadeAlpha : Backdrop.a;
                DrawFill(full, new Color(0f, 0f, 0f, backdrop));
                float titleH = _panelTitle.Length > 0 ? 40f : 0f;
                float h = Mathf.Max(PanelMinHeight, 32f + titleH + _panelLines.Count * LineHeight + 16f + ButtonHeight + 24f);
                h = Mathf.Min(h, RefHeight - Margin * 2f);
                var panel = new Rect((RefWidth - PanelWidth) * 0.5f, (RefHeight - h) * 0.5f, PanelWidth, h);
                GUI.Box(panel, GUIContent.none, _box);
                float y = panel.y + 16f;
                if (titleH > 0f)
                {
                    GUI.Label(new Rect(panel.x + 24f, y, panel.width - 48f, titleH), _panelTitle, _title);
                    y += titleH;
                }
                foreach (var line in _panelLines)
                {
                    GUI.Label(new Rect(panel.x + 24f, y, panel.width - 48f, LineHeight), line, _label);
                    y += LineHeight;
                }
                float bw = Mathf.Min(220f, (panel.width - 48f - ButtonGap * (_panelButtons.Count - 1)) / Mathf.Max(1, _panelButtons.Count));
                float bx = panel.x + (panel.width - (bw * _panelButtons.Count + ButtonGap * (_panelButtons.Count - 1))) * 0.5f;
                float by = panel.yMax - ButtonHeight - 16f;
                for (int i = 0; i < _panelButtons.Count; i++)
                {
                    if (GUI.Button(new Rect(bx + i * (bw + ButtonGap), by, bw, ButtonHeight), _panelButtons[i].Label, _button))
                    {
                        _panelButtons[i].Click();
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>Coin icon + money in gold with a dark shadow at the bottom left; pops (and the coin spins once) after a change.</summary>
        private void DrawMoney(float x)
        {
            if (_coin == null) _coin = CoinTexture();
            float pop = 1f, spin = 1f;
            if (_popLeft > 0f)
            {
                float k = 1f - _popLeft / MoneyPopSeconds;
                pop = 1f + MoneyPopScale * Mathf.Sin(k * Mathf.PI);
                if (_popUp) spin = Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(k * Mathf.PI * 2f)));
            }
            float size = CoinSize * pop;
            float cy = RefHeight - Margin - MoneyHeight * 0.5f;
            float cx = x + CoinSize * 0.5f;
            var old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx - size * spin * 0.5f, cy - size * 0.5f, size * spin, size), _coin, ScaleMode.StretchToFill, true);
            GUI.color = old;
            _moneyStyle.fontSize = Mathf.RoundToInt(MoneyFontSize * pop);
            var r = new Rect(x + CoinSize + 10f, cy - MoneyHeight * 0.5f * pop, 200f, MoneyHeight * pop);
            var shadow = new Rect(r.x + 2f, r.y + 2f, r.width, r.height);
            var gold = _moneyStyle.normal.textColor;
            _moneyStyle.normal.textColor = MoneyShadow;
            GUI.Label(shadow, _money, _moneyStyle);
            _moneyStyle.normal.textColor = gold;
            GUI.Label(r, _money, _moneyStyle);
        }

        private void DrawBoxLines(Rect r, List<string> lines, GUIStyle style, bool hit)
        {
            r.height = 12f + lines.Count * (LineHeight + 2f);
            GUI.Box(r, GUIContent.none, _box);
            if (hit) _hits.Add(r);
            float y = r.y + 6f;
            foreach (var line in lines)
            {
                GUI.Label(new Rect(r.x + 10f, y, r.width - 20f, LineHeight), line, style);
                y += LineHeight + 2f;
            }
        }

        private void DrawCrosshair(bool repaint)
        {
            if (_dot == null) _dot = DotTexture();
            var oldMatrix = GUI.matrix;
            var old = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = CrosshairDrawColor;
            GUI.DrawTexture(CrosshairRect(Screen.width, Screen.height, CrosshairGold), _dot, ScaleMode.StretchToFill, true);
            GUI.color = old;
            GUI.matrix = oldMatrix;
            if (repaint) CrosshairDrawCount++;
        }

        /// <summary>White anti-aliased disc (alpha = coverage) tinted by GUI.color.</summary>
        private static Texture2D DotTexture()
        {
            var tex = new Texture2D(DotTextureSize, DotTextureSize, TextureFormat.RGBA32, false)
            {
                name = "CrosshairDot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[DotTextureSize * DotTextureSize];
            float r = DotTextureSize * 0.5f;
            for (int y = 0; y < DotTextureSize; y++)
            {
                for (int x = 0; x < DotTextureSize; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * DotTextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>
        /// The HUD coin (64 px, anti-aliased): dark-gold rim, gold #F9CA20 face, an inner ring and a highlight — the same look as the
        /// coin on the price tags.
        /// </summary>
        internal static Texture2D CoinTexture()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "HudCoin",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var gold = CrosshairTargetColor;
            var rim = new Color(0x8A / 255f, 0x62 / 255f, 0x10 / 255f, 1f);
            var shine = new Color(1f, 0.945f, 0.72f, 1f);
            var px = new Color[n * n];
            float c = n * 0.5f, R = n * 0.5f - 1f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(R - d + 0.5f);
                    Color col = d > R * 0.84f ? rim : gold;
                    if (Mathf.Abs(d - R * 0.58f) < R * 0.06f) col = rim;
                    float hx = dx + R * 0.32f, hy = dy - R * 0.32f;
                    if (hx * hx + hy * hy < R * R * 0.025f) col = shine;
                    col.a = a;
                    px[y * n + x] = col;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        private static void DrawFill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Styles from the workshop skin (built lazily inside OnGUI; the skin already carries the Korean font, A-5).</summary>
        private void EnsureStyles(GUISkin skin)
        {
            if (_label != null && _box != null && _box.normal.background != null) return;
            _label = new GUIStyle(skin.label) { fontSize = FontSize, wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset(0, 0, 0, 0) };
            _small = new GUIStyle(_label) { fontSize = SmallFontSize, alignment = TextAnchor.MiddleCenter };
            _title = new GUIStyle(WorkshopSkin.Title) { fontSize = TitleFontSize, padding = new RectOffset(0, 0, 0, 0) };
            _toastStyle = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
            _toastStyle.normal.textColor = new Color(1f, 0.92f, 0.7f);
            _button = new GUIStyle(skin.button) { fontSize = SmallFontSize };
            _box = new GUIStyle(skin.box);
            _moneyStyle = new GUIStyle(_label) { fontSize = MoneyFontSize, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            _moneyStyle.normal.textColor = WorkshopSkin.Gold;
        }
    }
}
