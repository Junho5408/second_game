using System;
using System.Globalization;
using Origami.Core.Book;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Runtime.Book;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The chalk drawing on the chalkboard over the counter (C-195, CONTENT §6.7, F-011 AC-07): today's popular model's finished
    /// silhouette — the same picture as the book cover (<c>BookPages.Get(CoverPage(id), no pages).Cover</c> →
    /// <c>DiagramRaster.RenderShape(…, grey: false, 256)</c>) turned into chalk (outline strokes opaque, the paper area as a light
    /// chalk shading) — and "×1.5" on its right (built from <c>RuleConstants.PopularPct</c>). No letters. Drawn whether or not the
    /// player owns the model; redrawn only when the popular model changes (the frame the new day starts). The board itself is
    /// <c>WorkshopView</c>'s (front face z = −2.98); this card sits 2 mm in front of it, unlit chalk with alpha.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        /// <summary>Board front face z (= <c>WorkshopView.ChalkboardFaceZ</c>), board centre and the drawing card size.</summary>
        public const float BoardFaceZ = -2.98f;

        public static readonly Vector3 BoardCentre = new Vector3(2.5f, 1.65f, -2.97f);
        public static readonly Vector2 DrawingSize = new Vector2(0.74f, 0.49f);

        internal const int TexWidth = 384, TexHeight = 256, SilhouetteSize = 256;
        private const int ShapeBox = 220, ShapeLeft = 14;

        private RoomKit _kit;
        private MeshRenderer _card;
        private Texture2D _tex;
        private bool _built;

        /// <summary>Model id drawn (today's popular), null before the first Show.</summary>
        public string ShownModelId { get; private set; }

        /// <summary>The multiplier written next to the drawing ("×1.5").</summary>
        public string MultiplierText => Multiplier(RuleConstants.PopularPct);

        /// <summary>Times the drawing was rebuilt (tests: only on a new popular model).</summary>
        internal int DrawCount { get; private set; }

        /// <summary>The chalk texture (tests).</summary>
        internal Texture2D Texture => _tex;

        /// <summary>World centre of the drawing card.</summary>
        internal Vector3 Center
        {
            get
            {
                Build();
                return _card.transform.position;
            }
        }

        /// <summary>"×" + pct / 100 with one decimal when needed (150 → "×1.5", 200 → "×2").</summary>
        internal static string Multiplier(int pct)
        {
            pct = Math.Max(0, pct);
            int whole = pct / 100, tenth = (pct % 100) / 10;
            return "×" + whole.ToString(CultureInfo.InvariantCulture) + (tenth != 0 ? "." + tenth.ToString(CultureInfo.InvariantCulture) : "");
        }

        /// <summary>Draws <paramref name="modelId"/> (unknown/null → only the multiplier). No-op when it is already shown.</summary>
        public void Show(string modelId)
        {
            Build();
            if (_tex != null && modelId == ShownModelId) return;
            var old = _tex;
            _tex = Render(modelId);
            _card.sharedMaterial.mainTexture = _tex;
            if (old != null) Destroy(old);
            ShownModelId = modelId;
            DrawCount++;
        }

        /// <summary>The chalk drawing of <paramref name="modelId"/> on a transparent card (caller owns it).</summary>
        internal static Texture2D Render(string modelId)
        {
            var c = new WorldCanvas(TexWidth, TexHeight, WorldPalette.Clear);
            Texture2D shape = null;
            try
            {
                if (ModelCatalog.IndexOf(modelId) >= 0)
                {
                    var cover = BookPages.Get(BookLayout.CoverPage(modelId), Array.Empty<string>()).Cover;
                    if (cover != null && cover.Silhouette != null)
                        shape = DiagramRaster.RenderShape(cover.Silhouette, cover.RotationDeg, false, SilhouetteSize);
                }
                if (shape != null) Chalk(c, shape);
            }
            finally
            {
                if (shape != null) Destroy(shape);
            }
            string mult = Multiplier(RuleConstants.PopularPct);
            double textLeft = ShapeLeft + ShapeBox;
            WorldGlyphs.DrawCentred(c, mult, (textLeft + TexWidth) * 0.5, TexHeight * 0.5, 6, WorldPalette.Chalk);
            return c.ToTexture("Chalk_" + (modelId ?? "none"));
        }

        /// <summary>
        /// Copies the book picture into the left square as chalk: background (≈ <c>DiagramRaster.Background</c>) → transparent,
        /// dark edge/crease pixels → opaque chalk, the coloured paper area → chalk at 45 % (a filled-in chalk shape).
        /// </summary>
        private static void Chalk(WorldCanvas c, Texture2D shape)
        {
            var bg = DiagramRaster.Background;
            float y0 = (TexHeight - ShapeBox) * 0.5f;
            for (int y = 0; y < ShapeBox; y++)
            {
                for (int x = 0; x < ShapeBox; x++)
                {
                    var p = (Color32)shape.GetPixelBilinear((x + 0.5f) / ShapeBox, (y + 0.5f) / ShapeBox);
                    int diff = Math.Max(Math.Abs(p.r - bg.r), Math.Max(Math.Abs(p.g - bg.g), Math.Abs(p.b - bg.b)));
                    if (diff < 24) continue;
                    float luma = (0.2126f * p.r + 0.7152f * p.g + 0.0722f * p.b) / 255f;
                    byte a = luma < 0.35f ? (byte)255 : (byte)115;
                    var chalk = WorldPalette.Chalk;
                    c.Put(ShapeLeft + x, Mathf.RoundToInt(y0) + y, new Color32(chalk.r, chalk.g, chalk.b, a));
                }
            }
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _kit = new RoomKit(transform);
            var card = _kit.Card("ChalkDrawing", DrawingSize, new Vector3(BoardCentre.x, BoardCentre.y, BoardFaceZ + 0.002f), Quaternion.identity,
                WorldPalette.Grey(WorldPalette.ChalkBrightness), null, transform);
            _card = card.GetComponent<MeshRenderer>();
        }

        private void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
            _tex = null;
            _kit?.Dispose();
        }
    }
}
