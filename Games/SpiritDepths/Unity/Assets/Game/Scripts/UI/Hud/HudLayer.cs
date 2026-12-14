using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The game HUD (F-024), order 200, visible on the game screen. Every named item uses the rectangle of
    /// <see cref="UiLayout.Hud"/> as is (F-024 AC-02, AD-25); unnamed sub-items (portrait, HP bar, status icons, element icons,
    /// value texts) sit inside their named parent.
    /// <list type="bullet">
    /// <item><c>hud-party</c> with <c>hud-member-0..2</c> (hero, allies in recruit order): portrait (click → party window when
    /// P15 registered it), "name Lv n", HP bar, status icons, knot. An empty slot says "빈 자리". The party mode is in
    /// <c>hud-mode</c> (it is one mode for all allies).</item>
    /// <item><c>hud-light</c> (≤ balance.lightDim yellow, 0 red track), <c>hud-exp</c>, <c>hud-floor</c> (floor · region), <c>hud-time</c>.</item>
    /// <item><c>hud-bar</c>: <c>hud-moves</c> with <c>hud-move-1..3</c> (element icon, name, power/range or the cooldown turns;
    /// click = the 1/2/3 key: aim with the P15 cursor when the move needs a target, else <c>UseMove</c> — AD-64), <c>hud-mode</c>, buttons wait / rest / search (Core commands) and bag / menu
    /// (open the P15 windows; disabled until they are registered) in the one-line <see cref="UiStyles.BarButton"/> style.</item>
    /// <item><c>hud-log</c>: the last 4 lines incl. the reason of a rejected command (F-024 AC-03); click → the full log
    /// window (<see cref="LogWindow"/>, L).</item>
    /// </list>
    /// Command buttons are raw inputs through <c>InputRouter.SubmitRaw</c> (058, IC-21d: the same rules as the keys — buffer, automatic
    /// action stop, run-end gate) and window buttons take the router's window path (<c>RequestWindow</c>) — nothing while a modal is
    /// open. While a modal window is open
    /// (e.g. the full log) every HUD button is disabled: IMGUI gives a click to the first button under it in draw order, and the HUD
    /// (200) draws before windows, so an enabled HUD button under a modal would react (review 016 R-3). Items are rebuilt only when
    /// the shown state changed (world, last step, time, light, hero HP, log, party, windows, modal, size).
    /// </summary>
    public sealed class HudLayer : IUiLayer
    {
        /// <summary>P-19: the coloured HUD log line items, top (oldest) to bottom (newest).</summary>
        public static string LogLineName(int index) => "hud-log-line-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public const string WaitText = "기다리기";
        public const string RestText = "쉬기";
        public const string SearchText = "찾기";
        public const string BagText = "가방";
        public const string MenuText = "메뉴";

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private readonly List<UiItem> _items = new List<UiItem>();
        private Key _key;

        public HudLayer(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
        }

        public int Order => 200;

        /// <summary>Game screen with a run; 062: not while the P-23 HUD alpha (<c>AppServices.HudAlpha</c>) is 0.</summary>
        public bool Visible => _flow.Current == ScreenId.Game && _s.Host?.Session != null && _s.ContentErrors.Count == 0 && _s.HudAlpha > 0f;

        /// <summary>Times the item list was rebuilt (tests: unchanged state → no rebuild).</summary>
        public int Rebuilds { get; private set; }

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            GameSession session = _s.Host.Session;
            Key key = Key.Of(session, _s.Windows, screenWidth, screenHeight);
            if (!key.Equals(_key) || _items.Count == 0)
            {
                _key = key;
                _items.Clear();
                Make(session, screenWidth, screenHeight);
                Rebuilds++;
            }
            UiItems.AddAllFaded(into, _items, _s.HudAlpha);
        }

        /// <summary>
        /// A HUD command button (wait, rest, search, moves 1–3) — a raw input through <c>InputRouter.SubmitRaw</c> (IC-21d step 1): the
        /// same rules as the keys (dropped while blocked or after the run ended, only stops an automatic action, runs at the
        /// input-ready moment or waits in the buffer). Nothing while a modal is open or off the game screen. Returns whether it ran.
        /// </summary>
        public bool SubmitButton(string buttonName)
        {
            GameSession session = _s.Host?.Session;
            if (buttonName == null || session == null || _flow.Current != ScreenId.Game || ModalOpen || _s.Router == null) return false;
            return _s.Router.SubmitRaw(RawInput.OfButton(buttonName));
        }

        /// <summary>A HUD window button (bag, menu, log, party portrait): the router's window path (review 057 R-4r — 3a–3d, then 3f).</summary>
        private void Open(WindowId id)
        {
            if (_s.Windows == null || _s.Windows.AnyModalOpen || !_s.Windows.IsRegistered(id)) return;
            if (_s.Router != null) _s.Router.RequestWindow(id);
            else _s.Windows.Open(id);
        }

        private bool ModalOpen => _s.Windows != null && _s.Windows.AnyModalOpen;

        // ------------------------------------------------------------------ items

        private void Make(GameSession session, int w, int h)
        {
            World world = session.World;
            IReadOnlyDictionary<string, Rect> r = UiLayout.Hud(w, h);
            int fs = UiRoot.FontSizeFor(w, h);
            bool free = !ModalOpen;

            _items.Add(UiItems.Panel(UiNames.HudParty, r[UiNames.HudParty], null, UiStyles.Default));
            IReadOnlyList<Creature> party = world.PartyOrder;
            for (int i = 0; i < 3; i++) Member(world, i, i < party.Count ? party[i] : null, r[UiNames.HudMember(i)], w, h, free);

            Creature hero = world.Hero;
            UiItems.AddMeter(_items, UiNames.HudLight, r[UiNames.HudLight], HudTexts.LightFill(world), HudTexts.LightFrameStyle(world),
                HudTexts.LightFillStyle(world), HudTexts.LightText(world));
            UiItems.AddMeter(_items, UiNames.HudExp, r[UiNames.HudExp], HudTexts.ExpFill(world, hero), UiStyles.BarFrame, UiStyles.FillExp,
                HudTexts.ExpText(world, hero));
            _items.Add(UiItems.Panel(UiNames.HudFloor, r[UiNames.HudFloor], HudTexts.FloorText(world), UiStyles.Info));
            _items.Add(UiItems.Panel(UiNames.HudTime, r[UiNames.HudTime], HudTexts.TimeText(world), UiStyles.Info));

            _items.Add(UiItems.Panel(UiNames.HudBar, r[UiNames.HudBar], null, UiStyles.Default));
            _items.Add(UiItems.Panel(UiNames.HudMoves, r[UiNames.HudMoves], null, UiStyles.Default));
            int iconSize = Mathf.RoundToInt(fs * 1.25f), iconInset = Mathf.Max(2, Mathf.RoundToInt(fs * 0.2f));
            for (int slot = 1; slot <= 3; slot++)
            {
                Rect mr = r[UiNames.HudMove(slot)];
                string moveId = HudTexts.MoveId(hero, slot);
                int n = slot;
                _items.Add(UiItems.Button(UiNames.HudMove(slot), mr, HudTexts.MoveText(world, hero, slot), UiStyles.Move,
                    () => SubmitButton(UiNames.HudMove(n)), free && moveId != null).WithSound(UiSounds.Soft));
                if (moveId != null && world.Content.TryGetMove(moveId, out var def))
                {
                    float y = mr.y + Mathf.Max(0f, (mr.height - iconSize) / 2f);
                    _items.Add(UiItems.Icon(null, new Rect(mr.x + iconInset, y, iconSize, iconSize), SpriteKeys.ElementIcon(def.ElementId)));
                }
            }
            _items.Add(UiItems.Panel(UiNames.HudMode, r[UiNames.HudMode], HudTexts.ModeText(world), UiStyles.Info));
            _items.Add(UiItems.Button(UiNames.HudBtnWait, r[UiNames.HudBtnWait], WaitText, UiStyles.BarButton, () => SubmitButton(UiNames.HudBtnWait), free));
            _items.Add(UiItems.Button(UiNames.HudBtnRest, r[UiNames.HudBtnRest], RestText, UiStyles.BarButton, () => SubmitButton(UiNames.HudBtnRest), free));
            _items.Add(UiItems.Button(UiNames.HudBtnSearch, r[UiNames.HudBtnSearch], SearchText, UiStyles.BarButton, () => SubmitButton(UiNames.HudBtnSearch), free));
            _items.Add(UiItems.Button(UiNames.HudBtnBag, r[UiNames.HudBtnBag], BagText, UiStyles.BarButton, () => Open(WindowId.Bag),
                free && Registered(WindowId.Bag)));
            _items.Add(UiItems.Button(UiNames.HudBtnMenu, r[UiNames.HudBtnMenu], MenuText, UiStyles.BarButton, () => Open(WindowId.EscMenu),
                free && Registered(WindowId.EscMenu)));

            // P-19 (060): the log button keeps the whole text (click → log window; its own text is transparent) and every line is
            // drawn over it in its category colour (click-through labels "hud-log-line-<i>", top to bottom).
            Rect logRect = r[UiNames.HudLog];
            IReadOnlyList<HudLogLine> lines = HudTexts.LogLines(session, UiLayout.HudLogLines, _s.Notices);
            UiItem log = UiItems.Button(UiNames.HudLog, logRect, HudTexts.LogText(session, UiLayout.HudLogLines, _s.Notices), UiStyles.Log,
                () => Open(WindowId.Log), free);
            log.TextColor = new Color32(0, 0, 0, 0);
            _items.Add(log);
            float padX = UiLayout.Px(8, w, h), padY = UiLayout.Px(5, w, h);
            float lineH = Mathf.Max(1f, (logRect.height - 2f * padY) / UiLayout.HudLogLines);
            for (int i = 0; i < lines.Count; i++)
            {
                var lr = new Rect(logRect.x + padX, logRect.y + padY + i * lineH, Mathf.Max(1f, logRect.width - 2f * padX), lineH);
                UiItem line = UiItems.Label(LogLineName(i), lr, lines[i].Text, UiStyles.Small);
                line.TextColor = lines[i].Colour;
                line.ClickThrough = true;
                _items.Add(line);
            }
        }

        /// <summary>One member card: portrait (button → party window), "name Lv", HP bar, status icons, knot. No member → "빈 자리".</summary>
        private void Member(World world, int index, Creature c, Rect card, int w, int h, bool free)
        {
            string name = UiNames.HudMember(index);
            if (c == null)
            {
                _items.Add(UiItems.Panel(name, card, HudTexts.EmptySlot, UiStyles.CardEmpty));
                return;
            }
            _items.Add(UiItems.Panel(name, card, HudTexts.MemberLine(world, c), UiStyles.Card));
            int inset = UiLayout.Px(4, w, h);
            float pic = Mathf.Max(1f, card.height - 2 * inset);
            var portrait = new Rect(card.x + inset, card.y + inset, pic, pic);
            _items.Add(UiItems.Button(null, portrait, null, UiStyles.Portrait, () => Open(WindowId.Party), free));
            _items.Add(UiItems.Icon(null, portrait, SpriteKeys.Creature(c.SpeciesId)));

            float x = portrait.xMax + UiLayout.Px(8, w, h);
            float right = card.xMax - UiLayout.Px(6, w, h);
            var hp = new Rect(x, card.y + UiLayout.Px(24, w, h), Mathf.Max(1f, right - x), UiLayout.Px(16, w, h));
            UiItems.AddMeter(_items, null, hp, HudTexts.HpFill(c), UiStyles.BarFrame, HudTexts.HpFillStyle(c), HudTexts.HpText(c));

            float iy = card.y + UiLayout.Px(44, w, h);
            int size = UiLayout.Px(16, w, h), gap = UiLayout.Px(2, w, h);
            float ix = x;
            for (int i = 0; i < c.Statuses.Count && ix + size <= right; i++)
            {
                _items.Add(UiItems.Icon(null, new Rect(ix, iy, size, size), SpriteKeys.StatusIcon(c.Statuses[i].StatusId)));
                ix += size + gap;
            }
            string knot = HudTexts.KnotText(world, c);
            if (knot != null && right - ix > size)
                _items.Add(UiItems.Label(null, new Rect(ix + gap, iy - gap, right - ix - gap, size + 2 * gap), knot, UiStyles.Small));
        }

        private bool Registered(WindowId id) => _s.Windows != null && _s.Windows.IsRegistered(id);

        /// <summary>What the HUD shows depends on; any change → rebuild.</summary>
        private readonly struct Key
        {
            private readonly object _world, _result;
            private readonly int _w, _h, _now, _light, _heroHp, _heroMax, _log, _party, _mode, _windows;
            private readonly bool _modal;
            private readonly bool _valid;

            private Key(object world, object result, int w, int h, int now, int light, int heroHp, int heroMax, int log, int party, int mode, int windows, bool modal)
            {
                _modal = modal;
                _world = world;
                _result = result;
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
                _valid = true;
            }

            public static Key Of(GameSession s, WindowHost windows, int w, int h)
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
                return new Key(world, s.LastResult, w, h, world.Now.Quarters, world.Light, hero != null ? hero.Hp : -1,
                    hero != null ? hero.Level * 100000 + hero.Exp : -1, world.Log.Lines.Count, party, (int)world.Party.Mode, win, modal);
            }

            public bool Equals(Key o) =>
                _valid && o._valid && ReferenceEquals(_world, o._world) && ReferenceEquals(_result, o._result) && _w == o._w && _h == o._h &&
                _now == o._now && _light == o._light && _heroHp == o._heroHp && _heroMax == o._heroMax && _log == o._log &&
                _party == o._party && _mode == o._mode && _windows == o._windows && _modal == o._modal;
        }
    }
}
