using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>The per-frame part of the HUD (067): input looks, long press, cooldown ready, card effects, status icons, flights, busy.</summary>
    public sealed partial class HudLayer
    {
        /// <summary>P-54 low-HP pulse periods (s) and peak alpha.</summary>
        public const float LowHpPeriod = 1.0f, CriticalHpPeriod = 0.6f, LowHpPeak = 0.45f;

        /// <summary>P-54 level-up: white portrait (s), sparkles (count, life s, speed up/s).</summary>
        public const float LevelFlashSeconds = 0.15f, SparkSeconds = 0.6f, SparkSpeedUp = 20f;
        public const int SparkCount = 8;

        /// <summary>P-54 hover delay (s) before the board outline, its pulse period.</summary>
        public const float HoverOutlineDelay = 0.20f, HoverOutlinePeriod = 0.8f;

        /// <summary>P-55 status icon appear (s, 2× → 1×) and vanish (s, 1× → 2× → 3×, alpha 1 → 0).</summary>
        public const float StatusAppearSeconds = 0.10f, StatusVanishSeconds = 0.40f;

        /// <summary>P-53 cooldown-ready white flash (s).</summary>
        public const float ReadyFlashSeconds = 0.15f;

        /// <summary>P-56 pickup flight (s), stagger (s), arc height (up), bag button press on arrival (s), glow (s).</summary>
        public const float FlightSeconds = 0.50f, FlightStagger = 0.08f, FlightArcUp = 12f, FlightArrivePress = 0.08f, FlightGlowSeconds = 0.15f;

        /// <summary>P-54 hero experience bar fill time (s, OutQuad).</summary>
        public const float ExpSeconds = 0.30f;

        /// <summary>P-61 busy steps per second (45° each).</summary>
        public const int BusyStepsPerSecond = 12;

        // input state
        private float _holdStart = -1f;
        private string _holdButton;
        private bool _holdFired, _suppressClick;
        private string _infoSlot;
        private float _infoHoldStart = -1f;

        // effects state
        private object _fxWorld;
        private readonly int[] _cooldown = new int[4];
        private readonly float[] _readyAt = { -9f, -9f, -9f, -9f };
        private readonly Dictionary<int, float> _lowSince = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _levelAt = new Dictionary<int, float>();
        private readonly Dictionary<string, float> _statusSeen = new Dictionary<string, float>(System.StringComparer.Ordinal);
        private readonly List<Vanish> _vanishing = new List<Vanish>();
        private readonly Dictionary<string, Rect> _statusRects = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
        private readonly List<Flight> _flights = new List<Flight>();
        private int _flightsThisStep;
        private int _hoverCard = -1;
        private float _hoverSince;
        private float _bagGlowUntil = -1f;
        private float _expShown = -1f, _expFrom, _expTo, _expAt;

        /// <summary>P-61: the busy indicator is shown this frame (tests).</summary>
        public bool BusyShown { get; private set; }

        /// <summary>P-61: its rotation step 0..7 (45° each) = floor(app time × 12) mod 8.</summary>
        public int BusyStep { get; private set; }

        /// <summary>P-53 long press progress 0..1 of the held button (none → 0).</summary>
        public float HoldProgress { get; private set; }

        /// <summary>P-53: the skill slot whose info panel is open (1..3; none → 0).</summary>
        public int InfoSlot { get; private set; }

        /// <summary>P-56: active flights (tests).</summary>
        public int FlightCount => _flights.Count;

        private struct Vanish
        {
            public string Key;
            public string Sprite;
            public Rect Rect;
            public float At;
        }

        private struct Flight
        {
            public string ItemId;
            public float Start;
            public Vector2 From;
            public float FromSize;
            public int Index;
            public bool Arrived;
        }

        // ------------------------------------------------------------------ events

        private void OnStepStarted(StepResult r) => _flightsThisStep = 0;

        private void OnEventStarted(GameEvent e)
        {
            World w = _s.Host?.Session?.World;
            if (w == null) return;
            switch (e)
            {
                case LeveledUpEvent lv:
                    _levelAt[lv.Id] = Now;
                    break;
                case EvolvedEvent ev:
                    _levelAt[ev.Id] = Now;
                    break;
                case ItemPickedUpEvent p:
                {
                    Creature hero = w.Hero;
                    Vector2 from = Vector2.zero;
                    float size = 16f;
                    if (hero != null && _s.Board != null)
                    {
                        Vector2? g = _s.Board.WorldToGui(_s.Board.SpriteCenter(hero.Id));
                        if (g.HasValue) from = g.Value;
                        int z = _s.Camera != null ? Mathf.Max(1, _s.Camera.Zoom) : 1;
                        size = 16f * z;
                    }
                    _flights.Add(new Flight { ItemId = p.ItemId, Start = Now + FlightStagger * _flightsThisStep, From = from, FromSize = size, Index = _flightsThisStep });
                    _flightsThisStep++;
                    break;
                }
            }
        }

        /// <summary>The wait / skill button's click after a long press already acted (P-53): swallowed once.</summary>
        private bool TakeHoldClick()
        {
            if (!_suppressClick) return false;
            _suppressClick = false;
            return true;
        }

        // ------------------------------------------------------------------ per frame

        private void MakeDynamic(GameSession session, int w, int h)
        {
            World world = session.World;
            if (!ReferenceEquals(world, _fxWorld))
            {
                _fxWorld = world;
                ResetEffects(world);
            }
            int u = UiZoom.U(w, h);
            IReadOnlyDictionary<string, Rect> r = UiLayout.Hud(w, h);
            InputFrame f = _s.Frame;
            float now = Now;

            KeyLooks(f);
            LongPress(world, f, r, u, now);
            Cooldowns(world, r, u, now);
            Cards(world, r, f, u, now);
            Exp(world, r, u, now);
            Flights(world, r, u, now);
            Busy(r, u, now);
            Tags.Build(_dyn, world, w, h, u, now);
        }

        private void ResetEffects(World world)
        {
            Creature hero = world.Hero;
            for (int s = 1; s <= 3; s++) _cooldown[s] = HudTexts.CooldownTurns(world, hero, HudTexts.MoveId(hero, s));
            for (int s = 0; s < _readyAt.Length; s++) _readyAt[s] = -9f;
            _lowSince.Clear();
            _levelAt.Clear();
            _statusSeen.Clear();
            _vanishing.Clear();
            _statusRects.Clear();
            _flights.Clear();
            _holdButton = null;
            _suppressClick = false;
            InfoSlot = 0;
            _expShown = -1f;
            Tags.Reset();
        }

        /// <summary>
        /// P-54: the hero card's experience bar 64×2 up (#A88AF0) under the HP bar. The holder "hud-exp" carries the rule value
        /// (<see cref="UiItem.Fill"/> = <c>HudTexts.ExpFill</c>, the "경험치 n/m" text as data and tooltip); the drawn fill moves to a new
        /// value in 0.30 s OutQuad (<see cref="ExpShown"/>).
        /// </summary>
        private void Exp(World world, IReadOnlyDictionary<string, Rect> r, int u, float now)
        {
            Creature hero = world.Hero;
            if (hero == null) return;
            float target = HudTexts.ExpFill(world, hero);
            if (_expShown < 0f)
            {
                _expFrom = _expTo = target;
                _expAt = now - ExpSeconds;
            }
            else if (!Mathf.Approximately(target, _expTo))
            {
                _expFrom = _expShown;
                _expTo = target;
                _expAt = now;
            }
            _expShown = _expFrom + (_expTo - _expFrom) * OutQuad((now - _expAt) / ExpSeconds);
            Rect e = r[UiNames.HudExp];
            string text = HudTexts.ExpText(world, hero);
            UiItem holder = UiItems.Panel(UiNames.HudExp, e, text, UiStyles.Clear);
            holder.TextColor = Transparent;
            holder.Fill = target;
            holder.Tooltip = text;
            holder.ClickThrough = true;
            _dyn.Add(holder);
            _dyn.Add(SolidRect(null, e, UiPalette.Track));
            int px = Mathf.RoundToInt(64f * Mathf.Clamp01(_expShown));
            if (px > 0) _dyn.Add(SolidRect(UiNames.HudExpFill, new Rect(e.x, e.y, px * u, e.height), UiPalette.FillExp));
        }

        /// <summary>P-54: the drawn experience fill 0..1 this frame (tests; −1 before the first HUD frame).</summary>
        public float ExpShown => _expShown;

        /// <summary>P-53 AC-03: the bound key of a toolbar / skill button → that button's pressed look for 0.10 s.</summary>
        private void KeyLooks(InputFrame f)
        {
            if (_s.Ui == null || ModalOpen) return;
            KeyMap k = Keys;
            if (k.Pressed(f, KeyAction.WaitOrPickUp)) _s.Ui.ShowPressed(UiNames.HudBtnWait);
            if (k.Pressed(f, KeyAction.Rest)) _s.Ui.ShowPressed(UiNames.HudBtnRest);
            if (k.Pressed(f, KeyAction.Search)) _s.Ui.ShowPressed(UiNames.HudBtnSearch);
            if (k.Pressed(f, KeyAction.Bag)) _s.Ui.ShowPressed(UiNames.HudBtnBag);
            if (f.Pressed.Has(GameKey.Escape)) _s.Ui.ShowPressed(UiNames.HudBtnMenu);
            if (k.Pressed(f, KeyAction.Skill1)) _s.Ui.ShowPressed(UiNames.HudMove(1));
            if (k.Pressed(f, KeyAction.Skill2)) _s.Ui.ShowPressed(UiNames.HudMove(2));
            if (k.Pressed(f, KeyAction.Skill3)) _s.Ui.ShowPressed(UiNames.HudMove(3));
        }

        /// <summary>
        /// P-53 long press: the left button went down on the wait button or a skill slot; while it stays down over it the 2 up bar fills
        /// in 0.50 s; full → the wait button sends <c>Rest</c> (the router button "hud-btn-rest"), a skill slot opens its info panel, and
        /// the release's click is swallowed. Released earlier → the bar goes that frame. A right click on a skill slot opens the panel too.
        /// </summary>
        private void LongPress(World world, InputFrame f, IReadOnlyDictionary<string, Rect> r, int u, float now)
        {
            HoldProgress = 0f;
            bool free = !ModalOpen;
            string over = null;
            if (f.Mouse != Vector2.zero)
            {
                if (r[UiNames.HudBtnWait].Contains(f.Mouse)) over = UiNames.HudBtnWait;
                for (int s = 1; s <= 3 && over == null; s++)
                {
                    if (r[UiNames.HudMove(s)].Contains(f.Mouse) && HudTexts.MoveId(world.Hero, s) != null) over = UiNames.HudMove(s);
                }
            }
            if (f.LeftDown && !f.LeftUp)
            {
                _suppressClick = false;
                _holdButton = free ? over : null;
                _holdStart = now;
                _holdFired = false;
                if (InfoSlot != 0 && over == null) InfoSlot = 0;   // a click elsewhere closes the skill info
            }
            else if (_holdButton != null && (!f.LeftHeld || over != _holdButton))
            {
                _holdButton = null;
            }
            if (f.RightClick && free && over != null && over != UiNames.HudBtnWait) InfoSlot = SlotOf(over);
            if (f.AnyPress && !f.LeftDown && !f.RightClick && InfoSlot != 0) InfoSlot = 0;

            if (_holdButton != null && !_holdFired)
            {
                float p = Mathf.Clamp01((now - _holdStart) / HoldSeconds);
                if (p >= 1f)
                {
                    _holdFired = true;
                    _suppressClick = true;
                    if (_holdButton == UiNames.HudBtnWait) SubmitButton(HoldRestButton);
                    else InfoSlot = SlotOf(_holdButton);
                    _holdButton = null;
                }
                else
                {
                    HoldProgress = p;
                    Rect b = r[_holdButton];
                    float wpx = Mathf.Round(b.width * p / u) * u;
                    if (wpx > 0f) _dyn.Add(SolidRect(UiNames.HudHoldBar, new Rect(b.x, b.yMax, wpx, 2 * u), UiPalette.TitleText));
                }
            }

            if (InfoSlot != 0)
            {
                string text = HudTexts.MoveInfo(world, world.Hero, InfoSlot);
                if (text == null) InfoSlot = 0;
                else
                {
                    Rect slot = r[UiNames.HudMove(InfoSlot)];
                    var pr = new Rect(slot.x, slot.y - 36 * u, 120 * u, 34 * u);
                    UiItem panel = UiItems.Panel(UiNames.HudMoveInfo, pr, text, UiStyles.Toast);
                    panel.ClickThrough = true;
                    _dyn.Add(panel);
                }
            }
        }

        private static int SlotOf(string moveButton)
        {
            for (int s = 1; s <= 3; s++)
            {
                if (moveButton == UiNames.HudMove(s)) return s;
            }
            return 0;
        }

        /// <summary>P-53 AC-04: a cooldown that reaches 0 → <c>sfx_ui_ready</c> once and the slot white for 0.15 s.</summary>
        private void Cooldowns(World world, IReadOnlyDictionary<string, Rect> r, int u, float now)
        {
            Creature hero = world.Hero;
            for (int s = 1; s <= 3; s++)
            {
                string id = HudTexts.MoveId(hero, s);
                int wait = HudTexts.CooldownTurns(world, hero, id);
                if (_cooldown[s] > 0 && wait == 0 && id != null)
                {
                    _readyAt[s] = now;
                    _s.Sound?.Play(new SfxCue(UiSounds.Ready, SfxGrade.Ui), 0);
                }
                _cooldown[s] = wait;
                if (now - _readyAt[s] < ReadyFlashSeconds)
                {
                    UiItem flash = SolidRect(UiNames.HudMoveFlash(s), r[UiNames.HudMove(s)], new Color32(255, 255, 255, 255));
                    flash.Alpha = 0.8f * (1f - (now - _readyAt[s]) / ReadyFlashSeconds);
                    _dyn.Add(flash);
                }
            }
        }

        /// <summary>P-54 low-HP cover alpha at <paramref name="t"/> s into the pulse: 0.45 × (1 − cos 2πt/period) / 2.</summary>
        public static float LowHpAlpha(float t, float period) => LowHpPeak * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * t / Mathf.Max(0.01f, period)));

        /// <summary>P-54 pulse period for that HP: HP × 100 ≤ 15 × max → 0.6 s, HP × 3 ≤ max → 1.0 s, else none (0).</summary>
        public static float LowHpPeriodOf(int hp, int max)
        {
            if (hp <= 0 || max <= 0) return 0f;
            if (hp * 100 <= 15 * max) return CriticalHpPeriod;
            if (hp * 3 <= max) return LowHpPeriod;
            return 0f;
        }

        private void Cards(World world, IReadOnlyDictionary<string, Rect> r, InputFrame f, int u, float now)
        {
            IReadOnlyList<Creature> party = world.PartyOrder;
            var alive = new HashSet<string>(System.StringComparer.Ordinal);
            int hovered = -1;
            for (int i = 0; i < 3 && i < party.Count; i++)
            {
                Creature c = party[i];
                Rect card = r[UiNames.HudMember(i)];
                var pic = new Rect(card.x + 5 * u, card.y + 5 * u, 16 * u, 16 * u);
                if (f.Mouse != Vector2.zero && card.Contains(f.Mouse)) hovered = i;

                // low HP pulse
                float period = LowHpPeriodOf(c.Hp, c.MaxHp);
                if (period > 0f)
                {
                    if (!_lowSince.TryGetValue(c.Id, out float since))
                    {
                        since = now;
                        _lowSince[c.Id] = since;
                    }
                    UiItem cover = SolidRect(UiNames.HudLowHp(i), pic, UiPalette.Hex32(0xE0524A));
                    cover.Alpha = LowHpAlpha(now - since, period);
                    _dyn.Add(cover);
                }
                else _lowSince.Remove(c.Id);

                // level up / evolution: white portrait 0.15 s and 8 sparkles spreading 20 up/s for 0.6 s
                if (_levelAt.TryGetValue(c.Id, out float at))
                {
                    float t = now - at;
                    if (t < LevelFlashSeconds) _dyn.Add(SolidRect(UiNames.HudFlash(i), pic, new Color32(255, 255, 255, 255)));
                    if (t < SparkSeconds)
                    {
                        Vector2 centre = pic.center;
                        for (int k = 0; k < SparkCount; k++)
                        {
                            float ang = k * Mathf.PI * 2f / SparkCount;
                            float d = SparkSpeedUp * t * u;
                            var p = new Vector2(centre.x + Mathf.Cos(ang) * d, centre.y + Mathf.Sin(ang) * d);
                            UiItem sp = SolidRect(UiNames.HudSparkPrefix + Num(k), new Rect(Mathf.Round(p.x / u) * u - u, Mathf.Round(p.y / u) * u - u, 2 * u, 2 * u),
                                UiPalette.SeedCentre);
                            sp.Alpha = 1f - t / SparkSeconds;
                            _dyn.Add(sp);
                        }
                    }
                    else _levelAt.Remove(c.Id);
                }

                // P-55 status icons (max 6) with the remaining value; appear 2× → 1× in 0.10 s
                for (int k = 0; k < c.Statuses.Count && k < 6; k++)
                {
                    StatusInstance st = c.Statuses[k];
                    string key = c.Id + ":" + st.StatusId;
                    alive.Add(key);
                    if (!_statusSeen.TryGetValue(key, out float seen))
                    {
                        seen = now;
                        _statusSeen[key] = seen;
                    }
                    var ir = new Rect(card.x + (26 + 9 * k) * u, card.y + 17 * u, 8 * u, 8 * u);
                    _statusRects[key] = ir;
                    Rect drawn = now - seen < StatusAppearSeconds ? Grow(ir, 2) : ir;
                    UiItem icon = UiItems.Icon(UiNames.HudStatus(i, k), drawn, SpriteKeys.StatusIcon(st.StatusId));
                    bool actions = world.Content.TryGetStatus(st.StatusId, out StatusDef def) && def.Timing == StatusTiming.Actions;
                    int remaining = actions ? st.ActionsLeft : CeilTurns(st.EndsAt - world.Now);
                    icon.Tooltip = HudTexts.StatusTip(def != null ? def.Name : st.StatusId, remaining, actions);
                    _dyn.Add(icon);
                    if (remaining > 0)
                    {
                        string n = Num(remaining);
                        Vector2Int sz = PixelTextCache.SizeUp(n);
                        _dyn.Add(Number(UiNames.HudStatusTurns(i, k), ir.xMax - (sz.x - 1) * u, ir.yMax - (sz.y - 1) * u, n, UiPalette.BodyText, 1, u));
                    }
                }
            }

            // P-55 vanish: 1× (0–0.13 s) → 2× (0.13–0.26) → 3× (0.26–0.40), alpha 1 → 0
            var gone = new List<string>();
            foreach (KeyValuePair<string, float> kv in _statusSeen)
            {
                if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            }
            foreach (string key in gone)
            {
                _statusSeen.Remove(key);
                if (_statusRects.TryGetValue(key, out Rect last))
                    _vanishing.Add(new Vanish { Key = key, Sprite = SpriteKeys.StatusIcon(key.Substring(key.IndexOf(':') + 1)), Rect = last, At = now });
                _statusRects.Remove(key);
            }
            for (int v = _vanishing.Count - 1; v >= 0; v--)
            {
                float t = now - _vanishing[v].At;
                if (t >= StatusVanishSeconds)
                {
                    _vanishing.RemoveAt(v);
                    continue;
                }
                int scale = t < 0.13f ? 1 : t < 0.26f ? 2 : 3;
                UiItem icon = UiItems.Icon(UiNames.HudStatusVanish + _vanishing[v].Key, Grow(_vanishing[v].Rect, scale), _vanishing[v].Sprite);
                icon.Alpha = 1f - t / StatusVanishSeconds;
                icon.ClickThrough = true;
                _dyn.Add(icon);
            }

            // P-54 AC-03: hovering a card 0.20 s → a 1 ap outline #FFE9A8 (alpha 0.3 ↔ 1, 0.8 s) on that member's board picture
            if (hovered != _hoverCard)
            {
                _hoverCard = hovered;
                _hoverSince = now;
            }
            if (_hoverCard >= 0 && _hoverCard < party.Count && now - _hoverSince >= HoverOutlineDelay && _s.Board != null)
            {
                Creature c = party[_hoverCard];
                Sprite body = _s.Board.CreatureSprite(c.Id);
                Sprite outline = body != null && _s.Sprites != null ? _s.Sprites.OutlineOf(body) : null;
                Vector2? g = _s.Board.WorldToGui(_s.Board.SpriteCenter(c.Id));
                if (g.HasValue)
                {
                    int z = _s.Camera != null ? Mathf.Max(1, _s.Camera.Zoom) : 1;
                    float sw = (body != null ? body.rect.width + 2f : 18f) * z, sh = (body != null ? body.rect.height + 2f : 18f) * z;
                    UiItem o = UiItems.Icon(UiNames.HudOutline, new Rect(g.Value.x - sw / 2f, g.Value.y - sh / 2f, sw, sh), null);
                    o.Sprite = outline;
                    o.Tint = UiPalette.TitleText;
                    o.Alpha = 0.3f + 0.7f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * (now - _hoverSince - HoverOutlineDelay) / HoverOutlinePeriod));
                    o.ClickThrough = true;
                    _dyn.Add(o);
                }
            }
        }

        private static int CeilTurns(GameTime t)
        {
            int q = t.Quarters;
            return q <= 0 ? 0 : (q + GameTime.QuartersPerTurn - 1) / GameTime.QuartersPerTurn;
        }

        /// <summary>The rect scaled ×<paramref name="k"/> about its centre.</summary>
        private static Rect Grow(Rect r, int k)
        {
            if (k <= 1) return r;
            float w = r.width * k, h = r.height * k;
            return new Rect(r.center.x - w / 2f, r.center.y - h / 2f, w, h);
        }

        /// <summary>P-56: OutQuad(p) = 1 − (1 − p)².</summary>
        public static float OutQuad(float p)
        {
            p = Mathf.Clamp01(p);
            return 1f - (1f - p) * (1f - p);
        }

        /// <summary>P-56 flight position (GUI px) at progress p (0..1, linear time) from <paramref name="from"/> to <paramref name="to"/>:
        /// straight OutQuad progress + an arc 12 × 4q(1 − q) up upwards (q = OutQuad(p)).</summary>
        public static Vector2 FlightPoint(Vector2 from, Vector2 to, float p, int u)
        {
            float q = OutQuad(p);
            Vector2 s = Vector2.Lerp(from, to, q);
            s.y -= FlightArcUp * 4f * q * (1f - q) * u;
            return s;
        }

        private void Flights(World world, IReadOnlyDictionary<string, Rect> r, int u, float now)
        {
            Vector2 to = r[UiNames.HudBtnBag].center;
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                Flight fl = _flights[i];
                float t = now - fl.Start;
                if (t < 0f) continue;
                if (t >= FlightSeconds)
                {
                    if (_s.Ui != null) _s.Ui.ShowPressed(UiNames.HudBtnBag, FlightArrivePress);
                    _bagGlowUntil = now + FlightGlowSeconds;
                    _flights.RemoveAt(i);
                    continue;
                }
                float p = t / FlightSeconds;
                Vector2 c = FlightPoint(fl.From, to, p, u);
                float size = Mathf.Lerp(fl.FromSize, 16f * u, p);
                UiItem it = UiItems.Icon(UiNames.HudFlightPrefix + Num(fl.Index), new Rect(c.x - size / 2f, c.y - size / 2f, size, size), ItemIcons.Key(world, fl.ItemId));
                it.Sprite = _s.Board?.ItemSprite(world, fl.ItemId);
                it.ClickThrough = true;
                _dyn.Add(it);
            }
            if (now < _bagGlowUntil)
            {
                UiItem glow = SolidRect(UiNames.HudBagGlow, r[UiNames.HudBtnBag], new Color32(255, 255, 255, 255));
                glow.Alpha = 0.3f * (_bagGlowUntil - now) / FlightGlowSeconds;
                _dyn.Add(glow);
            }
        }

        /// <summary>P-61: shown while a blocking clip plays or an automatic action runs (no delay); "아무 키: 멈추기" during the automatic
        /// action. Click-through. The angle follows the app time (not reset when hidden).</summary>
        private void Busy(IReadOnlyDictionary<string, Rect> r, int u, float now)
        {
            bool auto = _s.Router != null && _s.Router.AutoPhase;
            BusyShown = (_s.Player != null && _s.Player.Blocking) || auto;
            BusyStep = ((int)Mathf.Floor((float)_s.FxTime * BusyStepsPerSecond)) % 8;
            if (!BusyShown) return;
            Rect b = r[UiNames.HudBusy];
            var icon = new Rect(b.x, b.y + u, 8 * u, 8 * u);
            if (_s.Sprites != null && _s.Sprites.Has(SpriteKeys.Busy))
            {
                UiItem it = UiItems.Icon(UiNames.HudBusy, icon, SpriteKeys.Busy);
                it.Alpha = 0.8f;
                it.ClickThrough = true;
                it.Text = Num(BusyStep);
                _dyn.Add(it);
            }
            else
            {
                // fallback: four 2×2 up dots turning in 45° steps
                UiItem holder = UiItems.Icon(UiNames.HudBusy, icon, null);
                holder.ClickThrough = true;
                holder.Text = Num(BusyStep);
                _dyn.Add(holder);
                for (int k = 0; k < 4; k++)
                {
                    float ang = (BusyStep * 45f + k * 90f) * Mathf.Deg2Rad;
                    float cx = icon.center.x + Mathf.Cos(ang) * 2.5f * u, cy = icon.center.y + Mathf.Sin(ang) * 2.5f * u;
                    UiItem dot = SolidRect(null, new Rect(Mathf.Round(cx / u) * u - u, Mathf.Round(cy / u) * u - u, 2 * u, 2 * u), UiPalette.SeedCentre);
                    dot.Alpha = 0.8f;
                    _dyn.Add(dot);
                }
            }
            if (auto)
            {
                UiItem t = UiItems.Label(UiNames.HudBusyText, new Rect(b.x + 11 * u, b.y, b.width - 11 * u, b.height), HudTexts.BusyText, UiStyles.Dim);
                t.ClickThrough = true;
                _dyn.Add(t);
            }
        }
    }
}
