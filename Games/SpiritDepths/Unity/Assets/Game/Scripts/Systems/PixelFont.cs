using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// A 3×5 pixel font for code-drawn marks: the letter on placeholder sprites ("속성 색 사각형 + 글자", ARCHITECTURE §9) and the
    /// floating damage digits and (067, P-52) every HUD number. Digits, A–Z, '+', '-', '?', (060, P-13 "...") '.', and (067)
    /// '/', ':', '%', '(', ')', '!', '×' and the space. Rows top first, '#' = lit. IC-21h's
    /// `Width(string)` cannot sit next to the <see cref="Width"/> constant in C# (CS0102); the string width is
    /// <see cref="TextWidth"/> (Orchestrator ruling, review 060 open point 1 — for the architect's contract sync).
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
            // 067 (P-52): the rest of the HUD number marks.
            { '/', "..#..#.#.#..#.." }, { ':', "....#.....#...." }, { '%', "#....#.#.#....#" }, { '(', ".#.#..#..#...#." },
            { ')', ".#...#..#..#.#." }, { '!', ".#..#..#.....#." }, { '\u00D7', "...#.#.#.#.#..." }, { ' ', "..............." },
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

        /// <summary>
        /// IC-21h "Width(string): up(자간 포함)": the drawn width of <paramref name="s"/> in font cells (up) — every character
        /// <see cref="Width"/> wide with 1 up between characters (P-52 자간 1 up), none after the last: n × (Width + 1) − 1.
        /// Null or empty → 0.
        /// </summary>
        public static int TextWidth(string s) => string.IsNullOrEmpty(s) ? 0 : s.Length * (Width + 1) - 1;
    }
}
