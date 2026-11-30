using System;
using System.Collections.Generic;
using System.Globalization;
using Origami.Core.Economy;
using Origami.Core.Game;
using Origami.Core.Run;
using Origami.Core.Story;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The story props of the room (C-395 "이야기 소품", CONTENT §6.10, F-015 AC-07, ORIGAMI-052 = T11). Digits and icons only (§6.7):
    /// <list type="bullet">
    /// <item><b>Door letter</b> (−3.0, 0.005, −2.75), 0.18 × 0.12: a folded paper <c>#E9E2D0</c> with a red wax dot <c>#661710</c> on
    /// the floor in front of the door, shown once S1 is in <c>Snapshot.StoryLog</c> (from the day-1 morning on) — the sign that the
    /// door re-reads the letters.</item>
    /// <item><b>Counter receipt</b> (1.75, 1.005, −2.1), 0.10 × 0.14: on the morning after a paid quota night (<see cref="ReceiptQuota"/>,
    /// S3·S5·S7·S8) a small paper with a coin icon and the paid amount; it stays until the next settlement. The counter screen
    /// shows its sentence (<c>OrigamiGui</c>).</item>
    /// <item><b>Paper scale</b> (2.5, 1.005, −2.5), 0.05 × 0.05: one half-moon paper scale once S6 is in the story log (day 8 morning
    /// to the end of the run, also with pieces on display — it lies behind the display row).</item>
    /// <item><b>Lamp oil</b> (3.35, 1.0, −2.35), Ø 0.08 × 0.12: a small brass oil bottle on day 13 with a "100" price card in front of
    /// it until the oil is bought (<c>Snapshot.LampOil</c>; the bottle stays for the boss night).</item>
    /// </list>
    /// Reads only the snapshot (no command, no Gameplay). <see cref="Show"/> applies a change only when one of the shown values changed
    /// (the receipt texture only for a new amount). The flat cards face up with their top toward the south wall (read from the room);
    /// numbers are unlit cards like the price tags (<see cref="WorldPalette.TagBrightness"/>), the paper and brass are lit.
    /// </summary>
    public sealed class StoryPropsView : MonoBehaviour
    {
        /// <summary>Door letter: centre (floor) and size (x × z), thickness.</summary>
        public static readonly Vector3 LetterCentre = new Vector3(-3.0f, 0.005f, -2.75f);

        public static readonly Vector2 LetterSize = new Vector2(0.18f, 0.12f);
        public const float LetterThickness = 0.004f, SealRadius = 0.014f;

        /// <summary>Counter receipt: centre (on the counter top, in front of display slot 1) and size (x × z).</summary>
        public static readonly Vector3 ReceiptCentre = new Vector3(1.75f, 1.005f, -2.1f);

        public static readonly Vector2 ReceiptSize = new Vector2(0.10f, 0.14f);

        /// <summary>Paper scale (S6): centre (counter top, behind the display row) and size.</summary>
        public static readonly Vector3 ScaleCentre = new Vector3(2.5f, 1.005f, -2.5f);

        public const float ScaleSize = 0.05f;

        /// <summary>Lamp oil bottle: bottom centre (counter top, right end), diameter, total height; the price card in front of it.</summary>
        public static readonly Vector3 OilBottom = new Vector3(3.35f, 1.0f, -2.35f);

        public const float OilDiameter = 0.08f, OilHeight = 0.12f, OilNeckHeight = 0.03f;
        public static readonly Vector2 OilCardSize = new Vector2(0.06f, 0.035f);

        internal const int ReceiptTexWidth = 100, ReceiptTexHeight = 140, ScaleTexSize = 64, OilCardTexWidth = 96, OilCardTexHeight = 56;

        /// <summary>Flat card: front up, texture top toward −z (the south wall), so it reads from the room side.</summary>
        internal static readonly Quaternion FlatUp = Quaternion.LookRotation(Vector3.up, Vector3.back);

        private static readonly Color LetterPaper = new Color(0xE9 / 255f, 0xE2 / 255f, 0xD0 / 255f);
        private static readonly Color LetterFold = new Color(0xBF / 255f, 0xB9 / 255f, 0xAA / 255f);
        private static readonly Color SealRed = new Color(0x66 / 255f, 0x17 / 255f, 0x10 / 255f);
        private static readonly Color OilBrass = new Color(0xB8 / 255f, 0x8A / 255f, 0x3C / 255f);

        private RoomKit _kit;
        private GameObject _letter, _receipt, _scale, _oil, _oilCard;
        private MeshRenderer _receiptCard;
        private Texture2D _receiptTex;
        private bool _built, _shownOnce;
        private int _receiptShown = -1;

        /// <summary>The door letter is shown (S1 fired).</summary>
        public bool LetterVisible { get; private set; }

        /// <summary>The counter receipt is shown (the morning after a paid quota night).</summary>
        public bool ReceiptVisible { get; private set; }

        /// <summary>Amount on the receipt (the paid quota), 0 when no receipt.</summary>
        public int ReceiptAmount { get; private set; }

        /// <summary>Digits on the receipt card ("" when no receipt).</summary>
        public string ReceiptText => ReceiptVisible ? ReceiptAmount.ToString(CultureInfo.InvariantCulture) : "";

        /// <summary>The paper scale is shown (S6 fired).</summary>
        public bool ScaleVisible { get; private set; }

        /// <summary>The lamp-oil bottle is shown (day 13).</summary>
        public bool OilVisible { get; private set; }

        /// <summary>The "100" price card in front of the bottle is shown (day 13, oil not bought yet).</summary>
        public bool OilPriceVisible { get; private set; }

        /// <summary>Digits on the oil price card (<see cref="RuleConstants.LampOilPrice"/>).</summary>
        public static string OilPriceText => RuleConstants.LampOilPrice.ToString(CultureInfo.InvariantCulture);

        /// <summary>Times a visibility or the receipt amount was applied (tests: unchanged snapshots do nothing).</summary>
        internal int ApplyCount { get; private set; }

        /// <summary>The receipt texture (tests).</summary>
        internal Texture2D ReceiptTexture => _receiptTex;

        /// <summary>World centre of a part: "letter", "receipt", "scale", "oil" (bottle bottom centre), "oilCard"; zero for others.</summary>
        internal Vector3 PartPosition(string part)
        {
            Build();
            GameObject go = Part(part);
            return go != null ? go.transform.position : Vector3.zero;
        }

        /// <summary>Every renderer of a part is active in the hierarchy (tests).</summary>
        internal bool PartShown(string part)
        {
            Build();
            var go = Part(part);
            return go != null && go.activeInHierarchy;
        }

        private GameObject Part(string part)
        {
            switch (part)
            {
                case "letter": return _letter;
                case "receipt": return _receipt;
                case "scale": return _scale;
                case "oil": return _oil;
                case "oilCard": return _oilCard;
                default: return null;
            }
        }

        /// <summary>
        /// The quota paid on the night before <paramref name="s"/>'s day (the receipt of that morning), or null: day − 1 is a quota night
        /// (<c>RunCalendar.QuotaOn</c>) and <c>QuotasPaidCount</c> ≥ its number. Null snapshot / day 1 → null.
        /// </summary>
        public static QuotaInfo ReceiptQuota(GameSnapshot s)
        {
            if (s == null || s.Day <= 1 || s.Day > RuleConstants.BossDay) return null;
            var q = RunCalendar.QuotaOn(s.Day - 1);
            return q != null && s.QuotasPaidCount >= q.Number ? q : null;
        }

        /// <summary>The receipt beat (S3·S5·S7·S8) of <see cref="ReceiptQuota"/>, or null when there is no receipt this morning.</summary>
        public static string ReceiptBeatId(GameSnapshot s)
        {
            var q = ReceiptQuota(s);
            if (q == null) return null;
            foreach (var b in StoryCatalog.Beats)
                if (b.Trigger == StoryTriggerKind.QuotaPaid && b.TriggerNumber == q.Number) return b.Id;
            return null;
        }

        /// <summary>Shows <paramref name="s"/> (null → nothing shown). Cheap when nothing changed.</summary>
        public void Show(GameSnapshot s)
        {
            Build();
            bool letter = s != null && Contains(s.StoryLog, StoryBeatIds.S1);
            bool scale = s != null && Contains(s.StoryLog, StoryBeatIds.S6);
            var quota = ReceiptQuota(s);
            int amount = quota != null ? quota.Amount : 0;
            bool oil = s != null && s.Day == RuleConstants.BossDay;
            bool oilPrice = oil && !s.LampOil;
            if (_shownOnce && letter == LetterVisible && scale == ScaleVisible && amount == ReceiptAmount && oil == OilVisible &&
                oilPrice == OilPriceVisible)
                return;
            _shownOnce = true;
            LetterVisible = letter;
            ScaleVisible = scale;
            ReceiptVisible = amount > 0;
            ReceiptAmount = amount;
            OilVisible = oil;
            OilPriceVisible = oilPrice;
            if (amount > 0 && amount != _receiptShown)
            {
                var old = _receiptTex;
                _receiptTex = RenderReceipt(amount);
                _receiptCard.sharedMaterial.mainTexture = _receiptTex;
                if (old != null) Destroy(old);
                _receiptShown = amount;
            }
            _letter.SetActive(letter);
            _scale.SetActive(scale);
            _receipt.SetActive(ReceiptVisible);
            _oil.SetActive(oil);
            _oilCard.SetActive(oilPrice);
            ApplyCount++;
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            if (ids == null) return false;
            for (int i = 0; i < ids.Count; i++)
                if (string.Equals(ids[i], id, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>The receipt: paper, faint frame and two rule lines, a coin icon on top and the amount in ink below (caller owns it).</summary>
        internal static Texture2D RenderReceipt(int amount)
        {
            var c = new WorldCanvas(ReceiptTexWidth, ReceiptTexHeight, WorldPalette.Paper);
            c.Frame(0, 0, ReceiptTexWidth, ReceiptTexHeight, 2, WorldPalette.InkFaint);
            c.Rect(12, 30, ReceiptTexWidth - 12, 32, WorldPalette.InkFaint);
            c.Rect(12, 22, ReceiptTexWidth - 12, 24, WorldPalette.InkFaint);
            WorldGlyphs.Coin(c, ReceiptTexWidth * 0.5, ReceiptTexHeight - 34, 20);
            string text = amount.ToString(CultureInfo.InvariantCulture);
            double scale = Math.Min(5.0, (ReceiptTexWidth - 16) / Math.Max(1.0, WorldGlyphs.TextWidth(text, 1.0)));
            WorldGlyphs.DrawCentred(c, text, ReceiptTexWidth * 0.5, 58, scale, WorldPalette.Ink);
            return c.ToTexture("Receipt" + text);
        }

        /// <summary>One paper scale: a half-moon (flat edge toward the room) with a faint fold line, on a transparent card.</summary>
        internal static Texture2D RenderScale()
        {
            var c = new WorldCanvas(ScaleTexSize, ScaleTexSize, WorldPalette.Clear);
            var pts = new List<Vector2>(26);
            const int n = 24;
            double cx = ScaleTexSize * 0.5, cy = ScaleTexSize * 0.3, r = ScaleTexSize * 0.46;
            for (int i = 0; i <= n; i++)
            {
                double a = Math.PI * i / n;
                pts.Add(new Vector2((float)(cx + r * Math.Cos(a)), (float)(cy + r * Math.Sin(a))));
            }
            c.Polygon(pts, WorldPalette.Paper);
            c.Line(cx, cy + 2, cx, cy + r * 0.85, 1.5, WorldPalette.InkFaint);
            return c.ToTexture("PaperScale");
        }

        /// <summary>The oil price card: paper with the digits "100" in ink.</summary>
        internal static Texture2D RenderOilCard()
        {
            var c = new WorldCanvas(OilCardTexWidth, OilCardTexHeight, WorldPalette.Paper);
            c.Frame(0, 0, OilCardTexWidth, OilCardTexHeight, 2, WorldPalette.InkFaint);
            WorldGlyphs.DrawCentred(c, OilPriceText, OilCardTexWidth * 0.5, OilCardTexHeight * 0.5, 5, WorldPalette.Ink);
            return c.ToTexture("OilPrice");
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _kit = new RoomKit(transform);

            // Door letter: a lit paper slab and the wax dot on top.
            _letter = new GameObject("StoryLetter");
            // The container sits at LetterCentre (PartPosition("letter") = its world centre); parts are local to it.
            _letter.transform.SetParent(transform, false);
            _letter.transform.localPosition = LetterCentre;
            var paper = _kit.Lit(LetterPaper);
            NoShadow(_kit.Box("StoryLetterPaper", new Vector3(LetterSize.x, LetterThickness, LetterSize.y), Vector3.zero, paper, 1f,
                _letter.transform));
            NoShadow(_kit.Box("StoryLetterFold", new Vector3(LetterSize.x * 0.96f, 0.001f, 0.004f),
                new Vector3(0f, LetterThickness * 0.5f + 0.0005f, -LetterSize.y * 0.12f), _kit.Lit(LetterFold), 1f,
                _letter.transform));
            NoShadow(_kit.Cylinder("StoryLetterSeal", SealRadius, 0.002f, new Vector3(0f, LetterThickness * 0.5f, 0f),
                _kit.Lit(SealRed), 0.3f, null, _letter.transform, 16));

            // Counter receipt: an unlit number card lying on the counter.
            _receipt = _kit.Card("StoryReceipt", ReceiptSize, ReceiptCentre, FlatUp, WorldPalette.Grey(WorldPalette.TagBrightness), null,
                transform);
            _receiptCard = _receipt.GetComponent<MeshRenderer>();

            // Paper scale.
            _scale = _kit.Card("StoryScale", new Vector2(ScaleSize, ScaleSize), ScaleCentre, FlatUp,
                WorldPalette.Grey(WorldPalette.TagBrightness), _kit.Track(RenderScale()), transform);

            // Lamp oil: brass body + neck, and the upright "100" card in front (toward the room, +z).
            _oil = new GameObject("StoryOil");
            _oil.transform.SetParent(transform, false);
            _oil.transform.localPosition = OilBottom;
            var brass = _kit.Lit(OilBrass);
            if (brass.HasProperty(Materials.GlossinessProperty)) brass.SetFloat(Materials.GlossinessProperty, 0.6f);
            float bodyH = OilHeight - OilNeckHeight;
            _kit.Cylinder("StoryOilBottle", OilDiameter * 0.5f, bodyH, Vector3.zero, brass, 0.3f, null, _oil.transform, 20);
            _kit.Cylinder("StoryOilNeck", OilDiameter * 0.18f, OilNeckHeight, new Vector3(0f, bodyH, 0f), brass, 0.3f, null, _oil.transform, 12);
            _oilCard = _kit.Card("StoryOilPrice", OilCardSize,
                new Vector3(OilBottom.x, OilBottom.y + OilCardSize.y * 0.5f + 0.002f, OilBottom.z + OilDiameter * 0.5f + 0.012f), Quaternion.identity,
                WorldPalette.Grey(WorldPalette.TagBrightness), _kit.Track(RenderOilCard()), transform);

            _letter.SetActive(false);
            _receipt.SetActive(false);
            _scale.SetActive(false);
            _oil.SetActive(false);
            _oilCard.SetActive(false);
        }

        private static void NoShadow(GameObject go)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void OnDestroy()
        {
            if (_receiptTex != null) Destroy(_receiptTex);
            _receiptTex = null;
            _kit?.Dispose();
        }
    }
}
