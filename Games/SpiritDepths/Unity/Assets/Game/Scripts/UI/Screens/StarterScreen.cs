using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The two-step spirit select (P-64, 068; F-001, F-029 2), order 100. One starter is always selected
    /// (<see cref="ScreenFlow.SelectedStarter"/>); a pick button (<c>btn-starter-i</c>, 48×48 up at x 160 + 56i, y 272) only selects it,
    /// "출발" (<see cref="GoName"/>, 100×20 up at (302, 186)) departs (<see cref="ScreenFlow.Depart"/>). Layout in the 480×360 up frame
    /// (the background fills the screen):
    /// <list type="bullet">
    /// <item>background: vertical gradient #0B0E18 → (selected element colour × 0.35), crossfading over <see cref="CrossfadeSeconds"/>;</item>
    /// <item>heading (240, 18) 10 up #FFE9A8, "뒤로" (8, 8, 40, 16);</item>
    /// <item>showcase: the selected starter at 4 up/ap (64×64 up) centred (120, 120) over a 40×8 up shadow, idling; a selection plays
    /// its attack clip once (art <c>_attack</c> when present), a 2 up hop over 0.15 s and brightness 1.4 → 1.0 over 0.40 s OutQuad
    /// (<see cref="ShowcaseBrightness"/> — drawn as a white silhouette over the picture);</item>
    /// <item>info panel 240×140 up at (232, 36), padding 6: name 10 up + element icon, role line, two intro lines (CONTENT §16.2),
    /// HP·ATK·DEF·AGI rows with bars, first move;</item>
    /// <item>pick row: selected = #FFE9A8 border and brightness 1.0, others 0.5, hovered 0.8; the key hint at (240, 340).</item>
    /// </list>
    /// <para>With a resumable save "출발" opens the new-run confirm <c>modal-new-run</c> (R-028, F-019 AC-06): <c>btn-new-run-ok</c> starts
    /// the run, <c>btn-new-run-cancel</c> keeps everything (the selection too). While it is open the buttons under it are disabled. The
    /// same holds for a P15 modal window over this screen (AD-65).</para>
    /// </summary>
    public sealed class StarterScreen : IUiLayer
    {
        public const string HeadingText = "함께 내려갈 정령을 고르세요";
        public const string StartText = "출발";
        public const string BackText = "뒤로";
        public const string HintText = "←·→ 고르기 · Enter 출발 · Esc 뒤로";
        public const string ConfirmText = "이어할 수 있는 런이 저장되어 있어요.\n새로 시작하면 그 런은 '포기'로 기록되고 저장은 지워져요.";
        public const string ConfirmOkText = "새로 시작";
        public const string ConfirmCancelText = "취소";

        /// <summary>068 item names (the others are <see cref="UiNames"/>).</summary>
        public const string GoName = "btn-starter-go", BackNewName = "starter-back-new", ShowcaseName = "starter-showcase",
                            ShowcaseGlowName = "starter-showcase-glow", ShadowName = "starter-shadow", InfoName = "starter-info",
                            InfoNameLabel = "starter-info-name", ElementIconName = "starter-element", RoleName = "starter-role",
                            IntroName = "starter-intro-", StatName = "starter-stat-", MoveName = "starter-move", HintName = "starter-hint",
                            PickIconName = "starter-pick-", BorderName = "starter-pick-border-";

        /// <summary>P-64 times (s) and values.</summary>
        public const float CrossfadeSeconds = 0.30f, BrightSeconds = 0.40f, BrightFrom = 1.4f, HopSeconds = 0.15f, HopUp = 2f,
                           PickDim = 0.5f, PickHover = 0.8f, ElementDim = 0.35f;

        private static readonly Color32 Top = FxColors.Hex(0x0B0E18), Gold = FxColors.Hex(0xFFE9A8), Body = FxColors.Hex(0xF4F1E8),
                                         Dim = FxColors.Hex(0xA9A3B8), ShadowColour = new Color32(0, 0, 0, 255);

        private static readonly StatKind[] Stats = { StatKind.Hp, StatKind.Atk, StatKind.Def, StatKind.Agi };
        private static readonly string[] StatLabels = { "HP", "ATK", "DEF", "AGI" };

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private readonly List<UiItem> _items = new List<UiItem>(), _confirm = new List<UiItem>();
        private int _kVersion = -1, _kW, _kH;
        private object _kDb;
        private bool _kModal;

        // animated items (made once)
        private readonly UiItem _back, _backNew, _shadow, _showcase, _showcaseGlow;
        private readonly UiItem[] _pickIcons = new UiItem[3];
        private readonly Sprite[] _gradients = new Sprite[3];
        private readonly Sprite[][] _idle = new Sprite[3][], _attack = new Sprite[3][], _white = new Sprite[3][];
        private readonly PixelSprite[] _idleArt = new PixelSprite[3], _attackArt = new PixelSprite[3];
        private readonly string[] _keys = new string[3];
        private object _kArt;
        private Sprite _shadowSprite;

        public StarterScreen(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
            _back = new UiItem { Name = UiNames.ScreenStarter, Kind = UiItemKind.Icon };
            _backNew = Deco(BackNewName);
            _shadow = Deco(ShadowName);
            _showcase = Deco(ShowcaseName);
            _showcaseGlow = Deco(ShowcaseGlowName);
            for (int i = 0; i < 3; i++) _pickIcons[i] = Deco(PickIconName + i);
        }

        public int Order => 100;

        public bool Visible => _flow.Current == ScreenId.Starter && _s.ContentErrors.Count == 0;

        // ------------------------------------------------------------------ the model (tests)

        /// <summary>P-64 AC-02: the showcase brightness <paramref name="since"/> s after a selection: 1.4 − 0.4 × OutQuad(since / 0.40);
        /// no selection yet (+∞) → 1.</summary>
        public static float BrightnessAt(float since)
        {
            if (float.IsInfinity(since) || since < 0f) return 1f;
            return BrightFrom - (BrightFrom - 1f) * Ease.Apply(EaseKind.OutQuad, since / BrightSeconds);
        }

        /// <summary>The showcase brightness now.</summary>
        public float ShowcaseBrightness => BrightnessAt(_flow.SinceSelected);

        /// <summary>The showcase hop (up, upward) <paramref name="since"/> s after a selection: 2 × sin(π × since / 0.15) during 0.15 s.</summary>
        public static float HopAt(float since)
        {
            if (float.IsInfinity(since) || since < 0f || since >= HopSeconds) return 0f;
            return HopUp * Mathf.Sin(Mathf.PI * since / HopSeconds);
        }

        /// <summary>The background's bottom colour of a starter: its element colour × 0.35 (alpha 1).</summary>
        public static Color32 BottomColour(ContentDb db, int starter)
        {
            SpeciesDef s = db != null && starter >= 0 && starter < db.Starters.Count ? db.Starters[starter] : null;
            Color32 c = TitleScreen.ElementColour(db, s?.ElementId);
            return new Color32((byte)Mathf.RoundToInt(c.r * ElementDim), (byte)Mathf.RoundToInt(c.g * ElementDim), (byte)Mathf.RoundToInt(c.b * ElementDim), 255);
        }

        /// <summary>P-64 AC-03: the crossfade of the new background (0 → 1 over 0.30 s from the selection; none → 1).</summary>
        public float BackgroundBlend
        {
            get
            {
                float since = _flow.SinceSelected;
                if (float.IsInfinity(since) || since >= CrossfadeSeconds - 1e-4f) return 1f;   // float sums of frame times
                return Mathf.Clamp01(since / CrossfadeSeconds);
            }
        }

        /// <summary>The background's bottom colour as drawn now (old → new by <see cref="BackgroundBlend"/>).</summary>
        public Color32 BackgroundBottom =>
            Color32.Lerp(BottomColour(_s.Content, _flow.PreviousStarter), BottomColour(_s.Content, _flow.SelectedStarter), BackgroundBlend);

        // ------------------------------------------------------------------ build

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            ContentDb db = _s.Content;
            int u = UiZoom.U(screenWidth, screenHeight);
            Vector2Int o = UiZoom.FrameOrigin(screenWidth, screenHeight);
            EnsureArt(db);
            AddAnimated(screenWidth, screenHeight, o, u, into);
            bool modal = _s.Windows != null && _s.Windows.AnyModalOpen;
            if (_kVersion != _flow.Version || _kW != screenWidth || _kH != screenHeight || !ReferenceEquals(_kDb, db) || _kModal != modal)
            {
                _kVersion = _flow.Version;
                _kW = screenWidth;
                _kH = screenHeight;
                _kDb = db;
                _kModal = modal;
                _items.Clear();
                _confirm.Clear();
                Make(db, screenWidth, screenHeight, o, u, modal);
                if (_flow.ConfirmingNewRun) AddConfirm(db, screenWidth, screenHeight, modal, _confirm);
            }
            UiItems.AddAll(into, _items);
            AddPickIcons(o, u, into);
            UiItems.AddAll(into, _confirm);
        }

        private void AddAnimated(int w, int h, Vector2Int o, int u, IList<UiItem> into)
        {
            int sel = _flow.SelectedStarter, prev = _flow.PreviousStarter;
            float blend = BackgroundBlend;
            _back.Rect = new Rect(0f, 0f, w, h);
            _back.Sprite = Gradient(blend < 1f ? prev : sel);
            into.Add(_back);
            if (blend < 1f)
            {
                _backNew.Rect = _back.Rect;
                _backNew.Sprite = Gradient(sel);
                _backNew.Alpha = blend;
                into.Add(_backNew);
            }

            float since = _flow.SinceSelected;
            float cx = o.x + 120f, cy = o.y + 120f - HopAt(since);
            _shadow.Rect = new Rect((o.x + 100f) * u, (o.y + 148f) * u, 40f * u, 8f * u);
            _shadow.Sprite = _shadowSprite;
            _shadow.Alpha = 0.35f;
            into.Add(_shadow);
            if (sel < 0 || sel >= 3 || _keys[sel] == null) return;
            int frame;
            Sprite[] frames = ShowcaseFrames(sel, since, out frame);
            _showcase.Rect = new Rect((cx - 32f) * u, (cy - 32f) * u, 64f * u, 64f * u);
            if (frames != null)
            {
                _showcase.Sprite = frames[frame];
                _showcase.SpriteKey = null;
            }
            else
            {
                _showcase.Sprite = null;
                _showcase.SpriteKey = _keys[sel];
            }
            into.Add(_showcase);
            float glow = ShowcaseBrightness - 1f;
            if (glow > 0f && frames != null)
            {
                _showcaseGlow.Sprite = frames == _attack[sel] ? AttackWhite(sel, frame) : IdleWhite(sel, frame);
                _showcaseGlow.Rect = _showcase.Rect;
                _showcaseGlow.Alpha = glow;
                if (_showcaseGlow.Sprite != null) into.Add(_showcaseGlow);
            }
        }

        /// <summary>The showcase frames now: the attack clip once after a selection (when the art has one), else the idle loop.</summary>
        private Sprite[] ShowcaseFrames(int sel, float since, out int frame)
        {
            frame = 0;
            PixelSprite attack = _attackArt[sel];
            if (attack != null && _attack[sel] != null && !float.IsInfinity(since) && since >= 0f && since < attack.CycleSeconds)
            {
                frame = Mathf.Clamp(attack.FrameAt(since), 0, _attack[sel].Length - 1);
                return _attack[sel];
            }
            PixelSprite idle = _idleArt[sel];
            if (idle == null || _idle[sel] == null) return null;
            frame = Mathf.Clamp(idle.FrameAt(_flow.ScreenTime), 0, _idle[sel].Length - 1);
            return _idle[sel];
        }

        private Sprite IdleWhite(int sel, int frame) => WhiteOf(_idle[sel], frame, 0, sel);

        private Sprite AttackWhite(int sel, int frame) => WhiteOf(_attack[sel], frame, _idle[sel] != null ? _idle[sel].Length : 0, sel);

        /// <summary>The white silhouettes are made once per frame picture (SpriteBank caches them) and kept in <c>_white</c>.</summary>
        private Sprite WhiteOf(Sprite[] frames, int frame, int offset, int sel)
        {
            Sprite[] whites = _white[sel];
            int i = offset + frame;
            if (whites == null || i < 0 || i >= whites.Length) return null;
            if (whites[i] == null && _s.Sprites != null) whites[i] = _s.Sprites.Silhouette(frames[frame]);
            return whites[i];
        }

        private void AddPickIcons(Vector2Int o, int u, IList<UiItem> into)
        {
            int n = _flow.StarterCount;
            Vector2 mouse = _s.Frame.Mouse;
            for (int i = 0; i < n && i < 3; i++)
            {
                if (_keys[i] == null) continue;
                var cell = new Rect((o.x + 160f + 56f * i) * u, (o.y + 272f) * u, 48f * u, 48f * u);
                UiItem it = _pickIcons[i];
                it.Rect = new Rect(cell.x + 8f * u, cell.y + 8f * u, 32f * u, 32f * u);
                if (_idle[i] != null && _idleArt[i] != null)
                {
                    it.Sprite = _idle[i][Mathf.Clamp(_idleArt[i].FrameAt(_flow.ScreenTime, i * 0.37), 0, _idle[i].Length - 1)];
                    it.SpriteKey = null;
                }
                else
                {
                    it.Sprite = null;
                    it.SpriteKey = _keys[i];
                }
                float b = i == _flow.SelectedStarter ? 1f : cell.Contains(mouse) ? PickHover : PickDim;
                byte v = (byte)Mathf.RoundToInt(255f * b);
                it.Tint = new Color32(v, v, v, 255);
                into.Add(it);
            }
        }

        /// <summary>The pick brightness of starter <paramref name="index"/> as drawn now (tests: 1.0 selected, 0.8 hovered, 0.5 else).</summary>
        public float PickBrightness(int index)
        {
            if (index < 0 || index >= 3) return 0f;
            Color32? t = _pickIcons[index].Tint;
            return t.HasValue ? t.Value.r / 255f : 1f;
        }

        /// <param name="modal">A P15 modal window is open (AD-65): every button is disabled.</param>
        private void Make(ContentDb db, int w, int h, Vector2Int o, int u, bool modal)
        {
            bool free = !_flow.ConfirmingNewRun && !modal;
            _items.Add(Text(UiNames.StarterHeading, Frame(o, u, 40f, 11f, 400f, 14f), HeadingText, UiZoom.FontPx(UiFont.Title, u), Gold, UiStyles.Centered));
            UiItem back = UiItems.Button(UiNames.BtnStarterBack, Frame(o, u, 8f, 8f, 40f, 16f), BackText, UiStyles.Default, _flow.ShowTitle, free);
            back.FontPx = UiZoom.FontPx(UiFont.Body, u);
            _items.Add(back);

            int count = _flow.StarterCount;
            int sel = _flow.SelectedStarter;
            if (db != null && sel >= 0 && sel < count) AddInfo(db, db.Starters[sel], o, u);

            for (int i = 0; i < count; i++)
            {
                int index = i;
                Rect cell = Frame(o, u, 160f + 56f * i, 272f, 48f, 48f);
                UiItem pick = UiItems.Button(UiNames.BtnStarter(i), cell, null, UiStyles.SlotButton, () => _flow.SelectStarter(index), free).WithSound("");
                pick.Tooltip = db.Starters[i].Name;
                _items.Add(pick);
                if (i != sel) continue;
                float t = u;
                _items.Add(Border(BorderName + 0, new Rect(cell.x, cell.y, cell.width, t)));
                _items.Add(Border(BorderName + 1, new Rect(cell.x, cell.yMax - t, cell.width, t)));
                _items.Add(Border(BorderName + 2, new Rect(cell.x, cell.y, t, cell.height)));
                _items.Add(Border(BorderName + 3, new Rect(cell.xMax - t, cell.y, t, cell.height)));
            }

            UiItem go = UiItems.Button(GoName, Frame(o, u, 302f, 186f, 100f, 20f), StartText, UiStyles.Primary, () => _flow.Depart(), free).WithSound("");
            go.FontPx = UiZoom.FontPx(UiFont.Body, u);
            _items.Add(go);
            _items.Add(Text(HintName, Frame(o, u, 40f, 334f, 400f, 12f), HintText, UiZoom.FontPx(UiFont.Small, u), Dim, UiStyles.Centered));
        }

        /// <summary>The info panel of the selected starter (P-64 / CONTENT §16.2): rows top to bottom inside a 6 up padding.</summary>
        private void AddInfo(ContentDb db, SpeciesDef s, Vector2Int o, int u)
        {
            _items.Add(UiItems.Panel(InfoName, Frame(o, u, 232f, 36f, 240f, 140f), null, UiStyles.Sheet));
            const float x = 238f, wIn = 228f;
            _items.Add(Text(InfoNameLabel, Frame(o, u, x, 42f, wIn - 20f, 12f), s.Name, UiZoom.FontPx(UiFont.Title, u), Gold, UiStyles.Body));
            if (s.ElementId != null)
            {
                UiItem icon = UiItems.Icon(ElementIconName, Frame(o, u, x + wIn - 16f, 40f, 16f, 16f), SpriteKeys.ElementIcon(s.ElementId));
                icon.Tooltip = ScreenTexts.ElementName(db, s.ElementId);
                _items.Add(icon);
            }
            _items.Add(Text(RoleName, Frame(o, u, x, 56f, wIn, 10f), ScreenTexts.StarterRole(s.Id), UiZoom.FontPx(UiFont.Body, u), Gold, UiStyles.Body));
            for (int i = 0; i < 2; i++)
                _items.Add(Text(IntroName + i, Frame(o, u, x, 68f + 10f * i, wIn, 10f), ScreenTexts.StarterIntro(s.Id, i), UiZoom.FontPx(UiFont.Small, u), Body, UiStyles.Body));
            for (int i = 0; i < Stats.Length; i++)
            {
                int value = StatCalculator.LevelValue(s, Stats[i], 1);
                float y = 92f + 10f * i;
                _items.Add(Text(StatName + i, Frame(o, u, x, y, 64f, 10f), StatLabels[i] + " " + value.ToString(CultureInfo.InvariantCulture),
                    UiZoom.FontPx(UiFont.Small, u), Body, UiStyles.Body));
                float max = StatMax(db, Stats[i]);
                UiItems.AddMeter(_items, StatName + i + "-bar", Frame(o, u, x + 68f, y + 2f, wIn - 72f, 6f), max > 0f ? value / max : 0f,
                    UiStyles.Default, UiStyles.FillLight, null);
            }
            _items.Add(Text(MoveName, Frame(o, u, x, 140f, wIn, 10f), ScreenTexts.FirstMoveLine(db, s), UiZoom.FontPx(UiFont.Body, u), Body, UiStyles.Body));
        }

        /// <summary>The bar scale of a stat: 1.25 × the largest Lv 1 value among the starters.</summary>
        private static float StatMax(ContentDb db, StatKind k)
        {
            int max = 0;
            for (int i = 0; i < db.Starters.Count; i++) max = Mathf.Max(max, StatCalculator.LevelValue(db.Starters[i], k, 1));
            return max * 1.25f;
        }

        private void AddConfirm(ContentDb db, int w, int h, bool modal, List<UiItem> into)
        {
            IReadOnlyDictionary<string, Rect> r = UiLayout.Starter(w, h);
            string pending = db != null && _flow.PendingStarterId != null ? ScreenTexts.SpeciesName(db, _flow.PendingStarterId) : null;
            string text = pending != null ? ConfirmText + "\n(" + pending + "와(과) 새로 시작)" : ConfirmText;
            into.Add(UiItems.Panel(UiNames.ModalNewRun, r[UiNames.ModalNewRun], text, UiStyles.Modal));
            into.Add(UiItems.Button(UiNames.BtnNewRunOk, r[UiNames.BtnNewRunOk], ConfirmOkText, UiStyles.Primary, () => _flow.ConfirmNewRun(true), !modal).WithSound(UiSounds.Confirm));
            into.Add(UiItems.Button(UiNames.BtnNewRunCancel, r[UiNames.BtnNewRunCancel], ConfirmCancelText, UiStyles.Default, () => _flow.ConfirmNewRun(false), !modal).WithSound(UiSounds.Close));
        }

        // ------------------------------------------------------------------ art

        private void EnsureArt(ContentDb db)
        {
            SpriteBank bank = _s.Sprites;
            if (_shadowSprite != null && ReferenceEquals(_kArt, bank) && ReferenceEquals(_kDb, db)) return;
            _kArt = bank;
            ColorSprites sw = _s.Swatches;
            _shadowSprite = sw.Circle(8, ShadowColour, false);
            for (int i = 0; i < 3; i++)
            {
                SpeciesDef s = db != null && i < db.Starters.Count ? db.Starters[i] : null;
                _keys[i] = s != null ? SpriteKeys.Creature(s.Id) : null;
                _gradients[i] = sw.Gradient(Top, BottomColour(db, i));
                _idleArt[i] = _attackArt[i] = null;
                _idle[i] = _attack[i] = null;
                _white[i] = null;
                if (s == null || bank == null) continue;
                if (bank.Library.TryGet(_keys[i], out PixelSprite idle))
                {
                    _idleArt[i] = idle;
                    _idle[i] = Frames(bank, _keys[i], idle);
                }
                string attackKey = SpriteKeys.CreatureClip(_keys[i], "attack");
                if (bank.Library.TryGet(attackKey, out PixelSprite attack))
                {
                    _attackArt[i] = attack;
                    _attack[i] = Frames(bank, attackKey, attack);
                }
                _white[i] = new Sprite[(_idle[i] != null ? _idle[i].Length : 0) + (_attack[i] != null ? _attack[i].Length : 0)];
            }
        }

        private Sprite Gradient(int starter) => starter >= 0 && starter < 3 ? _gradients[starter] : _gradients[0];

        private static Sprite[] Frames(SpriteBank bank, string key, PixelSprite art)
        {
            var frames = new Sprite[art.Frames.Count];
            for (int f = 0; f < frames.Length; f++) frames[f] = bank.Get(key, f);
            return frames;
        }

        // ------------------------------------------------------------------ helpers

        private static Rect Frame(Vector2Int o, int u, float x, float y, float w, float h) => new Rect((o.x + x) * u, (o.y + y) * u, w * u, h * u);

        private static UiItem Text(string name, Rect r, string text, int fontPx, Color32 colour, int style) => new UiItem
        {
            Name = name,
            Kind = UiItemKind.Label,
            Rect = r,
            Text = text,
            Style = style,
            FontPx = fontPx,
            TextColor = colour,
        };

        private UiItem Border(string name, Rect r) => new UiItem
        {
            Name = name,
            Kind = UiItemKind.Icon,
            Rect = r,
            Sprite = _s.Swatches.Solid(Gold),
            ClickThrough = true,
        };

        private static UiItem Deco(string name) => new UiItem { Name = name, Kind = UiItemKind.Icon, ClickThrough = true };
    }
}
