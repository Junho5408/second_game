using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using Origami.Core.Economy;
using Origami.Core.Run;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The wall calendar on the east wall (C-395, CONTENT §6.7, F-013 AC-03): a 0.70 × 0.55 paper card hanging from a brass nail,
    /// tilted 2°. Red header band (0.08) with a paper-crane icon and <b>13 cells</b> (top row 1–7, bottom row 8–13). Cells 1–12 carry
    /// their number; cell 13 (the boss night) a moon icon and no number. The past days 1 … day−1 carry a red X (two strokes), today's
    /// cell a thick red frame. The quota nights 3·6·9·12 (<c>RunCalendar.Quotas</c>) get a red circle round the date and, at the bottom
    /// of the cell, a coin icon and the amount (30, 100, 260, 610 — story S2); the first <c>QuotasPaidCount</c> amounts are crossed
    /// out (a red X over the amount). Future popular books are not drawn. Shows <c>Snapshot.Day</c> and
    /// <c>Snapshot.QuotasPaidCount</c>; the texture is redrawn only when one of them changes (the frame the new day starts). Digits
    /// and icons only.
    /// </summary>
    public sealed class CalendarView : MonoBehaviour
    {
        /// <summary>Card centre (CONTENT §6.7 (3.95, 1.50, 0.0); x moved within the ±0.05 tolerance so the card hangs 1 cm off the wall).</summary>
        public static readonly Vector3 HomeCentre = new Vector3(3.99f, 1.50f, 0.0f);

        public const float Width = 0.70f, Height = 0.55f, HeaderHeight = 0.08f, TiltDegrees = 2f;

        /// <summary>Cells of the v3 calendar (12 work days + the boss night).</summary>
        public const int CellCount = RuleConstants.BossDay;

        /// <summary>Cells in the top row (1–7); the bottom row holds 8–13.</summary>
        public const int TopRowCells = 7;

        /// <summary>Texture size (pixels, same aspect as the card: 700 / 550 = 0.70 / 0.55).</summary>
        internal const int TexWidth = 700, TexHeight = 550;

        /// <summary>Date number glyph cell size in pixels (5 × 7 glyph → 25 × 35 px).</summary>
        internal const int DigitScale = 5;

        /// <summary>Quota amount glyph cell size in pixels ("610" → 68 × 28 px).</summary>
        internal const int AmountScale = 4;

        /// <summary>Thickness (px) of today's red frame and of the plain cell frame.</summary>
        internal const float TodayFrame = 9f, CellFrame = 2f;

        private const float GridX0 = 14f, GridX1 = 686f, GridY0 = 12f, GridTopGap = 10f;

        private static readonly IReadOnlyList<int> QuotaNightList = CreateQuotaNights();
        private static readonly IReadOnlyList<string> AmountList = CreateAmounts();

        private RoomKit _kit;
        private MeshRenderer _card;
        private Texture2D _tex;
        private bool _built;

        /// <summary>Day shown (1..13), 0 before the first <see cref="Show"/>.</summary>
        public int ShownDay { get; private set; }

        /// <summary>Cells with an X (= ShownDay − 1).</summary>
        public int CrossCount { get; private set; }

        /// <summary>Cell with the thick red frame (= ShownDay), 0 before the first Show.</summary>
        public int TodayCell { get; private set; }

        /// <summary>Quota amounts crossed out (= QuotasPaidCount, 0..4).</summary>
        public int PaidQuotaCount { get; private set; }

        /// <summary>The circled quota-night cells (3, 6, 9, 12 — <c>RunCalendar.Quotas</c>).</summary>
        public IReadOnlyList<int> QuotaCells => QuotaNightList;

        /// <summary>The amount numbers written in the quota cells ("30", "100", "260", "610").</summary>
        public IReadOnlyList<string> QuotaAmountTexts => AmountList;

        /// <summary>Cell 13 carries the moon icon (always true once drawn).</summary>
        public bool HasMoon { get; private set; }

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

        /// <summary>Times the texture was drawn (redraw only on a new day / a paid quota).</summary>
        internal int DrawCount { get; private set; }

        /// <summary>
        /// Shows <paramref name="day"/> (clamped to 1..13) with the first <paramref name="quotasPaid"/> quota amounts crossed out
        /// (clamped to 0..4). Redraws only when either differs from what is shown.
        /// </summary>
        public void Show(int day, int quotasPaid)
        {
            Build();
            day = Mathf.Clamp(day, 1, CellCount);
            quotasPaid = Mathf.Clamp(quotasPaid, 0, QuotaNightList.Count);
            if (day == ShownDay && quotasPaid == PaidQuotaCount && _tex != null) return;
            var old = _tex;
            _tex = Render(day, quotasPaid);
            _card.sharedMaterial.mainTexture = _tex;
            if (old != null) Destroy(old);
            ShownDay = day;
            CrossCount = day - 1;
            TodayCell = day;
            PaidQuotaCount = quotasPaid;
            HasMoon = true;
            DrawCount++;
        }

        /// <summary>Pixel rectangle of cell <paramref name="cell"/> (1..13) in the texture (x, y from the bottom-left).</summary>
        internal static Rect CellRect(int cell)
        {
            int i = Mathf.Clamp(cell, 1, CellCount) - 1;
            float top = TexHeight - HeaderPixels - GridTopGap;
            float cw = (GridX1 - GridX0) / TopRowCells, ch = (top - GridY0) / 2f;
            int row = i < TopRowCells ? 0 : 1, col = i < TopRowCells ? i : i - TopRowCells;
            float y0 = row == 0 ? GridY0 + ch : GridY0;
            return new Rect(GridX0 + col * cw, y0, cw, ch);
        }

        /// <summary>Centre (px) of the date number of a cell — the quota circle is drawn round it.</summary>
        internal static Vector2 DateCentre(int cell)
        {
            var r = CellRect(cell);
            return new Vector2(r.center.x, r.yMax - 14f - WorldGlyphs.Rows * DigitScale * 0.5f);
        }

        /// <summary>Radius (px) of the quota circle round the date.</summary>
        internal static float QuotaRingRadius => 30f;

        /// <summary>Pixel rectangle of the quota amount (digits + coin) at the bottom of a quota cell.</summary>
        internal static Rect AmountRect(int cell)
        {
            var r = CellRect(cell);
            return new Rect(r.xMin + 6f, r.yMin + 4f, r.width - 12f, 72f);
        }

        private static float HeaderPixels => Mathf.Round(HeaderHeight / Height * TexHeight);

        /// <summary>Draws the calendar of <paramref name="day"/> (1..13) with <paramref name="quotasPaid"/> paid quotas (caller owns it).</summary>
        internal static Texture2D Render(int day, int quotasPaid)
        {
            var c = new WorldCanvas(TexWidth, TexHeight, WorldPalette.Paper);
            float header = HeaderPixels;
            c.Rect(0, TexHeight - header, TexWidth, TexHeight, WorldPalette.RedInk);
            WorldGlyphs.Crane(c, TexWidth * 0.5, TexHeight - header * 0.5, header * 0.4, WorldPalette.Paper);
            c.Frame(0, 0, TexWidth, TexHeight, 2, WorldPalette.InkFaint);

            for (int cell = 1; cell <= CellCount; cell++)
            {
                var r = CellRect(cell);
                c.Frame(r.xMin, r.yMin, r.xMax, r.yMax, CellFrame, WorldPalette.InkFaint);
                var date = DateCentre(cell);
                if (cell < CellCount)
                {
                    WorldGlyphs.DrawCentred(c, cell.ToString(CultureInfo.InvariantCulture), date.x, date.y, DigitScale, WorldPalette.Ink);
                }
                else
                {
                    WorldGlyphs.Moon(c, r.center.x, r.center.y + 20, 26, WorldPalette.Ink);
                }

                int quota = QuotaIndex(cell);
                if (quota >= 0)
                {
                    c.Ring(date.x, date.y, QuotaRingRadius, 5, WorldPalette.RedInk);
                    var a = AmountRect(cell);
                    string amount = AmountList[quota];
                    WorldGlyphs.Coin(c, a.center.x, a.yMax - 14, 10);
                    WorldGlyphs.DrawCentred(c, amount, a.center.x, a.yMin + 16, AmountScale, WorldPalette.Ink);
                    if (quota < quotasPaid)
                    {
                        // A paid quota: a red X over the amount (two strokes).
                        c.Line(a.xMin + 4, a.yMin + 2, a.xMax - 4, a.yMax - 2, 6, WorldPalette.RedInk);
                        c.Line(a.xMin + 4, a.yMax - 2, a.xMax - 4, a.yMin + 2, 6, WorldPalette.RedInk);
                    }
                }

                if (cell < day)
                {
                    // X of a past day: two strokes through the cell centre.
                    float cx = r.center.x, cy = r.center.y;
                    float hx = r.width * 0.32f, hy = Mathf.Min(r.height * 0.18f, hx * 1.4f);
                    c.Line(cx - hx, cy - hy, cx + hx, cy + hy, 8, WorldPalette.RedInk);
                    c.Line(cx - hx, cy + hy, cx + hx, cy - hy, 8, WorldPalette.RedInk);
                }
                else if (cell == day)
                {
                    c.Frame(r.xMin + 1, r.yMin + 1, r.xMax - 1, r.yMax - 1, TodayFrame, WorldPalette.RedInk);
                }
            }
            return c.ToTexture("Calendar" + day + "_" + quotasPaid);
        }

        /// <summary>Index (0..3) of the quota whose night is <paramref name="cell"/>, else −1.</summary>
        internal static int QuotaIndex(int cell)
        {
            for (int i = 0; i < QuotaNightList.Count; i++)
                if (QuotaNightList[i] == cell) return i;
            return -1;
        }

        private static IReadOnlyList<int> CreateQuotaNights()
        {
            var list = new List<int>();
            foreach (var q in RunCalendar.Quotas) list.Add(q.Night);
            return new ReadOnlyCollection<int>(list);
        }

        private static IReadOnlyList<string> CreateAmounts()
        {
            var list = new List<string>();
            foreach (var q in RunCalendar.Quotas) list.Add(q.Amount.ToString(CultureInfo.InvariantCulture));
            return new ReadOnlyCollection<string>(list);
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
