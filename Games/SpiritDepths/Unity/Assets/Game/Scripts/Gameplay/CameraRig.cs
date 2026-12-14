using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Orthographic board camera (IC-21g, P-07): integer zoom (one cell = 16 × <see cref="Zoom"/> screen pixels) that follows the
    /// hero's <b>picture</b> smoothly and keeps it at the centre of the P-60 board safe area (<see cref="UiZoom.BoardSafeArea"/>). There
    /// is no map-edge clamp (outside the map is the dark of the cave). Plain class; GameApp calls, in frame step 6,
    /// <see cref="SetScreen"/>, <see cref="Follow"/> (or <see cref="Snap"/> on a new floor / AttachHost) and <see cref="Tick"/>.
    /// <para><see cref="Position"/> follows <see cref="Target"/> with <see cref="Ease.Exp"/> (k = <see cref="FollowK"/> = 18/s; for
    /// 1 s after the target jumped ≥ 4 cells in one frame k = <see cref="TeleportK"/> = 6/s) and sticks to it when less than half a
    /// screen pixel is left — no overshoot. The camera transform gets <see cref="Position"/> rounded to whole screen pixels (P-07
    /// AC-03). A screen size change snaps in that frame.</para>
    /// </summary>
    public sealed class CameraRig
    {
        public const float FollowK = 18f, TeleportK = 6f, ArrivalPanK = 5f, ReturnK = 6f, LookK = 6f;

        /// <summary>Screen height per zoom step: 720 → ×2, 1080 → ×3 (about 22 rows visible).</summary>
        public const int PixelsPerZoomStep = 360;

        /// <summary>A target jump of at least this many cells in one frame is a teleport (P-07).</summary>
        public const float TeleportCells = 4f;

        /// <summary>How long the slower teleport k lasts (seconds).</summary>
        public const float TeleportSeconds = 1f;

        private int _screenW, _screenH;
        private Rect _safe;
        private bool _hasTarget;
        private bool _snapNext;
        private float _k = FollowK;
        private float _slowLeft;
        private Vector2 _focus;

        public CameraRig(Camera camera)
        {
            Camera = camera;
            if (camera == null) return;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }

        /// <summary>null when the app has no camera (nothing is written then; the model still works).</summary>
        public Camera Camera { get; }

        public int Zoom { get; private set; } = 1;

        /// <summary>Camera centre the rig moves to (world units).</summary>
        public Vector2 Target { get; private set; }

        /// <summary>Current camera centre (world units, before the pixel rounding of the transform).</summary>
        public Vector2 Position { get; private set; }

        /// <summary>The k used by the last <see cref="Tick"/> (tests).</summary>
        public float CurrentK => _slowLeft > 0f ? Mathf.Min(_k, TeleportK) : _k;

        /// <summary>Settings.ZoomOffset (−1..+1), stored by AppSettings.Apply (IC-21k). 058 only keeps it; 068 adds it to <see cref="Zoom"/>.</summary>
        public int ZoomOffset { get; set; }

        /// <summary>The safe area of the current screen (GUI pixels).</summary>
        public Rect SafeArea => _safe;

        /// <summary>max(1, RoundToInt(h / 360)) — unchanged (Mathf.RoundToInt rounds .5 to even: 900 px → 2). Not UiZoom.U.</summary>
        public static int ZoomFor(int screenHeight) => Mathf.Max(1, Mathf.RoundToInt(screenHeight / (float)PixelsPerZoomStep));

        /// <summary>The screen size (pixels): zoom, orthographic size and safe area. A changed size (after the first) snaps at the next
        /// <see cref="Follow"/>/<see cref="Tick"/> (P-07 edge case). Sizes ≤ 0 are ignored.</summary>
        public void SetScreen(int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            if (width == _screenW && height == _screenH) return;
            bool first = _screenW == 0;
            _screenW = width;
            _screenH = height;
            Zoom = ZoomFor(height);
            _safe = UiZoom.BoardSafeArea(width, height);
            if (Camera != null) Camera.orthographicSize = height / (2f * BoardView.CellPixels * Zoom);
            if (!first) _snapNext = true;
        }

        /// <summary>Every frame (step 6): the target becomes the camera centre that puts <paramref name="heroSpriteCenter"/> (world
        /// units) at the safe-area centre (P-07).</summary>
        public void Follow(Vector2 heroSpriteCenter) => SetTarget(heroSpriteCenter, FollowK);

        /// <summary>Puts <paramref name="focus"/> at the safe-area centre with follow speed <paramref name="k"/>. No edge clamp. The first
        /// target snaps; a jump of ≥ 4 cells in one frame uses <see cref="TeleportK"/> for 1 s.</summary>
        public void SetTarget(Vector2 focus, float k = FollowK)
        {
            _focus = focus;
            Vector2 next = CentreFor(focus);
            if (!_hasTarget || _snapNext)
            {
                Target = next;
                Position = next;
                _hasTarget = true;
                _snapNext = false;
                _slowLeft = 0f;
                _k = k;
                Write();
                return;
            }
            if ((next - Target).magnitude >= TeleportCells - 1e-4f) _slowLeft = TeleportSeconds;
            Target = next;
            _k = k;
        }

        /// <summary>Jumps to <paramref name="focus"/> at the safe-area centre now (new floor, AttachHost, screen size).</summary>
        public void Snap(Vector2 focus)
        {
            _snapNext = true;
            SetTarget(focus, FollowK);
        }

        /// <summary>Exponential follow towards <see cref="Target"/>, then writes the pixel-rounded position to the camera.</summary>
        public void Tick(float dt)
        {
            if (!_hasTarget) return;
            if (_snapNext)
            {
                Snap(_focus);
                return;
            }
            if (dt > 0f)
            {
                float k = CurrentK;
                float x = Ease.Exp(Position.x, Target.x, k, dt);
                float y = Ease.Exp(Position.y, Target.y, k, dt);
                Position = new Vector2(x, y);
                float unit = BoardView.CellPixels * Zoom;
                if ((Target - Position).magnitude * unit < 0.5f) Position = Target;
                if (_slowLeft > 0f) _slowLeft -= dt;
            }
            Write();
        }

        /// <summary>Screen pixels from the camera centre to a world point (tests: where a cell is drawn). Uses the GUI y direction.</summary>
        public Vector2 GuiPointOf(Vector2 world, Vector2 cameraCentre)
        {
            float unit = BoardView.CellPixels * Zoom;
            return new Vector2(_screenW / 2f + (world.x - cameraCentre.x) * unit, _screenH / 2f - (world.y - cameraCentre.y) * unit);
        }

        /// <summary>The camera centre (world units) that shows <paramref name="focus"/> at the safe-area centre.</summary>
        public Vector2 CentreFor(Vector2 focus)
        {
            if (_screenW <= 0 || _screenH <= 0) return focus;
            float unit = BoardView.CellPixels * Zoom;
            float sx = _safe.x + _safe.width / 2f, sy = _safe.y + _safe.height / 2f;
            return new Vector2(focus.x - (sx - _screenW / 2f) / unit, focus.y - (_screenH / 2f - sy) / unit);
        }

        /// <summary>The camera transform position (world units, rounded to whole screen pixels); no camera → the rounded position.</summary>
        public Vector2 PixelPosition
        {
            get
            {
                float unit = BoardView.CellPixels * Zoom;
                return new Vector2(Mathf.Round(Position.x * unit) / unit, Mathf.Round(Position.y * unit) / unit);
            }
        }

        private void Write()
        {
            if (Camera == null) return;
            Vector2 p = PixelPosition;
            Camera.transform.position = new Vector3(p.x, p.y, -10f);
        }
    }
}
