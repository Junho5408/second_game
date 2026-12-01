using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Util
{
    /// <summary>Direction helpers. East is x + 1, south is y + 1 (north = y − 1).</summary>
    public static class Dirs
    {
        private static readonly IReadOnlyList<Dir> AllDirs =
            Array.AsReadOnly(new[] { Dir.N, Dir.NE, Dir.E, Dir.SE, Dir.S, Dir.SW, Dir.W, Dir.NW });

        /// <summary>N, NE, E, SE, S, SW, W, NW (the fixed direction order).</summary>
        public static IReadOnlyList<Dir> All => AllDirs;

        public static int Dx(Dir d)
        {
            switch (d)
            {
                case Dir.NE:
                case Dir.E:
                case Dir.SE:
                    return 1;
                case Dir.SW:
                case Dir.W:
                case Dir.NW:
                    return -1;
                case Dir.N:
                case Dir.S:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(d));
            }
        }

        public static int Dy(Dir d)
        {
            switch (d)
            {
                case Dir.NW:
                case Dir.N:
                case Dir.NE:
                    return -1;
                case Dir.SW:
                case Dir.S:
                case Dir.SE:
                    return 1;
                case Dir.E:
                case Dir.W:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(d));
            }
        }

        /// <summary>True only when <paramref name="to"/> is adjacent to <paramref name="from"/> (Chebyshev distance 1).</summary>
        public static bool TryBetween(Pos from, Pos to, out Dir d)
        {
            int dx = to.X - from.X;
            int dy = to.Y - from.Y;
            if (dx < -1 || dx > 1 || dy < -1 || dy > 1 || (dx == 0 && dy == 0))
            {
                d = Dir.N;
                return false;
            }
            for (int i = 0; i < AllDirs.Count; i++)
            {
                Dir c = AllDirs[i];
                if (Dx(c) == dx && Dy(c) == dy)
                {
                    d = c;
                    return true;
                }
            }
            d = Dir.N;
            return false;
        }
    }
}
