using System;
using System.Globalization;

namespace SpiritDepths.Core.Util
{
    /// <summary>Grid cell. (0,0) is the top-left corner; x grows east, y grows south.</summary>
    public readonly struct Pos : IEquatable<Pos>
    {
        public Pos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public Pos Step(Dir d) => new Pos(X + Dirs.Dx(d), Y + Dirs.Dy(d));

        /// <summary>Distance (공통 약속): max(|dx|, |dy|).</summary>
        public static int Chebyshev(Pos a, Pos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        /// <summary>dx² + dy².</summary>
        public static int DistSq(Pos a, Pos b)
        {
            int dx = a.X - b.X;
            int dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        /// <summary>(y, x) ascending comparison — roll order and candidate sorting.</summary>
        public static int CompareYX(Pos a, Pos b)
        {
            int c = a.Y.CompareTo(b.Y);
            return c != 0 ? c : a.X.CompareTo(b.X);
        }

        public static bool operator ==(Pos a, Pos b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Pos a, Pos b) => !(a == b);

        public bool Equals(Pos other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Pos other && Equals(other);
        public override int GetHashCode() => unchecked(X * 397) ^ Y;

        /// <summary>"(3,2)".</summary>
        public override string ToString() =>
            "(" + X.ToString(CultureInfo.InvariantCulture) + "," + Y.ToString(CultureInfo.InvariantCulture) + ")";
    }
}
