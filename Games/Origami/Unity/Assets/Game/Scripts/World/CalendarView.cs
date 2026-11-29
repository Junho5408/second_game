using Origami.Core.Economy;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The wall calendar on the east wall (C-195, CONTENT §6.7, F-013 AC-03): a 0.70 × 0.55 paper card hanging from a brass nail,
    /// tilted 2°. Red header band (0.08) with a paper-crane icon, seven cells (top row 1–4, bottom row 5–7) with their numbers;
    /// the past days 1 … day−1 carry a red X (two strokes), today a red circle, and day 7 a small star in its corner. Future
    /// popular models are not drawn. Shows <c>Snapshot.Day</c>; the texture is redrawn only when the day changes (the frame the new
    /// day starts). Digits and icons only.
    /// </summary>
    public sealed class CalendarView : MonoBehaviour
    {
        /// <summary>Card centre (CONTENT §6.7 (3.95, 1.50, 0.0); x moved within the ±0.05 tolerance so the card hangs 1 cm off the wall).</summary>
        public static readonly Vector3 HomeCentre = new Vector3(3.99f, 1.50f, 0.0f);

        public const float Width = 0.70f, Height = 0.55f, HeaderHeight = 0.08f, TiltDegrees = 2f;

        /// <summary>Texture size (pixels, same aspect as the card).</summary>
        internal const int TexWidth = 448, TexHeight = 352;

        /// <summary>Cell number glyph cell size in pixels (5 × 7 glyph → 30 × 42 px; review 029 W-4, was 4).</summary>
        internal const int DigitScale = 6;

        private const float GridX0 = 14f, GridX1 = 434f, GridY0 = 12f, GridTopGap = 10f;

        private RoomKit _kit;
        private MeshRenderer _card;
        private Texture2D _tex;
        private bool _built;

        /// <summary>Day shown (1..7), 0 before the first <see cref="Show"/>.</summary>
        public int ShownDay { get; private set; }

        /// <summary>Cells with an X (= ShownDay − 1).</summary>
        public int CrossCount { get; private set; }

        /// <summary>Cell with the circle (= ShownDay), 0 before the first Show.</summary>
        public int CircledCell { get; private set; }

        /// <summary>The day-7 cell carries the star icon (always true once drawn).</summary>
        public bool HasStar { get; private set; }

        /// <summary>World centre of the card.</summary>
        public Vector3 Center
        {
            get
            {
                Build();
                return transform.position;
            }
        }

        /// <summary>The current calendar texture (tests read its pixels); null before the first Show.</summary>
        internal Texture2D Texture => _tex;

        /// <summary>Times the texture was drawn (redraw only on a new day).</summary>
        internal int DrawCount { get; private set; }

        /// <summary>Shows <paramref name="day"/> (clamped to 1..7). Redraws only when it differs from <see cref="ShownDay"/>.</summary>
        public void Show(int day)
        {
            Build();
            day = Mathf.Clamp(day, 1, RuleConstants.TotalDays);
            if (day == ShownDay && _tex != null) return;
            var old = _tex;
            _tex = Render(day);
            _card.sharedMaterial.mainTexture = _tex;
            if (old != null) Destroy(old);
            ShownDay = day;
            CrossCount = day - 1;
            CircledCell = day;
            HasStar = true;
            DrawCount++;
        }

        /// <summary>Pixel rectangle of cell <paramref name="cell"/> (1..7) in the texture (x, y from the bottom-left).</summary>
        internal static Rect CellRect(int cell)
        {
            int i = Mathf.Clamp(cell, 1, 7) - 1;
            float top = TexHeight - HeaderPixels - GridTopGap;
            float cw = (GridX1 - GridX0) / 4f, ch = (top - GridY0) / 2f;
            int row = i < 4 ? 0 : 1, col = i < 4 ? i : i - 4;
            float y0 = row == 0 ? GridY0 + ch : GridY0;
            return new Rect(GridX0 + col * cw, y0, cw, ch);
        }

        private static float HeaderPixels => Mathf.Round(HeaderHeight / Height * TexHeight);

        /// <summary>Draws the calendar of <paramref name="day"/> (1..7) into a new texture (caller owns it).</summary>
        internal static Texture2D Render(int day)
        {
            var c = new WorldCanvas(TexWidth, TexHeight, WorldPalette.Paper);
            float header = HeaderPixels;
            c.Rect(0, TexHeight - header, TexWidth, TexHeight, WorldPalette.RedInk);
            WorldGlyphs.Crane(c, TexWidth * 0.5, TexHeight - header * 0.5, header * 0.4, WorldPalette.Paper);
            c.Frame(0, 0, TexWidth, TexHeight, 2, WorldPalette.InkFaint);

            for (int cell = 1; cell <= RuleConstants.TotalDays; cell++)
            {
                var r = CellRect(cell);
                c.Frame(r.xMin, r.yMin, r.xMax, r.yMax, 2, WorldPalette.InkFaint);
                WorldGlyphs.DrawText(c, cell.ToString(System.Globalization.CultureInfo.InvariantCulture), r.xMin + 9, r.yMax - 9, DigitScale,
                    WorldPalette.Ink);
                if (cell < day)
                {
                    // X: two strokes through the cell centre.
                    c.Line(r.xMin + 18, r.yMin + 16, r.xMax - 18, r.yMax - 16, 8, WorldPalette.RedInk);
                    c.Line(r.xMin + 18, r.yMax - 16, r.xMax - 18, r.yMin + 16, 8, WorldPalette.RedInk);
                }
                else if (cell == day)
                {
                    c.Ring(r.center.x, r.center.y, Mathf.Min(r.width, r.height) * 0.37f, 7, WorldPalette.RedInk);
                }
                if (cell == RuleConstants.TotalDays) WorldGlyphs.Star(c, r.xMax - 20, r.yMax - 20, 12, WorldPalette.RedInk);
            }
            return c.ToTexture("Calendar" + day);
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _kit = new RoomKit(transform);
            transform.localPosition = HomeCentre;
            transform.localRotation = Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(0f, 0f, TiltDegrees);   // front (+z) faces −x
            var card = _kit.Card("CalendarCard", new Vector2(Width, Height), Vector3.zero, Quaternion.identity,
                WorldPalette.Grey(WorldPalette.CalendarBrightness), null, transform);
            _card = card.GetComponent<MeshRenderer>();
            // Brass nail above the header, into the wall (+z of the card is the room, so −z is the wall).
            var brass = _kit.Track(Materials.FromTemplate(MaterialTemplate.Plain, new Color(0.94f, 0.87f, 0.63f)));
            if (brass.HasProperty("_Metallic")) brass.SetFloat("_Metallic", 0.8f);
            if (brass.HasProperty(Materials.GlossinessProperty)) brass.SetFloat(Materials.GlossinessProperty, 0.55f);
            _kit.Cylinder("CalendarNail", 0.004f, 0.012f, new Vector3(0f, Height * 0.5f - 0.02f, 0.002f), brass, 0.1f,
                Quaternion.Euler(90f, 0f, 0f), transform, 8);
        }

        private void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
            _tex = null;
            _kit?.Dispose();
        }
    }
}
