using System;

namespace SpiritDepths.Core.Util
{
    /// <summary>
    /// Game time in quarter turns (AD-02). 37.5 turns = 150 quarters. Integer-only, so it is exact on every platform.
    /// </summary>
    public readonly struct GameTime : IEquatable<GameTime>, IComparable<GameTime>
    {
        public const int QuartersPerTurn = 4;

        public static readonly GameTime Zero = new GameTime(0);

        public GameTime(int quarters)
        {
            Quarters = quarters;
        }

        public int Quarters { get; }

        /// <summary>Whole turns.</summary>
        public static GameTime FromTurns(int turns)
        {
            return new GameTime(checked(turns * QuartersPerTurn));
        }

        /// <summary>Test convenience. Throws <see cref="ArgumentException"/> unless <paramref name="turns"/> is a whole multiple of 0.25.</summary>
        public static GameTime FromDouble(double turns)
        {
            if (double.IsNaN(turns) || double.IsInfinity(turns))
                throw new ArgumentException("GameTime.FromDouble: not a finite number", nameof(turns));
            double q = turns * QuartersPerTurn;
            if (q != Math.Floor(q) || q > int.MaxValue || q < int.MinValue)
                throw new ArgumentException("GameTime.FromDouble: " + turns.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + " is not a multiple of 0.25", nameof(turns));
            return new GameTime((int)q);
        }

        /// <summary>Turns as a double (tests and display only — never in rule arithmetic, AD-15).</summary>
        public double AsDouble => Quarters / (double)QuartersPerTurn;

        /// <summary>True when the time is a whole turn (Quarters % 4 == 0).</summary>
        public bool IsWhole => Quarters % QuartersPerTurn == 0;

        /// <summary>Whole turns rounded down (floor, also for negative values).</summary>
        public int FloorTurns => FloorDiv4(Quarters);

        /// <summary>Itself when whole, otherwise the next whole turn (R-021 a = arrival time rounded up).</summary>
        public GameTime CeilWhole()
        {
            if (IsWhole) return this;
            return FromTurns(FloorTurns + 1);
        }

        public static GameTime operator +(GameTime a, GameTime b) => new GameTime(checked(a.Quarters + b.Quarters));
        public static GameTime operator -(GameTime a, GameTime b) => new GameTime(checked(a.Quarters - b.Quarters));
        public static bool operator ==(GameTime a, GameTime b) => a.Quarters == b.Quarters;
        public static bool operator !=(GameTime a, GameTime b) => a.Quarters != b.Quarters;
        public static bool operator <(GameTime a, GameTime b) => a.Quarters < b.Quarters;
        public static bool operator >(GameTime a, GameTime b) => a.Quarters > b.Quarters;
        public static bool operator <=(GameTime a, GameTime b) => a.Quarters <= b.Quarters;
        public static bool operator >=(GameTime a, GameTime b) => a.Quarters >= b.Quarters;

        public bool Equals(GameTime other) => Quarters == other.Quarters;
        public override bool Equals(object obj) => obj is GameTime other && Equals(other);
        public override int GetHashCode() => Quarters;
        public int CompareTo(GameTime other) => Quarters.CompareTo(other.Quarters);

        /// <summary>"37.5", "2", "0.25", "-0.75" — culture-free (integer formatting), no trailing zeros.</summary>
        public override string ToString()
        {
            long q = Quarters;
            bool negative = q < 0;
            if (negative) q = -q;
            long whole = q / QuartersPerTurn;
            long frac = q % QuartersPerTurn;
            string s = whole.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (frac == 1) s += ".25";
            else if (frac == 2) s += ".5";
            else if (frac == 3) s += ".75";
            return negative ? "-" + s : s;
        }

        private static int FloorDiv4(int q)
        {
            if (q >= 0) return q / QuartersPerTurn;
            return (int)(-((-(long)q + QuartersPerTurn - 1) / QuartersPerTurn));
        }
    }
}
