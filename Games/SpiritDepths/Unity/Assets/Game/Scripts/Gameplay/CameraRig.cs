using SpiritDepths.Runtime.UI;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Orthographic board camera (ARCHITECTURE §9): integer zoom (one cell = 16 × <see cref="Zoom"/> screen pixels), follows a
    /// world point (the hero's sprite) and stops at the map edge; a map smaller than the view is centred. Plain class —
    /// GameApp calls <see cref="Follow"/> every frame.
    /// <para>HUD-safe area (SPIRITDEPTHS-028): after the edge clamp the camera moves just enough to keep the hero's cell inside
    /// <see cref="UiLayout.BoardSafeArea"/> — the screen part no HUD panel (party column, floor/time column, boss-bar slot, log,
    /// bottom bar) covers. Near a map edge or corner the map may then leave a dark margin under the HUD instead of hiding the hero
    /// behind a panel. Per axis the hero's on-screen position is clamped into the area, so the camera never jumps. The area is
    /// cached per screen size (no per-frame allocation).</para>
    /// </summary>
    public sealed class CameraRig
    {
        /// <summary>Screen height per zoom step: 720 → ×2, 1080 → ×3 (about 22 rows visible).</summary>
        public const int PixelsPerZoomStep = 360;

        private int _safeWidth = -1, _safeHeight = -1;
        private Rect _safe;

        public CameraRig(Camera camera)
        {
            Camera = camera;
            if (camera == null) return;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }

        /// <summary>null when the app has no camera (nothing happens then).</summary>
        public Camera Camera { get; }

        public int Zoom { get; private set; } = 1;

        public static int ZoomFor(int screenHeight) => Mathf.Max(1, Mathf.RoundToInt(screenHeight / (float)PixelsPerZoomStep));

        /// <summary>The HUD-free screen rectangle (pixels, top-left origin) used by the last <see cref="Follow"/>; before the first
        /// call an empty rectangle.</summary>
        public Rect SafeArea => _safe;

        /// <summary>Centres on <paramref name="focus"/> (world units, cell (x, y) centre = (x + 0.5, −y − 0.5)) clamped to the
        /// map <paramref name="mapWidth"/> × <paramref name="mapHeight"/> cells, then moves just enough to keep the focus cell inside
        /// <see cref="SafeArea"/> (see the class remarks).</summary>
        public void Follow(Vector2 focus, int mapWidth, int mapHeight, int screenWidth, int screenHeight)
        {
            if (Camera == null || screenWidth <= 0 || screenHeight <= 0) return;
            Zoom = ZoomFor(screenHeight);
            float unitPixels = BoardView.CellPixels * Zoom;
            float halfH = screenHeight / (2f * unitPixels);
            float halfW = halfH * screenWidth / screenHeight;
            Camera.orthographicSize = halfH;
            float x = Clamp(focus.x, halfW, mapWidth);
            float y = -Clamp(-focus.y, halfH, mapHeight);

            Rect safe = SafeAreaFor(screenWidth, screenHeight);
            // Distance (world units) from the view's left edge to the focus cell's left edge, kept in [safe left, safe right − 1].
            float dx = focus.x - 0.5f - (x - halfW);
            x += dx - KeepIn(dx, safe.xMin / unitPixels, safe.xMax / unitPixels);
            // Distance from the view's top edge down to the focus cell's top edge (world y grows upwards, screen y downwards).
            float dy = y + halfH - (focus.y + 0.5f);
            y += KeepIn(dy, safe.yMin / unitPixels, safe.yMax / unitPixels) - dy;

            // Snap to whole screen pixels so the point-filtered sprites stay crisp.
            x = Mathf.Round(x * unitPixels) / unitPixels;
            y = Mathf.Round(y * unitPixels) / unitPixels;
            Camera.transform.position = new Vector3(x, y, -10f);
        }

        private Rect SafeAreaFor(int screenWidth, int screenHeight)
        {
            if (screenWidth != _safeWidth || screenHeight != _safeHeight)
            {
                _safe = UiLayout.BoardSafeArea(screenWidth, screenHeight);
                _safeWidth = screenWidth;
                _safeHeight = screenHeight;
            }
            return _safe;
        }

        /// <summary>A one-cell span starting at <paramref name="d"/> kept inside [lo, hi]; a range narrower than a cell → centred.</summary>
        private static float KeepIn(float d, float lo, float hi)
        {
            if (hi - lo < 1f) return (lo + hi - 1f) / 2f;
            return Mathf.Clamp(d, lo, hi - 1f);
        }

        private static float Clamp(float v, float half, int size)
        {
            if (size <= 0) return v;
            if (2f * half >= size) return size / 2f;
            return Mathf.Clamp(v, half, size - half);
        }
    }
}
