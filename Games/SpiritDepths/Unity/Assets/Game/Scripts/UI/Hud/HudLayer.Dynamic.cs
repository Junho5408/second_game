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

        /// <summary>P-54 (review 067 F-16 a): the lost HP part (s, #F4F1E8), the 2× "Lv" after a level-up (s), the evolution cross-fade (s).</summary>
        public const float HpLostSeconds = 0.15f, LevelPopSeconds = 0.20f, EvolveFadeSeconds = 0.30f;

        /// <summary>P-54 hero experience bar fill time (s, OutQuad).</summary>
        public const float ExpSeconds = 0.30f;

        /// <summary>P-61 busy steps per second (45° each).</summary>
        public const int BusyStepsPerSecond = 12;

        // input state
        private float _holdStart = -1f;
        private string _holdButton;
        private bool _holdFired, _suppressClick;

        // effects state
        private object _fxWorld;
        private readonly int[] _cooldown = new int[4];
        private readonly string[] _cooldownMove = new string[4];   // W-3: the move the remembered cooldown belongs to
        private readonly float[] _readyAt = { -9f, -9f, -9f, -9f };
        private readonly Dictionary<int, float> _lowSince = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _levelAt = new Dictionary<int, float>();
        private readonly Dictionary<StatusKey, StatusShown> _statuses = new Dictionary<StatusKey, StatusShown>();
        private readonly List<StatusKey> _statusGone = new List<StatusKey>();   // reused every frame (F-12)
        private readonly List<Vanish> _vanishing = new List<Vanish>();
        private readonly Dictionary<int, HpTrail> _hpTrail = new Dictionary<int, HpTrail>();
        private readonly Dictionary<int, Evolve> _evolved = new Dictionary<int, Evolve>();
        private int _frameMark;
        private readonly List<Flight> _flights = new List<Flight>();
        private int _flightsThisStep;
        private int _hoverCard = -1;
        private float _hoverSince;
        private float _bagGlowUntil = -1f;
        private float _expShown = -1f, _expFrom, _expTo, _expAt;
        private SpriteBank _busyBank;   // P-61 frames resolved for this bank (BusyFrame)
        private Sprite[] _busyFrames;

        /// <summary>P-61: the busy indicator is shown this frame (tests).</summary>
        public bool BusyShown { get; private set; }

        /// <summary>P-61: its rotation step 0..7 (45° each) = floor(app time × 12) mod 8.</summary>
        public int BusyStep { get; private set; }

        /// <summary>P-53 long press progress 0..1 of the held button (none → 0).</summary>
        public float HoldProgress { get; private set; }

        /// <summary>P-53: the skill slot whose info panel (<see cref="SkillInfoWindow"/>) is open (1..3; none → 0).</summary>
        public int InfoSlot => SkillInfo != null ? SkillInfo.Slot : 0;

        private SkillInfoWindow SkillInfo => _s.Windows != null ? _s.Windows.Get(WindowId.SkillInfo) as SkillInfoWindow : null;

        /// <summary>Opens the skill info panel of <paramref name="slot"/> (the window decides whether it can).</summary>
        private void OpenInfo(int slot)
        {
            if (_s.Windows != null && _s.Windows.IsRegistered(WindowId.SkillInfo)) _s.Windows.Open(WindowId.SkillInfo, slot);
        }

        /// <summary>P-56: active flights (tests).</summary>
        public int FlightCount => _flights.Count;

        private struct Vanish
        {
            public string Name;
            public string Sprite;
            public Rect Rect;
            public float At;
        }

        /// <summary>A shown status icon: (creature id, status id) — no string is built per frame (F-12).</summary>
        private readonly struct StatusKey : System.IEquatable<StatusKey>
        {
            public readonly int Id;
            public readonly string Status;

            public StatusKey(int id, string status)
            {
                Id = id;
                Status = status;
            }

            public bool Equals(StatusKey o) => Id == o.Id && string.Equals(Status, o.Status, System.StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is StatusKey k && Equals(k);

            public override int GetHashCode() => unchecked(Id * 397 ^ (Status != null ? System.StringComparer.Ordinal.GetHashCode(Status) : 0));
        }

        private sealed class StatusShown
        {
            public float Seen;
            public Rect Rect;
            public int Mark;
            public int TipRemaining = int.MinValue;
            public string Tip;
        }

        private struct HpTrail
        {
            public int Hp;
            public int FillUp;
            public int FromUp;
            public int ToUp;
            public float At;
        }

        private struct Evolve
        {
            public string From;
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
            // made on the first drawn frame, then reused (review 067 W-8)
            public bool Resolved;
            public string Name, IconKey;
            public Sprite Sprite;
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
                    _evolved[ev.Id] = new Evolve { From = ev.FromSpeciesId, At = Now };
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
                        // P-56 "보드 크기(16 ap × Z)": the board's drawn scale now — mid zoom transition the fractional one (085)
                        size = 16f * BoardScale();
                    }
                    _flights.Add(new Flight { ItemId = p.ItemId, Start = Now + FlightStagger * _flightsThisStep, From = from, FromSize = size, Index = _flightsThisStep });
                    _flightsThisStep++;
                    break;
                }
            }
        }

        /// <summary>085 (068 report item 5): screen pixels per board ap now — <c>CameraRig.Scale</c>, the scale the board is drawn at
        /// (fractional during the 0.15 s zoom transition, P-65), so HUD items sized like a board picture (the pickup flight's start,
        /// the hovered member's outline) follow the board instead of jumping to the new integer step. No camera → 1.</summary>
        private float BoardScale() => _s.Camera != null ? Mathf.Max(1f, _s.Camera.Scale) : 1f;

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
            IReadOnlyDictionary<string, Rect> r = Layout(w, h);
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
            for (int s = 1; s <= 3; s++)
            {
                _cooldownMove[s] = HudTexts.MoveId(hero, s);
                _cooldown[s] = HudTexts.CooldownTurns(world, hero, _cooldownMove[s]);
            }
            for (int s = 0; s < _readyAt.Length; s++) _readyAt[s] = -9f;
            _lowSince.Clear();
            _levelAt.Clear();
            _statuses.Clear();
            _vanishing.Clear();
            _hpTrail.Clear();
            _evolved.Clear();
            _flights.Clear();
            _holdButton = null;
            _suppressClick = false;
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
            string text = ExpText(world, hero);
            UiItem holder = NewPanel(UiNames.HudExp, e, text, UiStyles.Clear);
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

        private string _expText;
        private object _expWorld;
        private int _expLevel = -1, _expPoints = -1;

        /// <summary><see cref="HudTexts.ExpText"/>, made again only when the hero's level or experience (or the run) changed.</summary>
        private string ExpText(World world, Creature hero)
        {
            if (_expText == null || !ReferenceEquals(world, _expWorld) || hero.Level != _expLevel || hero.Exp != _expPoints)
            {
                _expWorld = world;
                _expLevel = hero.Level;
                _expPoints = hero.Exp;
                _expText = HudTexts.ExpText(world, hero);
            }
            return _expText;
        }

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
            if (k.Pressed(f, KeyAction.Skill1)) _s.Ui.ShowPressed(_moveNames[1]);
            if (k.Pressed(f, KeyAction.Skill2)) _s.Ui.ShowPressed(_moveNames[2]);
            if (k.Pressed(f, KeyAction.Skill3)) _s.Ui.ShowPressed(_moveNames[3]);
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
                    if (r[_moveNames[s]].Contains(f.Mouse) && HudTexts.MoveId(world.Hero, s) != null) over = _moveNames[s];
                }
            }
            if (f.LeftDown && !f.LeftUp)
            {
                _suppressClick = false;
                _holdButton = free ? over : null;
                _holdStart = now;
                _holdFired = false;
            }
            else if (_holdButton != null && (!f.LeftHeld || over != _holdButton))
            {
                _holdButton = null;
            }
            // the panel is a window (review 067 F-3): it takes the key or board click that closes it before the router maps a command;
            // a release anywhere else that is not on the panel or a skill slot (no board cell → the router does not deliver it) closes it here
            if (f.RightClick && free && over != null && over != UiNames.HudBtnWait) OpenInfo(SlotOf(over));
            if (f.LeftUp && over == null && InfoSlot != 0)
            {
                Rect? panel = SkillInfo.FrameRect;
                if (!panel.HasValue || !panel.Value.Contains(f.Mouse)) CloseInfo();
            }

            if (_holdButton != null && !_holdFired)
            {
                float p = Mathf.Clamp01((now - _holdStart) / HoldSeconds);
                if (p >= 1f)
                {
                    _holdFired = true;
                    _suppressClick = true;
                    if (_holdButton == UiNames.HudBtnWait) SubmitButton(HoldRestButton);
                    else OpenInfo(SlotOf(_holdButton));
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
        }

        private int SlotOf(string moveButton)
        {
            for (int s = 1; s <= 3; s++)
            {
                if (moveButton == _moveNames[s]) return s;
            }
            return 0;
        }

        /// <summary>P-53 AC-04: a cooldown that reaches 0 → <c>sfx_ui_ready</c> once and the slot white for 0.15 s (the same move id only,
        /// review 067 W-3).</summary>
        private void Cooldowns(World world, IReadOnlyDictionary<string, Rect> r, int u, float now)
        {
            Creature hero = world.Hero;
            for (int s = 1; s <= 3; s++)
            {
                string id = HudTexts.MoveId(hero, s);
                int wait = HudTexts.CooldownTurns(world, hero, id);
                // only the same move going from > 0 to 0 is "ready" — a cooling move replaced by learning / forgetting is not (review W-3)
                if (_cooldown[s] > 0 && wait == 0 && id != null && string.Equals(id, _cooldownMove[s], System.StringComparison.Ordinal))
                {
                    _readyAt[s] = now;
                    _s.Sound?.Play(new SfxCue(UiSounds.Ready, SfxGrade.Ui), 0);
                }
                _cooldown[s] = wait;
                _cooldownMove[s] = id;
                if (now - _readyAt[s] < ReadyFlashSeconds)
                {
                    UiItem flash = SolidRect(_moveFlashNames[s], r[_moveNames[s]], new Color32(255, 255, 255, 255));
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
            int mark = ++_frameMark;
            int hovered = -1;
            for (int i = 0; i < 3 && i < party.Count; i++)
            {
                Creature c = party[i];
                Rect card = r[_memberNames[i]];
                var pic = new Rect(card.x + 5 * u, card.y + 5 * u, 16 * u, 16 * u);
                if (f.Mouse != Vector2.zero && card.Contains(f.Mouse)) hovered = i;

                // P-54 evolution: the old species picture over the new one, alpha 1 → 0 in 0.30 s (a cross-fade)
                if (_evolved.TryGetValue(c.Id, out Evolve ev))
                {
                    float t = now - ev.At;
                    if (t < EvolveFadeSeconds)
                    {
                        UiItem old = NewIcon(_evolveNames[i], pic, CreatureKey(ev.From));
                        old.Alpha = 1f - t / EvolveFadeSeconds;
                        old.ClickThrough = true;
                        _dyn.Add(old);
                    }
                    else _evolved.Remove(c.Id);
                }

                // low HP pulse
                float period = LowHpPeriodOf(c.Hp, c.MaxHp);
                if (period > 0f)
                {
                    if (!_lowSince.TryGetValue(c.Id, out float since))
                    {
                        since = now;
                        _lowSince[c.Id] = since;
                    }
                    UiItem cover = SolidRect(_lowHpNames[i], pic, UiPalette.Hex32(0xE0524A));
                    cover.Alpha = LowHpAlpha(now - since, period);
                    _dyn.Add(cover);
                }
                else _lowSince.Remove(c.Id);

                // P-54: the HP bar part just lost shows #F4F1E8 for 0.15 s
                HpLost(i, c, card, u, now);

                // level up / evolution: white portrait 0.15 s and 8 sparkles spreading 20 up/s for 0.6 s; "Lv" 2× → 1× at 0.20 s
                bool pop = false;
                if (_levelAt.TryGetValue(c.Id, out float at))
                {
                    float t = now - at;
                    pop = t < LevelPopSeconds;
                    if (t < LevelFlashSeconds) _dyn.Add(SolidRect(_flashNames[i], pic, new Color32(255, 255, 255, 255)));
                    if (t < SparkSeconds)
                    {
                        Vector2 centre = pic.center;
                        for (int k = 0; k < SparkCount; k++)
                        {
                            float ang = k * Mathf.PI * 2f / SparkCount;
                            float d = SparkSpeedUp * t * u;
                            var p = new Vector2(centre.x + Mathf.Cos(ang) * d, centre.y + Mathf.Sin(ang) * d);
                            UiItem sp = SolidRect(_sparkNames[k], new Rect(Mathf.Round(p.x / u) * u - u, Mathf.Round(p.y / u) * u - u, 2 * u, 2 * u),
                                UiPalette.SeedCentre);
                            sp.Alpha = 1f - t / SparkSeconds;
                            _dyn.Add(sp);
                        }
                    }
                    else _levelAt.Remove(c.Id);
                }
                _dyn.Add(LevelNumber(i, c.Level, card, u, pop));

                // P-55 status icons (max 6) with the remaining value; appear 2× → 1× in 0.10 s
                for (int k = 0; k < c.Statuses.Count && k < 6; k++)
                {
                    StatusInstance st = c.Statuses[k];
                    var key = new StatusKey(c.Id, st.StatusId);
                    if (!_statuses.TryGetValue(key, out StatusShown shown))
                    {
                        shown = new StatusShown { Seen = now };
                        _statuses[key] = shown;
                    }
                    shown.Mark = mark;
                    var ir = new Rect(card.x + (26 + 9 * k) * u, card.y + 17 * u, 8 * u, 8 * u);
                    shown.Rect = ir;
                    Rect drawn = now - shown.Seen < StatusAppearSeconds ? Grow(ir, 2) : ir;
                    UiItem icon = NewIcon(_statusNames[i, k], drawn, StatusIconKey(st.StatusId));
                    bool known = world.Content.TryGetStatus(st.StatusId, out StatusDef def);
                    bool actions = known && def.Timing == StatusTiming.Actions;
                    int remaining = actions ? st.ActionsLeft : CeilTurns(st.EndsAt - world.Now);
                    if (shown.Tip == null || shown.TipRemaining != remaining)
                    {
                        // the tooltip string is made only when the remaining value changes (F-12)
                        shown.TipRemaining = remaining;
                        shown.Tip = known
                            ? HudTexts.StatusTip(def.Name, def.IsBad, remaining, actions, HudTexts.StatusEffect(def))
                            : HudTexts.StatusTip(st.StatusId, remaining, false);
                    }
                    icon.Tooltip = shown.Tip;
                    _dyn.Add(icon);
                    if (remaining > 0)
                    {
                        string n = Num(remaining);
                        Vector2Int sz = PixelTextCache.SizeUp(n);
                        _dyn.Add(Number(_statusTurnNames[i, k], ir.xMax - (sz.x - 1) * u, ir.yMax - (sz.y - 1) * u, n, UiPalette.BodyText, 1, u));
                    }
                }
            }

            // P-55 vanish: 1× (0–0.13 s) → 2× (0.13–0.26) → 3× (0.26–0.40), alpha 1 → 0
            _statusGone.Clear();
            foreach (KeyValuePair<StatusKey, StatusShown> kv in _statuses)
            {
                if (kv.Value.Mark != mark) _statusGone.Add(kv.Key);
            }
            for (int g = 0; g < _statusGone.Count; g++)
            {
                StatusKey key = _statusGone[g];
                StatusShown last = _statuses[key];
                _statuses.Remove(key);
                _vanishing.Add(new Vanish
                {
                    Name = UiNames.HudStatusVanish + Num(key.Id) + ":" + key.Status, Sprite = StatusIconKey(key.Status), Rect = last.Rect, At = now,
                });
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
                UiItem icon = NewIcon(_vanishing[v].Name, Grow(_vanishing[v].Rect, scale), _vanishing[v].Sprite);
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
                // 093 (review 090 W-1): centred on the picture as drawn — its P-49 lift (3 ap, floating 5~6 ap with the bob) on top of
                // SpriteCenter, the same centre the P-57 marker frames (BoardView.TargetMarkerCenter: Pos + LiftNow).
                Vector2 centre = _s.Board.SpriteCenter(c.Id);
                centre.y += _s.Board.LiftOf(c.Id) / BoardView.CellPixels;
                Vector2? g = _s.Board.WorldToGui(centre);
                if (g.HasValue)
                {
                    float z = BoardScale();   // 085: the drawn (transitioning) scale, like the picture under it
                    float sw = (body != null ? body.rect.width + 2f : 18f) * z, sh = (body != null ? body.rect.height + 2f : 18f) * z;
                    UiItem o = NewIcon(UiNames.HudOutline, new Rect(g.Value.x - sw / 2f, g.Value.y - sh / 2f, sw, sh), null);
                    o.Sprite = outline;
                    o.Tint = UiPalette.TitleText;
                    o.Alpha = 0.3f + 0.7f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * (now - _hoverSince - HoverOutlineDelay) / HoverOutlinePeriod));
                    o.ClickThrough = true;
                    _dyn.Add(o);
                }
            }
        }

        /// <summary>P-54: "LV n" on the card (1 up pixel font, #FFF0A8) at (80, 3) up; for 0.20 s after a level-up drawn 2× with the same
        /// right and top edges ("Lv" 2× → 1×, one step at 0.20 s).</summary>
        private UiItem LevelNumber(int i, int level, Rect card, int u, bool pop)
        {
            string text = LevelText(level);
            if (!pop) return Number(_levelNames[i], card.x + 80 * u, card.y + 3 * u, text, UiPalette.LevelText, 1, u);
            Vector2Int one = PixelTextCache.SizeUp(text), two = PixelTextCache.SizeUp(text, 2);
            return Number(_levelNames[i], card.x + (80 + one.x - two.x) * u, card.y + 3 * u, text, UiPalette.LevelText, 2, u);
        }

        /// <summary>P-54: when a member's HP drops, the bar part between the new and the old fill shows #F4F1E8 for 0.15 s.</summary>
        private void HpLost(int i, Creature c, Rect card, int u, float now)
        {
            int fillUp = HpFillUp(c);
            if (!_hpTrail.TryGetValue(c.Id, out HpTrail tr))
            {
                _hpTrail[c.Id] = new HpTrail { Hp = c.Hp, FillUp = fillUp, At = -9f };
                return;
            }
            if (c.Hp != tr.Hp)
            {
                if (c.Hp < tr.Hp && fillUp < tr.FillUp)
                {
                    tr.FromUp = tr.FillUp;
                    tr.ToUp = fillUp;
                    tr.At = now;
                }
                tr.Hp = c.Hp;
                tr.FillUp = fillUp;
                _hpTrail[c.Id] = tr;
            }
            if (now - tr.At >= HpLostSeconds || tr.FromUp <= tr.ToUp) return;
            Rect bar = HpBarRect(card, u);
            _dyn.Add(SolidRect(_hpLostNames[i], new Rect(bar.x + tr.ToUp * u, bar.y, (tr.FromUp - tr.ToUp) * u, bar.height), UiPalette.HpLost));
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
                if (!fl.Resolved)
                {
                    fl.Resolved = true;
                    fl.Name = UiNames.HudFlightPrefix + Num(fl.Index);
                    fl.IconKey = ItemIcons.Key(world, fl.ItemId);
                    fl.Sprite = _s.Board != null ? _s.Board.ItemSprite(world, fl.ItemId) : null;
                    _flights[i] = fl;
                }
                float p = t / FlightSeconds;
                Vector2 c = FlightPoint(fl.From, to, p, u);
                float size = Mathf.Lerp(fl.FromSize, 16f * u, p);
                UiItem it = NewIcon(fl.Name, new Rect(c.x - size / 2f, c.y - size / 2f, size, size), fl.IconKey);
                it.Sprite = fl.Sprite;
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

        /// <summary>
        /// P-61 with the 070 art (SPIRITDEPTHS-087, review 070 R-3): the <c>ui_busy</c> sprite of rotation step <paramref name="step"/> —
        /// frame <c>step mod frame count</c> (070 draws 4 frames, 0°/45°/90°/135°; the seed is point-symmetric, so step 4..7 repeat
        /// them). The frames are resolved once per SpriteBank (SpriteBank.Get builds a cache-key string per call) and again only if the
        /// bank changes or destroyed its sprites, so the indicator adds no per-frame allocation. No art (or no bank) → null (the code
        /// fallback is drawn).
        /// </summary>
        private Sprite BusyFrame(int step)
        {
            SpriteBank bank = _s.Sprites;
            if (bank == null) return null;
            if (!ReferenceEquals(bank, _busyBank) || _busyFrames == null)
            {
                _busyBank = bank;
                int count = bank.FrameCount(SpriteKeys.Busy);
                _busyFrames = new Sprite[count];
                for (int f = 0; f < count; f++) _busyFrames[f] = bank.Get(SpriteKeys.Busy, f);
            }
            if (_busyFrames.Length == 0) return null;
            int i = ((step % _busyFrames.Length) + _busyFrames.Length) % _busyFrames.Length;
            if (_busyFrames[i] == null) _busyFrames[i] = bank.Get(SpriteKeys.Busy, i);   // destroyed by SpriteBank.Destroy → fetch again
            return _busyFrames[i];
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
            Sprite frame = BusyFrame(BusyStep);
            if (frame != null)
            {
                UiItem it = NewIcon(UiNames.HudBusy, icon, SpriteKeys.Busy);
                it.Sprite = frame;   // 087 (review 070 R-3): the turning frame, not the key's frame 0
                it.Alpha = 0.8f;
                it.ClickThrough = true;
                it.Text = Num(BusyStep);
                _dyn.Add(it);
            }
            else
            {
                // fallback: four 2×2 up dots turning in 45° steps
                UiItem holder = NewIcon(UiNames.HudBusy, icon, null);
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
                UiItem t = NewLabel(UiNames.HudBusyText, new Rect(b.x + 11 * u, b.y, b.width - 11 * u, b.height), HudTexts.BusyText, UiStyles.Dim);
                t.ClickThrough = true;
                _dyn.Add(t);
            }
        }
    }
}
