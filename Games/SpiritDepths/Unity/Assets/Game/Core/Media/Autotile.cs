using System;
using System.Globalization;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// SPIRITDEPTHS-066 (IC-20a, PRESENTATION P-43 … P-46, DS-33 region pieces): the piece choice of the 3/4 board — pure functions of
    /// what the caller tells about the neighbours (no map reference), and the §1.7 cell hash that picks variants and decorations (the same
    /// run, floor and cell always look the same, also after continuing). Piece names are the DS-33 names without the
    /// <c>tile_&lt;palette&gt;_</c> prefix (<see cref="SpriteKeys.Tile"/> adds it).
    /// <para>Masks use the bits <see cref="North"/> = 1, <see cref="East"/> = 2, <see cref="South"/> = 4, <see cref="West"/> = 8.</para>
    /// </summary>
    public static class Autotile
    {
        public const int North = 1, East = 2, South = 4, West = 8;

        /// <summary>P-46: share of floor cells that get a decoration (variant 3), percent.</summary>
        public const int DecorationPercent = 5;

        /// <summary>P-46: share of wall faces that get a wall decoration, percent.</summary>
        public const int WallDecorationPercent = 8;

        /// <summary>P-46: decorations per region (floor) and wall decorations per region.</summary>
        public const int FloorDecorations = 4, WallDecorations = 2;

        /// <summary>
        /// P-46 / P-47 wall decoration indices (<c>wall_deco_&lt;i&gt;</c>, review 066 W-3 — DS-33 to name them): moss 0 = glowing mushroom
        /// cluster, 1 = dripping root (the P-47 drip source); kiln 0 = glowing vent (the P-47 smoke source), 1 = iron ring.
        /// </summary>
        public const int MossDripDecoration = 1, KilnVentDecoration = 0;

        /// <summary>
        /// P-43 wall piece. <paramref name="wallBelow"/> false → a face (the wall's front shows): <c>face_single</c> / <c>face_left</c>
        /// (only the right neighbour is a face) / <c>face_right</c> (only the left one is) / <c>face_mid</c> (both; <paramref name="alt"/> →
        /// <c>face_mid_alt</c>). true → a top: <c>top_&lt;mask&gt;</c> where <paramref name="topMask"/> has a bit for every side whose
        /// neighbour is not a top (a non-wall or a face); mask 0 with <paramref name="alt"/> → <c>top_0_alt</c>.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="topMask"/> outside 0..15 (for a top).</exception>
        public static string WallPiece(bool wallBelow, bool faceLeft, bool faceRight, int topMask, bool alt)
        {
            if (!wallBelow)
            {
                if (faceLeft && faceRight) return alt ? "face_mid_alt" : "face_mid";
                if (faceRight) return "face_left";
                if (faceLeft) return "face_right";
                return "face_single";
            }
            CheckMask(topMask, nameof(topMask));
            return topMask == 0 && alt ? "top_0_alt" : "top_" + topMask.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>P-43 eave (a non-wall cell with a wall below): <c>eave_single</c> / <c>eave_left</c> (only the right neighbour has an
        /// eave) / <c>eave_right</c> (only the left one) / <c>eave_mid</c>.</summary>
        public static string EavePiece(bool eaveLeft, bool eaveRight)
        {
            if (eaveLeft && eaveRight) return "eave_mid";
            if (eaveRight) return "eave_left";
            if (eaveLeft) return "eave_right";
            return "eave_single";
        }

        /// <summary>P-44 shore of a water cell: <c>shore_&lt;mask&gt;</c>, a bit for every side whose neighbour is not water.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="landMask"/> outside 0..15.</exception>
        public static string ShorePiece(int landMask)
        {
            CheckMask(landMask, nameof(landMask));
            return "shore_" + landMask.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// P-43 door: walls left and right → the front door <c>door_front_&lt;state&gt;</c>; else walls above and below → the side door
        /// <c>door_side_&lt;state&gt;</c>; any other shape → front. <paramref name="state"/> 0 closed, 1 half, 2 open.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="state"/> outside 0..2.</exception>
        public static string DoorPiece(bool wallsLeftRight, bool wallsUpDown, int state)
        {
            string s;
            switch (state)
            {
                case 0: s = "closed"; break;
                case 1: s = "half"; break;
                case 2: s = "open"; break;
                default: throw new ArgumentOutOfRangeException(nameof(state), "door state is 0 (closed), 1 (half) or 2 (open)");
            }
            bool side = !wallsLeftRight && wallsUpDown;
            return (side ? "door_side_" : "door_front_") + s;
        }

        /// <summary>
        /// §1.7 cell hash: FNV-1a 32 over the 16 bytes of (<paramref name="runSeed"/>, <paramref name="floor"/>, <paramref name="x"/>,
        /// <paramref name="y"/>), each 4 bytes little-endian. Picks variants, decorations and wall decorations (presentation only — the
        /// rules never read it, no Core stream is used).
        /// </summary>
        public static uint CellHash(uint runSeed, int floor, int x, int y)
        {
            uint h = 2166136261u;
            h = Add(h, runSeed);
            h = Add(h, unchecked((uint)floor));
            h = Add(h, unchecked((uint)x));
            h = Add(h, unchecked((uint)y));
            return h;
        }

        /// <summary>P-46 floor variant: 0 (40 %), 1 (40 %), 2 (15 %) or 3 = variant 0 with a decoration (5 %).</summary>
        public static int FloorVariant(uint hash)
        {
            uint r = Mix(hash) % 100u;
            if (r < 40u) return 0;
            if (r < 80u) return 1;
            if (r < 100u - DecorationPercent) return 2;
            return 3;
        }

        /// <summary>P-46: which of the region's <see cref="FloorDecorations"/> decorations a variant-3 floor cell shows.</summary>
        public static int FloorDecoration(uint hash) => (int)((Mix(hash) >> 12) % FloorDecorations);

        /// <summary>P-43 / P-46: the 50 % variant of a face (<c>face_mid_alt</c>), a top (<c>top_0_alt</c>) or a grass cell.</summary>
        public static bool Alt(uint hash) => ((Mix(hash) >> 20) & 1u) == 1u;

        /// <summary>P-46 grass variant (tall and short grass, and the front leaves of tall grass): 0 or 1, 50 % each (= <see cref="Alt"/>).</summary>
        public static int GrassVariant(uint hash) => Alt(hash) ? 1 : 0;

        /// <summary>P-46 wall decoration of a face: −1 = none (92 %), else 0 or 1 (8 % together).</summary>
        public static int WallDecoration(uint hash)
        {
            uint m = Mix(hash);
            if ((m >> 8) % 100u >= WallDecorationPercent) return -1;
            return (int)((m >> 24) % WallDecorations);
        }

        /// <summary>
        /// P-40 baked grid check of a tile picture (RGBA, R in the high byte, top row first): its right column
        /// (<paramref name="rightColumn"/>) or bottom row is one opaque colour that is the darkest colour of the picture.
        /// </summary>
        public static bool HasBakedEdge(uint[] rgba, int width, int height, bool rightColumn)
        {
            if (rgba == null || width <= 1 || height <= 1 || rgba.Length != width * height) return false;
            int n = rightColumn ? height : width;
            uint first = rightColumn ? rgba[width - 1] : rgba[(height - 1) * width];
            if ((first & 0xFFu) == 0u) return false;
            for (int i = 1; i < n; i++)
            {
                uint c = rightColumn ? rgba[i * width + width - 1] : rgba[(height - 1) * width + i];
                if (c != first) return false;
            }
            int edge = Luma(first);
            foreach (uint c in rgba)
            {
                if ((c & 0xFFu) != 0u && Luma(c) < edge) return false;
            }
            return true;
        }

        /// <summary>
        /// P-40: a copy of the picture without a baked grid — a baked right column (<see cref="HasBakedEdge"/>) is replaced by the column
        /// left of it and a baked bottom row by the row above it. Pictures without one come back as an equal copy.
        /// </summary>
        public static uint[] WithoutBakedEdges(uint[] rgba, int width, int height)
        {
            if (rgba == null) return null;
            var px = (uint[])rgba.Clone();
            if (rgba.Length != width * height || width <= 1 || height <= 1) return px;
            bool right = HasBakedEdge(rgba, width, height, true), bottom = HasBakedEdge(rgba, width, height, false);
            if (right)
            {
                for (int y = 0; y < height; y++) px[y * width + width - 1] = px[y * width + width - 2];
            }
            if (bottom)
            {
                for (int x = 0; x < width; x++) px[(height - 1) * width + x] = px[(height - 2) * width + x];
            }
            return px;
        }

        private static int Luma(uint rgba) => (int)(((rgba >> 24) * 299u + ((rgba >> 16) & 0xFFu) * 587u + ((rgba >> 8) & 0xFFu) * 114u) / 1000u);

        private static uint Add(uint h, uint value)
        {
            for (int i = 0; i < 4; i++)
            {
                h ^= (value >> (8 * i)) & 0xFFu;
                h = unchecked(h * 16777619u);
            }
            return h;
        }

        /// <summary>A 32-bit finaliser (murmur3 fmix) so the choices use well-spread bits of the FNV hash.</summary>
        private static uint Mix(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }

        private static void CheckMask(int mask, string name)
        {
            if (mask < 0 || mask > 15) throw new ArgumentOutOfRangeException(name, "a 4-bit mask (N=1, E=2, S=4, W=8) is 0..15");
        }
    }
}
