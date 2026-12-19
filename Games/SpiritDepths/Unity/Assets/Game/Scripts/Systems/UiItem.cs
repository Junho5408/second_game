using System;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// One thing <see cref="UiRoot"/> draws (IC-18). Layers create items in <see cref="IUiLayer.Build"/> (outside OnGUI);
    /// OnGUI only draws them. Tests find items by <see cref="Name"/> (IC-18 name table).
    /// </summary>
    public sealed class UiItem
    {
        /// <summary>IC-18 name (tests use it); null for decoration. Buttons work without a name too (W3-08: OnGUI remembers the
        /// pressed item itself), but <see cref="UiRoot.Click"/> can only reach named ones.</summary>
        public string Name;

        public UiItemKind Kind;

        /// <summary>Screen pixels, top-left origin (GUI coordinates).</summary>
        public Rect Rect;

        /// <summary>Shown text (Korean). Optional for Bar and Icon.</summary>
        public string Text;

        public bool Visible = true;

        public bool Enabled = true;

        /// <summary>Bar fill 0..1.</summary>
        public float Fill;

        /// <summary>Icon: a SpriteKeys (IC-17) id, drawn through <see cref="UiRoot.IconSource"/> when <see cref="Sprite"/> is null.</summary>
        public string SpriteKey;

        /// <summary>
        /// Icon: a picture to draw as is, instead of <see cref="SpriteKey"/> (AD-62 — pictures that differ per run, e.g. the bag's
        /// unidentified dew in its assigned colour or the charm paper with its glyph, from <c>BoardView.ItemSprite</c>). Owned by
        /// whoever made it (the SpriteBank cache): the item and <see cref="UiRoot"/> only borrow it and never destroy it.
        /// </summary>
        public Sprite Sprite;

        /// <summary>Skin style number — its meaning belongs to the <see cref="IUiSkin"/> implementation; 0 = the kind's default.</summary>
        public int Style;

        /// <summary>062 (review W-3): the skin's centred-label style number (= <c>UiStyles.Centered</c>, defined here so that Systems / Fx
        /// layers can use it without a UI reference — ARCHITECTURE §15.2).</summary>
        public const int CenteredLabelStyle = 13;

        /// <summary>Button action (run by <see cref="UiRoot.Click"/> or, after an OnGUI press, at the start of the next frame).</summary>
        public Action OnClick;

        /// <summary>Draw alpha multiplier (IC-21h, 058): 1 = as before. Multiplies <c>GUI.color</c> for the whole item.</summary>
        public float Alpha = 1f;

        /// <summary>Text colour; null = the skin's colour (as before).</summary>
        public Color32? TextColor;

        /// <summary>Text size in screen pixels; 0 = the skin's size (as before).</summary>
        public int FontPx;

        /// <summary>Label text with a 1 screen-pixel 8-way outline #1B1426 (P-13, P-22): OnGUI draws the same text 8 times offset by
        /// one pixel, then the text itself. Only Label items draw an outline.</summary>
        public bool Outline;

        /// <summary><see cref="UiRoot.HitTest"/> skips the item: clicks, hover and the wheel go to the board below (P-60 guide toast and
        /// cursor hint column, busy indicator — F-021 AC-07).</summary>
        public bool ClickThrough;

        /// <summary>062 (P-22 two-band title): a Label drawn only inside this GUI rectangle (null = not clipped). Other kinds ignore
        /// it.</summary>
        public Rect? Clip;

        /// <summary>
        /// 064 (P-62): the sound a press of this Button requests (<see cref="UiRoot.PressSound"/>): null = <c>sfx_ui_click</c>, "" = none
        /// (the action plays its own, P-64), else that catalogue id (<see cref="UiSounds"/>: slots / tabs / list rows = soft, spirit
        /// choice = select). A disabled button never sounds.
        /// </summary>
        public string Sound;

        /// <summary>
        /// 067 (P-53): the hover tooltip text (CONTENT §16.7 line, key names already filled by <c>KeyMap.Format</c>); null = none. The
        /// tooltip layer shows it after 0.50 s of the mouse over the item's rectangle (also for Icons and Panels — not for Labels, which
        /// take no hover).
        /// </summary>
        public string Tooltip;

        /// <summary>067: colour multiplied into the draw colour (an Icon's tint — the white outline sprite drawn #FFE9A8); null = none.</summary>
        public Color32? Tint;

        /// <summary>064: sets <see cref="Sound"/> and returns this item (builder style).</summary>
        public UiItem WithSound(string sfxId)
        {
            Sound = sfxId;
            return this;
        }

        /// <summary>062: a shallow copy (a faded copy of a cached item — HUD alpha, toast fades).</summary>
        public UiItem Copy() => (UiItem)MemberwiseClone();

        public override string ToString() => Kind + " " + (Name ?? "-") + " \"" + Text + "\" " + Rect;
    }
}
