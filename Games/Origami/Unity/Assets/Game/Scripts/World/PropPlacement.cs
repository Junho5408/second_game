using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>Where a desk prop is relative to its home spot (C-195 paper avoidance).</summary>
    public enum PropPlacement
    {
        /// <summary>At home (no overlap with the folded paper).</summary>
        Home = 0,
        /// <summary>Pushed outward along x just far enough to clear the paper.</summary>
        Slid,
        /// <summary>Even the desk-edge limit overlaps: renderers off (no fading, C-195).</summary>
        Hidden,
    }

    /// <summary>
    /// The pure rule of the desk-prop avoidance (C-195, DECISIONS 2026-11-29): compares the paper's top-view rectangle (already
    /// widened by <see cref="WorldProps.PaperMargin"/>) with the prop's home rectangle and returns the smallest <b>outward</b> x
    /// offset that clears it. World x/z metres; <see cref="Rect"/> x = world x, y = world z. No state.
    /// </summary>
    public static class PropSlide
    {
        /// <summary>
        /// Target placement and x offset (m) of a prop.
        /// <paramref name="paper"/> null (no sheet) or not overlapping <paramref name="home"/> → <see cref="PropPlacement.Home"/>, 0.
        /// Otherwise the offset that puts the prop's inner edge on the paper's outer edge (<paramref name="outward"/> +1 → right,
        /// −1 → left); if its size is within <paramref name="limitOffset"/> (signed, same direction) → <see cref="PropPlacement.Slid"/>,
        /// else <see cref="PropPlacement.Hidden"/> with the offset clamped to the limit. Rect edges that only touch do not overlap.
        /// </summary>
        public static PropPlacement Target(Rect? paper, Rect home, int outward, float limitOffset, out float offset)
        {
            offset = 0f;
            if (!paper.HasValue || !paper.Value.Overlaps(home)) return PropPlacement.Home;
            var p = paper.Value;
            float needed = outward >= 0 ? p.xMax - home.xMin : p.xMin - home.xMax;
            if (Mathf.Abs(needed) <= Mathf.Abs(limitOffset) + 1e-5f)
            {
                offset = needed;
                return PropPlacement.Slid;
            }
            offset = limitOffset;
            return PropPlacement.Hidden;
        }

        /// <summary>Moves <paramref name="current"/> towards <paramref name="target"/> at <paramref name="speed"/> m/s for dt (NaN/negative dt → 0).</summary>
        public static float Step(float current, float target, float speed, float dt)
        {
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            if (float.IsInfinity(dt)) return target;
            return Mathf.MoveTowards(current, target, speed * dt);
        }
    }
}
