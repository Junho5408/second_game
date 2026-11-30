using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Folding;

namespace Origami.Core.Catalog
{
    /// <summary>
    /// One model of the catalogue (C-120, C-320, D-110/D-111, D-311). Immutable.
    /// Two kinds of instances exist until T5 (C-320 "v2와 공존"): the v2 <see cref="ModelCatalog"/> instances (BookId null) and
    /// the v3 instances held by <see cref="BookCatalog"/> (BookId = their book).
    /// </summary>
    public sealed class ModelDefinition
    {
        private readonly Lazy<PaperState[]> _states;

        /// <summary>v2 instance (ModelCatalog literals). BookId null.</summary>
        internal ModelDefinition(int order, string id, string displayName, int basePrice, int pagePrice, bool initiallyOwned,
            int difficulty, string techniques, double coverRotationDeg, FoldStep[] steps, string[] stepTexts)
            : this(order, id, displayName, null, basePrice, pagePrice, initiallyOwned, difficulty, techniques, coverRotationDeg, steps,
                stepTexts)
        {
        }

        /// <summary>
        /// [T3] v3 instance of a book (D-311). <paramref name="pagePrice"/> / <paramref name="initiallyOwned"/> are the v2 members
        /// (deleted in T5); BookCatalog fills them with the book's price / initial ownership (v3 buys whole books).
        /// </summary>
        internal ModelDefinition(int order, string id, string displayName, string bookId, int basePrice, int pagePrice,
            bool initiallyOwned, int difficulty, string techniques, double coverRotationDeg, FoldStep[] steps, string[] stepTexts)
        {
            if (steps.Length != stepTexts.Length) throw new ArgumentException("steps and texts differ in length for " + id);
            Order = order;
            Id = id;
            DisplayName = displayName;
            BookId = bookId;
            BasePrice = basePrice;
            PagePrice = pagePrice;
            InitiallyOwned = initiallyOwned;
            Difficulty = difficulty;
            Techniques = techniques;
            CoverRotationDeg = coverRotationDeg;
            Steps = new ReadOnlyCollection<FoldStep>((FoldStep[])steps.Clone());
            StepTexts = new ReadOnlyCollection<string>((string[])stepTexts.Clone());
            int folds = 0;
            foreach (var s in steps) if (s.Kind == FoldStepKind.Fold) folds++;
            FoldCount = folds;
            _states = new Lazy<PaperState[]>(ComputeStates);
        }

        /// <summary>Catalogue position 1..N (catalogue order = recognition tie order, R-012).</summary>
        public int Order { get; }
        public string Id { get; }
        public string DisplayName { get; }

        /// <summary>[T3] The book that holds the model (dragon = BOSS). null on the v2 ModelCatalog instances.</summary>
        public string BookId { get; }

        /// <summary>[T3] BookId != BOSS (the dragon is not sold).</summary>
        public bool Sellable => !string.Equals(BookId, BookIds.Boss, StringComparison.Ordinal);

        public int BasePrice { get; }
        public int PagePrice { get; }
        public bool InitiallyOwned { get; }

        /// <summary>Number of ★ shown in the book.</summary>
        public int Difficulty { get; }

        /// <summary>Cover "쓰는 기법" text.</summary>
        public string Techniques { get; }

        /// <summary>CONTENT §2 reference sequence.</summary>
        public IReadOnlyList<FoldStep> Steps { get; }

        /// <summary>CONTENT §2 "책 설명" (same length as <see cref="Steps"/>).</summary>
        public IReadOnlyList<string> StepTexts { get; }

        /// <summary>= Steps.Count (book actions).</summary>
        public int ActionCount => Steps.Count;

        /// <summary>Number of Fold steps.</summary>
        public int FoldCount { get; }

        /// <summary>Cover / complete picture rotation (tulip, cicada 45; others 0).</summary>
        public double CoverRotationDeg { get; }

        /// <summary>[T3] ApplyAll(Steps) with the Core engine, computed once per instance (Lazy, thread-safe; shared immutable state).</summary>
        public PaperState ReferenceState
        {
            get
            {
                var states = _states.Value;
                return states[states.Length - 1];
            }
        }

        /// <summary>[T3] 1-based: 1 → Initial, N + 1 → <see cref="ReferenceState"/>.</summary>
        /// <exception cref="ArgumentOutOfRangeException">stepNumber not in 1..N+1.</exception>
        public PaperState StateBeforeStep(int stepNumber)
        {
            var states = _states.Value;
            if (stepNumber < 1 || stepNumber > states.Length) throw new ArgumentOutOfRangeException(nameof(stepNumber));
            return states[stepNumber - 1];
        }

        private PaperState[] ComputeStates()
        {
            var states = new PaperState[Steps.Count + 1];
            states[0] = PaperState.Initial;
            for (int s = 0; s < Steps.Count; s++) states[s + 1] = FoldPlanner.Apply(states[s], Steps[s]);
            return states;
        }
    }
}
