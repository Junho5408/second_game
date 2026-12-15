using SpiritDepths.Core.Util;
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
    /// <para><b>Looking</b> (059, P-57 / F-028 "카메라"): <see cref="LookAt"/> (Tab / danger tag on a target whose cell is not wholly
    /// inside the safe area — <see cref="CellInSafeArea"/>) moves the target there with k = <see cref="LookK"/>; while
    /// <see cref="Looking"/> <see cref="Follow"/> leaves the target alone. <see cref="ReturnToHero"/> (the next command goes to Core)
    /// ends it and the following <see cref="Follow"/> targets the hero with k = <see cref="ReturnK"/> until the camera got there (P-65
    /// return curve). A snap (new floor, AttachHost) also ends it.</para>
    /// <para><b>Zoom and drag-look</b> (068, P-65 / F-027 8): <see cref="Zoom"/> = max(1, <see cref="ZoomFor"/>(h) + <see cref="ZoomOffset"/>).
    /// <see cref="StepZoom"/> (wheel, 확대/축소 keys) changes the offset by the F-027 rules; a changed step moves <see cref="Scale"/> there
    /// over <see cref="ZoomSeconds"/> with OutQuad, keeping the focus (the hero, or the looked-at point) at the safe-area centre, and
    /// ends on the whole step. <see cref="Pan"/> (the router's drag-look) moves the camera 1:1 with the mouse (grab style) and
    /// makes it <see cref="Looking"/>; the centre is clamped to the map (<see cref="SetMapSize"/>) plus <see cref="DragMarginCells"/>.
    /// <see cref="CellAt"/> is the screen → cell mapping of the current camera (InputReader). All of it is presentation only.</para>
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
        private bool _returning;
        private float _arrivalLeft;
        private bool _arrivalHold;
        private int _auto = 1;
        private int _zoomOffset;
        private float _zoomFrom = 1f;
        private float _zoomElapsed = ZoomSeconds;
        private int _mapW, _mapH;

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

        /// <summary>The zoom step (068, F-027 8): max(1, <see cref="ZoomFor"/>(h) + <see cref="ZoomOffset"/>). During a zoom transition
        /// it is already the new step; <see cref="Scale"/> is the drawn (fractional) one.</summary>
        public int Zoom { get; private set; } = 1;

        /// <summary>P-65: the drawn scale (screen pixels per art pixel): <see cref="Zoom"/> except during the 0.15 s OutQuad zoom
        /// transition, when it lies between the old and the new step.</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>P-65 zoom transition length (seconds).</summary>
        public const float ZoomSeconds = 0.15f;

        /// <summary>A transition this close to <see cref="ZoomSeconds"/> ends (float sums of frame times, e.g. 10 × 0.015).</summary>
        private const float ZoomEndEpsilon = 1e-5f;

        /// <summary>P-65: the drag-look camera centre stays inside the map rectangle plus this many cells.</summary>
        public const int DragMarginCells = 4;

        /// <summary>A zoom transition runs (<see cref="Scale"/> ≠ <see cref="Zoom"/>).</summary>
        public bool ZoomTransitioning => _zoomElapsed < ZoomSeconds;

        /// <summary>Camera centre the rig moves to (world units).</summary>
        public Vector2 Target { get; private set; }

        /// <summary>Current camera centre (world units, before the pixel rounding of the transform).</summary>
        public Vector2 Position { get; private set; }

        /// <summary>The k used by the last <see cref="Tick"/> (tests).</summary>
        public float CurrentK => _arrivalLeft > 0f ? ArrivalPanK : _slowLeft > 0f ? Mathf.Min(_k, TeleportK) : _k;

        /// <summary>P-21 (062): seconds of the arrival pan left (k = <see cref="ArrivalPanK"/>); 0 = normal follow.</summary>
        public float ArrivalLeft => _arrivalLeft;

        /// <summary>P-21 arrival pan length.</summary>
        public const float ArrivalSeconds = 1.0f;

        /// <summary>
        /// P-21 (062): at the fade-in start of a floor / continue card the camera is one cell north of its target and then eases to it
        /// with k = 5 for 1.0 s (no move on this frame's Tick), then normal follow. No target yet → nothing.
        /// </summary>
        public void ArrivalPan()
        {
            if (!_hasTarget) return;
            Looking = false;
            _returning = false;
            _snapNext = false;
            _slowLeft = 0f;
            Position = Target + new Vector2(0f, 1f);
            _arrivalLeft = ArrivalSeconds;
            _arrivalHold = true;
            Write();
        }

        /// <summary>Settings.ZoomOffset (−1..+1, clamped), set by AppSettings.Apply (IC-21k) and <see cref="StepZoom"/>. 068 adds it to
        /// <see cref="Zoom"/>; setting it directly snaps to the new step (no transition — boot, settings).</summary>
        public int ZoomOffset
        {
            get => _zoomOffset;
            set
            {
                _zoomOffset = Mathf.Clamp(value, -1, 1);
                ApplyZoom(false);
            }
        }

        /// <summary>
        /// 068 (F-027 8, P-65): one zoom input (+1 = in: wheel up, 확대, keypad +; −1 = out). +1 is ignored when the offset is already +1;
        /// −1 when it is already −1 or the step is already at most 1 (auto + offset ≤ 1). Any other input changes the offset by one;
        /// when the step changes the transition starts (a change that leaves the step as it is plays nothing). Returns whether the
        /// offset changed (the caller saves it). 0 → false.
        /// </summary>
        public bool StepZoom(int delta)
        {
            if (delta > 0)
            {
                if (_zoomOffset >= 1) return false;
                _zoomOffset++;
            }
            else if (delta < 0)
            {
                if (_zoomOffset <= -1 || _auto + _zoomOffset <= 1) return false;
                _zoomOffset--;
            }
            else return false;
            ApplyZoom(true);
            return true;
        }

        /// <summary>Recomputes <see cref="Zoom"/>; a changed step either starts the transition (<paramref name="animate"/>, from the
        /// scale drawn now) or snaps. An unchanged step changes nothing (a running transition goes on).</summary>
        private void ApplyZoom(bool animate)
        {
            int next = Mathf.Max(1, _auto + _zoomOffset);
            if (next == Zoom) return;
            Zoom = next;
            if (animate && _hasTarget && _screenH > 0)
            {
                _zoomFrom = Scale;
                _zoomElapsed = 0f;
            }
            else
            {
                _zoomElapsed = ZoomSeconds;
                SetScale(next);
            }
        }

        /// <summary>Changes the drawn scale keeping the points the camera position and the target show at the safe-area centre.</summary>
        private void SetScale(float scale)
        {
            if (_hasTarget && _screenH > 0)
            {
                Vector2 posFocus = FocusAt(Position), targetFocus = FocusAt(Target);
                Scale = scale;
                Position = CentreFor(posFocus);
                Target = CentreFor(targetFocus);
            }
            else Scale = scale;
            WriteSize();
        }

        private void WriteSize()
        {
            if (Camera != null && _screenH > 0) Camera.orthographicSize = _screenH / (2f * BoardView.CellPixels * Scale);
        }

        /// <summary>068 (P-65): the floor size in cells for the drag-look clamp (GameApp, frame step 6). ≤ 0 → no clamp.</summary>
        public void SetMapSize(int width, int height)
        {
            _mapW = width;
            _mapH = height;
        }

        /// <summary>
        /// 068 (P-65 drag-look, IC-21g): moves the camera by <paramref name="deltaWorld"/> (world units) at once — position and target,
        /// no easing — clamped so the centre stays inside the map rectangle plus <see cref="DragMarginCells"/> (<see cref="SetMapSize"/>;
        /// none → no clamp). <see cref="Looking"/> and <see cref="Panning"/> become true; the arrival pan and a return end.
        /// <see cref="ReturnToHero"/> (the next command) brings the camera back. No target yet → nothing.
        /// </summary>
        public void Pan(Vector2 deltaWorld)
        {
            if (!_hasTarget) return;
            Vector2 c = Position + deltaWorld;
            if (_mapW > 0 && _mapH > 0)
            {
                c.x = Mathf.Clamp(c.x, -DragMarginCells, _mapW + DragMarginCells);
                c.y = Mathf.Clamp(c.y, -_mapH - DragMarginCells, DragMarginCells);
            }
            Looking = true;
            Panning = true;
            _returning = false;
            _arrivalLeft = 0f;
            _arrivalHold = false;
            _slowLeft = 0f;
            Position = c;
            Target = c;
            _focus = FocusAt(c);
            Write();
        }

        /// <summary>068: the drag-look's button went up — <see cref="Panning"/> ends; the camera stays where it was dragged
        /// (<see cref="Looking"/>) until <see cref="ReturnToHero"/>.</summary>
        public void EndPan() => Panning = false;

        /// <summary>068: a drag-look moves the camera now (between the first <see cref="Pan"/> and <see cref="EndPan"/>).</summary>
        public bool Panning { get; private set; }

        /// <summary>068: world units per screen pixel now (1 / (16 × <see cref="Scale"/>)).</summary>
        public float WorldPerPixel => 1f / (BoardView.CellPixels * Scale);

        /// <summary>068 (P-65 "클릭한 칸 계산은 지금 카메라 기준"): the board cell under GUI point <paramref name="gui"/> (top-left origin,
        /// screen pixels) for the camera as written now (pixel-rounded position, drawn scale; the shake is left out). The cell may be
        /// off the map — the caller checks bounds.</summary>
        public Pos CellAt(Vector2 gui)
        {
            float unit = BoardView.CellPixels * Scale;
            Vector2 p = PixelPosition;
            float wx = p.x + (gui.x - _screenW / 2f) / unit;
            float wy = p.y - (gui.y - _screenH / 2f) / unit;
            return new Pos(Mathf.FloorToInt(wx), Mathf.FloorToInt(-wy));
        }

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
            _auto = ZoomFor(height);
            _safe = UiZoom.BoardSafeArea(width, height);
            Zoom = Mathf.Max(1, _auto + _zoomOffset);
            _zoomElapsed = ZoomSeconds;
            Scale = Zoom;
            WriteSize();
            if (!first) _snapNext = true;
        }

        /// <summary>Every frame (step 6): the target becomes the camera centre that puts <paramref name="heroSpriteCenter"/> (world
        /// units) at the safe-area centre (P-07). While <see cref="Looking"/> nothing changes; after <see cref="ReturnToHero"/> the
        /// speed is <see cref="ReturnK"/> until the camera reached the hero.</summary>
        public void Follow(Vector2 heroSpriteCenter)
        {
            if (Looking) return;
            SetTarget(heroSpriteCenter, _returning ? ReturnK : FollowK);
        }

        /// <summary>059: a look (Tab / danger tag, P-57; 068 drag-look) holds the target away from the hero.</summary>
        public bool Looking { get; private set; }

        /// <summary>059 (P-57): <see cref="Looking"/> = true and the target puts <paramref name="focus"/> (world units) at the
        /// safe-area centre with speed <paramref name="k"/>. Callers use it only when the cell is not <see cref="CellInSafeArea"/>.</summary>
        public void LookAt(Vector2 focus, float k = LookK)
        {
            Looking = true;
            _returning = false;
            SetTarget(focus, k);
        }

        /// <summary>059 (P-65 return): ends a look; the next <see cref="Follow"/> moves to the hero with k = <see cref="ReturnK"/>. Not
        /// looking → nothing changes.</summary>
        public void ReturnToHero()
        {
            if (!Looking) return;
            Looking = false;
            _returning = true;
        }

        /// <summary>
        /// 059 (F-028 "카메라"): the whole cell lies inside the board safe area (<see cref="SafeArea"/>, GUI pixels) at the camera's
        /// current position. Cells under the log / party panel / guide column count as inside (they are not cut out of the safe area).
        /// No screen yet → true (nothing to move).
        /// </summary>
        public bool CellInSafeArea(Pos cell)
        {
            if (_screenW <= 0 || _screenH <= 0 || !_hasTarget) return true;
            Vector2 topLeft = GuiPointOf(new Vector2(cell.X, -cell.Y), Position);
            Vector2 bottomRight = GuiPointOf(new Vector2(cell.X + 1, -cell.Y - 1), Position);
            const float eps = 1e-3f;
            return topLeft.x >= _safe.xMin - eps && topLeft.y >= _safe.yMin - eps &&
                   bottomRight.x <= _safe.xMax + eps && bottomRight.y <= _safe.yMax + eps;
        }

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
            if (ZoomTransitioning)
            {
                _zoomElapsed = ZoomSeconds;
                Scale = Zoom;
                WriteSize();
            }
            _arrivalLeft = 0f;
            _arrivalHold = false;
            Looking = false;
            _returning = false;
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
            if (ZoomTransitioning && dt > 0f)
            {
                _zoomElapsed += dt;
                if (_zoomElapsed >= ZoomSeconds - ZoomEndEpsilon) _zoomElapsed = ZoomSeconds;   // frame times summed in float
                float t = _zoomElapsed / ZoomSeconds;
                SetScale(_zoomElapsed >= ZoomSeconds ? Zoom : Mathf.Lerp(_zoomFrom, Zoom, Ease.Apply(EaseKind.OutQuad, t)));
            }
            if (_arrivalHold)
            {
                _arrivalHold = false;   // the pan's first frame shows the start position (P-21 AC-01) — one cell north of this frame's target
                Position = Target + new Vector2(0f, 1f);
                Write();
                return;
            }
            if (dt > 0f)
            {
                float k = CurrentK;
                float x = Ease.Exp(Position.x, Target.x, k, dt);
                float y = Ease.Exp(Position.y, Target.y, k, dt);
                Position = new Vector2(x, y);
                float unit = BoardView.CellPixels * Scale;
                if ((Target - Position).magnitude * unit < 0.5f) Position = Target;
                if (_slowLeft > 0f) _slowLeft -= dt;
                if (_arrivalLeft > 0f) _arrivalLeft -= dt;
                if (_returning && Position == Target) _returning = false;
            }
            Write();
        }

        /// <summary>Screen pixels from the camera centre to a world point (tests: where a cell is drawn). Uses the GUI y direction.</summary>
        public Vector2 GuiPointOf(Vector2 world, Vector2 cameraCentre)
        {
            float unit = BoardView.CellPixels * Scale;
            return new Vector2(_screenW / 2f + (world.x - cameraCentre.x) * unit, _screenH / 2f - (world.y - cameraCentre.y) * unit);
        }

        /// <summary>The camera centre (world units) that shows <paramref name="focus"/> at the safe-area centre.</summary>
        public Vector2 CentreFor(Vector2 focus)
        {
            if (_screenW <= 0 || _screenH <= 0) return focus;
            float unit = BoardView.CellPixels * Scale;
            float sx = _safe.x + _safe.width / 2f, sy = _safe.y + _safe.height / 2f;
            return new Vector2(focus.x - (sx - _screenW / 2f) / unit, focus.y - (_screenH / 2f - sy) / unit);
        }

        /// <summary>The inverse of <see cref="CentreFor"/>: the world point a camera centre shows at the safe-area centre.</summary>
        public Vector2 FocusAt(Vector2 centre)
        {
            if (_screenW <= 0 || _screenH <= 0) return centre;
            float unit = BoardView.CellPixels * Scale;
            float sx = _safe.x + _safe.width / 2f, sy = _safe.y + _safe.height / 2f;
            return new Vector2(centre.x + (sx - _screenW / 2f) / unit, centre.y + (_screenH / 2f - sy) / unit);
        }

        /// <summary>The camera transform position (world units, rounded to whole screen pixels); no camera → the rounded position.</summary>
        public Vector2 PixelPosition
        {
            get
            {
                float unit = BoardView.CellPixels * Scale;
                return new Vector2(Mathf.Round(Position.x * unit) / unit, Mathf.Round(Position.y * unit) / unit);
            }
        }

        /// <summary>060 (P-11): the board's shake; its whole-ap <see cref="ShakeState.Offset"/> is added when the camera is written.</summary>
        public ShakeState Shake { get; set; }

        /// <summary>The shake offset added now (whole ap; none → zero).</summary>
        public Vector2Int ShakeOffset => Shake != null ? Shake.Offset : Vector2Int.zero;

        private void Write()
        {
            if (Camera == null) return;
            Vector2 p = PixelPosition;
            Vector2Int shake = ShakeOffset;
            Camera.transform.position = new Vector3(p.x + shake.x / (float)BoardView.CellPixels, p.y + shake.y / (float)BoardView.CellPixels, -10f);
        }
    }
}
