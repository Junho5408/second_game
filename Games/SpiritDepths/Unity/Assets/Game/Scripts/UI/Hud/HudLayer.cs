using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The game HUD (F-024, 067 pixel UI P-50 – P-62), order 200, visible on the game screen. Every named item uses the rectangle of
    /// <see cref="UiLayout.Hud"/> as is (F-024 AC-02, P-60 — whole up × U, P-50 AC-02); unnamed sub-items sit inside their named parent.
    /// <list type="bullet">
    /// <item><c>hud-party</c>: three P-54 cards <c>hud-member-0..2</c> (portrait frame 22 up with the species picture 16 up, name 7 up +
    /// "Lv n" pixel number, HP bar 64×4 with "hp/max" pixel number, up to six status icons with remaining values, the knot icon), the
    /// hero's experience bar <c>hud-exp</c> (64×2, #A88AF0, 0.30 s OutQuad), the light row <c>hud-light</c> (lamp, 64×4 bar, pixel value)
    /// and the party mode icon <c>hud-mode</c>. A card's Panel keeps its text (name, Lv — transparent) for tests.</item>
    /// <item><c>hud-floor</c> (region icon + 2 up floor number, tooltip "{지역} {N}층"), <c>hud-time</c> (pixel number). Their Panel texts
    /// are transparent data (the pixel numbers are what is drawn — P-52 AC-01).</item>
    /// <item><c>hud-bar</c>: skill slots <c>hud-move-1..3</c> (24×24, element icon 2 up/ap, key digit, cooldown cover α0.55 + turns,
    /// <c>sfx_ui_ready</c> and 0.15 s white when the cooldown reaches 0) and the toolbar <c>hud-btn-*</c> (20×20 icon buttons with
    /// §16.7 tooltips). The bound key of a button shows its pressed look 0.10 s (<c>UiRoot.ShowPressed</c>); holding the wait button
    /// 0.5 s sends <c>Rest</c> (2 up bar #FFE9A8), holding a skill slot 0.5 s or right-clicking it opens its info panel.</item>
    /// <item><c>hud-log</c>: no box (P-60); the newest entries that fit whole in n × 9 up lines (<see cref="LogLayout"/>), 7 up, 1 up
    /// shadow, newest entry α1.0, older 0.85. Its Text is the entries joined by '\n' (newest last); click → log window.</item>
    /// <item><c>hud-tags</c> (P-57, <see cref="HudTags"/>), <c>hud-busy</c> (P-61), the pickup flights (P-56) and the card effects
    /// (P-54 low-HP pulse, level-up flash and sparkles, hover outline; P-55 status icon appear / vanish) are rebuilt every frame.</item>
    /// </list>
    /// Command buttons are raw inputs through <c>InputRouter.SubmitRaw</c> (058, IC-21d) and window buttons take the router's window
    /// path (<c>RequestWindow</c>) — nothing while a modal is open (every HUD button is then disabled — review 016 R-3). The static
    /// items are rebuilt only when the shown state changed (<see cref="Rebuilds"/>); the dynamic ones every frame.
    /// </summary>
    public sealed partial class HudLayer : IUiLayer
    {
        /// <summary>P-19: the coloured HUD log line items, top (oldest) to bottom (newest).</summary>
        public static string LogLineName(int index) => "hud-log-line-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public const string WaitText = "기다리기";
        public const string RestText = "쉬기";
        public const string SearchText = "찾기";
        public const string BagText = "가방";
        public const string MenuText = "메뉴";

        /// <summary>P-53 long press (s).</summary>
        public const float HoldSeconds = 0.5f;

        /// <summary>P-60 log alphas.</summary>
        public const float LogNewestAlpha = 1f, LogOlderAlpha = 0.85f;

        /// <summary>The router button the wait button's long press sends (InputMapper maps "hud-btn-rest" to <c>Rest</c>).</summary>
        public const string HoldRestButton = UiNames.HudBtnRest;

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private readonly List<UiItem> _items = new List<UiItem>();
        private readonly List<UiItem> _dyn = new List<UiItem>();
        private Key _key;

        public HudLayer(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
            MakeNames();
            Tags = new HudTags(this);
            if (_s.Player != null)
            {
                _s.Player.EventStarted += OnEventStarted;
                _s.Player.StepStarted += OnStepStarted;
            }
        }

        public int Order => 200;

        /// <summary>Game screen with a run; 062: not while the P-23 HUD alpha (<c>AppServices.HudAlpha</c>) is 0.</summary>
        public bool Visible => _flow.Current == ScreenId.Game && _s.Host?.Session != null && _s.ContentErrors.Count == 0 && _s.HudAlpha > 0f;

        /// <summary>Times the static item list was rebuilt (tests: unchanged state → no rebuild).</summary>
        public int Rebuilds { get; private set; }

        /// <summary>P-57 tag column.</summary>
        public HudTags Tags { get; }

        /// <summary>The services (tags, effects).</summary>
        internal AppServices Services => _s;

        private float Now => (float)_s.FxTime;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            GameSession session = _s.Host.Session;
            Key key = Key.Of(session, _s.Windows, _s.Keys, _s.Notices?.Current, screenWidth, screenHeight);
            if (!key.Equals(_key) || _items.Count == 0)
            {
                _key = key;
                _items.Clear();
                Make(session, screenWidth, screenHeight);
                Rebuilds++;
            }
            UiItems.AddAllFaded(into, _items, _s.HudAlpha);
            _dyn.Clear();
            _pooled = 0;   // the dynamic items of the last frame are handed out again (review 067 W-8)
            _pooling = true;
            try
            {
                MakeDynamic(session, screenWidth, screenHeight);
            }
            finally
            {
                _pooling = false;
            }
            UiItems.AddAllFaded(into, _dyn, _s.HudAlpha);
        }

        /// <summary>
        /// A HUD command button (wait, rest, search, moves 1–3) — a raw input through <c>InputRouter.SubmitRaw</c> (IC-21d step 1): the
        /// same rules as the keys. Nothing while a modal is open or off the game screen. Returns whether it ran.
        /// </summary>
        public bool SubmitButton(string buttonName)
        {
            GameSession session = _s.Host?.Session;
            if (buttonName == null || session == null || _flow.Current != ScreenId.Game || ModalOpen || _s.Router == null) return false;
            CloseInfo();
            return _s.Router.SubmitRaw(RawInput.OfButton(buttonName));
        }

        /// <summary>P-57: a tag's action as the bound key's action (F-028) through <c>SubmitRaw</c>.</summary>
        internal bool SubmitAction(KeyAction action)
        {
            GameSession session = _s.Host?.Session;
            if (session == null || _flow.Current != ScreenId.Game || ModalOpen || _s.Router == null) return false;
            CloseInfo();
            return _s.Router.SubmitRaw(RawInput.OfAction(action));
        }

        /// <summary>
        /// A HUD window button (bag, menu, log, party portrait): the router's window path (review 057 R-4r — 3a–3d, then 3f). Like the
        /// command buttons it closes the skill info panel first (review 067 W-7): the non-modal panel (order 360) would otherwise stay
        /// above the new window, cover it (its buttons disabled) and take its first Esc.
        /// </summary>
        private void Open(WindowId id)
        {
            if (_s.Windows == null || _s.Windows.AnyModalOpen || !_s.Windows.IsRegistered(id)) return;
            CloseInfo();
            if (_s.Router != null) _s.Router.RequestWindow(id);
            else _s.Windows.Open(id);
        }

        /// <summary>A HUD button press closes the skill info panel first (it describes the state before the press).</summary>
        private void CloseInfo()
        {
            if (_s.Windows != null && _s.Windows.IsRegistered(WindowId.SkillInfo)) _s.Windows.Close(WindowId.SkillInfo);
        }

        internal bool ModalOpen => _s.Windows != null && _s.Windows.AnyModalOpen;

        // ------------------------------------------------------------------ static items

        private void Make(GameSession session, int w, int h)
        {
            World world = session.World;
            IReadOnlyDictionary<string, Rect> r = Layout(w, h);
            int u = UiZoom.U(w, h);
            bool free = !ModalOpen;

            // ---- party panel (P-54): the panel itself is a clear holder; each card has the window chrome
            _items.Add(UiItems.Panel(UiNames.HudParty, r[UiNames.HudParty], null, UiStyles.Clear));
            IReadOnlyList<Creature> party = world.PartyOrder;
            for (int i = 0; i < 3; i++) Member(world, i, i < party.Count ? party[i] : null, r[UiNames.HudMember(i)], u, free);

            // light row: lamp icon 8×8, bar 64×4, the value (3 digits) — F-024 colours incl. the red track at 0
            Rect light = r[UiNames.HudLight];
            UiItem lightHolder = UiItems.Panel(UiNames.HudLight, light, HudTexts.LightText(world), UiStyles.Clear);
            lightHolder.TextColor = Transparent;
            lightHolder.Tooltip = HudTexts.LightText(world);
            lightHolder.Fill = HudTexts.LightFill(world);
            _items.Add(lightHolder);
            _items.Add(IconOr(null, new Rect(light.x + 1 * u, light.y + 1 * u, 8 * u, 8 * u), "ui_icon_light", UiPalette.Seed));
            var lightBar = new Rect(light.x + 12 * u, light.y + 3 * u, 64 * u, 4 * u);
            _items.Add(SolidRect(null, lightBar, HudTexts.Band(world) == LightBand.Out ? (Color32)UiPalette.TrackDanger : (Color32)UiPalette.Track));
            float lf = HudTexts.LightFill(world);
            if (lf > 0f)
                _items.Add(SolidRect(null, new Rect(lightBar.x, lightBar.y, Mathf.Round(lightBar.width * lf / u) * u, lightBar.height),
                    HudTexts.Band(world) == LightBand.Dim ? (Color32)UiPalette.FillLightDim : (Color32)UiPalette.FillLight));
            _items.Add(Number(UiNames.HudLightNumber, light.x + 78 * u, light.y + 2 * u, Digits(world.Light, 3),
                HudTexts.Band(world) == LightBand.Out ? UiPalette.DangerText : HudTexts.Band(world) == LightBand.Dim ? UiPalette.WarnText : UiPalette.BodyText, 1, u));
            Rect mode = r[UiNames.HudMode];
            UiItem modeHolder = UiItems.Panel(UiNames.HudMode, mode, HudTexts.ModeText(world), UiStyles.Clear);
            modeHolder.TextColor = Transparent;
            modeHolder.Tooltip = HudTexts.ModeText(world).Replace("\n", " · ");
            _items.Add(modeHolder);
            _items.Add(IconOr(null, new Rect(mode.x + 1 * u, mode.y + 1 * u, 8 * u, 8 * u), ModeIcon(world.Party.Mode), UiPalette.BodyText, ModeLetter(world.Party.Mode)));
            // P-54 focus mark over the mode icon (070 ui_icon_focus, 8×8 ap with a 1 ap clear margin): P-50 "1 ap = 1 up", so 8U × 8U
            // (087, review 070 R-5 — was 5U, a non-integer 0.625 up per ap). At (mode + 3, mode − 1) up its visible 6×6 is up
            // (mode.x + 4 … + 9, mode.y … + 5): inside the 10×10 mode cell, over the mode icon's top-right 5×5; only the clear margin
            // reaches 1 up past the cell. No art → a 4×4 up red mark at the same top-right (IconOr's fallback, 2 up inset).
            if (world.Party.FocusId.HasValue)
                _items.Add(IconOr(null, new Rect(mode.x + 3 * u, mode.y - 1 * u, 8 * u, 8 * u), "ui_icon_focus", UiPalette.DangerText));

            // ---- floor mark and time (P-52 pixel numbers; the Korean region name is the tooltip, P-60)
            Rect floor = r[UiNames.HudFloor];
            UiItem fl = UiItems.Panel(UiNames.HudFloor, floor, HudTexts.FloorText(world), UiStyles.Info);
            fl.TextColor = Transparent;
            fl.Tooltip = HudTexts.FloorTip(world);
            _items.Add(fl);
            FloorState f = world.Floor;
            if (f != null)
            {
                _items.Add(IconOr(null, new Rect(floor.x + 5 * u, floor.y + 4 * u, 8 * u, 8 * u), RegionIcon(f.RegionId), UiPalette.Seed));
                _items.Add(Number(UiNames.HudFloorNumber, floor.x + 16 * u, floor.y + 3 * u, Num(f.Number), UiPalette.TitleText, 2, u));
                if (f.Kind == FloorKind.Boss)
                    _items.Add(IconOr(null, new Rect(floor.x + 33 * u, floor.y + 4 * u, 8 * u, 8 * u), "ui_icon_boss", UiPalette.DangerText));
            }
            Rect time = r[UiNames.HudTime];
            UiItem tm = UiItems.Panel(UiNames.HudTime, time, HudTexts.TimeText(world), UiStyles.Clear);
            tm.TextColor = Transparent;
            _items.Add(tm);
            string tn = HudTexts.TimeNumber(world);
            Vector2Int tsz = PixelTextCache.SizeUp(tn);
            _items.Add(Number(UiNames.HudTimeNumber, time.xMax - (tsz.x + 1) * u, time.y + 1 * u, tn, UiPalette.BodyText, 1, u));

            // ---- skills + toolbar (P-53)
            _items.Add(UiItems.Panel(UiNames.HudBar, r[UiNames.HudBar], null, UiStyles.Clear));
            _items.Add(UiItems.Panel(UiNames.HudMoves, r[UiNames.HudMoves], null, UiStyles.Clear));
            Creature hero = world.Hero;
            for (int slot = 1; slot <= 3; slot++) Skill(world, hero, slot, r[UiNames.HudMove(slot)], u, free);
            Tool(UiNames.HudBtnWait, r, u, () => { if (!TakeHoldClick()) SubmitButton(UiNames.HudBtnWait); }, free, "ui_tool_wait", 'W');
            Tool(UiNames.HudBtnRest, r, u, () => SubmitButton(UiNames.HudBtnRest), free, "ui_tool_rest", 'R');
            Tool(UiNames.HudBtnSearch, r, u, () => SubmitButton(UiNames.HudBtnSearch), free, "ui_tool_search", 'S');
            Tool(UiNames.HudBtnBag, r, u, () => Open(WindowId.Bag), free && Registered(WindowId.Bag), "ui_tool_bag", 'B');
            Tool(UiNames.HudBtnMenu, r, u, () => Open(WindowId.EscMenu), free && Registered(WindowId.EscMenu), "ui_tool_menu", 'M');

            // ---- log (P-60): no box; the button keeps the whole text (click → log window, transparent) and the rows are drawn over it
            Log(session, r[UiNames.HudLog], w, h, u, free);
        }

        private void Log(GameSession session, Rect logRect, int w, int h, int u, bool free)
        {
            int n = UiLayout.HudLogLinesFor(w, h);
            IReadOnlyList<HudLogLine> entries = HudTexts.LogLines(session, n, _s.Notices);
            var texts = new List<string>(entries.Count);
            for (int i = 0; i < entries.Count; i++) texts.Add(entries[i].Text);
            UiItem log = UiItems.Button(UiNames.HudLog, logRect, string.Join("\n", texts), UiStyles.Log, () => Open(WindowId.Log), free);
            log.TextColor = Transparent;
            log.Tooltip = Keys.Format(HudTexts.TipLog);
            _items.Add(log);
            int px = UiZoom.FontPx(UiFont.Small, u);
            Font font = _s.Ui != null ? _s.Ui.Font : null;
            List<LogRow> rows = LogLayout.Visible(texts, n, t => TextMeasure.Width(t, px, font), 220 * u);
            float lineH = UiLayout.LogLineUp * u;
            float top = logRect.yMax - rows.Count * lineH;   // newest at the bottom, stacked upwards
            for (int i = 0; i < rows.Count; i++)
            {
                var lr = new Rect(logRect.x, top + i * lineH, logRect.width, lineH);
                Color32 c = entries[rows[i].Entry].Colour;
                float a = rows[i].Newest ? LogNewestAlpha : LogOlderAlpha;
                UiItem shadow = UiItems.Label(null, new Rect(lr.x + u, lr.y + u, lr.width, lr.height), rows[i].Text, UiStyles.Small);
                shadow.TextColor = new Color32(0, 0, 0, 204);
                shadow.ClickThrough = true;
                shadow.Alpha = a;
                _items.Add(shadow);
                UiItem line = UiItems.Label(LogLineName(i), lr, rows[i].Text, UiStyles.Small);
                line.TextColor = c;
                line.ClickThrough = true;
                line.Alpha = a;
                _items.Add(line);
            }
        }

        /// <summary>One P-54 card: chrome, portrait (button → party window), name + Lv, HP bar + value, knot icon. No member → "빈 자리".
        /// Status icons are dynamic (P-55 appear / vanish).</summary>
        private void Member(World world, int index, Creature c, Rect card, int u, bool free)
        {
            string name = UiNames.HudMember(index);
            if (c == null)
            {
                _items.Add(UiItems.Panel(name, card, HudTexts.EmptySlot, UiStyles.CardEmpty));
                return;
            }
            UiItem panel = UiItems.Panel(name, card, HudTexts.MemberLine(world, c), UiStyles.Card);
            panel.TextColor = Transparent;
            _items.Add(panel);
            var frame = new Rect(card.x + 2 * u, card.y + 2 * u, 22 * u, 22 * u);
            UiItem portrait = UiItems.Button(UiNames.HudPortrait(index), frame, null, UiStyles.Portrait, () => Open(WindowId.Party), free);
            portrait.Tooltip = Keys.Format(HudTexts.TipParty);
            _items.Add(portrait);
            UiItem pic = UiItems.Icon(UiNames.HudPicture(index), new Rect(card.x + 5 * u, card.y + 5 * u, 16 * u, 16 * u), SpriteKeys.Creature(c.SpeciesId));
            pic.ClickThrough = true;
            _items.Add(pic);
            string shown = c.Species != null ? c.Species.Name : c.SpeciesId;
            UiItem nm = UiItems.Label(null, new Rect(card.x + 26 * u, card.y + 1 * u, 50 * u, 9 * u), shown, UiStyles.Small);
            nm.ClickThrough = true;
            _items.Add(nm);
            // "LV n" is dynamic (P-54: 2× → 1× after a level-up — HudLayer.Dynamic LevelNumber)
            Rect hp = HpBarRect(card, u);
            _items.Add(SolidRect(null, hp, UiPalette.Track));
            int fillUp = HpFillUp(c);
            if (fillUp > 0) _items.Add(SolidRect(null, new Rect(hp.x, hp.y, fillUp * u, hp.height), HpColour(c)));
            string hpText = Num(c.Hp) + "/" + Num(c.MaxHp);
            Rect hn = HpNumberRect(card, hpText, u);
            _items.Add(Number(UiNames.HudHp(index), hn.x, hn.y, hpText, UiPalette.BarText, 1, u));
            if (c.KnotId != null)
            {
                UiItem knot = IconOr(null, new Rect(card.x + 102 * u, card.y + 17 * u, 8 * u, 8 * u), KnotIcon(c.KnotId), UiPalette.Seed);
                knot.Tooltip = HudTexts.KnotText(world, c);
                _items.Add(knot);
            }
        }

        private void Skill(World world, Creature hero, int slot, Rect r, int u, bool free)
        {
            string moveId = HudTexts.MoveId(hero, slot);
            int n = slot;
            // The slot draws no text (P-53: the name went to the tooltip, power / range / cooldown to the info panel); the button keeps
            // the F-024 move text as data only (transparent) for tests and the info panel.
            UiItem b = UiItems.Button(UiNames.HudMove(slot), r, HudTexts.MoveText(world, hero, slot), UiStyles.Tool,
                () => { if (!TakeHoldClick()) SubmitButton(UiNames.HudMove(n)); }, free && moveId != null).WithSound(UiSounds.Soft);
            b.TextColor = Transparent;
            b.Tooltip = HudTexts.MoveTip(world, hero, slot, Keys);
            _items.Add(b);
            if (moveId != null && world.Content.TryGetMove(moveId, out MoveDef def))
            {
                UiItem icon = UiItems.Icon(null, new Rect(r.x + 4 * u, r.y + 4 * u, 16 * u, 16 * u), SpriteKeys.ElementIcon(def.ElementId));
                icon.ClickThrough = true;
                _items.Add(icon);
            }
            _items.Add(Number(null, r.x + 2 * u, r.y + 2 * u, Num(slot), UiPalette.TitleText, 1, u));
            int wait = HudTexts.CooldownTurns(world, hero, moveId);
            if (wait > 0)
            {
                UiItem cover = SolidRect(UiNames.HudMoveCover(slot), new Rect(r.x + u, r.y + u, 22 * u, 22 * u), new Color32(0, 0, 0, 140));
                _items.Add(cover);
                string t = Num(wait);
                Vector2Int sz = PixelTextCache.SizeUp(t, 2);
                _items.Add(Number(UiNames.HudMoveTurns(slot), r.x + (24 - sz.x) / 2 * u, r.y + (24 - sz.y) / 2 * u, t, UiPalette.BodyText, 2, u));
            }
        }

        private void Tool(string name, IReadOnlyDictionary<string, Rect> r, int u, System.Action click, bool enabled, string icon, char letter)
        {
            Rect br = r[name];
            UiItem b = UiItems.Button(name, br, null, UiStyles.Tool, click, enabled);
            b.Tooltip = HudTexts.ToolTip(name, Keys);
            _items.Add(b);
            UiItem ic = IconOr(null, new Rect(br.x + 2 * u, br.y + 2 * u, 16 * u, 16 * u), icon, UiPalette.BodyText, letter);
            if (!enabled) ic.Alpha = 0.4f;   // P-51: a disabled button's icon at alpha 0.4
            _items.Add(ic);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>P-54: a card's HP bar, 64×4 up at (26, 10) up inside the card.</summary>
        public static Rect HpBarRect(Rect card, int u) => new Rect(card.x + 26 * u, card.y + 10 * u, 64 * u, 4 * u);

        /// <summary>
        /// P-54 (review 067 F-11): the "hp/max" pixel number sits on the HP bar ("막대 위에"), right-aligned 1 up inside its right end and
        /// 1 up above its top (5 up glyphs + shadow over the 4 up bar). Even "999/999" (28 up) stays inside the bar and the card.
        /// </summary>
        public static Rect HpNumberRect(Rect card, string text, int u)
        {
            Rect bar = HpBarRect(card, u);
            Vector2Int sz = PixelTextCache.SizeUp(text);
            return new Rect(bar.xMax - (sz.x + 1) * u, bar.y - u, sz.x * u, sz.y * u);
        }

        /// <summary>The HP fill in up (0..64; any HP left → at least 1).</summary>
        internal static int HpFillUp(Creature c)
        {
            float fill = HudTexts.HpFill(c);
            return fill > 0f ? Mathf.Max(1, Mathf.RoundToInt(64 * fill)) : 0;
        }

        /// <summary>
        /// The HUD rectangles for this screen size (<see cref="UiLayout.Hud"/>), kept until the size changes — the per-frame HUD makes no
        /// layout dictionaries (CODING_CONVENTION §3, review 067 F-12). Same size → the same instance.
        /// </summary>
        public IReadOnlyDictionary<string, Rect> Layout(int w, int h)
        {
            if (_layout == null || w != _layoutW || h != _layoutH)
            {
                _layout = UiLayout.Hud(w, h);
                _layoutW = w;
                _layoutH = h;
            }
            return _layout;
        }

        private IReadOnlyDictionary<string, Rect> _layout;
        private int _layoutW, _layoutH;
        private readonly string[] _numbers = new string[NumberCacheSize];
        private readonly string[] _levels = new string[NumberCacheSize];
        private const int NumberCacheSize = 1000;

        internal static readonly Color32 Transparent = new Color32(0, 0, 0, 0);

        /// <summary>The decimal text of <paramref name="n"/>; 0..999 come from a per-HUD table, so a frame that shows the same number
        /// makes no new string (review 067 F-12).</summary>
        internal string Num(int n)
        {
            if (n < 0 || n >= NumberCacheSize) return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return _numbers[n] ?? (_numbers[n] = n.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>"LV n" (cached like <see cref="Num"/>).</summary>
        internal string LevelText(int level)
        {
            if (level < 0 || level >= NumberCacheSize) return "LV" + Num(level);
            return _levels[level] ?? (_levels[level] = "LV" + Num(level));
        }

        private string Digits(int n, int width)
        {
            string s = Num(Mathf.Max(0, n));
            return s.Length >= width ? s : new string(' ', width - s.Length) + s;
        }

        /// <summary>P-14 colours on the card HP bar: ≤ 25% low (orange), else normal.</summary>
        private static Color32 HpColour(Creature c) => c.Hp * 4 <= c.MaxHp ? (Color32)UiPalette.FillHpLow : (Color32)UiPalette.FillHp;

        /// <summary>A pixel-font number (P-52) at (x, y) screen pixels: an Icon of the <c>PixelText</c> picture, size = SizeUp × U.</summary>
        internal UiItem Number(string name, float x, float y, string text, Color32 colour, int cell, int u)
        {
            Vector2Int sz = PixelTextCache.SizeUp(text, cell);
            UiItem it = NewIcon(name, new Rect(x, y, sz.x * u, sz.y * u), null);
            it.Sprite = _s.PixelText.Get(text, colour, cell);
            it.Text = text;   // data only (Icons draw no text) — tests read the number
            it.ClickThrough = true;
            return it;
        }

        /// <summary>A solid colour rectangle (Icon of a ColorSprites swatch).</summary>
        internal UiItem SolidRect(string name, Rect r, Color32 c)
        {
            UiItem it = NewIcon(name, r, null);
            it.Sprite = Solid(c);
            it.ClickThrough = true;
            return it;
        }

        /// <summary>The art icon <paramref name="key"/> when the SpriteBank has it (070), else a code fallback: a pixel letter or a small
        /// solid square in <paramref name="fallback"/>.</summary>
        internal UiItem IconOr(string name, Rect r, string key, Color32 fallback, char letter = '\0')
        {
            UiItem it = NewIcon(name, r, null);
            it.ClickThrough = true;
            if (key != null && _s.Sprites != null && _s.Sprites.Has(key))
            {
                it.SpriteKey = key;
                return it;
            }
            if (letter != '\0')
            {
                int cell = r.width >= 16 * Mathf.Max(1, UiZoom.U(_s.Ui.ScreenSize.x, _s.Ui.ScreenSize.y)) ? 2 : 1;
                string text = Letter(letter);
                it.Sprite = _s.PixelText.Get(text, fallback, cell);
                Vector2Int sz = PixelTextCache.SizeUp(text, cell);
                int u = UiZoom.U(_s.Ui.ScreenSize.x, _s.Ui.ScreenSize.y);
                it.Rect = new Rect(r.x + Mathf.Floor((r.width / u - sz.x) / 2f) * u, r.y + Mathf.Floor((r.height / u - sz.y) / 2f) * u, sz.x * u, sz.y * u);
                return it;
            }
            it.Sprite = Solid(fallback);
            int k = UiZoom.U(_s.Ui.ScreenSize.x, _s.Ui.ScreenSize.y);
            it.Rect = new Rect(r.x + 2 * k, r.y + 2 * k, Mathf.Max(k, r.width - 4 * k), Mathf.Max(k, r.height - 4 * k));
            return it;
        }

        private static string ModeIcon(PartyMode m) =>
            m == PartyMode.Fight ? "ui_icon_mode_fight" : m == PartyMode.Hold ? "ui_icon_mode_hold" : "ui_icon_mode_follow";

        private static char ModeLetter(PartyMode m) => m == PartyMode.Fight ? 'F' : m == PartyMode.Hold ? 'H' : 'T';

        private static string RegionIcon(string regionId) =>
            regionId != null && regionId.Contains("kiln") ? "ui_icon_region_kiln" : "ui_icon_region_moss";

        private static string KnotIcon(string knotId) => knotId != null && knotId.StartsWith("knot_", System.StringComparison.Ordinal)
            ? "icon_" + knotId
            : "icon_knot_sturdy";

        private bool Registered(WindowId id) => _s.Windows != null && _s.Windows.IsRegistered(id);

        /// <summary>What the static HUD shows depends on; any change → rebuild.</summary>
        private readonly struct Key
        {
            private readonly object _world, _result, _keys, _notice;
            private readonly int _w, _h, _now, _light, _heroHp, _heroMax, _log, _party, _mode, _windows, _hpSum;
            private readonly bool _modal;
            private readonly bool _valid;

            private Key(object world, object result, object keys, object notice, int w, int h, int now, int light, int heroHp, int heroMax, int log,
                        int party, int mode, int windows, int hpSum, bool modal)
            {
                _modal = modal;
                _world = world;
                _result = result;
                _keys = keys;
                _notice = notice;
                _w = w;
                _h = h;
                _now = now;
                _light = light;
                _heroHp = heroHp;
                _heroMax = heroMax;
                _log = log;
                _party = party;
                _mode = mode;
                _windows = windows;
                _hpSum = hpSum;
                _valid = true;
            }

            public static Key Of(GameSession s, WindowHost windows, KeyMap keys, string notice, int w, int h)
            {
                World world = s.World;
                Creature hero = world.Hero;
                int win = 0;
                bool modal = windows != null && windows.AnyModalOpen;
                if (windows != null)
                {
                    if (windows.IsRegistered(WindowId.Bag)) win |= 1;
                    if (windows.IsRegistered(WindowId.EscMenu)) win |= 2;
                    if (windows.IsRegistered(WindowId.Party)) win |= 4;
                }
                int party = world.PartyOrder.Count * 1000 + (world.Party.FocusId ?? -1);
                int hpSum = 0;
                IReadOnlyList<Creature> order = world.PartyOrder;
                for (int i = 0; i < order.Count; i++)   // no boxed enumerator per frame (review 067 W-8)
                {
                    Creature c = order[i];
                    hpSum = hpSum * 31 + c.Hp * 7 + c.Level + (c.KnotId != null ? c.KnotId.GetHashCode() : 0);
                }
                return new Key(world, s.LastResult, keys, notice, w, h, world.Now.Quarters, world.Light, hero != null ? hero.Hp : -1,
                    hero != null ? hero.Level * 100000 + hero.Exp : -1, world.Log.Lines.Count, party, (int)world.Party.Mode, win, hpSum, modal);
            }

            public bool Equals(Key o) =>
                _valid && o._valid && ReferenceEquals(_world, o._world) && ReferenceEquals(_result, o._result) && ReferenceEquals(_keys, o._keys) && Equals(_notice, o._notice) &&
                _w == o._w && _h == o._h && _now == o._now && _light == o._light && _heroHp == o._heroHp && _heroMax == o._heroMax &&
                _log == o._log && _party == o._party && _mode == o._mode && _windows == o._windows && _hpSum == o._hpSum && _modal == o._modal;
        }
    }
}
