using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Origami.Core.Catalog
{
    /// <summary>
    /// One book (C-320 [T3], D-310, R-010, CONTENT §3.1·§3.2). Immutable. Page layout (same frame for every book):
    /// [0 contents (BOSS: <see cref="BookPageKind.Note"/>)][1 symbols] + per model in book order [cover, step 1 … step N, complete].
    /// Page count and cover pages are always computed (2 + Σ(N + 2)), so adding a model to a book file updates them.
    /// </summary>
    public sealed class BookDefinition
    {
        public const int ContentsPage = 0, SymbolsPage = 1;

        private readonly int[] _covers;

        internal BookDefinition(int order, string id, string displayName, int price, bool initiallyOwned, bool sellable, string teaches,
            string marginBeatId, string colorHex, ModelDefinition[] models)
        {
            Order = order;
            Id = id;
            DisplayName = displayName;
            Price = price;
            InitiallyOwned = initiallyOwned;
            Sellable = sellable;
            Teaches = teaches;
            MarginBeatId = marginBeatId;
            ColorHex = colorHex;
            Models = new ReadOnlyCollection<ModelDefinition>((ModelDefinition[])models.Clone());
            _covers = new int[models.Length];
            int p = SymbolsPage + 1;
            for (int i = 0; i < models.Length; i++)
            {
                _covers[i] = p;
                p += models[i].ActionCount + 2;
            }
            PageCount = p;
        }

        /// <summary><see cref="BookIds"/> value.</summary>
        public string Id { get; }

        /// <summary>B1..B6 = 1..6, BOSS = 7 (shelf order).</summary>
        public int Order { get; }

        /// <summary>Book name without 「」 (the display function adds them).</summary>
        public string DisplayName { get; }

        /// <summary>CONTENT §3.1 price (B1 0, BOSS 0).</summary>
        public int Price { get; }

        /// <summary>Only B1.</summary>
        public bool InitiallyOwned { get; }

        /// <summary>False only for BOSS (not a BuyBook target).</summary>
        public bool Sellable { get; }

        /// <summary>Contents page line = CONTENT §3.2 "가르치는 것" (BOSS "").</summary>
        public string Teaches { get; }

        /// <summary>B3 "S4", BOSS "S10", otherwise null (literal story beat IDs — Catalog does not reference Story, §15.2).</summary>
        public string MarginBeatId { get; }

        /// <summary>"#RRGGBB" spine / cover colour (A3-13).</summary>
        public string ColorHex { get; }

        /// <summary>Models in book order (CONTENT §1).</summary>
        public IReadOnlyList<ModelDefinition> Models { get; }

        /// <summary>2 + Σ(ActionCount + 2).</summary>
        public int PageCount { get; }

        /// <summary>Ordinal; null → false.</summary>
        public bool Contains(string modelId) => IndexOf(modelId) >= 0;

        /// <summary>Cover page of the model inside this book.</summary>
        /// <exception cref="ArgumentException">the model is not in this book, or null.</exception>
        public int CoverPage(string modelId)
        {
            int i = IndexOf(modelId);
            if (i < 0) throw new ArgumentException("model " + (modelId ?? "null") + " is not in book " + Id, nameof(modelId));
            return _covers[i];
        }

        /// <summary>0 → Contents (BOSS: Note), 1 → Symbols, otherwise Cover / Step / Complete.</summary>
        /// <exception cref="ArgumentOutOfRangeException">page not in 0..PageCount − 1.</exception>
        public BookPageKind KindOf(int page)
        {
            int m = Locate(page, out int offset);
            if (m < 0)
            {
                if (page == SymbolsPage) return BookPageKind.Symbols;
                return string.Equals(Id, BookIds.Boss, StringComparison.Ordinal) ? BookPageKind.Note : BookPageKind.Contents;
            }
            if (offset == 0) return BookPageKind.Cover;
            return offset <= Models[m].ActionCount ? BookPageKind.Step : BookPageKind.Complete;
        }

        /// <summary>Model ID of the page; null for pages 0 and 1.</summary>
        /// <exception cref="ArgumentOutOfRangeException">page not in 0..PageCount − 1.</exception>
        public string ModelAt(int page)
        {
            int m = Locate(page, out _);
            return m < 0 ? null : Models[m].Id;
        }

        /// <summary>1-based step number of a Step page, else 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">page not in 0..PageCount − 1.</exception>
        public int StepAt(int page)
        {
            int m = Locate(page, out int offset);
            if (m < 0 || offset == 0 || offset > Models[m].ActionCount) return 0;
            return offset;
        }

        /// <summary>q = clamp(page, 0, PageCount − 1); returns q − q mod 2 (R-010 TurnPage, never throws).</summary>
        public int ClampToSpread(int page)
        {
            int q = Math.Max(0, Math.Min(PageCount - 1, page));
            return q - q % 2;
        }

        private int IndexOf(string modelId)
        {
            if (modelId == null) return -1;
            for (int i = 0; i < Models.Count; i++)
                if (string.Equals(Models[i].Id, modelId, StringComparison.Ordinal)) return i;
            return -1;
        }

        private int Locate(int page, out int offset)
        {
            if (page < 0 || page >= PageCount) throw new ArgumentOutOfRangeException(nameof(page));
            offset = 0;
            for (int i = _covers.Length - 1; i >= 0; i--)
            {
                if (page >= _covers[i])
                {
                    offset = page - _covers[i];
                    return i;
                }
            }
            return -1;
        }
    }
}
