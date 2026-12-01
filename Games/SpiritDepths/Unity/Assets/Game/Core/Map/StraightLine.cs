using System;
using System.Collections.Generic;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>
    /// 공통 약속 "직선" (shots, beams, throws): from S toward T along the major axis (x when |dx| ≥ |dy|, else y),
    /// k = 1, 2, … cells; minor coordinate = S + round(k × minorDiff / |majorDiff|), round = half away from zero.
    /// Cell k has distance k. Beams extend with the same slope up to their length. Blocking is the caller's job.
    /// </summary>
    public static class StraightLine
    {
        /// <summary>Cells k = 1..<paramref name="length"/>. S == T (no direction) or length ≤ 0 → empty list.</summary>
        public static IReadOnlyList<Pos> Cells(Pos start, Pos target, int length)
        {
            var cells = new List<Pos>(length > 0 ? length : 0);
            int dx = target.X - start.X;
            int dy = target.Y - start.Y;
            if ((dx == 0 && dy == 0) || length <= 0) return cells.AsReadOnly();
            bool xMajor = Math.Abs(dx) >= Math.Abs(dy);
            int major = xMajor ? dx : dy;
            int minor = xMajor ? dy : dx;
            int majorAbs = Math.Abs(major);
            int majorSign = major > 0 ? 1 : -1;
            for (int k = 1; k <= length; k++)
            {
                int along = majorSign * k;
                int across = RoundHalfAwayFromZero((long)k * minor, majorAbs);
                cells.Add(xMajor ? new Pos(start.X + along, start.Y + across) : new Pos(start.X + across, start.Y + along));
            }
            return cells.AsReadOnly();
        }

        /// <summary>round(n / d) with 0.5 rounded away from zero; d &gt; 0.</summary>
        private static int RoundHalfAwayFromZero(long n, int d)
        {
            if (n >= 0) return (int)((2 * n + d) / (2L * d));
            return -(int)((-2 * n + d) / (2L * d));
        }
    }
}
