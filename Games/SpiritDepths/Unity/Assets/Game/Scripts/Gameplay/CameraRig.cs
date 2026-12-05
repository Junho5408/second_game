using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Orthographic board camera (ARCHITECTURE §9): integer zoom (one cell = 16 × <see cref="Zoom"/> screen pixels), follows a
    /// world point (the hero's sprite) and stops at the map edge; a map smaller than the view is centred. Plain class —
    /// GameApp calls <see cref="Follow"/> every frame.
    /// </summary>
    public sealed class CameraRig
    {
        /// <summary>Screen height per zoom step: 720 → ×2, 1080 → ×3 (about 22 rows visible).</summary>
        public const int PixelsPerZoomStep = 360;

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

        /// <summary>Centres on <paramref name="focus"/> (world units, cell (x, y) centre = (x + 0.5, −y − 0.5)) clamped to the
        /// map <paramref name="mapWidth"/> × <paramref name="mapHeight"/> cells.</summary>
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
            // Snap to whole screen pixels so the point-filtered sprites stay crisp.
            x = Mathf.Round(x * unitPixels) / unitPixels;
            y = Mathf.Round(y * unitPixels) / unitPixels;
            Camera.transform.position = new Vector3(x, y, -10f);
        }

        private static float Clamp(float v, float half, int size)
        {
            if (size <= 0) return v;
            if (2f * half >= size) return size / 2f;
            return Mathf.Clamp(v, half, size - half);
        }
    }
}
