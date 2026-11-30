using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using Origami.Core.Game;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// Price tags at the front of the counter (C-395, CONTENT §6.7, F-010 AC-07): one 0.07 × 0.045 folded card leaning 60° in
    /// front of each displayed piece (6 slots, slot i at x = 1.75 + 0.3 i, y 1.0, z −2.05), none for an empty slot. Top row: a coin icon
    /// and tonight's sale price <c>DisplayedPiece.Price</c> (the Core value with grade, popular book and saturation, A3-7 — the view does
    /// not recompute it): vermilion #C0301C + a 2 px underline when <c>DisplayedPiece.Popular</c>, else ink; a saturated slot
    /// (<c>CopyIndex</c> ≥ 2) draws the number and the underline at opacity 0.5 (<see cref="FadedAlpha"/>). Bottom row: 1–3 brass stars
    /// of the grade (never faded). Digits and icons only. Rebuilt when the <c>Display</c> reference or the day changes
    /// (the frame after <c>Finish</c>; after the settlement 0 tags). A new tag pops in (scale <see cref="PopFrom"/> → 1 in
    /// <see cref="PopSeconds"/>, smoothstep — the short "sale" juice, dt from <see cref="Tick"/>).
    /// </summary>
    public sealed class PriceTagsView : MonoBehaviour
    {
        /// <summary>Counter slots (CONTENT §6.1 v3: 6).</summary>
        public const int SlotCount = 6;

        /// <summary>Slot x = 1.75, 2.05, 2.35, 2.65, 2.95, 3.25 (CONTENT §6.7).</summary>
        public const float FirstSlotX = 1.75f, SlotSpacing = 0.3f, TagY = 1.0f, TagZ = -2.05f;
        public const float TagWidth = 0.07f, TagHeight = 0.045f, TagLeanDegrees = 60f;

        /// <summary>Pop-in of a new tag (not in the design docs; Scripts/World/README.md).</summary>
        public const float PopSeconds = 0.2f, PopFrom = 0.6f;

        internal const int TexWidth = 112, TexHeight = 72;

        /// <summary>Underline of a popular price (texture px): thickness and gap under the digits (ORIGAMI-034).</summary>
        internal const int UnderlineWidth = 2, UnderlineGap = 3;

        /// <summary>Alpha of the number and underline of a saturated slot (k ≥ 2): opacity 0.5 (F-010 AC-07).</summary>
        internal const byte FadedAlpha = 128;

        private static readonly IReadOnlyList<string> NoTexts = new ReadOnlyCollection<string>(new string[0]);

        private RoomKit _kit;
        private readonly GameObject[] _tags = new GameObject[SlotCount];
        private readonly MeshRenderer[] _renderers = new MeshRenderer[SlotCount];
        private readonly float[] _age = new float[SlotCount];
        private readonly int[] _keys = new int[SlotCount];
        private readonly Dictionary<int, Texture2D> _textures = new Dictionary<int, Texture2D>();
        private IReadOnlyList<DisplayedPiece> _shownDisplay;
        private int _shownDay;
        private bool _built;

        /// <summary>Tags standing (= displayed pieces, max 6).</summary>
        public int TagCount { get; private set; }

        /// <summary>Price number of each standing tag, slot order.</summary>
        public IReadOnlyList<string> Texts { get; private set; } = NoTexts;

        /// <summary>Stars (1–3) of each standing tag.</summary>
        public IReadOnlyList<int> Stars { get; private set; } = new ReadOnlyCollection<int>(new int[0]);

        /// <summary>The tag's price includes the popular ×1.5 (number drawn vermilion + underline).</summary>
        public IReadOnlyList<bool> PopularPrice { get; private set; } = new ReadOnlyCollection<bool>(new bool[0]);

        /// <summary>The tag is saturated (k ≥ 2): number and underline at opacity 0.5.</summary>
        public IReadOnlyList<bool> Faded { get; private set; } = new ReadOnlyCollection<bool>(new bool[0]);

        /// <summary>World centre of slot <paramref name="i"/>'s tag (tests), zero when out of range.</summary>
        internal Vector3 TagCentre(int i)
        {
            Build();
            return i >= 0 && i < SlotCount ? _renderers[i].transform.position : Vector3.zero;
        }

        /// <summary>The tag of slot i is drawn (active).</summary>
        internal bool TagVisible(int i) => i >= 0 && i < SlotCount && _tags[i] != null && _tags[i].activeSelf;

        /// <summary>Current pop scale of slot i (1 = settled).</summary>
        internal float TagScale(int i) => i >= 0 && i < SlotCount && _tags[i] != null ? _tags[i].transform.localScale.x : 0f;

        /// <summary>Texture of slot i's tag (tests).</summary>
        internal Texture2D TagTexture(int i) =>
            i >= 0 && i < SlotCount && _renderers[i] != null ? _renderers[i].sharedMaterial.mainTexture as Texture2D : null;

        /// <summary>Shows the display of <paramref name="snapshot"/> (null → no tags). Rebuilds only when Display or Day changed.</summary>
        public void Show(GameSnapshot snapshot)
        {
            Build();
            var display = snapshot?.Display;
            int day = snapshot != null ? snapshot.Day : 0;
            if (ReferenceEquals(display, _shownDisplay) && day == _shownDay && _shownDisplay != null) return;
            _shownDisplay = display;
            _shownDay = day;

            var texts = new List<string>();
            var stars = new List<int>();
            var popular = new List<bool>();
            var faded = new List<bool>();
            int count = display == null ? 0 : Mathf.Min(display.Count, SlotCount);
            for (int i = 0; i < SlotCount; i++)
            {
                var piece = i < count ? display[i] : null;
                if (piece == null)
                {
                    _tags[i].SetActive(false);
                    _keys[i] = -1;
                    continue;
                }
                int price = Mathf.Max(0, piece.Price);
                int star = Mathf.Clamp((int)piece.Grade, 1, 3);
                bool pop = piece.Popular;
                bool fade = piece.CopyIndex >= 2;
                int key = ((price * 4 + star) * 2 + (pop ? 1 : 0)) * 2 + (fade ? 1 : 0);
                if (!_textures.TryGetValue(key, out var tex) || tex == null)
                {
                    tex = Render(price, star, pop, fade);
                    _textures[key] = tex;
                }
                _renderers[i].sharedMaterial.mainTexture = tex;
                if (!_tags[i].activeSelf || _keys[i] != key)
                {
                    _age[i] = 0f;
                    _tags[i].transform.localScale = Vector3.one * PopFrom;
                }
                _keys[i] = key;
                _tags[i].SetActive(true);
                texts.Add(price.ToString(CultureInfo.InvariantCulture));
                stars.Add(star);
                popular.Add(pop);
                faded.Add(fade);
            }
            TagCount = texts.Count;
            Texts = new ReadOnlyCollection<string>(texts);
            Stars = new ReadOnlyCollection<int>(stars);
            PopularPrice = new ReadOnlyCollection<bool>(popular);
            Faded = new ReadOnlyCollection<bool>(faded);
        }

        /// <summary>Advances the pop-in of new tags by dt (NaN/negative → 0).</summary>
        public void Tick(float dt)
        {
            Build();
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            for (int i = 0; i < SlotCount; i++)
            {
                if (!_tags[i].activeSelf || _age[i] >= PopSeconds) continue;
                _age[i] = float.IsInfinity(dt) ? PopSeconds : Mathf.Min(PopSeconds, _age[i] + dt);
                float k = _age[i] / PopSeconds;
                k = k * k * (3f - 2f * k);
                _tags[i].transform.localScale = Vector3.one * Mathf.Lerp(PopFrom, 1f, k);
            }
        }

        /// <summary>
        /// A tag texture: coin + price (vermilion + underline when popular; number and underline at opacity 0.5 when
        /// <paramref name="faded"/>) over 1–3 brass stars (caller owns it).
        /// </summary>
        internal static Texture2D Render(int price, int stars, bool popular, bool faded = false)
        {
            var c = new WorldCanvas(TexWidth, TexHeight, WorldPalette.Paper);
            c.Frame(0, 0, TexWidth, TexHeight, 2, WorldPalette.InkFaint);
            string text = Mathf.Max(0, price).ToString(CultureInfo.InvariantCulture);
            double scale = 4;
            double w = WorldGlyphs.TextWidth(text, scale);
            double coinR = 11, gap = 6;
            double left = (TexWidth - (coinR * 2 + gap + w)) * 0.5;
            WorldGlyphs.Coin(c, left + coinR, 52, coinR);
            double textLeft = left + coinR * 2 + gap, textTop = 52 + WorldGlyphs.Rows * scale * 0.5;
            var ink = popular ? WorldPalette.PopularRed : WorldPalette.Ink;
            if (faded) ink.a = FadedAlpha;
            WorldGlyphs.DrawText(c, text, textLeft, textTop, scale, ink);
            // ORIGAMI-034 (W-8): a popular price is also underlined — 2 px PopularRed, 3 px under the digits, above the stars.
            if (popular)
            {
                double bottom = textTop - WorldGlyphs.Rows * scale;
                c.Rect(textLeft, bottom - UnderlineGap - UnderlineWidth, textLeft + w, bottom - UnderlineGap, ink);
            }
            stars = Mathf.Clamp(stars, 1, 3);
            const double spacing = 26, r = 10;
            double x0 = TexWidth * 0.5 - (stars - 1) * spacing * 0.5;
            for (int i = 0; i < stars; i++) WorldGlyphs.Star(c, x0 + i * spacing, 18, r, WorldPalette.Brass, WorldPalette.Ink);
            return c.ToTexture("PriceTag" + text + (faded ? "_k2" : ""));
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _kit = new RoomKit(transform);
            float lean = TagLeanDegrees * Mathf.Deg2Rad;
            var normal = new Vector3(0f, Mathf.Cos(lean), Mathf.Sin(lean));    // faces the room (+z) and up
            var up = new Vector3(0f, Mathf.Sin(lean), -Mathf.Cos(lean));       // leans back towards the wall
            var rot = Quaternion.LookRotation(normal, up);
            for (int i = 0; i < SlotCount; i++)
            {
                // Pivot at the bottom edge (pops in from the counter), card centre above it.
                var pivot = new GameObject("PriceTag" + (i + 1));
                pivot.transform.SetParent(transform, false);
                pivot.transform.localPosition = new Vector3(FirstSlotX + SlotSpacing * i, TagY + 0.001f, TagZ);
                var card = _kit.Card("PriceTagCard" + (i + 1), new Vector2(TagWidth, TagHeight), up * (TagHeight * 0.5f), rot,
                    WorldPalette.Grey(WorldPalette.TagBrightness), null, pivot.transform);
                _renderers[i] = card.GetComponent<MeshRenderer>();
                _keys[i] = -1;
                _age[i] = PopSeconds;
                pivot.SetActive(false);
                _tags[i] = pivot;
            }
        }

        private void OnDestroy()
        {
            foreach (var t in _textures.Values)
                if (t != null) Destroy(t);
            _textures.Clear();
            _kit?.Dispose();
        }
    }
}
