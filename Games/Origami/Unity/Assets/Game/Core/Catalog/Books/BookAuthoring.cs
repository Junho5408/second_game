using System;
using System.Collections.Generic;
using Origami.Core.Folding;
using Origami.Core.Geometry;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// One model as written in a book file (D-312). Plain data; <see cref="BookCatalog"/> turns it into a
    /// <see cref="ModelDefinition"/> (catalogue order and book are computed, never written here).
    /// </summary>
    internal sealed class ModelDraft
    {
        internal ModelDraft(string id, string displayName, int basePrice, int difficulty, string techniques, double coverRotationDeg,
            FoldStep[] steps, string[] texts)
        {
            Id = id;
            DisplayName = displayName;
            BasePrice = basePrice;
            Difficulty = difficulty;
            Techniques = techniques;
            CoverRotationDeg = coverRotationDeg;
            Steps = steps;
            Texts = texts;
        }

        internal string Id { get; }
        internal string DisplayName { get; }

        /// <summary>CONTENT §1 기본가 (dragon 0).</summary>
        internal int BasePrice { get; }

        /// <summary>CONTENT §4.4 책 난이도 (★ count).</summary>
        internal int Difficulty { get; }

        /// <summary>CONTENT §1 접기 개요.</summary>
        internal string Techniques { get; }

        internal double CoverRotationDeg { get; }

        /// <summary>CONTENT §2 reference sequence.</summary>
        internal FoldStep[] Steps { get; }

        /// <summary>CONTENT §2 책 설명, one per step.</summary>
        internal string[] Texts { get; }
    }

    /// <summary>One book as written in a book file (D-310, D-312). Order is the position in <see cref="BookCatalog.Books"/>.</summary>
    internal sealed class BookDraft
    {
        internal BookDraft(string id, string displayName, int price, string teaches, string marginBeatId, string colorHex,
            ModelDraft[] models)
        {
            Id = id;
            DisplayName = displayName;
            Price = price;
            Teaches = teaches;
            MarginBeatId = marginBeatId;
            ColorHex = colorHex;
            Models = models;
        }

        internal string Id { get; }
        internal string DisplayName { get; }
        internal int Price { get; }
        internal string Teaches { get; }
        internal string MarginBeatId { get; }

        /// <summary>"#RRGGBB" spine / cover colour (A3-13 — content-designer adjusts the literal in T13).</summary>
        internal string ColorHex { get; }

        /// <summary>Models in book order (CONTENT §1). Empty where the book has no model yet.</summary>
        internal ModelDraft[] Models { get; }
    }

    /// <summary>
    /// Shared geometry helpers of the book files (D-312, T3 — later tasks do not change this API). Python names in the comments
    /// are `balance_check.py`. Book files use only these helpers (CODING_CONVENTION v3) and never reference each other.
    /// </summary>
    internal static class BookAuthoring
    {
        /// <summary>t = √2 − 1 (Python TQ = S2 − 1, same operation order → same bits).</summary>
        internal static readonly double T = Math.Sqrt(2) - 1;

        internal static readonly Vec2 C = new Vec2(-1, -1), A = new Vec2(-1, 1), B = new Vec2(1, -1), TR = new Vec2(1, 1), O = new Vec2(0, 0);

        internal static Vec2 V(double x, double y) => new Vec2(x, y);

        /// <summary>= FoldStep.Fold.</summary>
        internal static FoldStep F(Vec2 g, Vec2 d, bool mountain = false, int layers = 0) => FoldStep.Fold(g, d, mountain, layers);

        /// <summary>= FoldStep.Crease.</summary>
        internal static FoldStep Cr(Vec2 g, Vec2 d, int layers = 0) => FoldStep.Crease(g, d, layers);

        /// <summary>Python _TRI = [F(TR, C)] — diagonal triangle. A new array on every call.</summary>
        internal static FoldStep[] Tri => new[] { F(TR, C) };

        /// <summary>Python _HALF = [F(A, (−1,−1))] — top edge onto the bottom edge. A new array on every call.</summary>
        internal static FoldStep[] Half => new[] { F(A, V(-1, -1)) };

        /// <summary>Python _DIAG = Cr(A, B).</summary>
        internal static FoldStep Diag => Cr(A, B);

        /// <summary>Python _KITE = [Cr(B, A), F(A, (T, T)), F(B, (T, T))] — kite base. A new array on every call.</summary>
        internal static FoldStep[] Kite => new[] { Cr(B, A), F(A, V(T, T)), F(B, V(T, T)) };

        /// <summary>Python _KHALF = F((1, 2T − 1), (2T − 1, 1)) — kite folded in half.</summary>
        internal static FoldStep KiteHalf => F(V(1, 2 * T - 1), V(2 * T - 1, 1));

        /// <summary>Python _BLZ = [Cr(C, TR), Cr(B, A), F(C, O), F(B, O), F(TR, O), F(A, O)] — blintz base. A new array on every call.</summary>
        internal static FoldStep[] Blintz => new[] { Cr(C, TR), Cr(B, A), F(C, O), F(B, O), F(TR, O), F(A, O) };

        /// <summary>Joins <see cref="FoldStep"/> and <see cref="FoldStep"/>[] parts in order.</summary>
        /// <exception cref="ArgumentException">a part is neither (or null).</exception>
        internal static FoldStep[] Concat(params object[] parts)
        {
            var list = new List<FoldStep>();
            foreach (var p in parts)
            {
                switch (p)
                {
                    case FoldStep s: list.Add(s); break;
                    case FoldStep[] a: list.AddRange(a); break;
                    default: throw new ArgumentException("Concat takes FoldStep or FoldStep[] parts", nameof(parts));
                }
            }
            return list.ToArray();
        }

        /// <summary>A model draft (argument order of <see cref="ModelDraft"/>).</summary>
        internal static ModelDraft Model(string id, string displayName, int basePrice, int difficulty, string techniques,
            double coverRotationDeg, FoldStep[] steps, string[] texts) =>
            new ModelDraft(id, displayName, basePrice, difficulty, techniques, coverRotationDeg, steps, texts);
    }
}
