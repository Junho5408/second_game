using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Folding;
using Origami.Core.Recognition;

namespace Origami.Core.Catalog
{
    /// <summary>
    /// v3 model catalogue (C-320 [T5 전환], A3-1, D-311): the models of <see cref="BookCatalog.Books"/> joined in book order
    /// (B1 … B6, then BOSS — the dragon last), which is the catalogue order (R-012 tie order). The model literals live in the book
    /// files (<c>Core/Catalog/Books/</c>); this class only indexes them. Reference states come from each
    /// <see cref="ModelDefinition"/> (computed once with the Core engine, never hard-coded). The popular-model table of v2 is gone:
    /// see <see cref="BookCatalog.PopularBookId"/>.
    /// </summary>
    public static class ModelCatalog
    {
        private static readonly ModelDefinition[] ModelArray = CreateModels();

        private static readonly IReadOnlyList<ModelDefinition> ModelList = new ReadOnlyCollection<ModelDefinition>(ModelArray);

        private static readonly Lazy<RecognitionCatalog> RecognitionLazy = new Lazy<RecognitionCatalog>(() =>
        {
            var refs = new List<KeyValuePair<string, PaperState>>();
            foreach (var m in ModelArray) refs.Add(new KeyValuePair<string, PaperState>(m.Id, m.ReferenceState));
            return new RecognitionCatalog(refs);
        });

        /// <summary>Catalogue order = book order, then order inside the book (read-only). Same instances as the books hold.</summary>
        public static IReadOnlyList<ModelDefinition> Models => ModelList;

        /// <summary>The model, or null for null/unknown IDs (Ordinal).</summary>
        public static ModelDefinition Find(string id)
        {
            int i = IndexOf(id);
            return i < 0 ? null : ModelArray[i];
        }

        /// <summary>Catalogue index (Ordinal), −1 if unknown or null.</summary>
        public static int IndexOf(string id)
        {
            if (id == null) return -1;
            for (int i = 0; i < ModelArray.Length; i++)
                if (string.Equals(ModelArray[i].Id, id, StringComparison.Ordinal)) return i;
            return -1;
        }

        /// <summary>= <c>Find(id).ReferenceState</c> (shared immutable instance).</summary>
        /// <exception cref="ArgumentException">unknown or null ID.</exception>
        public static PaperState ReferenceState(string id) => Require(id).ReferenceState;

        /// <summary>= <c>Find(id).StateBeforeStep(stepNumber)</c>: 1 → Initial, N + 1 → reference state.</summary>
        /// <exception cref="ArgumentException">unknown or null ID.</exception>
        /// <exception cref="ArgumentOutOfRangeException">stepNumber not in 1..N+1.</exception>
        public static PaperState StateBeforeStep(string id, int stepNumber) => Require(id).StateBeforeStep(stepNumber);

        /// <summary>
        /// Recognition catalogue of every model's reference state (the dragon included) in catalogue order. Callers pass the
        /// candidates (<see cref="BookCatalog.ModelIdsOf"/>, A3-11).
        /// </summary>
        public static RecognitionCatalog Recognition => RecognitionLazy.Value;

        private static ModelDefinition Require(string id)
        {
            var m = Find(id);
            if (m == null) throw new ArgumentException("unknown model ID " + (id ?? "null"), nameof(id));
            return m;
        }

        private static ModelDefinition[] CreateModels()
        {
            var list = new List<ModelDefinition>();
            foreach (var b in BookCatalog.Books) list.AddRange(b.Models);
            return list.ToArray();
        }
    }
}
