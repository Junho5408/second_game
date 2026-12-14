using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The code-built IMGUI skin (AD-32, IC-18 <see cref="IUiSkin"/>): <see cref="UiStyles"/> numbers → GUIStyles with generated
    /// textures (<see cref="UiPalette"/>; 4×4 with a 1 px border, 9-slice border 1, point filter). Built without <c>GUI.skin</c>
    /// (like Origami's WorkshopSkin), so <see cref="Get"/> also works outside OnGUI — the tests call it directly.
    /// <para>Lifetime (CODING_CONVENTION §3): textures and styles are created on the first <see cref="Get"/> and cached in this
    /// instance (key = kind, style, font size; a different font clears the style cache); <see cref="Release"/> destroys the
    /// textures and empties both caches (UiRoot calls it on OnDestroy and when the skin is replaced). After a release the next
    /// <see cref="Get"/> builds again. No static state.</para>
    /// <para>Font sizes: <c>fontSize</c> is UiRoot's already scaled size (W3-02); styles apply only their own multipliers.</para>
    /// </summary>
    public sealed class UiSkin : IUiSkin
    {
        private readonly Dictionary<int, GUIStyle> _styles = new Dictionary<int, GUIStyle>();
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>(System.StringComparer.Ordinal);
        private Font _font;

        /// <summary>Textures created and not yet released (tests).</summary>
        public int TextureCount => _textures.Count;

        /// <summary>Cached styles (tests).</summary>
        public int StyleCount => _styles.Count;

        /// <summary>Times <see cref="Release"/> ran (tests).</summary>
        public int Releases { get; private set; }

        public GUIStyle Get(UiItemKind kind, int style, Font font, int fontSize)
        {
            if (kind == UiItemKind.Icon) return null;
            Font f = font != null ? font : null;
            if (!ReferenceEquals(f, _font))
            {
                _styles.Clear();
                _font = f;
            }
            int size = Mathf.Clamp(fontSize, 6, 200);
            int key = ((int)kind * 100 + Mathf.Clamp(style, 0, 99)) * 1000 + size;
            if (_styles.TryGetValue(key, out GUIStyle cached)) return cached;
            GUIStyle made = Make(kind, style, size);
            _styles[key] = made;
            return made;
        }

        public void Release()
        {
            foreach (Texture2D t in _textures.Values)
            {
                if (t != null) UnityEngine.Object.Destroy(t);
            }
            _textures.Clear();
            _styles.Clear();
            _font = null;
            Releases++;
        }

        /// <summary>The generated texture with that name (tests); none → null.</summary>
        public Texture2D TextureNamed(string name) => name != null && _textures.TryGetValue(name, out Texture2D t) ? t : null;

        // ------------------------------------------------------------------ styles

        private GUIStyle Make(UiItemKind kind, int style, int fs)
        {
            switch (kind)
            {
                case UiItemKind.Panel: return PanelStyle(style, fs);
                case UiItemKind.Label: return LabelStyle(style, fs);
                case UiItemKind.Button: return ButtonStyle(style, fs);
                case UiItemKind.Bar: return BarStyle(style, fs);
                default: return null;
            }
        }

        private GUIStyle PanelStyle(int style, int fs)
        {
            switch (style)
            {
                case UiStyles.Backdrop: return Plain(fs, Solid("backdrop", UiPalette.Backdrop), TextAnchor.MiddleCenter);
                case UiStyles.Veil: return Plain(fs, Solid("veil", UiPalette.Veil), TextAnchor.MiddleCenter);
                case UiStyles.Card:
                {
                    GUIStyle s = Base(fs, UiPalette.Text, TextAnchor.UpperLeft, Bordered("card", UiPalette.Card, UiPalette.CardBorder));
                    s.padding = new RectOffset(Mathf.RoundToInt(fs * 3.9f), 6, 3, 3);
                    s.wordWrap = false;
                    return s;
                }
                case UiStyles.CardEmpty:
                    return Base(Scaled(fs, 0.85f), UiPalette.TextDim, TextAnchor.MiddleCenter, Bordered("card-empty", UiPalette.Panel, UiPalette.PanelBorder));
                case UiStyles.Modal:
                {
                    GUIStyle s = Base(fs, UiPalette.Text, TextAnchor.UpperCenter, Bordered("modal", UiPalette.ModalFill, UiPalette.Gold));
                    s.padding = new RectOffset(18, 18, 16, 16);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.Info: return Base(fs, UiPalette.Text, TextAnchor.MiddleCenter, Bordered("panel", UiPalette.Panel, UiPalette.PanelBorder));
                case UiStyles.Sheet:
                {
                    GUIStyle s = Base(Scaled(fs, 0.9f), UiPalette.Text, TextAnchor.UpperLeft, Bordered("panel", UiPalette.Panel, UiPalette.PanelBorder));
                    s.padding = new RectOffset(14, 14, 10, 10);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.FillHp: return Plain(fs, Solid("fill-hp", UiPalette.FillHp), TextAnchor.MiddleCenter);
                case UiStyles.FillHpLow: return Plain(fs, Solid("fill-hp-low", UiPalette.FillHpLow), TextAnchor.MiddleCenter);
                case UiStyles.FillLight: return Plain(fs, Solid("fill-light", UiPalette.FillLight), TextAnchor.MiddleCenter);
                case UiStyles.FillLightDim: return Plain(fs, Solid("fill-light-dim", UiPalette.FillLightDim), TextAnchor.MiddleCenter);
                case UiStyles.FillExp: return Plain(fs, Solid("fill-exp", UiPalette.FillExp), TextAnchor.MiddleCenter);
                case UiStyles.FillDanger: return Plain(fs, Solid("fill-danger", UiPalette.FillDanger), TextAnchor.MiddleCenter);
                default: return Base(fs, UiPalette.Text, TextAnchor.UpperLeft, Bordered("panel", UiPalette.Panel, UiPalette.PanelBorder));
            }
        }

        private GUIStyle LabelStyle(int style, int fs)
        {
            switch (style)
            {
                case UiStyles.Heading:
                {
                    GUIStyle s = Base(Scaled(fs, 2.2f), UiPalette.Gold, TextAnchor.MiddleCenter, null);
                    s.fontStyle = FontStyle.Bold;
                    return s;
                }
                case UiStyles.SubHeading: return Base(Scaled(fs, 1.25f), UiPalette.Gold, TextAnchor.MiddleCenter, null);
                case UiStyles.Subtle: return Base(Scaled(fs, 0.85f), UiPalette.TextSubtle, TextAnchor.MiddleCenter, null);
                case UiStyles.Centered:
                {
                    GUIStyle s = Base(fs, UiPalette.Text, TextAnchor.MiddleCenter, null);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.BarText:
                {
                    GUIStyle s = Base(Scaled(fs, 0.78f), UiPalette.BarText, TextAnchor.MiddleCenter, null);
                    s.padding = new RectOffset(2, 2, 0, 0);
                    s.fontStyle = FontStyle.Bold;
                    return s;
                }
                case UiStyles.BarTextShadow:
                {
                    // Same text as BarText, its content rectangle moved 1 px right and 1 px down (padding 3/1, 2/0 instead of 2/2, 0/0).
                    GUIStyle s = Base(Scaled(fs, 0.78f), UiPalette.BarTextShadow, TextAnchor.MiddleCenter, null);
                    s.padding = new RectOffset(3, 1, 2, 0);
                    s.fontStyle = FontStyle.Bold;
                    return s;
                }
                case UiStyles.Body:
                {
                    GUIStyle s = Base(fs, UiPalette.Text, TextAnchor.UpperLeft, null);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.Warning:
                {
                    GUIStyle s = Base(fs, UiPalette.TextWarning, TextAnchor.MiddleCenter, null);
                    s.wordWrap = true;
                    return s;
                }
                case UiStyles.LogBody:
                {
                    GUIStyle s = Base(fs, UiPalette.Text, TextAnchor.LowerLeft, null);
                    s.padding = new RectOffset(4, 4, UiLayout.LogBodyPadding, UiLayout.LogBodyPadding);
                    s.wordWrap = false;
                    return s;
                }
                case UiStyles.Small:
                {
                    GUIStyle s = Base(Scaled(fs, 0.78f), UiPalette.TextSubtle, TextAnchor.MiddleLeft, null);
                    s.padding = new RectOffset(2, 2, 0, 0);
                    return s;
                }
                case UiStyles.SmallRight:
                {
                    GUIStyle s = Base(Scaled(fs, 0.78f), UiPalette.TextSubtle, TextAnchor.MiddleRight, null);
                    s.padding = new RectOffset(2, 2, 0, 0);
                    return s;
                }
                default: return Base(fs, UiPalette.Text, TextAnchor.MiddleLeft, null);
            }
        }

        private GUIStyle ButtonStyle(int style, int fs)
        {
            switch (style)
            {
                case UiStyles.Primary:
                {
                    GUIStyle s = Interactive(Scaled(fs, 1.12f), TextAnchor.MiddleCenter, "primary", UiPalette.PrimaryFill, UiPalette.PrimaryHover, UiPalette.Gold);
                    s.fontStyle = FontStyle.Bold;
                    return s;
                }
                case UiStyles.Move:
                {
                    GUIStyle s = Interactive(Scaled(fs, 0.82f), TextAnchor.UpperLeft, "button", UiPalette.Button, UiPalette.ButtonHover, UiPalette.ButtonBorder);
                    s.padding = new RectOffset(Mathf.RoundToInt(fs * 1.6f), 4, 3, 2);
                    s.wordWrap = false;
                    return s;
                }
                case UiStyles.Portrait:
                    return Interactive(fs, TextAnchor.MiddleCenter, "portrait", UiPalette.Track, UiPalette.ButtonActive, UiPalette.PanelBorder);
                case UiStyles.Log:
                {
                    GUIStyle s = Interactive(Scaled(fs, 0.88f), TextAnchor.UpperLeft, "log", UiPalette.LogFill, UiPalette.LogHover, UiPalette.LogBorder);
                    s.padding = new RectOffset(8, 8, 5, 5);
                    s.wordWrap = false;
                    s.hover.textColor = UiPalette.Text;
                    s.active.textColor = UiPalette.Text;
                    return s;
                }
                case UiStyles.BarButton:
                {
                    GUIStyle s = Interactive(fs, TextAnchor.MiddleCenter, "button", UiPalette.Button, UiPalette.ButtonHover, UiPalette.ButtonBorder);
                    s.padding = new RectOffset(UiStyles.BarButtonPadding, UiStyles.BarButtonPadding, 4, 4);
                    s.wordWrap = false;
                    return s;
                }
                default: return Interactive(fs, TextAnchor.MiddleCenter, "button", UiPalette.Button, UiPalette.ButtonHover, UiPalette.ButtonBorder);
            }
        }

        private GUIStyle BarStyle(int style, int fs)
        {
            if (style == UiStyles.BarFrameDanger)
                return Plain(fs, Bordered("track-danger", UiPalette.TrackDanger, UiPalette.Danger), TextAnchor.MiddleCenter);
            return Plain(fs, Bordered("track", UiPalette.Track, UiPalette.PanelBorder), TextAnchor.MiddleCenter);
        }

        /// <summary>Button style: normal / hover (gold text) / active background, 1 px border in <paramref name="border"/>.</summary>
        private GUIStyle Interactive(int fs, TextAnchor anchor, string name, Color fill, Color hover, Color border)
        {
            GUIStyle s = Base(fs, UiPalette.Text, anchor, Bordered(name, fill, border));
            Texture2D hov = Bordered(name + "-hover", hover, border);
            Texture2D act = Bordered(name + "-active", UiPalette.ButtonActive, UiPalette.Gold);
            s.hover.background = hov;
            s.hover.textColor = UiPalette.Gold;
            s.active.background = act;
            s.active.textColor = UiPalette.Gold;
            s.focused.background = hov;
            s.focused.textColor = UiPalette.Text;
            s.wordWrap = true;
            return s;
        }

        private GUIStyle Plain(int fs, Texture2D background, TextAnchor anchor)
        {
            GUIStyle s = Base(fs, UiPalette.Text, anchor, background);
            s.padding = new RectOffset(0, 0, 0, 0);
            return s;
        }

        private GUIStyle Base(int fs, Color text, TextAnchor anchor, Texture2D background)
        {
            var s = new GUIStyle
            {
                fontSize = fs,
                alignment = anchor,
                padding = new RectOffset(8, 8, 4, 4),
                border = new RectOffset(1, 1, 1, 1),
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Clip,
            };
            if (_font != null) s.font = _font;
            s.normal.background = background;
            s.normal.textColor = text;
            s.hover.textColor = text;
            s.active.textColor = text;
            s.focused.textColor = text;
            return s;
        }

        private static int Scaled(int fs, float factor) => Mathf.Max(6, Mathf.RoundToInt(fs * factor));

        // ------------------------------------------------------------------ textures

        /// <summary>4×4 texture: 1 px <paramref name="border"/> frame around <paramref name="fill"/> (9-slice border 1). Cached by name.</summary>
        private Texture2D Bordered(string name, Color fill, Color border)
        {
            if (_textures.TryGetValue(name, out Texture2D t) && t != null) return t;
            const int n = 4;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++) px[y * n + x] = x == 0 || y == 0 || x == n - 1 || y == n - 1 ? border : fill;
            }
            return Store(name, n, px);
        }

        /// <summary>2×2 single-colour texture. Cached by name.</summary>
        private Texture2D Solid(string name, Color fill)
        {
            if (_textures.TryGetValue(name, out Texture2D t) && t != null) return t;
            Color32 c = fill;
            return Store(name, 2, new[] { c, c, c, c });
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
