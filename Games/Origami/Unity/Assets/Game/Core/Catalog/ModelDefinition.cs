using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Folding;

namespace Origami.Core.Catalog
{
    /// <summary>
    /// One model of the catalogue (C-320, D-311). Immutable. Instances are built once by <see cref="BookCatalog"/> from the book files
    /// and shared by <see cref="ModelCatalog"/> (v3 buys whole books, so there is no per-model price or ownership).
    /// </summary>
    public sealed class ModelDefinition
    {
        private readonly Lazy<PaperState[]> _states;

        /// <summary>Model of a book (D-311); <paramref name="order"/> = catalogue position + 1.</summary>
        internal ModelDefinition(int order, string id, string displayName, string bookId, int basePrice, int difficulty, string techniques,
            double coverRotationDeg, FoldStep[] steps, string[] stepTexts)
        {
            if (steps.Length != stepTexts.Length) throw new ArgumentException("steps and texts differ in length for " + id);
            Order = order;
            Id = id;
            DisplayName = displayName;
            BookId = bookId;
            BasePrice = basePrice;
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

        /// <summary>The book that holds the model (dragon = BOSS).</summary>
        public string BookId { get; }

        /// <summary>[T3] BookId != BOSS (the dragon is not sold).</summary>
        public bool Sellable => !string.Equals(BookId, BookIds.Boss, StringComparison.Ordinal);

        /// <summary>CONTENT §1 기본가 (dragon 0).</summary>
        public int BasePrice { get; }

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
