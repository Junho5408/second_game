using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// The game's only <c>OnGUI</c> (AD-11, IC-18). Layers build an item model in <see cref="Refresh"/> (outside OnGUI);
    /// OnGUI only draws <see cref="Items"/> in layer order (no GUILayout). Tests use the model (<see cref="Find"/>,
    /// <see cref="Click"/>) — batch-mode editors never call OnGUI.
    /// <para>Buttons (W3-08): an OnGUI press only remembers the pressed <see cref="UiItem"/> (<see cref="Press"/>); the next
    /// <c>GameApp.ProcessFrame</c> runs it first thing (<see cref="RunPendingPress"/>), so OnGUI never changes the model and a real
    /// click takes the same path as <see cref="Click"/>. The press is matched by reference, or — when the layer rebuilt its items —
    /// by name, kind, rectangle and text, so unnamed buttons work too.</para>
    /// <para>Font size (067, P-52): <see cref="FontSize"/> = the body size <c>UiZoom.FontPx(Body, U)</c> = 8 up × <see cref="Zoom"/>;
    /// the skin derives U from it (FontSize / 8) and gives every style its fixed up size (body 8, small 7, title 10, banner 16). The old
    /// fractional scale (1280×720 reference) is gone (IC-21a).</para>
    /// </summary>
    public sealed class UiRoot : MonoBehaviour
    {
        /// <summary>The size the dynamic OS font is created with (glyphs are rendered at each style's own size).</summary>
        private const int FontCreateSize = 16;

        private readonly List<IUiLayer> _layers = new List<IUiLayer>();
        private List<UiItem> _items = new List<UiItem>();
        private IReadOnlyList<UiItem> _itemsView;
        private readonly HashSet<string> _warnedNames = new HashSet<string>(StringComparer.Ordinal);
        private IUiSkin _skin;
        private bool _skinWarned;
        private Vector2Int? _screenSize;
        private UiItem _pressed;
        private Font _font;
        private bool _fontTried;
        private GUIStyle _box, _label, _button;
        private int _builtinSize = -1;
        private readonly Dictionary<StyleKey, GUIStyle> _ownStyles = new Dictionary<StyleKey, GUIStyle>();

        /// <summary>Number of OnGUI repaint passes that drew items (0 in batch-mode editors — tests must not rely on it).</summary>
        public int OnGuiPasses { get; private set; }

        public IReadOnlyList<UiItem> Items => _itemsView ?? (_itemsView = _items.AsReadOnly());

        /// <summary>
        /// The skin (AD-32). null → OnGUI uses the built-in GUI.skin box (Panel, Bar background), label and button styles with
        /// <see cref="Font"/> and <see cref="FontSize"/>. Replacing a skin calls the old one's <see cref="IUiSkin.Release"/>.
        /// </summary>
        public IUiSkin Skin
        {
            get => _skin;
            set
            {
                if (_skin != null && !ReferenceEquals(_skin, value)) _skin.Release();
                _skin = value;
            }
        }

        /// <summary>Default (Screen.width, Screen.height); tests may set a size (setting (0, 0) or less returns to the default).</summary>
        public Vector2Int ScreenSize
        {
            get => _screenSize ?? new Vector2Int(Screen.width, Screen.height);
            set => _screenSize = value.x > 0 && value.y > 0 ? value : (Vector2Int?)null;
        }

        /// <summary>The Korean OS font (KoreanFont), created on first use; null when none is available (default font).</summary>
        public Font Font
        {
            get
            {
                if (!_fontTried)
                {
                    _fontTried = true;
                    _font = KoreanFont.TryCreate(FontCreateSize);
                }
                return _font != null ? _font : null;
            }
        }

        /// <summary>The integer UI zoom U for the current <see cref="ScreenSize"/> (IC-21h, <see cref="UiZoom.U"/>).</summary>
        public int Zoom
        {
            get
            {
                Vector2Int s = ScreenSize;
                return UiZoom.U(s.x, s.y);
            }
        }

        /// <summary>The outline colour of <see cref="UiItem.Outline"/> (#1B1426, PRESENTATION §1.3).</summary>
        public static readonly Color32 OutlineColor = new Color32(0x1B, 0x14, 0x26, 0xFF);

        private static readonly Vector2[] s_outline =
        {
            new Vector2(-1f, -1f), new Vector2(0f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 0f),
            new Vector2(1f, 0f), new Vector2(-1f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f),
        };

        /// <summary>The 8 one-pixel offsets OnGUI draws an outlined label at before the label itself.</summary>
        public static IReadOnlyList<Vector2> OutlineOffsets => s_outline;

        /// <summary>GUI colour an item is drawn with: <paramref name="guiColor"/> with its alpha × clamp01(<see cref="UiItem.Alpha"/>).
        /// Alpha 1 → <paramref name="guiColor"/> unchanged.</summary>
        public static Color TintOf(UiItem item, Color guiColor)
        {
            if (item == null) return guiColor;
            Color c = guiColor;
            if (item.Tint.HasValue)
            {
                Color t = item.Tint.Value;
                c = new Color(c.r * t.r, c.g * t.g, c.b * t.b, c.a * t.a);
            }
            if (item.Alpha >= 1f) return c;
            return new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(item.Alpha));
        }

        /// <summary>Text size an item is drawn with: <see cref="UiItem.FontPx"/> when &gt; 0, else <paramref name="skinPx"/>.</summary>
        public static int FontPxOf(UiItem item, int skinPx) => item != null && item.FontPx > 0 ? item.FontPx : skinPx;

        /// <summary>Whether OnGUI draws the 8-way outline for the item (an outlined Label with text).</summary>
        public static bool DrawsOutline(UiItem item) =>
            item != null && item.Outline && item.Kind == UiItemKind.Label && !string.IsNullOrEmpty(item.Text);

        /// <summary>Whether the item needs its own style (a text colour or size of its own); false = the skin/built-in style as before.</summary>
        public static bool NeedsOwnStyle(UiItem item) => item != null && (item.TextColor.HasValue || item.FontPx > 0);

        /// <summary>P-52 body text size for the current <see cref="ScreenSize"/>: 8 up × <see cref="Zoom"/> (the skin's base size).</summary>
        public int FontSize => UiZoom.FontPx(UiFont.Body, Zoom);

        /// <summary>Sprite for an Icon item's SpriteKey (set by GameApp to SpriteBank.Get); null → keyed icons are not drawn.</summary>
        public Func<string, Sprite> IconSource { get; set; }

        /// <summary>
        /// The picture an Icon item is drawn with (AD-62): its own <see cref="UiItem.Sprite"/> when there is one (a live object —
        /// the <c>!=</c> comparison sees Unity's fake null of a destroyed sprite), else <see cref="IconSource"/>(SpriteKey), not
        /// called when the source or the key is null. Item null → null. Always a real null when there is no picture. OnGUI's icon
        /// drawing uses only this (batch mode has no OnGUI, so tests check it here).
        /// </summary>
        public Sprite IconOf(UiItem item)
        {
            if (item == null) return null;
            if (item.Sprite != null) return item.Sprite;
            Func<string, Sprite> source = IconSource;
            if (source == null || item.SpriteKey == null) return null;
            Sprite s = source(item.SpriteKey);
            return s != null ? s : null;
        }

        /// <summary>
        /// The pixel-number cache (067 F-1; set by GameApp). <see cref="Refresh"/> touches the sprites of every item it built, so the
        /// LRU cache never evicts a number that is on screen. null → nothing is touched.
        /// </summary>
        public PixelTextCache PixelText { get; set; }

        /// <summary>Adds a layer (stable by <see cref="IUiLayer.Order"/>). Null → ArgumentNullException; twice → ignored.</summary>
        public void Register(IUiLayer layer)
        {
            if (layer == null) throw new ArgumentNullException(nameof(layer));
            if (_layers.Contains(layer)) return;
            int at = _layers.Count;
            while (at > 0 && _layers[at - 1].Order > layer.Order) at--;
            _layers.Insert(at, layer);
        }

        public void Unregister(IUiLayer layer) => _layers.Remove(layer);

        public IReadOnlyList<IUiLayer> Layers => _layers.AsReadOnly();

        /// <summary>Rebuilds <see cref="Items"/> from the visible layers at <see cref="ScreenSize"/> (called at the end of
        /// GameApp.ProcessFrame, Boot, AttachHost and Click). Warns once per name when two visible buttons share a name.</summary>
        public void Refresh()
        {
            Vector2Int size = ScreenSize;
            var next = new List<UiItem>(_items.Count + 8);
            for (int i = 0; i < _layers.Count; i++)
            {
                IUiLayer layer = _layers[i];
                if (layer.Visible) layer.Build(size.x, size.y, next);
            }
            _items = next;
            _itemsView = null;
            if (PixelText != null) PixelText.Touch(next);
            WarnDuplicateButtons();
        }

        /// <summary>The visible item with that name, upper layer first; none → null.</summary>
        public UiItem Find(string name)
        {
            if (name == null) return null;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                UiItem it = _items[i];
                if (it != null && it.Visible && string.Equals(it.Name, name, StringComparison.Ordinal)) return it;
            }
            return null;
        }

        /// <summary>064 (P-62): called after a button's OnClick ran (<see cref="Click"/>, <see cref="RunPendingPress"/> — the one press
        /// path), with that button; GameApp requests its <see cref="UiItem.Sound"/>. Disabled buttons never get here.</summary>
        public Action<UiItem> PressSound { get; set; }

        /// <summary>Runs the OnClick of the visible, enabled Button with that name (upper layer first), then <see cref="Refresh"/>.
        /// No such button → false.</summary>
        public bool Click(string name)
        {
            if (name == null) return false;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                UiItem it = _items[i];
                if (it == null || !it.Visible || it.Kind != UiItemKind.Button || !string.Equals(it.Name, name, StringComparison.Ordinal)) continue;
                if (!it.Enabled) return false;
                it.OnClick?.Invoke();
                PressSound?.Invoke(it);   // 064 P-62
                ShowPressed(it.Name);   // 067 P-51
                Refresh();
                return true;
            }
            return false;
        }

        /// <summary>067 (P-51): the presentation clock the pressed look is timed with (GameApp sets it to FxTime every frame).</summary>
        public double Now { get; set; }

        /// <summary>067 (P-51): how long a button keeps its pressed look after the press (s).</summary>
        public const float PressedLookSeconds = 0.10f;

        private readonly Dictionary<string, double> _pressedUntil = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly Dictionary<GUIStyle, GUIStyle> _pressedStyles = new Dictionary<GUIStyle, GUIStyle>();

        /// <summary>067 (P-51, P-53, P-56): show the named button pressed for <paramref name="seconds"/> from <see cref="Now"/> (a press,
        /// the bound key of a toolbar button, a pickup flight arriving at the bag button). Null name → nothing.</summary>
        public void ShowPressed(string name, float seconds = PressedLookSeconds)
        {
            if (name == null) return;
            double until = Now + seconds;
            if (!_pressedUntil.TryGetValue(name, out double old) || old < until) _pressedUntil[name] = until;
        }

        /// <summary>067 (P-51 AC-04): whether a Button item is drawn with its pressed look now (the press was less than its hold time ago).</summary>
        public bool ShowsPressed(UiItem item) =>
            item != null && item.Kind == UiItemKind.Button && item.Name != null && _pressedUntil.TryGetValue(item.Name, out double until) && Now < until;

        /// <summary>Remembers a pressed button (OnGUI; tests may call it to take the same path). Runs at the next
        /// <see cref="RunPendingPress"/>. Null clears.</summary>
        public void Press(UiItem item) => _pressed = item;

        /// <summary>True while a press waits for the next frame.</summary>
        public bool HasPendingPress => _pressed != null;

        /// <summary>
        /// GameApp.ProcessFrame calls this first: if a button was pressed and it (or an item with the same name, kind, rectangle and text
        /// after a rebuild) is still a visible, enabled Button, run its OnClick and <see cref="Refresh"/>. Returns whether it ran.
        /// </summary>
        public bool RunPendingPress()
        {
            UiItem pressed = _pressed;
            _pressed = null;
            if (pressed == null) return false;
            UiItem target = null;
            for (int i = _items.Count - 1; i >= 0 && target == null; i--)
            {
                if (ReferenceEquals(_items[i], pressed)) target = pressed;
            }
            for (int i = _items.Count - 1; i >= 0 && target == null; i--)
            {
                UiItem it = _items[i];
                if (it != null && it.Kind == pressed.Kind && it.Rect == pressed.Rect &&
                    string.Equals(it.Name, pressed.Name, StringComparison.Ordinal) && string.Equals(it.Text, pressed.Text, StringComparison.Ordinal))
                    target = it;
            }
            if (target == null || !target.Visible || !target.Enabled || target.Kind != UiItemKind.Button) return false;
            target.OnClick?.Invoke();
            PressSound?.Invoke(target);   // 064 P-62
            ShowPressed(target.Name);   // 067 P-51
            Refresh();
            return true;
        }

        /// <summary>True when <paramref name="guiPoint"/> (top-left origin) is over a visible non-Label item that takes clicks (not
        /// <see cref="UiItem.ClickThrough"/>) — the board then receives no mouse cell (InputReader).</summary>
        public bool HitTest(Vector2 guiPoint)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                UiItem it = _items[i];
                if (it != null && it.Visible && !it.ClickThrough && it.Kind != UiItemKind.Label && it.Rect.Contains(guiPoint)) return true;
            }
            return false;
        }

        private void WarnDuplicateButtons()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                UiItem a = _items[i];
                if (a == null || a.Kind != UiItemKind.Button || !a.Visible || a.Name == null) continue;
                for (int j = i + 1; j < _items.Count; j++)
                {
                    UiItem b = _items[j];
                    if (b == null || b.Kind != UiItemKind.Button || !b.Visible) continue;
                    if (string.Equals(a.Name, b.Name, StringComparison.Ordinal) && _warnedNames.Add(a.Name))
                        Debug.LogWarning("[UiRoot] two visible buttons are named '" + a.Name + "' — Click(name) reaches only the upper one");
                }
            }
        }

        // ------------------------------------------------------------------ drawing

        private void OnGUI()
        {
            List<UiItem> items = _items;
            if (items.Count == 0) return;
            if (Event.current != null && Event.current.type == EventType.Repaint) OnGuiPasses++;
            int size = FontSize;
            Font font = Font;
            EnsureBuiltinStyles(font, size);
            bool oldEnabled = GUI.enabled;
            Color oldColor = GUI.color;
            for (int i = 0; i < items.Count; i++)
            {
                UiItem it = items[i];
                if (it == null || !it.Visible) continue;
                GUIStyle style = SkinStyle(it, font, size);
                string text = it.Text ?? string.Empty;
                GUI.color = TintOf(it, oldColor);
                switch (it.Kind)
                {
                    case UiItemKind.Panel:
                        GUI.Box(it.Rect, text, OwnStyle(it, style ?? _box));
                        break;
                    case UiItemKind.Label:
                        GUIStyle labelStyle = OwnStyle(it, style ?? _label);
                        if (it.Clip.HasValue)
                        {
                            Rect clip = it.Clip.Value;
                            Rect inGroup = new Rect(it.Rect.x - clip.x, it.Rect.y - clip.y, it.Rect.width, it.Rect.height);
                            GUI.BeginGroup(clip);
                            if (DrawsOutline(it)) DrawOutline(inGroup, text, labelStyle);
                            GUI.Label(inGroup, text, labelStyle);
                            GUI.EndGroup();
                        }
                        else
                        {
                            if (DrawsOutline(it)) DrawOutline(it.Rect, text, labelStyle);
                            GUI.Label(it.Rect, text, labelStyle);
                        }
                        break;
                    case UiItemKind.Button:
                        GUI.enabled = it.Enabled;
                        GUIStyle bs = OwnStyle(it, style ?? _button);
                        if (ShowsPressed(it)) bs = PressedStyle(bs);
                        if (GUI.Button(it.Rect, text, bs)) Press(it);
                        GUI.enabled = oldEnabled;
                        break;
                    case UiItemKind.Bar:
                        DrawBar(it, style);
                        break;
                    case UiItemKind.Icon:
                        DrawIcon(it);
                        break;
                }
                GUI.color = oldColor;
            }
            GUI.enabled = oldEnabled;
            GUI.color = oldColor;
        }

        /// <summary>The item's text colour/size on top of <paramref name="baseStyle"/> (cached per base style, colour and size); an item
        /// without either gets <paramref name="baseStyle"/> itself.</summary>
        private GUIStyle OwnStyle(UiItem it, GUIStyle baseStyle)
        {
            if (!NeedsOwnStyle(it) || baseStyle == null) return baseStyle;
            Color32 c = it.TextColor ?? (Color32)baseStyle.normal.textColor;
            int px = FontPxOf(it, baseStyle.fontSize);
            var key = new StyleKey(baseStyle, ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a, px);
            if (_ownStyles.TryGetValue(key, out GUIStyle cached)) return cached;
            if (_ownStyles.Count > 256) _ownStyles.Clear();
            var own = new GUIStyle(baseStyle) { fontSize = px };
            if (it.TextColor.HasValue)
            {
                Color tc = it.TextColor.Value;
                own.normal.textColor = tc;
                own.hover.textColor = tc;
                own.active.textColor = tc;
            }
            _ownStyles[key] = own;
            return own;
        }

        /// <summary>067 (P-51): the style's pressed look — normal background = its active background, content 1 up lower.</summary>
        private GUIStyle PressedStyle(GUIStyle style)
        {
            if (style == null) return null;
            if (_pressedStyles.TryGetValue(style, out GUIStyle cached)) return cached;
            if (_pressedStyles.Count > 128) _pressedStyles.Clear();
            var p = new GUIStyle(style);
            if (style.active.background != null) p.normal.background = style.active.background;
            p.contentOffset = style.contentOffset + new Vector2(0f, Zoom);
            _pressedStyles[style] = p;
            return p;
        }

        private void DrawOutline(Rect r, string text, GUIStyle style)
        {
            var key = new StyleKey(style, 0x1B1426FFu, -1);
            if (!_ownStyles.TryGetValue(key, out GUIStyle outline))
            {
                outline = new GUIStyle(style);
                outline.normal.textColor = OutlineColor;
                outline.hover.textColor = OutlineColor;
                outline.active.textColor = OutlineColor;
                _ownStyles[key] = outline;
            }
            for (int i = 0; i < s_outline.Length; i++)
            {
                GUI.Label(new Rect(r.x + s_outline[i].x, r.y + s_outline[i].y, r.width, r.height), text, outline);
            }
        }

        private readonly struct StyleKey : IEquatable<StyleKey>
        {
            private readonly GUIStyle _style;
            private readonly uint _color;
            private readonly int _px;

            public StyleKey(GUIStyle style, uint color, int px)
            {
                _style = style;
                _color = color;
                _px = px;
            }

            public bool Equals(StyleKey o) => ReferenceEquals(_style, o._style) && _color == o._color && _px == o._px;

            public override bool Equals(object obj) => obj is StyleKey o && Equals(o);

            public override int GetHashCode() => (System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_style) * 397) ^ (int)_color ^ (_px << 7);
        }

        private GUIStyle SkinStyle(UiItem it, Font font, int size)
        {
            if (_skin == null) return null;
            try
            {
                return _skin.Get(it.Kind, it.Style, font, size);
            }
            catch (Exception e)
            {
                if (!_skinWarned) Debug.LogWarning("[UiRoot] skin failed, built-in styles are used: " + e.Message);
                _skinWarned = true;
                return null;
            }
        }

        private void DrawBar(UiItem it, GUIStyle style)
        {
            GUI.Box(it.Rect, GUIContent.none, style ?? _box);
            float fill = Mathf.Clamp01(it.Fill);
            if (fill > 0f)
            {
                var inner = new Rect(it.Rect.x + 2f, it.Rect.y + 2f, Mathf.Max(0f, (it.Rect.width - 4f) * fill), Mathf.Max(0f, it.Rect.height - 4f));
                Color old = GUI.color;
                GUI.color = new Color(0.36f, 0.78f, 0.42f, old.a);
                GUI.DrawTexture(inner, Texture2D.whiteTexture);
                GUI.color = old;
            }
            if (!string.IsNullOrEmpty(it.Text)) GUI.Label(it.Rect, it.Text, _label);
        }

        private void DrawIcon(UiItem it)
        {
            Sprite s = IconOf(it);
            if (s == null || s.texture == null) return;
            Rect tr = s.textureRect;
            float w = s.texture.width, h = s.texture.height;
            GUI.DrawTextureWithTexCoords(it.Rect, s.texture, new Rect(tr.x / w, tr.y / h, tr.width / w, tr.height / h));
        }

        private void EnsureBuiltinStyles(Font font, int size)
        {
            if (_box != null && _builtinSize == size) return;
            GUISkin skin = GUI.skin;
            _box = new GUIStyle(skin.box) { font = font, fontSize = size };
            _label = new GUIStyle(skin.label) { font = font, fontSize = size };
            _button = new GUIStyle(skin.button) { font = font, fontSize = size };
            _builtinSize = size;
        }

        private void OnDestroy()
        {
            if (_skin != null) _skin.Release();
            _skin = null;
            if (_font != null) Destroy(_font);
            _font = null;
        }
    }
}
