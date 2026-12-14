using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// A 3×5 pixel font for code-drawn marks: the letter on placeholder sprites ("속성 색 사각형 + 글자", ARCHITECTURE §9) and the
    /// floating damage digits. Digits, A–Z, '+', '-', '?' and (060, P-13 "...") '.'. Rows top first, '#' = lit. (IC-21h's
    /// `Width(string)` cannot sit next to the `Width` constant in C# — not added; see the 060 report.)
    /// </summary>
    public static class PixelFont
    {
        public const int Width = 3, Height = 5;

        private static readonly IReadOnlyDictionary<char, string> Glyphs = new ReadOnlyDictionary<char, string>(new Dictionary<char, string>
        {
            { '0', "####.##.##.####" }, { '1', ".#.##..#..#.###" }, { '2', "###..#####..###" }, { '3', "###..####..####" },
            { '4', "#.##.####..#..#" }, { '5', "####..###..####" }, { '6', "####..####.####" }, { '7', "###..#..#..#..#" },
            { '8', "####.#####.####" }, { '9', "####.####..####" },
            { 'A', ".#.#.#####.##.#" },{ 'B', "##.#.###.#.###." }, { 'C', ".###..#..#...##" }, { 'D', "##.#.##.##.###." },
            { 'E', "####..##.#..###" }, { 'F', "####..##.#..#.." }, { 'G', ".###..#.##.#.##" }, { 'H', "#.##.#####.##.#" },
            { 'I', "###.#..#..#.###" }, { 'J', "..#..#..##.#.#." }, { 'K', "#.##.###.#.##.#" }, { 'L', "#..#..#..#..###" },
            { 'M', "#.########.##.#" }, { 'N', "##.#.##.##.##.#" }, { 'O', ".#.#.##.##.#.#." }, { 'P', "##.#.###.#..#.." },
            { 'Q', ".#.#.##.###..##" }, { 'R', "##.#.###.#.##.#" }, { 'S', ".###...#...###." }, { 'T', "###.#..#..#..#." },
            { 'U', "#.##.##.##.####" }, { 'V', "#.##.##.##.#.#." }, { 'W', "#.##.########.#" }, { 'X', "#.##.#.#.#.##.#" },
            { 'Y', "#.##.#.#..#..#." }, { 'Z', "###..#.#.#..###" },
            { '+', "....#.###.#...." }, { '-', "......###......" }, { '?', "##...#.#.....#." },
            { '.', ".............#." },
        });

        /// <summary>15 cells (row-major, top first) for the upper-cased character; unknown → '?'.</summary>
        public static bool[] Glyph(char c)
        {
            char u = char.ToUpperInvariant(c);
            if (!Glyphs.TryGetValue(u, out string rows)) rows = Glyphs['?'];
            var lit = new bool[Width * Height];
            int n = Math.Min(rows.Length, lit.Length);
            for (int i = 0; i < n; i++) lit[i] = rows[i] == '#';
            return lit;
        }

        public static bool Has(char c) => Glyphs.ContainsKey(char.ToUpperInvariant(c));
    }
}
