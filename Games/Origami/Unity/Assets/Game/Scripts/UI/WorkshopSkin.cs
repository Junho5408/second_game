using UnityEngine;

namespace Origami.Runtime.UI
{
    /// <summary>
    /// The code-built IMGUI skin of the workshop (C-194, plan D6, CONTENT §6.5 palette): walnut panels <c>#2E170A</c> at 92 % with
    /// a 1 px brass border <c>#EFDDA1</c>, off-white text <c>#E9E7E1</c>, gold titles <c>#F9CA20</c>, paper panels <c>#E9E2D0</c> with
    /// ink text for the book pages, and the Korean OS font (<see cref="KoreanFont.Get"/>, null → the default font). Built without
    /// <c>GUI.skin</c> (so it can be made and tested outside OnGUI); textures are generated (readable, 4 × 4, 9-slice border 1).
    /// One shared instance per domain (<see cref="Get"/>); rebuilt if it was destroyed. <c>OrigamiGui</c> and <c>BookPanel</c> use
    /// its styles; IMGUI draws after PPv2 so no bloom or grading touches it (intended).
    /// </summary>
    internal static class WorkshopSkin
    {
        public static readonly Color Walnut = new Color(0x2E / 255f, 0x17 / 255f, 0x0A / 255f, 0.92f);
        public static readonly Color WalnutHover = new Color(0x57 / 255f, 0x35 / 255f, 0x1C / 255f, 0.95f);
        public static readonly Color WalnutActive = new Color(0x1C / 255f, 0x0E / 255f, 0x06 / 255f, 0.95f);
        public static readonly Color Brass = new Color(0xEF / 255f, 0xDD / 255f, 0xA1 / 255f, 1f);
        public static readonly Color Text = new Color(0xE9 / 255f, 0xE7 / 255f, 0xE1 / 255f, 1f);
        public static readonly Color Gold = new Color(0xF9 / 255f, 0xCA / 255f, 0x20 / 255f, 1f);
        public static readonly Color PaperPanel = new Color(0xE9 / 255f, 0xE2 / 255f, 0xD0 / 255f, 1f);
        public static readonly Color Ink = new Color(0x2E / 255f, 0x17 / 255f, 0x0A / 255f, 1f);
        public static readonly Color DisabledText = new Color(0xE9 / 255f, 0xE7 / 255f, 0xE1 / 255f, 0.4f);

        public const int FontSize = 20, ButtonFontSize = 18, TitleFontSize = 26;

        /// <summary>Name of the extra style for panel titles (gold, bold).</summary>
        public const string TitleStyle = "OrigamiTitle", PaperStyle = "OrigamiPaper";

        private static GUISkin s_skin;
        private static GUIStyle s_title, s_paperStyle;
        private static Texture2D s_panel, s_hover, s_active, s_paper;

        /// <summary>Panel title style (gold, bold) — also in <c>customStyles</c> as <see cref="TitleStyle"/>.</summary>
        public static GUIStyle Title
        {
            get
            {
                Get();
                return s_title;
            }
        }

        /// <summary>Paper panel style (#E9E2D0, ink text) — also in <c>customStyles</c> as <see cref="PaperStyle"/>.</summary>
        public static GUIStyle Paper
        {
            get
            {
                Get();
                return s_paperStyle;
            }
        }

        /// <summary>The shared skin (created on first use).</summary>
        public static GUISkin Get()
        {
            if (s_skin != null && s_panel != null) return s_skin;
            s_skin = Create();
            return s_skin;
        }

        /// <summary>Texture of the walnut panel (tests read its pixels).</summary>
        internal static Texture2D PanelTexture
        {
            get
            {
                Get();
                return s_panel;
            }
        }

        private static GUISkin Create()
        {
            s_panel = Bordered("WalnutPanel", Walnut, Brass);
            s_hover = Bordered("WalnutHover", WalnutHover, Brass);
            s_active = Bordered("WalnutActive", WalnutActive, Gold);
            s_paper = Bordered("PaperPanel", PaperPanel, Brass);

            var skin = ScriptableObject.CreateInstance<GUISkin>();
            skin.name = "OrigamiWorkshopSkin";
            skin.hideFlags = HideFlags.HideAndDontSave;
            var font = KoreanFont.Get(FontSize);
            if (font != null) skin.font = font;

            skin.box = Style(font, FontSize, Text, TextAnchor.UpperLeft, s_panel);
            skin.label = Style(font, FontSize, Text, TextAnchor.MiddleLeft, null);
            skin.label.wordWrap = false;
            skin.label.clipping = TextClipping.Clip;

            var button = Style(font, ButtonFontSize, Text, TextAnchor.MiddleCenter, s_panel);
            button.hover.background = s_hover;
            button.hover.textColor = Gold;
            button.active.background = s_active;
            button.active.textColor = Gold;
            button.focused.background = s_hover;
            button.focused.textColor = Text;
            button.onNormal.background = s_active;
            button.onNormal.textColor = Gold;
            button.wordWrap = true;
            skin.button = button;

            var title = Style(font, TitleFontSize, Gold, TextAnchor.MiddleLeft, null);
            title.fontStyle = FontStyle.Bold;
            title.name = TitleStyle;
            var paper = Style(font, FontSize, Ink, TextAnchor.UpperLeft, s_paper);
            paper.name = PaperStyle;
            skin.customStyles = new[] { title, paper };
            s_title = title;
            s_paperStyle = paper;
            return skin;
        }

        private static GUIStyle Style(Font font, int size, Color text, TextAnchor anchor, Texture2D background)
        {
            var s = new GUIStyle
            {
                fontSize = size,
                alignment = anchor,
                padding = new RectOffset(8, 8, 4, 4),
                border = new RectOffset(1, 1, 1, 1),
                richText = false,
            };
            if (font != null) s.font = font;
            s.normal.textColor = text;
            s.normal.background = background;
            s.hover.textColor = text;
            s.active.textColor = text;
            s.focused.textColor = text;
            return s;
        }

        /// <summary>4 × 4 texture: 1 px <paramref name="border"/> frame around <paramref name="fill"/> (9-slice border 1).</summary>
        private static Texture2D Bordered(string name, Color fill, Color border)
        {
            const int n = 4;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point,
            };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = x == 0 || y == 0 || x == n - 1 || y == n - 1 ? border : fill;
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }
    }
}
