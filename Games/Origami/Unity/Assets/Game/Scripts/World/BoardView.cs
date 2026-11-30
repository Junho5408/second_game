using System;
using System.Globalization;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The chalk drawing on the chalkboard over the counter (C-395, CONTENT §6.7, F-011 AC-08): today's popular <b>book</b> as an
    /// icon — a book spine outline with its shelf number 1–6 (<c>BookDefinition.Order</c>) — and "×1.5" on its right (built from
    /// <c>RuleConstants.PopularPct</c>), both in chalk white. No letters. Drawn whether or not the player owns the book; day 13 (no
    /// popular book, <c>PopularBookId</c> null) leaves the board empty. Redrawn only when the popular book changes (the frame the new
    /// day starts). The board itself is <c>WorkshopView</c>'s (front face z = −2.98); this card sits 2 mm in front of it, unlit chalk
    /// with alpha.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        /// <summary>Board front face z (= <c>WorkshopView.ChalkboardFaceZ</c>), board centre and the drawing card size.</summary>
        public const float BoardFaceZ = -2.98f;

        public static readonly Vector3 BoardCentre = new Vector3(2.5f, 1.65f, -2.97f);
        public static readonly Vector2 DrawingSize = new Vector2(0.74f, 0.49f);

        internal const int TexWidth = 384, TexHeight = 256;

        /// <summary>The spine icon: centre x, width and height (texture px), stroke and digit cell size.</summary>
        internal const int SpineCentreX = 110, SpineWidth = 84, SpineHeight = 210, SpineStroke = 8, SpineDigitScale = 9;

        /// <summary>Left edge (px) of the "×1.5" area.</summary>
        internal const int TextLeft = 230;

        private RoomKit _kit;
        private MeshRenderer _card;
        private Texture2D _tex;
        private bool _built;

        /// <summary>Book drawn (today's popular), null before the first Show and on day 13 (empty board).</summary>
        public string ShownBookId { get; private set; }

        /// <summary>The number on the spine icon ("1".."6"); "" when the board is empty.</summary>
        public string BookNumberText { get; private set; } = "";

        /// <summary>The board shows nothing (day 13 / unknown book).</summary>
        public bool IsEmpty => BookNumberText.Length == 0;

        /// <summary>The multiplier written next to the drawing ("×1.5").</summary>
        public string MultiplierText => Multiplier(RuleConstants.PopularPct);

        /// <summary>Times the drawing was rebuilt (tests: only on a new popular book).</summary>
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

        /// <summary>Draws <paramref name="bookId"/> (null/unknown → an empty board). No-op when it is already shown.</summary>
        public void Show(string bookId)
        {
            Build();
            if (_tex != null && string.Equals(bookId, ShownBookId, StringComparison.Ordinal)) return;
            var old = _tex;
            _tex = Render(bookId);
            _card.sharedMaterial.mainTexture = _tex;
            if (old != null) Destroy(old);
            ShownBookId = bookId;
            BookNumberText = NumberOf(bookId);
            DrawCount++;
        }

        /// <summary>Shelf number "1".."6" of a shelf book; "" for null, BOSS and unknown IDs.</summary>
        internal static string NumberOf(string bookId)
        {
            if (!BookIds.IsShelfBook(bookId)) return "";
            var b = BookCatalog.Find(bookId);
            return b == null ? "" : b.Order.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The chalk drawing of <paramref name="bookId"/> on a transparent card (caller owns it); empty for no book.</summary>
        internal static Texture2D Render(string bookId)
        {
            var c = new WorldCanvas(TexWidth, TexHeight, WorldPalette.Clear);
            string number = NumberOf(bookId);
            if (number.Length > 0)
            {
                WorldGlyphs.Spine(c, SpineCentreX, TexHeight * 0.5, SpineWidth, SpineHeight, number, SpineDigitScale, SpineStroke,
                    WorldPalette.Chalk);
                string mult = Multiplier(RuleConstants.PopularPct);
                WorldGlyphs.DrawCentred(c, mult, (TextLeft + TexWidth) * 0.5, TexHeight * 0.5, 6, WorldPalette.Chalk);
            }
            return c.ToTexture("Chalk_" + (bookId ?? "none"));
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
