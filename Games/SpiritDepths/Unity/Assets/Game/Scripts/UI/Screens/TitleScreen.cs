using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The animated title (P-63, 068; F-019 title part, F-029 1), order 100. Everything is placed in the 480×360 up frame
    /// (<see cref="UiZoom.FrameOrigin"/>) except the background, which fills the screen:
    /// <list type="bullet">
    /// <item>four background layers flowing <b>up</b> at <see cref="LayerSpeeds"/> up/s, tiled vertically (art <c>title_layer_0..3</c>,
    /// else code-drawn bands, crystals, roots and rocks), and the bottom darkness (#05060B α 0.6 at the bottom → 0 at the middle);</item>
    /// <item>the light seed at (240, 40) bobbing 2 up (Pulse 3.0 s) with its r 20 glow (art <c>title_seed</c>, else a 6×6 #FFD98A
    /// diamond); a 2×3 #FFF4C8 drop lands on the logo's top (y 56) every <see cref="DropEvery"/> s after a 0.40 s InQuad fall;</item>
    /// <item>the logo at (240, 84) (<c>title_logo</c>, else 16 up text) with its #FFE8B0 glow overlay — <see cref="LogoGlowAlpha"/>;</item>
    /// <item>the subtitle (y 124), the notice, the 120×18 up menu buttons from y 160 (continue or delete-save, new run, records,
    /// settings — order unchanged, F-029 AC-01; 8×8 icons <c>ui_icon_title_*</c> only when the art has them);</item>
    /// <item>the three starters floating at x 72 / 240 / 408 around y 290 (amplitude 12 up, periods 6 / 7.5 / 9 s) with their element
    /// glow, the tip line at (240, 344) (<see cref="TipAt"/>) and the version bottom-right. The old footer help line is gone.</item>
    /// </list>
    /// Time = <see cref="ScreenFlow.ScreenTime"/> (0 = the frame the title was shown). The animated items are made once and updated
    /// in place every frame (no per-frame allocation); the buttons are rebuilt only when the flow, save state, size or modal state
    /// changed. While a modal window is open every button is disabled (AD-65).
    /// </summary>
    public sealed class TitleScreen : IUiLayer
    {
        public const string NewRunText = "새 런";
        public const string ContinueText = "이어하기";
        public const string DeleteSaveText = "저장 삭제";
        public const string RecordsText = "기록";
        public const string RecordsCloseText = "기록 닫기";
        public const string SettingsText = "설정";

        /// <summary>068 item names (the others are <see cref="UiNames"/>).</summary>
        public const string LayerName = "title-layer-", ShadeName = "title-shade", SeedName = "title-seed", SeedGlowName = "title-seed-glow",
                            DropName = "title-drop", LogoGlowName = "title-logo-glow", SpiritName = "title-spirit-", SpiritGlowName = "title-spirit-glow-",
                            TipName = "title-tip", VersionName = "title-version";

        /// <summary>P-63 layer speeds (up/s), far to near.</summary>
        public static readonly IReadOnlyList<float> LayerSpeeds = System.Array.AsReadOnly(new[] { 3f, 6f, 10f, 16f });

        /// <summary>Height (up) of a code-drawn background tile (480 wide).</summary>
        public const int FallbackTileHeight = 180;

        /// <summary>P-63 times (s).</summary>
        public const float SeedBobPeriod = 3.0f, DropEvery = 1.6f, DropFall = 0.40f, LogoGlowPeriod = 4.0f, DropGlowSeconds = 0.30f,
                           TipShow = 8.0f, TipFade = 0.30f;

        /// <summary>P-63 logo glow: base, pulse amplitude, drop boost.</summary>
        public const float LogoGlowBase = 0.15f, LogoGlowPulse = 0.30f, DropGlowBoost = 0.25f;

        /// <summary>P-63 spirits: centre x (up), periods (s), base y, amplitude.</summary>
        public static readonly IReadOnlyList<float> SpiritX = System.Array.AsReadOnly(new[] { 72f, 240f, 408f }),
                                                    SpiritPeriods = System.Array.AsReadOnly(new[] { 6f, 7.5f, 9f });

        public const float SpiritBaseY = 290f, SpiritAmplitude = 12f;

        public const string SeedArt = "title_seed", LogoArt = "title_logo", LayerArt = "title_layer_";

        private static readonly string[] IconKeys = { "ui_icon_title_continue", "ui_icon_title_delete", "ui_icon_title_new", "ui_icon_title_records", "ui_icon_title_settings" };

        private static readonly Color32 Base = FxColors.Hex(0x141226), Shade = FxColors.Hex(0x05060B), SeedColour = FxColors.Hex(0xFFD98A),
                                         DropColour = FxColors.Hex(0xFFF4C8), GlowColour = FxColors.Hex(0xFFE8B0), LogoColour = FxColors.Hex(0xFFF4D8),
                                         SubColour = FxColors.Hex(0xF4F1E8), TipColour = FxColors.Hex(0xA9A3B8);

        /// <summary>Upper bound of tiles per layer (a guard against degenerate art heights; 1 up tall tiles at 4K would need ~2000).
        /// Review 068 R-4: the pool grows to rows × cols of the current size, so every supported size is covered.</summary>
        private const int MaxTiles = 512;

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private readonly List<UiItem> _items = new List<UiItem>();
        private int _kVersion = -1, _kW, _kH;
        private SaveSlotStatus _kStatus;
        private bool _kHasRun, _kSettings, _kModal;
        private object _kProfile, _kHost;

        // animated items (made once)
        private readonly List<UiItem>[] _tiles = { new List<UiItem>(), new List<UiItem>(), new List<UiItem>(), new List<UiItem>() };
        private readonly UiItem _back, _shade, _seedGlow, _seed, _drop, _logo, _logoGlow, _sub, _tip, _version;
        private readonly UiItem[] _spirits = new UiItem[3], _spiritGlows = new UiItem[3];
        private readonly Sprite[] _layerSprites = new Sprite[4];
        private readonly int[] _layerHeights = new int[4];
        private readonly string[] _spiritKeys = new string[3];
        private readonly PixelSprite[] _spiritArt = new PixelSprite[3];
        private readonly Sprite[][] _spiritFrames = new Sprite[3][];
        private Sprite[] _seedFrames;
        private Sprite _backSprite, _shadeSprite, _seedGlowSprite, _seedFallback, _dropSprite, _logoGlowSprite;
        private readonly Sprite[] _spiritGlowSprites = new Sprite[3];
        private PixelSprite _seedArt;
        private object _kArt;
        private int _tipIndex = -1;
        private KeyMap _tipKeys;
        private string _versionText;

        public TitleScreen(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
            _back = Deco(UiNames.ScreenTitle);
            _back.ClickThrough = false;
            _shade = Deco(ShadeName);
            _seedGlow = Deco(SeedGlowName);
            _seed = Deco(SeedName);
            _drop = Deco(DropName);
            _logo = new UiItem { Name = UiNames.TitleLogo, Text = ScreenTexts.GameTitle, Style = UiStyles.Centered, TextColor = LogoColour, Outline = true, ClickThrough = true };
            _logoGlow = new UiItem { Name = LogoGlowName, Text = ScreenTexts.GameTitle, Style = UiStyles.Centered, TextColor = GlowColour, ClickThrough = true };
            _sub = new UiItem { Name = UiNames.TitleSub, Kind = UiItemKind.Label, Text = ScreenTexts.GameSubtitle, Style = UiStyles.Centered, TextColor = SubColour, ClickThrough = true };
            _tip = new UiItem { Name = TipName, Kind = UiItemKind.Label, Style = UiStyles.Centered, TextColor = TipColour, ClickThrough = true };
            _version = new UiItem { Name = VersionName, Kind = UiItemKind.Label, Style = UiStyles.SmallRight, TextColor = TipColour, ClickThrough = true };
            for (int i = 0; i < 3; i++)
            {
                _spirits[i] = Deco(SpiritName + i);
                _spiritGlows[i] = Deco(SpiritGlowName + i);
            }
        }

        public int Order => 100;

        public bool Visible => _flow.Current == ScreenId.Title && _s.ContentErrors.Count == 0;

        /// <summary>Seconds since the title was shown.</summary>
        public float Time => Mathf.Max(0f, _flow.ScreenTime);

        // ------------------------------------------------------------------ the model (pure functions of time — tests)

        /// <summary>P-63 AC-01: the upward offset (up) of background layer <paramref name="layer"/> at <paramref name="t"/> s for a tile
        /// of <paramref name="tileHeight"/> up (speed × t, wrapped to the tile).</summary>
        public static float LayerOffset(int layer, float t, int tileHeight)
        {
            if (layer < 0 || layer >= LayerSpeeds.Count || tileHeight <= 0) return 0f;
            float v = LayerSpeeds[layer] * Mathf.Max(0f, t);
            return v - Mathf.Floor(v / tileHeight) * tileHeight;
        }

        /// <summary>The drop's fall progress at <paramref name="t"/> (0..1, InQuad not applied) or −1 when none falls. Drop k (k ≥ 1)
        /// falls during [k·1.6 − 0.40, k·1.6) and lands at k·1.6.</summary>
        public static float DropProgress(float t)
        {
            if (t < DropEvery - DropFall) return -1f;
            float next = Mathf.Ceil((t + 1e-5f) / DropEvery) * DropEvery;   // the next landing (≥ t)
            float start = next - DropFall;
            if (t < start) return -1f;
            return Mathf.Clamp01((t - start) / DropFall);
        }

        /// <summary>Seconds since the last drop landed at <paramref name="t"/> (+∞ before the first).</summary>
        public static float SinceLanding(float t)
        {
            if (t + 1e-5f < DropEvery) return float.PositiveInfinity;
            float last = Mathf.Floor((t + 1e-5f) / DropEvery) * DropEvery;
            return Mathf.Max(0f, t - last);
        }

        /// <summary>P-63 AC-02: the logo glow alpha at <paramref name="t"/> s — 0.15 + 0.30 × Pulse(t, 4.0) plus a landed drop's
        /// +0.25 falling linearly to 0 over 0.30 s; at most 1.</summary>
        public static float LogoGlowAlpha(float t)
        {
            float a = LogoGlowBase + LogoGlowPulse * Ease.Pulse(t, LogoGlowPeriod);
            float since = SinceLanding(t);
            if (since < DropGlowSeconds) a += DropGlowBoost * (1f - since / DropGlowSeconds);
            return Mathf.Min(1f, a);
        }

        /// <summary>
        /// P-63 AC-03 tip schedule: the tip index (0-based) shown at <paramref name="t"/> s when the first is <paramref name="first"/>, and
        /// its alpha. The first tip is fully shown from 0; every tip fades out over 0.30 s from 8.0 s after it began to appear, and the next
        /// fades in over 0.30 s (period 8.3 s; the new tip's 8.0 s count from the start of its fade-in).
        /// </summary>
        public static int TipAt(float t, int first, out float alpha)
        {
            int n = ScreenTexts.Tips.Count;
            if (t < 0f) t = 0f;
            float period = TipShow + TipFade;
            int cycle = (int)Mathf.Floor((t + 1e-5f) / period);
            float p = t - cycle * period;
            if (p < 0f) p = 0f;
            if (cycle > 0 && p < TipFade) alpha = p / TipFade;
            else if (p >= TipShow) alpha = 1f - (p - TipShow) / TipFade;
            else alpha = 1f;
            alpha = Mathf.Clamp01(alpha);
            return (((first + cycle) % n) + n) % n;
        }

        /// <summary>The first tip's index for the current profile (F-029 1).</summary>
        public int FirstTip => ScreenTexts.FirstTipIndex(_s.Host?.Profile != null ? _s.Host.Profile.TotalRuns : 0);

        // ------------------------------------------------------------------ build

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            float t = Time;
            int u = UiZoom.U(screenWidth, screenHeight);
            Vector2Int o = UiZoom.FrameOrigin(screenWidth, screenHeight);
            EnsureArt();
            AddBackground(screenWidth, screenHeight, u, t, into);
            AddSeedAndLogo(o, u, t, into);
            AddSpirits(o, u, t, into);
            AddTipAndVersion(screenWidth, screenHeight, o, u, t, into);
            AddMenu(screenWidth, screenHeight, o, u, into);
        }

        private void AddBackground(int w, int h, int u, float t, IList<UiItem> into)
        {
            _back.Rect = new Rect(0f, 0f, w, h);
            _back.Sprite = _backSprite;
            into.Add(_back);
            float vw = w / (float)u, vh = h / (float)u;
            for (int l = 0; l < 4; l++)
            {
                Sprite sp = _layerSprites[l];
                int th = _layerHeights[l];
                if (sp == null || th <= 0) continue;
                float off = LayerOffset(l, t, th);
                int rows = (int)Mathf.Ceil(vh / th) + 1;
                int cols = Mathf.Max(1, (int)Mathf.Ceil(vw / 480f));
                float x0 = (vw - 480f * cols) / 2f;
                List<UiItem> pool = _tiles[l];
                int need = Mathf.Min(MaxTiles, rows * cols);
                while (pool.Count < need) pool.Add(Deco(LayerName + l + "-" + pool.Count));   // grows only when the size needs more
                int k = 0;
                for (int r = 0; r < rows && k < need; r++)
                {
                    for (int c = 0; c < cols && k < need; c++, k++)
                    {
                        UiItem it = pool[k];
                        it.Rect = new Rect((x0 + 480f * c) * u, (r * th - off) * u, 480f * u, th * u);
                        it.Sprite = sp;
                        into.Add(it);
                    }
                }
            }
            _shade.Rect = new Rect(0f, h / 2f, w, h - h / 2f);
            _shade.Sprite = _shadeSprite;
            into.Add(_shade);
        }

        private void AddSeedAndLogo(Vector2Int o, int u, float t, IList<UiItem> into)
        {
            float cx = o.x + 240f, cy = o.y + 40f - 2f * Ease.Pulse(t, SeedBobPeriod);
            _seedGlow.Rect = Square(cx, cy, 20f, u);
            _seedGlow.Sprite = _seedGlowSprite;
            _seedGlow.Alpha = 0.20f;
            into.Add(_seedGlow);
            if (_seedArt != null)
            {
                _seed.Sprite = Frame(_seedFrames, _seedArt.FrameAt(t));
                _seed.Tint = null;
                _seed.Rect = new Rect((cx - 8f) * u, (cy - 8f) * u, 16f * u, 16f * u);
            }
            else
            {
                _seed.Sprite = _seedFallback;
                _seed.Tint = SeedColour;
                _seed.Rect = new Rect((cx - 3f) * u, (cy - 3f) * u, 6f * u, 6f * u);
            }
            into.Add(_seed);

            float p = DropProgress(t);
            if (p >= 0f && p < 1f)
            {
                float y = o.y + 46f + (56f - 3f - 46f) * Ease.Apply(EaseKind.InQuad, p);
                _drop.Rect = new Rect((o.x + 239f) * u, y * u, 2f * u, 3f * u);
                _drop.Sprite = _dropSprite;
                into.Add(_drop);
            }

            Sprite logoArt = _s.Sprites != null && _s.Sprites.Has(LogoArt) ? _s.Sprites.Get(LogoArt) : null;
            float glow = LogoGlowAlpha(t);
            if (logoArt != null)
            {
                float lw = logoArt.rect.width, lh = logoArt.rect.height;
                var r = new Rect((o.x + 240f - lw / 2f) * u, (o.y + 84f - lh / 2f) * u, lw * u, lh * u);
                _logo.Kind = UiItemKind.Icon;
                _logo.Sprite = logoArt;
                _logo.Rect = r;
                _logoGlow.Kind = UiItemKind.Icon;
                _logoGlow.Sprite = _logoGlowSprite;
                _logoGlow.Tint = GlowColour;
                _logoGlow.Rect = r;
            }
            else
            {
                var r = new Rect((o.x + 100f) * u, (o.y + 72f) * u, 280f * u, 24f * u);
                _logo.Kind = UiItemKind.Label;
                _logo.Sprite = null;
                _logo.FontPx = UiZoom.FontPx(UiFont.Banner, u);
                _logo.Rect = r;
                _logoGlow.Kind = UiItemKind.Label;
                _logoGlow.Sprite = null;
                _logoGlow.Tint = null;
                _logoGlow.FontPx = _logo.FontPx;
                _logoGlow.Rect = r;
            }
            _logoGlow.Alpha = glow;
            into.Add(_logo);
            into.Add(_logoGlow);

            _sub.Rect = new Rect((o.x + 40f) * u, (o.y + 118f) * u, 400f * u, 12f * u);
            _sub.FontPx = UiZoom.FontPx(UiFont.Body, u);
            into.Add(_sub);
        }

        private void AddSpirits(Vector2Int o, int u, float t, IList<UiItem> into)
        {
            for (int i = 0; i < 3; i++)
            {
                if (_spiritKeys[i] == null) continue;
                float cx = o.x + SpiritX[i];
                float cy = o.y + SpiritBaseY + SpiritAmplitude * Mathf.Sin(2f * Mathf.PI * t / SpiritPeriods[i]);
                UiItem g = _spiritGlows[i];
                g.Rect = Square(cx, cy, 10f, u);
                g.Sprite = _spiritGlowSprites[i];
                g.Alpha = 0.12f;
                into.Add(g);
                UiItem s = _spirits[i];
                s.Rect = new Rect((cx - 8f) * u, (cy - 8f) * u, 16f * u, 16f * u);
                PixelSprite art = _spiritArt[i];
                if (art != null)
                {
                    s.Sprite = Frame(_spiritFrames[i], art.FrameAt(t, i * 0.37));
                    s.SpriteKey = null;
                }
                else
                {
                    s.Sprite = null;
                    s.SpriteKey = _spiritKeys[i];
                }
                into.Add(s);
            }
        }

        private void AddTipAndVersion(int w, int h, Vector2Int o, int u, float t, IList<UiItem> into)
        {
            int index = TipAt(t, FirstTip, out float alpha);
            KeyMap keys = _s.Keys ?? KeyMap.Default();
            if (index != _tipIndex || !ReferenceEquals(keys, _tipKeys))
            {
                _tipIndex = index;
                _tipKeys = keys;
                _tip.Text = keys.Format(ScreenTexts.Tips[index]);
            }
            _tip.Rect = new Rect((o.x + 40f) * u, (o.y + 338f) * u, 400f * u, 12f * u);
            _tip.FontPx = UiZoom.FontPx(UiFont.Small, u);
            _tip.Alpha = alpha;
            into.Add(_tip);

            if (_versionText == null) _versionText = "v" + Application.version;
            _version.Text = _versionText;
            _version.FontPx = UiZoom.FontPx(UiFont.Small, u);
            _version.Rect = new Rect(w - 4f * u - 200f * u, h - 4f * u - 10f * u, 200f * u, 10f * u);
            into.Add(_version);
        }

        private void AddMenu(int w, int h, Vector2Int o, int u, IList<UiItem> into)
        {
            GameHost host = _s.Host;
            SaveSlotStatus status = host != null ? host.SaveStatus : SaveSlotStatus.None;
            bool hasRun = host != null && host.Store.HasRun;
            bool settings = _s.Windows != null && _s.Windows.IsRegistered(WindowId.Settings);
            object profile = host?.Profile;
            bool modal = _s.Windows != null && _s.Windows.AnyModalOpen;
            if (_kVersion != _flow.Version || _kW != w || _kH != h || _kStatus != status || _kHasRun != hasRun || _kSettings != settings ||
                _kModal != modal || !ReferenceEquals(_kProfile, profile) || !ReferenceEquals(_kHost, host))
            {
                _kVersion = _flow.Version;
                _kW = w;
                _kH = h;
                _kStatus = status;
                _kHasRun = hasRun;
                _kSettings = settings;
                _kModal = modal;
                _kProfile = profile;
                _kHost = host;
                _items.Clear();
                Make(w, h, o, u, settings, !modal);
            }
            UiItems.AddAll(into, _items);
        }

        /// <param name="free">No modal window is open (AD-65): false disables every button.</param>
        private void Make(int w, int h, Vector2Int o, int u, bool settings, bool free)
        {
            string notice = _flow.Notice;
            if (notice != null)
            {
                UiItem n = UiItems.Label(UiNames.TitleMessage, new Rect((o.x + 20f) * u, (o.y + 138f) * u, 440f * u, 18f * u), notice, UiStyles.Warning);
                n.FontPx = UiZoom.FontPx(UiFont.Body, u);
                _items.Add(n);
            }
            int slot = 0;
            if (_flow.CanContinue) AddButton(UiNames.BtnContinue, ContinueText, UiStyles.Primary, () => _flow.ContinueRun(), free, IconKeys[0], o, u, slot++);
            else if (_flow.CanDeleteSave) AddButton(UiNames.BtnDeleteSave, DeleteSaveText, UiStyles.Default, _flow.DeleteSave, free, IconKeys[1], o, u, slot++);
            AddButton(UiNames.BtnNewRun, NewRunText, UiStyles.Primary, _flow.RequestNewRun, free, IconKeys[2], o, u, slot++);
            AddButton(UiNames.BtnRecords, _flow.RecordsOpen ? RecordsCloseText : RecordsText, UiStyles.Default, _flow.ToggleRecords, free, IconKeys[3], o, u, slot++);
            AddButton(UiNames.BtnSettings, SettingsText, UiStyles.Default, _flow.OpenSettings, settings && free, IconKeys[4], o, u, slot);
            if (_flow.RecordsOpen)
            {
                IReadOnlyDictionary<string, Rect> r = UiLayout.Title(w, h);
                _items.Add(UiItems.Panel(UiNames.TitleRecords, r[UiNames.TitleRecords], ScreenTexts.Records(_s.Host?.Profile, _s.Content), UiStyles.Sheet));
            }
        }

        /// <summary>P-63 menu: 120×18 up at x 180, y 160 + 22·slot; an 8×8 up icon at the left when the art has it.</summary>
        private void AddButton(string name, string text, int style, System.Action onClick, bool enabled, string iconKey, Vector2Int o, int u, int slot)
        {
            var r = new Rect((o.x + 180f) * u, (o.y + 160f + 22f * slot) * u, 120f * u, 18f * u);
            UiItem b = UiItems.Button(name, r, text, style, onClick, enabled);
            b.FontPx = UiZoom.FontPx(UiFont.Body, u);
            _items.Add(b);
            if (_s.Sprites == null || !_s.Sprites.Has(iconKey)) return;
            UiItem icon = UiItems.Icon(name + "-icon", new Rect(r.x + 5f * u, r.y + 5f * u, 8f * u, 8f * u), iconKey);
            icon.ClickThrough = true;
            _items.Add(icon);
        }

        // ------------------------------------------------------------------ art

        /// <summary>Resolves the pictures once per sprite bank: art when present (070), else the code-drawn fallbacks.</summary>
        private void EnsureArt()
        {
            SpriteBank bank = _s.Sprites;
            if (_backSprite != null && ReferenceEquals(_kArt, bank)) return;
            _kArt = bank;
            ColorSprites sw = _s.Swatches;
            _backSprite = sw.Solid(Base);
            _shadeSprite = sw.Gradient(new Color32(Shade.r, Shade.g, Shade.b, 0), new Color32(Shade.r, Shade.g, Shade.b, 153));
            _seedGlowSprite = sw.Circle(20, SeedColour, false);
            _dropSprite = sw.Solid(DropColour);
            ContentDb db = _s.Content;
            for (int i = 0; i < 3; i++)
            {
                SpeciesDef sp = db != null && i < db.Starters.Count ? db.Starters[i] : null;
                _spiritKeys[i] = sp != null ? SpriteKeys.Creature(sp.Id) : null;
                _spiritArt[i] = null;
                if (sp != null && bank != null) bank.Library.TryGet(_spiritKeys[i], out _spiritArt[i]);
                _spiritFrames[i] = Frames(bank, _spiritKeys[i], _spiritArt[i]);
                Color32 light = FxColors.Light(ElementColour(db, sp?.ElementId));
                _spiritGlowSprites[i] = sw.Circle(10, light, false);
            }
            _seedArt = null;
            if (bank != null) bank.Library.TryGet(SeedArt, out _seedArt);
            _seedFrames = Frames(bank, SeedArt, _seedArt);
            _seedFallback = bank?.Pattern("title_seed_diamond", 6, 6, "  ##  " + " #### " + "######" + "######" + " #### " + "  ##  ");
            Sprite logo = bank != null && bank.Has(LogoArt) ? bank.Get(LogoArt) : null;
            _logoGlowSprite = logo != null ? bank.Silhouette(logo) : null;
            for (int l = 0; l < 4; l++)
            {
                string key = LayerArt + l;
                Sprite art = bank != null && bank.Has(key) ? bank.Get(key) : null;
                if (art != null)
                {
                    _layerSprites[l] = art;
                    _layerHeights[l] = Mathf.RoundToInt(art.rect.height);
                }
                else
                {
                    _layerSprites[l] = bank?.FromPixels("title_fallback_layer_" + l, 480, FallbackTileHeight, FallbackLayer(l));
                    _layerHeights[l] = FallbackTileHeight;
                }
            }
        }

        /// <summary>Every frame of a picture, resolved once (SpriteBank.Get builds a cache key per call). No art → null.</summary>
        private static Sprite[] Frames(SpriteBank bank, string key, PixelSprite art)
        {
            if (bank == null || key == null || art == null) return null;
            var frames = new Sprite[art.Frames.Count];
            for (int f = 0; f < frames.Length; f++) frames[f] = bank.Get(key, f);
            return frames;
        }

        private static Sprite Frame(Sprite[] frames, int f) =>
            frames == null || frames.Length == 0 ? null : frames[Mathf.Clamp(f, 0, frames.Length - 1)];

        /// <summary>An element's colour from the content (#C8C8C8 when unknown).</summary>
        internal static Color32 ElementColour(ContentDb db, string elementId)
        {
            if (db != null && elementId != null && db.TryGetElement(elementId, out ElementDef e) && e.ColorHex != null) return SpriteBank.ColorOf(e.ColorHex);
            return FxColors.Hex(0xC8C8C8);
        }

        /// <summary>
        /// The code-drawn background tiles (480 × <see cref="FallbackTileHeight"/>, RGBA top row first, seamless vertically): 0 far strata
        /// (opaque wavy bands #141226 / #1C1A33), 1 light crystals (#4AA8B8 with #CFF6FF sparkles), 2 roots and moss (#2E4A36), 3 near rock
        /// and grass silhouettes (#0B0E18) at the sides. Deterministic (a hash, no Random).
        /// </summary>
        internal static uint[] FallbackLayer(int layer)
        {
            const int w = 480, h = FallbackTileHeight;
            var px = new uint[w * h];
            const float tau = 6.2831853f;
            switch (layer)
            {
                case 0:
                {
                    uint a = SpriteBank.Pack(FxColors.Hex(0x141226)), b = SpriteBank.Pack(FxColors.Hex(0x1C1A33));
                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < w; x++)
                        {
                            float v = y + 4f * Mathf.Sin(tau * x / 120f + tau * y / 90f);
                            int band = Mathf.FloorToInt(v / 15f);
                            px[y * w + x] = (band & 1) == 0 ? a : b;
                        }
                    }
                    break;
                }
                case 1:
                {
                    uint c = SpriteBank.Pack(FxColors.Hex(0x4AA8B8)), s = SpriteBank.Pack(FxColors.Hex(0xCFF6FF));
                    for (int i = 0; i < 14; i++)
                    {
                        int cx = (int)(Hash(i * 3 + 1) * w), cy = (int)(Hash(i * 3 + 2) * h), r = 2 + (int)(Hash(i * 3 + 3) * 3f);
                        for (int dy = -r - 1; dy <= r + 1; dy++)
                        {
                            for (int dx = -r; dx <= r; dx++)
                            {
                                if (Mathf.Abs(dx) * 2 + Mathf.Abs(dy) > r * 2) continue;
                                Put(px, w, h, cx + dx, cy + dy, c);
                            }
                        }
                        Put(px, w, h, cx, cy - r, s);
                    }
                    for (int i = 0; i < 30; i++) Put(px, w, h, (int)(Hash(100 + i) * w), (int)(Hash(200 + i) * h), s);
                    break;
                }
                case 2:
                {
                    uint c = SpriteBank.Pack(FxColors.Hex(0x2E4A36));
                    for (int root = 0; root < 4; root++)
                    {
                        float baseX = root < 2 ? 14f + 26f * root : w - 14f - 26f * (root - 2);
                        float phase = Hash(300 + root) * tau;
                        for (int y = 0; y < h; y++)
                        {
                            int x = Mathf.RoundToInt(baseX + 6f * Mathf.Sin(tau * 2f * y / h + phase));
                            Put(px, w, h, x, y, c);
                            Put(px, w, h, x + 1, y, c);
                            if ((y + root * 7) % 23 == 0)
                            {
                                int dir = root < 2 ? 1 : -1;
                                for (int k = 1; k <= 4; k++) Put(px, w, h, x + dir * k, y - k / 2, c);
                            }
                        }
                    }
                    break;
                }
                default:
                {
                    uint c = SpriteBank.Pack(FxColors.Hex(0x0B0E18));
                    for (int y = 0; y < h; y++)
                    {
                        int left = Mathf.RoundToInt(16f + 9f * Mathf.Sin(tau * y / h) + 5f * Mathf.Sin(tau * 3f * y / h + 1f));
                        int right = Mathf.RoundToInt(16f + 9f * Mathf.Sin(tau * y / h + 2f) + 5f * Mathf.Sin(tau * 4f * y / h));
                        for (int x = 0; x < left; x++) px[y * w + x] = c;
                        for (int x = w - right; x < w; x++) px[y * w + x] = c;
                        if (y % 12 == 0)
                        {
                            for (int k = 1; k <= 5; k++)
                            {
                                Put(px, w, h, left + k / 2, y - k, c);
                                Put(px, w, h, w - right - 1 - k / 2, y - k, c);
                            }
                        }
                    }
                    break;
                }
            }
            return px;
        }

        /// <summary>Sets a pixel; x outside the tile is dropped, y wraps (seamless tiles).</summary>
        private static void Put(uint[] px, int w, int h, int x, int y, uint c)
        {
            if (x < 0 || x >= w) return;
            y = ((y % h) + h) % h;
            px[y * w + x] = c;
        }

        private static float Hash(int k)
        {
            unchecked
            {
                uint x = (uint)k * 2654435761u + 0x9E3779B9u;
                x ^= x >> 15;
                x *= 2246822519u;
                x ^= x >> 13;
                return (x & 0xFFFFFF) / 16777216f;
            }
        }

        private static Rect Square(float cx, float cy, float radius, int u) =>
            new Rect((cx - radius) * u, (cy - radius) * u, (2f * radius + 1f) * u, (2f * radius + 1f) * u);

        private static UiItem Deco(string name) => new UiItem { Name = name, Kind = UiItemKind.Icon, ClickThrough = true };
    }
}
