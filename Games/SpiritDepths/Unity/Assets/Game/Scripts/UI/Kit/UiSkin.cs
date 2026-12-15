using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The code-built IMGUI skin (AD-32, IC-18 <see cref="IUiSkin"/>), 067 (P-51, P-52): <see cref="UiStyles"/> numbers → GUIStyles
    /// whose backgrounds are the <see cref="UiChrome"/> pieces upscaled ×U (nearest, point filter) with a 9-slice border of the piece
    /// border × U — the same pixels <see cref="NineSlice.Compose"/> computes. Built without <c>GUI.skin</c>, so <see cref="Get"/> also
    /// works outside OnGUI — the tests call it directly.
    /// <para>U comes from <c>fontSize</c>: UiRoot passes the P-52 body size 8 up × U (<see cref="UiZoom.FontPx"/>), so U =
    /// max(1, fontSize / 8). Every style then has its fixed size: body 8 up, small 7 up (8 at U = 1), title 10 up, banner 16 up
    /// (<see cref="FontOf"/>); no bold, no fractional multipliers.</para>
    /// <para>Lifetime (CODING_CONVENTION §3): textures and styles are created on the first <see cref="Get"/> and cached in this
    /// instance (key = kind, style, font size; a different font clears the style cache); <see cref="Release"/> destroys the
    /// textures and empties both caches. After a release the next <see cref="Get"/> builds again. No static state.</para>
    /// </summary>
    public sealed class UiSkin : IUiSkin
    {
        private readonly Dictionary<int, GUIStyle> _styles = new Dictionary<int, GUIStyle>();
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>(System.StringComparer.Ordinal);
        private Font _font;
        private int _u = 1;

        /// <summary>
        /// The DS-33 art the chrome is drawn from when it has the piece (070; review 067 F-13): every chrome texture is
        /// <see cref="UiChrome.DrawnPixels"/> of the piece id ×U — the art, else the code fallback. null → the fallback. Set by
        /// ScreensInstall (the app's SpriteBank); changing it clears the caches.
        /// </summary>
        public SpriteBank Art
        {
            get => _art;
            set
            {
                if (ReferenceEquals(_art, value)) return;
                _art = value;
                DropTextures();
            }
        }

        private SpriteBank _art;

        /// <summary>Textures created and not yet released (tests).</summary>
        public int TextureCount => _textures.Count;

        /// <summary>Cached styles (tests).</summary>
        public int StyleCount => _styles.Count;

        /// <summary>Times <see cref="Release"/> ran (tests).</summary>
        public int Releases { get; private set; }

        /// <summary>The P-52 text size class of a style (kind + style number).</summary>
        public static UiFont FontOf(UiItemKind kind, int style)
        {
            switch (kind)
            {
                case UiItemKind.Label:
                    switch (style)
                    {
                        case UiStyles.Heading: case UiStyles.Banner: return UiFont.Banner;
                        case UiStyles.SubHeading: case UiStyles.Title: return UiFont.Title;
                        case UiStyles.Subtle: case UiStyles.BarText: case UiStyles.BarTextShadow: case UiStyles.Small: case UiStyles.SmallRight:
                        case UiStyles.LogBody: case UiStyles.Dim: case UiStyles.SmallBody: case UiStyles.SmallCentered:
                            return UiFont.Small;
                        default: return UiFont.Body;
                    }
                case UiItemKind.Panel:
                    switch (style)
                    {
                        case UiStyles.Sheet: case UiStyles.Toast: case UiStyles.CardEmpty: return UiFont.Small;
                        default: return UiFont.Body;
                    }
                case UiItemKind.Button:
                    switch (style)
                    {
                        case UiStyles.Log: case UiStyles.Move: case UiStyles.KeyCell: return UiFont.Small;
                        default: return UiFont.Body;
                    }
                default: return UiFont.Small;
            }
        }

        public GUIStyle Get(UiItemKind kind, int style, Font font, int fontSize)
        {
            if (kind == UiItemKind.Icon) return null;
            Font f = font != null ? font : null;
            if (!ReferenceEquals(f, _font))
            {
                _styles.Clear();
                _font = f;
            }
            int size = Mathf.Clamp(fontSize, 6, 400);
            int key = ((int)kind * 100 + Mathf.Clamp(style, 0, 99)) * 1000 + size;
            if (_styles.TryGetValue(key, out GUIStyle cached)) return cached;
            _u = Mathf.Max(1, size / 8);
            GUIStyle made = Make(kind, style);
            _styles[key] = made;
            return made;
        }

        public void Release()
        {
            DropTextures();
            _font = null;
            Releases++;
        }

        private void DropTextures()
        {
            foreach (Texture2D t in _textures.Values)
            {
                if (t != null) UnityEngine.Object.Destroy(t);
            }
            _textures.Clear();
            _styles.Clear();
        }

        /// <summary>The generated texture with that name (tests); none → null. Chrome textures are named "&lt;piece&gt;[-hover][-tint]@U".</summary>
        public Texture2D TextureNamed(string name) => name != null && _textures.TryGetValue(name, out Texture2D t) ? t : null;

        // ------------------------------------------------------------------ styles

        private GUIStyle Make(UiItemKind kind, int style)
        {
            switch (kind)
            {
                case UiItemKind.Panel: return PanelStyle(style);
                case UiItemKind.Label: return LabelStyle(style);
                case UiItemKind.Button: return ButtonStyle(style);
                case UiItemKind.Bar: return BarStyle(style);
                default: return null;
            }
        }

        private int Px(UiItemKind kind, int style) => UiZoom.FontPx(FontOf(kind, style), _u);

        private int Up(int up) => up * _u;

        private GUIStyle PanelStyle(int style)
        {
            int fs = Px(UiItemKind.Panel, style);
            switch (style)
            {
                case UiStyles.Backdrop: return Plain(fs, Solid("backdrop", UiPalette.Backdrop), TextAnchor.MiddleCenter);
                case UiStyles.Veil: return Plain(fs, Solid("veil", UiPalette.Veil), TextAnchor.MiddleCenter);
                case UiStyles.Scrim: return Plain(fs, Solid("scrim", UiPalette.Scrim), TextAnchor.MiddleCenter);
                case UiStyles.Shadow: return Plain(fs, Solid("shadow", UiPalette.Scrim), TextAnchor.MiddleCenter);
                case UiStyles.Clear: return Plain(fs, null, TextAnchor.UpperLeft);
                case UiStyles.Card:
                {
                    GUIStyle s = Chrome(fs, UiPalette.BodyText, TextAnchor.UpperLeft, ChromePiece.Window);
                    s.padding = new RectOffset(Up(26), Up(3), Up(3), Up(3));
                    return s;
                }
                case UiStyles.CardEmpty:
                    return Chrome(fs, UiPalette.DimText, TextAnchor.MiddleCenter, ChromePiece.Window);
                case UiStyles.Modal:
                {
                    GUIStyle s = Chrome(fs, UiPalette.BodyText, TextAnchor.UpperCenter, ChromePiece.Window);
                    s.padding = new RectOffset(Up(8), Up(8), Up(8), Up(8));
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.Info: return Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Window);
                case UiStyles.Sheet:
                {
                    GUIStyle s = Chrome(fs, UiPalette.BodyText, TextAnchor.UpperLeft, ChromePiece.Window);
                    s.padding = new RectOffset(Up(7), Up(7), Up(6), Up(6));
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.Slot: return Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Slot);
                case UiStyles.SlotSelected: return Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Slot, true);
                case UiStyles.Toast:
                {
                    GUIStyle s = Chrome(fs, UiPalette.BodyText, TextAnchor.UpperLeft, ChromePiece.Toast);
                    s.padding = new RectOffset(Up(3), Up(3), Up(3), Up(3));
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.TagDanger: return Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Tag, false, UiPalette.TagDanger);
                case UiStyles.TagAttack: return Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Tag, false, UiPalette.TagAttack);
                case UiStyles.TagLoot: return Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Tag, false, UiPalette.TagLoot);
                case UiStyles.TagStairs: return Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Tag, false, UiPalette.TagStairs);
                case UiStyles.TagResume: return Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Tag, false, UiPalette.TagResume);
                case UiStyles.FillHp: return Plain(fs, Solid("fill-hp", UiPalette.FillHp), TextAnchor.MiddleCenter);
                case UiStyles.FillHpLow: return Plain(fs, Solid("fill-hp-low", UiPalette.FillHpLow), TextAnchor.MiddleCenter);
                case UiStyles.FillLight: return Plain(fs, Solid("fill-light", UiPalette.FillLight), TextAnchor.MiddleCenter);
                case UiStyles.FillLightDim: return Plain(fs, Solid("fill-light-dim", UiPalette.FillLightDim), TextAnchor.MiddleCenter);
                case UiStyles.FillExp: return Plain(fs, Solid("fill-exp", UiPalette.FillExp), TextAnchor.MiddleCenter);
                case UiStyles.FillDanger: return Plain(fs, Solid("fill-danger", UiPalette.FillDanger), TextAnchor.MiddleCenter);
                default: return Chrome(fs, UiPalette.BodyText, TextAnchor.UpperLeft, ChromePiece.Window);
            }
        }

        private GUIStyle LabelStyle(int style)
        {
            int fs = Px(UiItemKind.Label, style);
            switch (style)
            {
                case UiStyles.Heading: case UiStyles.Banner: return Base(fs, UiPalette.TitleText, TextAnchor.MiddleCenter, null);
                case UiStyles.SubHeading: return Base(fs, UiPalette.TitleText, TextAnchor.MiddleCenter, null);
                case UiStyles.Title: return Base(fs, UiPalette.TitleText, TextAnchor.UpperLeft, null);
                case UiStyles.Subtle: return Base(fs, UiPalette.DimText, TextAnchor.MiddleCenter, null);
                case UiStyles.Dim:
                {
                    GUIStyle s = Base(fs, UiPalette.DimText, TextAnchor.MiddleLeft, null);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.Centered:
                {
                    GUIStyle s = Base(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, null);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.SmallCentered: return Base(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, null);
                case UiStyles.BarText:
                {
                    GUIStyle s = Base(fs, UiPalette.BarText, TextAnchor.MiddleCenter, null);
                    s.padding = new RectOffset(Up(1), Up(1), 0, 0);
                    return s;
                }
                case UiStyles.BarTextShadow:
                {
                    // Same text as BarText, its content rectangle moved 1 up right and down.
                    GUIStyle s = Base(fs, UiPalette.BarTextShadow, TextAnchor.MiddleCenter, null);
                    s.padding = new RectOffset(Up(2), 0, Up(1) * 2, 0);
                    return s;
                }
                case UiStyles.Body: case UiStyles.SmallBody:
                {
                    GUIStyle s = Base(fs, UiPalette.BodyText, TextAnchor.UpperLeft, null);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.Warning:
                {
                    GUIStyle s = Base(fs, UiPalette.WarnText, TextAnchor.MiddleCenter, null);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.LogBody:
                {
                    GUIStyle s = Base(fs, UiPalette.BodyText, TextAnchor.LowerLeft, null);
                    s.padding = new RectOffset(Up(2), Up(2), UiLayout.LogBodyPadding, UiLayout.LogBodyPadding);
                    return s;
                }
                case UiStyles.Small: return Base(fs, UiPalette.BodyText, TextAnchor.MiddleLeft, null);
                case UiStyles.SmallRight: return Base(fs, UiPalette.DimText, TextAnchor.MiddleRight, null);
                default: return Base(fs, UiPalette.BodyText, TextAnchor.MiddleLeft, null);
            }
        }

        private GUIStyle ButtonStyle(int style)
        {
            int fs = Px(UiItemKind.Button, style);
            switch (style)
            {
                case UiStyles.Move:
                {
                    GUIStyle s = Interactive(fs, TextAnchor.UpperLeft, ChromePiece.Slot);
                    s.padding = new RectOffset(Up(2), Up(1), Up(1), Up(1));
                    return s;
                }
                case UiStyles.Portrait: return Interactive(fs, TextAnchor.MiddleCenter, ChromePiece.Slot);
                case UiStyles.Log:
                {
                    // P-60: no box — the log's pixels without text are the board's (AC-03), also on hover.
                    GUIStyle s = Base(fs, UiPalette.BodyText, TextAnchor.UpperLeft, null);
                    s.padding = new RectOffset(0, 0, 0, 0);
                    return s;
                }
                case UiStyles.Tool: return Interactive(fs, TextAnchor.MiddleCenter, ChromePiece.Button);
                case UiStyles.SlotButton: return Interactive(fs, TextAnchor.MiddleCenter, ChromePiece.Slot);
                case UiStyles.SlotButtonSelected:
                {
                    GUIStyle s = Interactive(fs, TextAnchor.MiddleCenter, ChromePiece.Slot);
                    s.normal.background = Piece(ChromePiece.Slot, true, null);
                    return s;
                }
                case UiStyles.KeyCell: return Interactive(fs, TextAnchor.MiddleCenter, ChromePiece.Slot);
                case UiStyles.ClearButton:
                {
                    GUIStyle s = Base(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, null);
                    s.padding = new RectOffset(0, 0, 0, 0);
                    return s;
                }
                case UiStyles.ButtonDown:
                {
                    GUIStyle s = Interactive(fs, TextAnchor.MiddleCenter, ChromePiece.ButtonDown);
                    s.contentOffset = new Vector2(0f, Up(1));
                    return s;
                }
                default:
                {
                    GUIStyle s = Interactive(fs, TextAnchor.MiddleCenter, ChromePiece.Button);
                    if (style == UiStyles.BarButton) s.padding = new RectOffset(Up(2), Up(2), Up(1), Up(1));
                    return s;
                }
            }
        }

        private GUIStyle BarStyle(int style)
        {
            int fs = Px(UiItemKind.Bar, style);
            GUIStyle s = Chrome(fs, UiPalette.BodyText, TextAnchor.MiddleCenter, ChromePiece.Bar);
            if (style == UiStyles.BarFrameDanger) s.normal.background = Piece(ChromePiece.Bar, false, new Color32(0xFF, 0x6B, 0x5A, 0xFF));
            s.padding = new RectOffset(0, 0, 0, 0);
            return s;
        }

        /// <summary>Button style (P-51): normal = the piece, hover = the piece with the 1 up #FFE9A8 α0.6 ring, active = the pressed
        /// piece with the content 1 up lower; text colour body; disabled buttons are drawn by UiRoot with GUI.enabled false.</summary>
        private GUIStyle Interactive(int fs, TextAnchor anchor, ChromePiece piece)
        {
            GUIStyle s = Chrome(fs, UiPalette.BodyText, anchor, piece);
            Texture2D hov = Piece(piece, true, null);
            Texture2D act = Piece(piece == ChromePiece.Button ? ChromePiece.ButtonDown : piece, false, null);
            s.hover.background = hov;
            s.active.background = act;
            s.focused.background = hov;
            s.onNormal.background = act;
            s.padding = new RectOffset(Up(2), Up(2), Up(1), Up(1));
            return s;
        }

        private GUIStyle Chrome(int fs, Color text, TextAnchor anchor, ChromePiece piece, bool hover = false, Color32? tint = null)
        {
            GUIStyle s = Base(fs, text, anchor, Piece(piece, hover, tint));
            int b = UiChrome.Border(piece) * _u;
            s.border = new RectOffset(b, b, b, b);
            return s;
        }

        private GUIStyle Plain(int fs, Texture2D background, TextAnchor anchor)
        {
            GUIStyle s = Base(fs, UiPalette.BodyText, anchor, background);
            s.padding = new RectOffset(0, 0, 0, 0);
            return s;
        }

        private GUIStyle Base(int fs, Color text, TextAnchor anchor, Texture2D background)
        {
            var s = new GUIStyle
            {
                fontSize = fs,
                alignment = anchor,
                padding = new RectOffset(Up(4), Up(4), Up(2), Up(2)),
                border = new RectOffset(1, 1, 1, 1),
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Clip,
                fontStyle = FontStyle.Normal,
            };
            if (_font != null) s.font = _font;
            s.normal.background = background;
            s.normal.textColor = text;
            s.hover.textColor = text;
            s.active.textColor = text;
            s.focused.textColor = text;
            return s;
        }

        // ------------------------------------------------------------------ textures

        /// <summary>The chrome piece as drawn (<see cref="UiChrome.DrawnPixels"/>: the <see cref="Art"/> when it has it, else the code
        /// fallback) upscaled ×U (point filter). Cached by name "&lt;piece&gt;[-hover][-RRGGBB]@U".</summary>
        private Texture2D Piece(ChromePiece piece, bool hover, Color32? tint)
        {
            string name = piece.ToString().ToLowerInvariant() + (hover ? "-hover" : "") +
                          (tint.HasValue ? "-" + tint.Value.r.ToString("X2") + tint.Value.g.ToString("X2") + tint.Value.b.ToString("X2") : "") + "@" + _u;
            if (_textures.TryGetValue(name, out Texture2D t) && t != null) return t;
            Color32[] drawn = UiChrome.DrawnPixels(UiChrome.Id(piece), _art, out int n, hover, tint);
            Color32[] up = NineSlice.Upscale(drawn, n, _u);
            return Store(name, n * _u, FlipRows(up, n * _u));
        }

        /// <summary>2×2 single-colour texture. Cached by name.</summary>
        private Texture2D Solid(string name, Color fill)
        {
            if (_textures.TryGetValue(name, out Texture2D t) && t != null) return t;
            Color32 c = fill;
            return Store(name, 2, new[] { c, c, c, c });
        }

        /// <summary>Top-first rows → bottom-first rows (Texture2D order).</summary>
        private static Color32[] FlipRows(Color32[] px, int n)
        {
            var o = new Color32[px.Length];
            for (int y = 0; y < n; y++) System.Array.Copy(px, y * n, o, (n - 1 - y) * n, n);
            return o;
        }

        private Texture2D Store(string name, int n, Color32[] px)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "UiSkin " + name,
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point,
            };
            tex.SetPixels32(px);
            tex.Apply(false);
            _textures[name] = tex;
            return tex;
        }
    }
}
