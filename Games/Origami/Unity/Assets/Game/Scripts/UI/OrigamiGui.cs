using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Boss;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Run;
using Origami.Core.Screens;
using Origami.Core.Story;
using Origami.Core.Texts;
using Origami.Runtime.Book;
using Origami.Runtime.Boss;
using Origami.Runtime.Gameplay;
using Origami.Runtime.World;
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
    /// Layout: <see cref="GuiLayout"/> (ORIGAMI-034) — GUI units of 1/720 screen height (width-limited below 960 units) applied
    /// with <c>GUI.matrix</c>; every box is anchored to a screen edge and every text is wrapped to its box (positions are not
    /// part of the contract).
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
    /// <para>
    /// v3 (C-394, ORIGAMI-051 = T10 minimum): the Story overlay is a paper card (<see cref="WorkshopSkin.Paper"/>, ink text) with
    /// <c>StoryCatalog.Find(CurrentBeatId).Text</c> (S10 under the title <c>LastPageTitle</c>) and the close hint
    /// <see cref="WorkshopTexts.StoryCloseHint"/> — E / Esc close it through <c>ScreenFlow.ProcessKeys</c>, the "닫기" button through
    /// <c>AcknowledgeStory</c>. The Letters overlay lists <c>LetterIds</c> as buttons (→ <c>SelectLetter</c>) and shows the picked
    /// letter (T11 finishes its look). The result buttons are <c>GameTexts.ResultButtons</c>: the first one = Enter (A3-17,
    /// <c>RestoreChapter</c> while <c>CanRestore</c>, else <c>ConfirmNewRun</c>), "처음부터" = <c>ConfirmNewRun</c>. Prompts use
    /// <c>GameTexts.InteractPrompt(candidate, Day)</c>.
    /// </para>
    /// <para>
    /// v3 T11 (C-394, ORIGAMI-052): the story card gets its title and mark (<see cref="StoryTitle"/>: S1 "편지" with the red wax dot,
    /// receipts "영수증 · Q원" with a coin, S9·S11 "밤손님", S10 <c>LastPageTitle</c>); a letter picked at the door is the same card.
    /// The settlement panel draws its quota line ("빚 …", F-011 AC-09) in gold (<see cref="EmphasizedLines"/>). The result panel puts
    /// the ending name in the title. The counter screen adds the receipt of a quota morning (<c>StoryPropsView.ReceiptBeatId</c>:
    /// "영수증 · Q원" + the sentence) and on day 13 the "기름 사기(100)" button → <c>ScreenFlow.BuyLampOil</c> until the oil is
    /// bought (F-016 AC-08). Walking on the boss eve shows <c>GameTexts.BossEveHint</c> while <c>BossEveHintVisible</c>.
    /// </para>
    /// <para>
    /// v3 T12 (C-394 boss HUD, ORIGAMI-054): in the boss night (mode Boss, no overlay) the money place shows a paper icon and the boss
    /// sheets left (<see cref="HudShowsBossSheets"/>); lamps and the guest's HP are shown by the room (C-399). The boss night uses the
    /// seated layout: the fold/crease corner line, the side buttons of Seated without 「일어서기」 and the guide skip, the book on
    /// the left when open.
    /// </para>
    /// <para>
    /// ORIGAMI-054 fix (review W-1, DECISIONS "보스 HUD 인셋"): the window is outside the boss fold view, so in phase 1 (no overlay,
    /// the boss not over) the HUD also shows the current demand as a small copy of the window plate at the bottom right
    /// (<see cref="BossInsetRect"/>, under the side buttons, right of the paper) — the same <c>ModelCatalog.ReferenceState</c>
    /// outline as the plate (<c>BossView.RasterPlate</c>: dark plate, moonlit rim). Hidden in phase 2 (the window plate is hidden
    /// too). <see cref="BossInsetModelId"/> is the model shown (null = hidden).
    /// </para>
    /// </summary>
    public sealed class OrigamiGui : MonoBehaviour, IAppView
    {
        internal const float ToastSeconds = 2f;

        /// <summary>Share of the screen width the seated book takes on the left (layout: <see cref="GuiLayout.BookArea"/>).</summary>
        internal const float SeatedBookFraction = GuiLayout.BookFraction;

        private const int FontSize = 20, SmallFontSize = 18, TitleFontSize = 26, MoneyFontSize = 30;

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

        /// <summary>The letter card's wax dot (CONTENT §6.10 seal red #661710).</summary>
        internal static readonly Color SealColor = new Color(0x66 / 255f, 0x17 / 255f, 0x10 / 255f, 1f);

        /// <summary>The small mark drawn on the story card (C-394 T11).</summary>
        internal enum StoryMark { None, Seal, Coin }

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
        private readonly HashSet<int> _panelEmphasis = new HashSet<int>();
        private readonly List<GuiButton> _sideButtons = new List<GuiButton>();
        private readonly List<GuiButton> _panelButtons = new List<GuiButton>();
        private readonly List<Rect> _hits = new List<Rect>();
        private string _panelTitle = "";
        private bool _storyCard;
        private string _storyText = "";
        private StoryMark _storyMark;
        private string _counterBook;
        private string _toast = "";
        private float _toastLeft;
        private int _seenMessage;
        private int _seenChange;
        private bool _wasDragging;
        private BookPlacement _book;
        private float _scale = 1f;
        private bool _crosshair, _crosshairOnTarget;
        private Texture2D _dot, _coin, _paper;
        private string _money = "";
        private bool _bossHud;
        private Texture2D _inset;
        private string _insetTextureId;
        private int _moneyShown;
        private float _popLeft;
        private bool _popUp;
        private float _night, _wake;
        private bool _sawSettlement;

        private GUIStyle _label, _inkLabel, _goldLabel, _small, _title, _button, _toastStyle, _box, _moneyStyle;
        private Func<string, float> _measureLabel, _measureSmall, _measureTitle;

        // Review 034 W-2: wrapped/measured text per box, recomputed only when the text, the style or the width changes.
        private readonly WrappedText _cornerText = new WrappedText(), _hintText = new WrappedText(), _toastText = new WrappedText();
        private readonly WrappedText _panelText = new WrappedText(), _titleText = new WrappedText(), _cursorText = new WrappedText();

        /// <summary>Wrap computations of the hint box so far (tests: unchanged text is not re-wrapped per OnGUI event).</summary>
        internal int HintWrapCount => _hintText.WrapCount;

        /// <summary>
        /// The number next to the coin at the bottom left (C-194): walking or seated with no overlay → the money (e.g. "20"),
        /// otherwise "".
        /// </summary>
        public string HudMoneyText => _money;

        /// <summary>
        /// v3 T12 (C-394 boss HUD): the boss night (mode Boss, no overlay) shows the boss sheets left next to a paper icon in the money
        /// place — <see cref="HudMoneyText"/> is then that number (e.g. "9"), the money is not shown. Lamps and the guest's HP are
        /// room objects (C-399), not HUD text.
        /// </summary>
        internal bool HudShowsBossSheets => _bossHud;

        /// <summary>Boss HUD inset size (GUI units): the side-button column width, the window plate's 1.1 : 0.9 shape; texture pixels.</summary>
        internal const float BossInsetWidth = GuiLayout.SideButtonWidth, BossInsetPad = 6f;
        internal const int BossInsetTextureWidth = 176, BossInsetTextureHeight = 144;
        internal const float BossInsetMarginPx = 12f, BossInsetRimPx = 3f;

        /// <summary>
        /// ORIGAMI-054 (review W-1): the demand shown by the boss HUD inset — <c>Boss.CurrentDemandId</c> in boss phase 1 with no
        /// overlay and the boss not over; null otherwise (phase 2, overlays, every other mode).
        /// </summary>
        internal string BossInsetModelId { get; private set; }

        /// <summary>The inset picture (<c>BossView.RasterPlate</c> of <see cref="BossInsetModelId"/>), rebuilt only when the demand changes.</summary>
        internal Texture2D BossInsetTexture => BossInsetModelId != null ? _inset : null;

        /// <summary>Repaints that drew the inset (tests).</summary>
        internal int BossInsetDrawCount { get; private set; }

        /// <summary>
        /// The boss HUD inset at the bottom right of the GUI <paramref name="space"/>: the side-button column's width and right edge,
        /// bottom edge = screen bottom − margin. The seated buttons (≤ 7 under a 2-row corner box) end above it and the paper
        /// (centred) stays left of the column on every screen of at least 960 × 720 GUI units (tests: BossHudInsetTests).
        /// </summary>
        internal static Rect BossInsetRect(Vector2 space)
        {
            float w = BossInsetWidth;
            float h = BossInsetPad * 2f + (w - BossInsetPad * 2f) * BossView.PlateSize.y / BossView.PlateSize.x;
            return new Rect(space.x - GuiLayout.Margin - w, space.y - GuiLayout.Margin - h, w, h);
        }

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

        /// <summary>The panel is the Story paper card (C-394).</summary>
        internal bool StoryCardShown => _storyCard;

        /// <summary>Text of the story card on screen; "" when none.</summary>
        internal string StoryText => _storyText;

        /// <summary>Mark on the story card on screen (letter seal, receipt coin), None when no card / no mark.</summary>
        internal StoryMark StoryCardMark => _storyMark;

        /// <summary>Panel lines drawn emphasised (gold): the settlement's quota line (F-011 AC-09). Empty otherwise.</summary>
        internal IReadOnlyList<string> EmphasizedLines
        {
            get
            {
                var list = new List<string>();
                for (int i = 0; i < _panelLines.Count; i++)
                    if (_panelEmphasis.Contains(i)) list.Add(_panelLines[i]);
                return list;
            }
        }

        /// <summary>
        /// Title of the story card of <paramref name="beatId"/> (C-394 T11): S1 <see cref="WorkshopTexts.LetterTitle"/>, the receipts
        /// S3·S5·S7·S8 <see cref="WorkshopTexts.ReceiptTitle"/>(Q of that quota), S9·S11 <see cref="WorkshopTexts.GuestTitle"/>, S10
        /// <c>StoryCatalog.LastPageTitle</c>; "" for other / unknown beats.
        /// </summary>
        internal static string StoryTitle(string beatId)
        {
            var beat = StoryCatalog.Find(beatId);
            if (beat == null) return "";
            switch (beat.Id)
            {
                case StoryBeatIds.S1: return WorkshopTexts.LetterTitle;
                case StoryBeatIds.S9:
                case StoryBeatIds.S11: return WorkshopTexts.GuestTitle;
                case StoryBeatIds.S10: return StoryCatalog.LastPageTitle;
            }
            if (beat.Trigger == StoryTriggerKind.QuotaPaid)
                foreach (var q in RunCalendar.Quotas)
                    if (q.Number == beat.TriggerNumber) return WorkshopTexts.ReceiptTitle(q.Amount);
            return "";
        }

        private static StoryMark MarkOf(string beatId)
        {
            var beat = StoryCatalog.Find(beatId);
            if (beat == null) return StoryMark.None;
            if (beat.Id == StoryBeatIds.S1) return StoryMark.Seal;
            return beat.Trigger == StoryTriggerKind.QuotaPaid ? StoryMark.Coin : StoryMark.None;
        }

        /// <summary>
        /// F-011 AC-08: the counter screen draws today's popular book as a spine icon (book colour + shelf number) at the top right
        /// of the panel; null when the counter is not shown or there is no popular book (day 13).
        /// </summary>
        internal string CounterPopularBookId => _counterBook;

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
            // T12 (C-394): the boss night shows the boss sheets left (paper icon) in the money place.
            _bossHud = overlay == Overlay.None && mode == WorkshopMode.Boss && s.Boss != null;
            bool hud = overlay == Overlay.None && (mode == WorkshopMode.Walking || mode == WorkshopMode.Seated) || _bossHud;
            _money = !hud ? ""
                : _bossHud ? s.Boss.SheetsLeft.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : s.Money.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (hud)
            {
                _hudLines.Add(_money);
                if (OrigamiApp.SitsAtTable(mode) && s.Sheet != null)
                    foreach (var line in GameTexts.Hud(s).Lines)
                        if (line.StartsWith(FoldCountPrefix, StringComparison.Ordinal)) _cornerLines.Add(line);
                _hudLines.AddRange(_cornerLines);
            }
            lines.AddRange(_hudLines);
            if (frame) UpdateJuice(flow, s, hud, dt);
            UpdateBossInset(s);

            _hintLines.Clear();
            if (overlay == Overlay.None)
            {
                string prompt = GameTexts.InteractPrompt(_app.InteractCandidate, s.Day);
                if (prompt.Length > 0) _hintLines.Add(prompt);
                if (flow.WalkHintVisible)
                {
                    _hintLines.Add(GameTexts.WalkHint);
                    _hintLines.Add(WorkshopTexts.LookHint);
                }
                if (flow.TakeSheetHintVisible) _hintLines.Add(GameTexts.TakeSheetHint);
                if (flow.BossEveHintVisible) _hintLines.Add(GameTexts.BossEveHint);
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
                : OrigamiApp.SitsAtTable(mode) && s.BookOpen ? BookPlacement.Left
                : BookPlacement.None;
            _crosshair = _app.CrosshairVisible;
            _crosshairOnTarget = _app.CrosshairOnTarget;

            _visible = new ReadOnlyCollection<string>(lines.ToArray());
            if (frame) GuardCursor();
        }

        /// <summary>ORIGAMI-054 (review W-1): the inset shows the current demand in phase 1; its picture follows the demand.</summary>
        private void UpdateBossInset(GameSnapshot s)
        {
            var boss = s.Boss;
            BossInsetModelId = _bossHud && boss != null && boss.Phase == BossPhase.Demands && !boss.IsOver ? boss.CurrentDemandId : null;
            if (BossInsetModelId == null || BossInsetModelId == _insetTextureId) return;
            if (_inset == null)
            {
                _inset = new Texture2D(BossInsetTextureWidth, BossInsetTextureHeight, TextureFormat.RGBA32, false)
                {
                    name = "BossDemandInset",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.DontSave,
                };
            }
            _inset.SetPixels32(BossView.RasterPlate(BossInsetModelId, BossInsetTextureWidth, BossInsetTextureHeight, BossInsetMarginPx, BossInsetRimPx));
            _inset.Apply(false, false);
            _insetTextureId = BossInsetModelId;
        }

        /// <summary>Start of the settlement's quota line in Core <c>GameTexts.SettlementLines</c> (C-370: "빚 Q원 냄 → …", "빚 Q원 — 모자람 …").</summary>
        private const string QuotaLinePrefix = "빚 ";

        /// <summary>Start of the seated fold/crease HUD line of Core <c>GameTexts.Hud</c> ("접은 횟수 N · 자국 N").</summary>
        private const string FoldCountPrefix = "접은 횟수";

        /// <summary>Money pop and the sleep fades (frame refresh only).</summary>
        private void UpdateJuice(ScreenFlow flow, GameSnapshot s, bool hud, float dt)
        {
            if (_popLeft > 0f) _popLeft = Mathf.Max(0f, _popLeft - dt);
            if (hud && !_bossHud && s.Money != _moneyShown)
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
            if (_paper != null) Destroy(_paper);
            if (_inset != null) Destroy(_inset);
            _inset = null;
            _insetTextureId = null;
            _dot = null;
            _coin = null;
            _paper = null;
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
            _panelEmphasis.Clear();
            _storyCard = false;
            _storyText = "";
            _storyMark = StoryMark.None;
            _counterBook = null;
            switch (flow.Overlay)
            {
                case Overlay.Story:
                {
                    var beat = StoryCatalog.Find(flow.CurrentBeatId);
                    _storyCard = true;
                    _storyText = beat != null ? beat.Text : "";
                    _panelTitle = StoryTitle(flow.CurrentBeatId);
                    _storyMark = MarkOf(flow.CurrentBeatId);
                    if (_storyText.Length > 0) _panelLines.Add(_storyText);
                    _panelLines.Add(WorkshopTexts.StoryCloseHint);
                    _panelButtons.Add(new GuiButton(WorkshopTexts.Close, flow.AcknowledgeStory));
                    return;
                }
                case Overlay.Letters:
                {
                    _panelTitle = WorkshopTexts.LettersTitle;
                    var ids = flow.LetterIds;
                    var picked = StoryCatalog.Find(flow.SelectedLetterId);
                    if (picked != null)
                    {
                        _storyCard = true;
                        _storyText = picked.Text;
                        _storyMark = MarkOf(picked.Id);
                        _panelTitle = StoryTitle(picked.Id);
                        _panelLines.Add(picked.Text);
                    }
                    else
                    {
                        _panelLines.Add(ids.Count > 0 ? WorkshopTexts.LettersPick : WorkshopTexts.LettersNone);
                    }
                    _panelLines.Add(WorkshopTexts.StoryCloseHint);
                    for (int i = 0; i < ids.Count; i++)
                    {
                        string id = ids[i];
                        _panelButtons.Add(new GuiButton(WorkshopTexts.LetterLabel(id, i), () => flow.SelectLetter(id)));
                    }
                    _panelButtons.Add(new GuiButton(WorkshopTexts.Close, flow.CloseLetters));
                    return;
                }
                case Overlay.Settlement:
                    if (flow.PendingSettlement != null)
                    {
                        var settlement = flow.PendingSettlement;
                        foreach (var line in GameTexts.SettlementLines(settlement))
                        {
                            // F-011 AC-09: the quota line ("빚 Q원 냄 → …" / "빚 Q원 — 모자람 …") stands out.
                            if (settlement.Quota != null && settlement.Quota.Status != QuotaStatus.None &&
                                line.StartsWith(QuotaLinePrefix, StringComparison.Ordinal))
                                _panelEmphasis.Add(_panelLines.Count);
                            _panelLines.Add(line);
                        }
                    }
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
                {
                    _counterBook = s.PopularBookId;
                    _panelLines.AddRange(GameTexts.CounterLines(s));
                    // CONTENT §6.8: a quota morning shows the receipt sentence (S3·S5·S7·S8) on the counter screen.
                    var receipt = StoryCatalog.Find(StoryPropsView.ReceiptBeatId(s));
                    var quota = StoryPropsView.ReceiptQuota(s);
                    if (receipt != null && quota != null)
                    {
                        _panelLines.Add(WorkshopTexts.ReceiptTitle(quota.Amount));
                        _panelLines.Add(receipt.Text);
                    }
                    // F-016 AC-08 / R-026: day 13, oil not bought yet → the buy button (Core decides: money, already owned).
                    if (s.Day == RuleConstants.BossDay && !s.LampOil)
                        _panelButtons.Add(new GuiButton(WorkshopTexts.BuyLampOil, () => flow.BuyLampOil()));
                    _panelButtons.Add(new GuiButton(WorkshopTexts.Close, () => flow.CloseCounter()));
                    return;
                }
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

        /// <summary>Result lines + the <c>GameTexts.ResultButtons</c> (first = Enter, A3-17): retry → RestoreChapter, "처음부터" → NewRun.</summary>
        private void AddResult(ScreenFlow flow, GameSnapshot s)
        {
            var result = GameTexts.ResultLines(s);
            // F-012 AC-09: the ending name (first result line when there is an ending) is the panel title.
            int first = 0;
            if (s.EndingId != null && result.Count > 0)
            {
                _panelTitle = result[0];
                first = 1;
            }
            for (int i = first; i < result.Count; i++) _panelLines.Add(result[i]);
            var labels = GameTexts.ResultButtons(s);
            for (int i = 0; i < labels.Count; i++)
            {
                bool retry = i == 0 && labels.Count > 1 && s.CanRestore;
                _panelButtons.Add(new GuiButton(labels[i], retry ? (Action)(() => flow.RestoreChapter()) : flow.ConfirmNewRun));
            }
            if (_panelButtons.Count == 0) _panelButtons.Add(new GuiButton(WorkshopTexts.NewRun, flow.ConfirmNewRun));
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
            if (!OrigamiApp.SitsAtTable(s.Mode)) return;
            bool boss = s.Mode == WorkshopMode.Boss;   // T12 (C-393): the folding keys of Seated, no stand-up, no guide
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
            if (boss) return;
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
            float scale = GuiLayout.Scale(Screen.width, Screen.height);
            var space = GuiLayout.Space(Screen.width, Screen.height);
            if (repaint) _scale = scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            try
            {
                if (DrawAll(space, repaint)) Rebuild(0f, false);
            }
            finally
            {
                GUI.color = oldColor;
                GUI.matrix = oldMatrix;
                GUI.skin = oldSkin;
            }
            if (repaint) DrawCount++;
        }

        /// <summary>
        /// Draws in the C-194 order into the GUI <paramref name="space"/> (<see cref="GuiLayout"/>: the whole screen in GUI units).
        /// Returns true after a button click (the lists are stale → refresh, stop drawing).
        /// </summary>
        private bool DrawAll(Vector2 space, bool repaint)
        {
            var flow = _app.Flow;
            var s = flow.Snapshot;
            bool bookLeft = _book == BookPlacement.Left;
            bool seated = OrigamiApp.SitsAtTable(s.Mode);

            // 0. Morning fade from black (after the settlement), under every text.
            if (flow.Overlay == Overlay.None && _wake > 0f) DrawFill(GuiLayout.Full(space), new Color(0f, 0f, 0f, SleepFadeAlpha));

            // 1. HUD: coin + money at the bottom left; the seated fold line at the top right. Then the hints (wrapped, never clipped).
            if (_money.Length > 0) DrawMoney(GuiLayout.MoneyRect(space, bookLeft));
            float cornerW = 0f;
            int cornerRows = 0;
            if (_cornerLines.Count > 0)
            {
                _cornerText.SetTexts(_cornerLines, _label, _measureLabel);
                cornerW = GuiLayout.CornerWidth(_cornerText.Widest);
                var corner = _cornerText.Wrap(GuiLayout.BoxInnerWidth(cornerW));
                cornerRows = corner.Count;
                DrawBoxLines(GuiLayout.CornerRect(space, cornerW, cornerRows), corner, _label, repaint);
            }
            float hintTop = space.y;
            if (_hintLines.Count > 0)
            {
                _hintText.SetTexts(_hintLines, _label, _measureLabel);
                float widest = _hintText.Widest;
                float w = GuiLayout.HintBoxWidth(space, seated, bookLeft, cornerW, widest);
                var hint = _hintText.Wrap(GuiLayout.BoxInnerWidth(w));
                var r = GuiLayout.HintRect(space, seated, bookLeft, cornerW, widest, hint.Count);
                if (!seated) hintTop = r.y;
                DrawBoxLines(r, hint, _label, false);
            }

            // 1b. Centre dot (screen pixels, independent of the GUI.matrix scale).
            if (_crosshair) DrawCrosshair(repaint);

            // 2. Side buttons (seated column under the HUD corner; bookshelf: close at the top right over the book).
            for (int i = 0; i < _sideButtons.Count; i++)
            {
                var r = GuiLayout.SideButton(space, seated, cornerRows, i);   // wrapped rows (review 034 W-3)
                if (repaint) _hits.Add(r);
                if (GUI.Button(r, _sideButtons[i].Label, _button))
                {
                    _sideButtons[i].Click();
                    return true;
                }
            }

            // 2b. Boss HUD inset (ORIGAMI-054, review W-1): the current demand's window plate at the bottom right, phase 1 only.
            if (BossInsetModelId != null && _inset != null)
            {
                var r = BossInsetRect(space);
                if (repaint)
                {
                    _hits.Add(r);
                    BossInsetDrawCount++;
                }
                GUI.Box(r, GUIContent.none, _box);
                var old = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(r.x + BossInsetPad, r.y + BossInsetPad, r.width - BossInsetPad * 2f, r.height - BossInsetPad * 2f),
                    _inset, ScaleMode.StretchToFill, false);
                GUI.color = old;
            }

            // 3. Book.
            if (_book != BookPlacement.None && _app.Book != null)
            {
                var area = GuiLayout.BookArea(space, _book == BookPlacement.Full);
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
                _cursorText.SetText(cursor, _small, _measureSmall);
                float cw = Mathf.Max(220f, _cursorText.Widest + 20f);
                var r = new Rect(m.x + 18f, m.y + 12f, cw, GuiLayout.LineHeight + 4f);
                GUI.Box(r, GUIContent.none, _box);
                GUI.Label(r, cursor, _small);
            }

            // 5. Toast (wrapped, above the walking hint).
            if (_toast.Length > 0)
            {
                float inner = GuiLayout.ToastBoxWidth(space) - GuiLayout.ToastPadX * 2f;
                _toastText.SetText(_toast, _label, _measureLabel);
                var toast = _toastText.Wrap(inner);
                var r = GuiLayout.ToastRect(space, toast.Count, hintTop);
                GUI.Box(r, GUIContent.none, _box);
                float ty = r.y + (r.height - toast.Count * (GuiLayout.LineHeight + GuiLayout.LineGap)) * 0.5f;
                foreach (var line in toast)
                {
                    GUI.Label(new Rect(r.x + GuiLayout.ToastPadX, ty, inner, GuiLayout.LineHeight), line, _toastStyle);
                    ty += GuiLayout.LineHeight + GuiLayout.LineGap;
                }
            }

            // 6. Overlay panel (the settlement backdrop fades to black, F-011 juice).
            if (_panelButtons.Count > 0 || _panelLines.Count > 0)
            {
                var full = GuiLayout.Full(space);
                if (repaint) _hits.Add(full);
                float backdrop = flow.Overlay == Overlay.Settlement ? SleepFadeAlpha : Backdrop.a;
                DrawFill(full, new Color(0f, 0f, 0f, backdrop));
                float inner = GuiLayout.PanelBoxWidth(space) - GuiLayout.PanelPadX * 2f;
                var lineStyle = _storyCard ? _inkLabel : _label;   // C-394: the story card is paper with ink text
                _panelText.SetTexts(_panelLines, lineStyle, _measureLabel);
                var lines = _panelText.Wrap(inner);
                var sources = _panelText.LineSources;
                _titleText.SetText(_panelTitle, _title, _measureTitle);
                var title = _titleText.Wrap(inner);   // "" → no lines
                // A wrapped title takes the room of its extra lines from the body lines.
                var panel = GuiLayout.PanelRect(space, title.Count > 0, lines.Count + Mathf.Max(0, title.Count - 1) * 2);
                GUI.Box(panel, GUIContent.none, _storyCard ? WorkshopSkin.Paper : _box);
                if (_counterBook != null) DrawSpineIcon(new Rect(panel.xMax - 16f - 30f, panel.y + 14f, 30f, 60f), _counterBook);
                if (_storyCard && _storyMark != StoryMark.None) DrawStoryMark(new Rect(panel.xMax - 16f - 34f, panel.y + 14f, 34f, 34f));
                float y = panel.y + 16f;
                foreach (var t in title)
                {
                    GUI.Label(new Rect(panel.x + GuiLayout.PanelPadX, y, inner, 40f), t, _title);
                    y += 40f + (title.Count > 1 ? 12f : 0f);
                }
                for (int li = 0; li < lines.Count; li++)
                {
                    bool gold = _panelEmphasis.Count > 0 && li < sources.Count && _panelEmphasis.Contains(sources[li]);
                    GUI.Label(new Rect(panel.x + GuiLayout.PanelPadX, y, inner, GuiLayout.LineHeight), lines[li], gold ? _goldLabel : lineStyle);
                    y += GuiLayout.LineHeight;
                }
                float gap = GuiLayout.ButtonGap;
                float bw = Mathf.Min(220f, (inner - gap * (_panelButtons.Count - 1)) / Mathf.Max(1, _panelButtons.Count));
                float bx = panel.x + (panel.width - (bw * _panelButtons.Count + gap * (_panelButtons.Count - 1))) * 0.5f;
                float by = panel.yMax - GuiLayout.ButtonHeight - 16f;
                for (int i = 0; i < _panelButtons.Count; i++)
                {
                    if (GUI.Button(new Rect(bx + i * (bw + gap), by, bw, GuiLayout.ButtonHeight), _panelButtons[i].Label, _button))
                    {
                        _panelButtons[i].Click();
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Coin icon + money in gold with a dark shadow at the bottom left; pops (and the coin spins once) after a change. In the boss
        /// night (T12) the icon is a paper sheet and the number the boss sheets left.
        /// </summary>
        private void DrawMoney(Rect block)
        {
            const float CoinSize = GuiLayout.CoinSize, MoneyHeight = GuiLayout.MoneyHeight;
            float x = block.x;
            if (_coin == null) _coin = CoinTexture();
            if (_bossHud && _paper == null) _paper = PaperIconTexture();
            var icon = _bossHud ? _paper : _coin;
            float pop = 1f, spin = 1f;
            if (_popLeft > 0f)
            {
                float k = 1f - _popLeft / MoneyPopSeconds;
                pop = 1f + MoneyPopScale * Mathf.Sin(k * Mathf.PI);
                if (_popUp) spin = Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(k * Mathf.PI * 2f)));
            }
            float size = CoinSize * pop;
            float cy = block.center.y;
            float cx = x + CoinSize * 0.5f;
            var old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx - size * spin * 0.5f, cy - size * 0.5f, size * spin, size), icon, ScaleMode.StretchToFill, true);
            GUI.color = old;
            _moneyStyle.fontSize = Mathf.RoundToInt(MoneyFontSize * pop);
            var r = new Rect(x + CoinSize + GuiLayout.MoneyGap, cy - MoneyHeight * 0.5f * pop, 200f, MoneyHeight * pop);
            var shadow = new Rect(r.x + 2f, r.y + 2f, r.width, r.height);
            var gold = _moneyStyle.normal.textColor;
            _moneyStyle.normal.textColor = MoneyShadow;
            GUI.Label(shadow, _money, _moneyStyle);
            _moneyStyle.normal.textColor = gold;
            GUI.Label(r, _money, _moneyStyle);
        }

        /// <summary>A walnut box with already wrapped lines (r.height = <see cref="GuiLayout.BoxHeight"/> of the lines).</summary>
        private void DrawBoxLines(Rect r, IReadOnlyList<string> lines, GUIStyle style, bool hit)
        {
            GUI.Box(r, GUIContent.none, _box);
            if (hit) _hits.Add(r);
            float y = r.y + GuiLayout.BoxPadY;
            foreach (var line in lines)
            {
                GUI.Label(new Rect(r.x + GuiLayout.BoxPadX, y, GuiLayout.BoxInnerWidth(r.width), GuiLayout.LineHeight), line, style);
                y += GuiLayout.LineHeight + GuiLayout.LineGap;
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

        /// <summary>
        /// The boss HUD's paper icon (T12, 64 px): an off-white sheet <c>#E9E2D0</c> with a thin ink border and a folded top-right corner.
        /// </summary>
        internal static Texture2D PaperIconTexture()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "HudPaper",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var paper = new Color(0xE9 / 255f, 0xE2 / 255f, 0xD0 / 255f, 1f);
            var ink = new Color(0x2E / 255f, 0x17 / 255f, 0x0A / 255f, 1f);
            var fold = new Color(0.78f, 0.74f, 0.64f, 1f);
            var px = new Color[n * n];
            const int x0 = 10, x1 = 54, y0 = 4, y1 = 60, corner = 14;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    var col = Color.clear;
                    bool inside = x >= x0 && x < x1 && y >= y0 && y < y1;
                    int dx = x1 - 1 - x, dy = y1 - 1 - y;   // distance from the top-right corner (y up)
                    if (inside && dx + dy >= corner)
                    {
                        bool border = x < x0 + 2 || x >= x1 - 2 || y < y0 + 2 || y >= y1 - 2 || dx + dy < corner + 2;
                        col = border ? ink : paper;
                    }
                    else if (inside && dx < corner && dy < corner && dx + dy < corner && x >= x1 - corner && y >= y1 - corner)
                    {
                        col = fold;   // the folded-over corner
                    }
                    px[y * n + x] = col;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>The story card's mark (C-394 T11): the letter's red wax dot or the receipt's coin, at the card's top right.</summary>
        private void DrawStoryMark(Rect r)
        {
            var old = GUI.color;
            if (_storyMark == StoryMark.Seal)
            {
                if (_dot == null) _dot = DotTexture();
                GUI.color = SealColor;
                GUI.DrawTexture(r, _dot, ScaleMode.StretchToFill, true);
            }
            else
            {
                if (_coin == null) _coin = CoinTexture();
                GUI.color = Color.white;
                GUI.DrawTexture(r, _coin, ScaleMode.StretchToFill, true);
            }
            GUI.color = old;
        }

        /// <summary>The popular book's spine icon on the counter screen: the book colour with its shelf number (F-011 AC-08).</summary>
        private void DrawSpineIcon(Rect r, string bookId)
        {
            var book = Origami.Core.Catalog.BookCatalog.Find(bookId);
            if (book == null) return;
            DrawFill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), WorkshopSkin.Brass);
            DrawFill(r, BookColors.Of(bookId));
            GUI.Label(r, book.Order.ToString(System.Globalization.CultureInfo.InvariantCulture), _small);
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
            _inkLabel = new GUIStyle(_label);
            _inkLabel.normal.textColor = WorkshopSkin.Ink;
            _goldLabel = new GUIStyle(_label) { fontStyle = FontStyle.Bold };
            _goldLabel.normal.textColor = WorkshopSkin.Gold;
            _title = new GUIStyle(WorkshopSkin.Title) { fontSize = TitleFontSize, padding = new RectOffset(0, 0, 0, 0) };
            _toastStyle = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
            _toastStyle.normal.textColor = new Color(1f, 0.92f, 0.7f);
            _button = new GUIStyle(skin.button) { fontSize = SmallFontSize };
            _box = new GUIStyle(skin.box);
            _moneyStyle = new GUIStyle(_label) { fontSize = MoneyFontSize, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            _moneyStyle.normal.textColor = WorkshopSkin.Gold;
            _measureLabel = GuiLayout.MeasureWith(_label);
            _measureSmall = GuiLayout.MeasureWith(_small);
            _measureTitle = GuiLayout.MeasureWith(_title);
        }
    }
}
