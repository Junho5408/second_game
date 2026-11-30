using Origami.Core.Game;
using UnityEngine;

namespace Origami.Runtime.Gameplay
{
    /// <summary>
    /// First-person eye camera and the 0.6 s sit/stand blend (C-193, F-002 AC-06, F-003 AC-06, ARCHITECTURE §6–7).
    /// <para>
    /// The camera is obtained lazily on the first <see cref="Tick"/> (review ORIGAMI-008 N-2): <c>Camera.main</c> (the
    /// Bootstrap / build-scene camera, made perspective here) or, if there is none, a new camera tagged MainCamera — so the order of
    /// the AfterSceneLoad hooks does not matter. The rig keeps its own pose (<see cref="Position"/>/<see cref="Rotation"/>/
    /// <see cref="FieldOfView"/>) and copies it to the camera, so tests can check the pose without a camera.
    /// </para>
    /// <para>
    /// Walking (no blend): position = (x, <see cref="EyeHeight"/>, z) of the invisible body <b>exactly</b> (no follow, lag or bob),
    /// rotation = <c>Quaternion.Euler(−pitch, yaw, 0)</c> (roll 0), FOV <see cref="WalkFieldOfView"/>, near clip <see cref="WalkNearClip"/>.
    /// Seated: <c>FoldTable.GetSeatedCameraPose</c> (read every frame, so the seated orbit/zoom keep working) with FOV
    /// <see cref="SeatedFieldOfView"/>. A mode change between the two starts a blend of <see cref="BlendDuration"/> seconds from
    /// the pose and FOV at that moment to the live target: s = smoothstep(t / 0.6) = 3u² − 2u³ for the position (Lerp), the rotation
    /// (Slerp) and the FOV (Lerp); near clip <see cref="SeatedNearClip"/> from the start of a blend until a stand-up blend ends.
    /// New day / new run (<see cref="Snap"/>) jumps without a blend. No own Update — <see cref="OrigamiApp"/> calls <see cref="Tick"/>.
    /// </para>
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public const float EyeHeight = 1.55f, WalkFieldOfView = 60f, SeatedFieldOfView = 50f, BlendDuration = 0.6f;
        public const float WalkNearClip = 0.1f, SeatedNearClip = 0.01f;

        private const float FarClip = 60f;
        private static readonly Color Background = new Color(0.11f, 0.12f, 0.16f);

        private OrigamiApp _app;
        private Camera _camera;
        private bool _ownsCamera;
        private bool _hasPose;
        private bool _seated;
        private bool _blending;
        private float _blendTime;
        private Vector3 _fromPos;
        private Quaternion _fromRot = Quaternion.identity;
        private float _fromFov = WalkFieldOfView;

        /// <summary>Seated and the sit blend has finished: the rig is at the folding view.</summary>
        public bool InSeatedView => _seated && !_blending;

        /// <summary>A 0.6 s sit or stand-up blend is in progress (move/look input is ignored meanwhile).</summary>
        public bool Blending => _blending;

        /// <summary>
        /// Ray through the screen centre after the last Tick: origin = the rig position, direction = its forward (the same line as
        /// <c>Camera.ViewportPointToRay(0.5, 0.5)</c>, but independent of the camera object and its near plane).
        /// </summary>
        public Ray CentreRay => new Ray(Position, Rotation * Vector3.forward);

        /// <summary>Current pose of the rig (world).</summary>
        internal Vector3 Position { get; private set; }

        internal Quaternion Rotation { get; private set; } = Quaternion.identity;

        /// <summary>Vertical field of view the rig applies (60 walking, 50 seated, blended in between).</summary>
        internal float FieldOfView { get; private set; } = WalkFieldOfView;

        /// <summary>Seconds into the current blend (0 when none).</summary>
        internal float BlendTime => _blending ? _blendTime : 0f;

        /// <summary>The controlled camera (null before the first Tick unless set with <see cref="UseCamera"/>).</summary>
        internal Camera Camera => _camera != null ? _camera : null;

        /// <summary>Near clip plane the rig applies (walking 0.1; seated and during any blend 0.01).</summary>
        internal float NearClip => _seated || _blending ? SeatedNearClip : WalkNearClip;

        internal void Bind(OrigamiApp app)
        {
            _app = app;
        }

        /// <summary>Uses <paramref name="camera"/> instead of acquiring <c>Camera.main</c> (tests; null = acquire lazily again).</summary>
        internal void UseCamera(Camera camera)
        {
            _camera = camera;
            _ownsCamera = false;
            if (camera != null) Setup(camera);
        }

        /// <summary>
        /// Teleport (new day, new run, debug states): any blend ends and the next Tick jumps straight to the target of the current mode.
        /// </summary>
        internal void Snap()
        {
            _hasPose = false;
            _blending = false;
            _blendTime = 0f;
            _seated = _app != null && OrigamiApp.SitsAtTable(_app.Flow.Snapshot.Mode);
        }

        /// <summary>
        /// Tells the rig whether the player sits (called by <see cref="OrigamiApp"/> in the frame the mode changes, so
        /// <see cref="Blending"/> is already true in that frame; <see cref="Tick"/> calls it as well). A change starts a blend from the
        /// current pose; no change does nothing.
        /// </summary>
        internal void SetSeated(bool seated)
        {
            if (seated == _seated) return;
            _seated = seated;
            if (!_hasPose)
            {
                _blending = false;   // nothing drawn yet: jump
                return;
            }
            _blending = true;
            _blendTime = 0f;
            _fromPos = Position;
            _fromRot = Rotation;
            _fromFov = FieldOfView;
        }

        /// <summary>One frame (dt seconds, NaN/negative → 0). See the class remarks.</summary>
        public void Tick(float dt)
        {
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            if (_app == null) return;
            EnsureCamera();

            SetSeated(OrigamiApp.SitsAtTable(_app.Flow.Snapshot.Mode));   // v3 T12: the boss night is the seated fold view (C-393)
            Target(out var pos, out var rot, out var fov);
            if (_blending)
            {
                _blendTime = Mathf.Min(BlendDuration, _blendTime + dt);
                float u = BlendDuration <= 0f ? 1f : Mathf.Clamp01(_blendTime / BlendDuration);
                float s = u * u * (3f - 2f * u);
                Position = Vector3.Lerp(_fromPos, pos, s);
                Rotation = Quaternion.Slerp(_fromRot, rot, s);
                FieldOfView = Mathf.Lerp(_fromFov, fov, s);
                if (u >= 1f)
                {
                    _blending = false;
                    _blendTime = 0f;
                }
            }
            else
            {
                Position = pos;
                Rotation = rot;
                FieldOfView = fov;
            }
            _hasPose = true;
            Apply();
        }

        /// <summary>Eye pose of a body at <paramref name="xz"/> looking at yaw/pitch (degrees).</summary>
        internal static void EyePose(Vector2 xz, float yaw, float pitch, out Vector3 position, out Quaternion rotation)
        {
            position = new Vector3(xz.x, EyeHeight, xz.y);
            rotation = Quaternion.Euler(-pitch, yaw, 0f);
        }

        private void Target(out Vector3 pos, out Quaternion rot, out float fov)
        {
            if (_seated)
            {
                var table = _app.Table;
                if (table != null)
                {
                    table.GetSeatedCameraPose(out pos, out rot);
                    fov = SeatedFieldOfView;
                    return;
                }
            }
            EyePose(_app.CharacterPosition, _app.CharacterYaw, _app.CharacterPitch, out pos, out rot);
            fov = _seated ? SeatedFieldOfView : WalkFieldOfView;
        }

        private void EnsureCamera()
        {
            if (_camera != null) return;
            var main = Camera.main;
            if (main != null)
            {
                _camera = main;
                _ownsCamera = false;
            }
            else
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                _camera = go.AddComponent<Camera>();
                _ownsCamera = true;
            }
            Setup(_camera);
        }

        private static void Setup(Camera cam)
        {
            cam.orthographic = false;
            cam.fieldOfView = WalkFieldOfView;
            cam.farClipPlane = FarClip;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
        }

        private void Apply()
        {
            if (_camera == null) return;
            var t = _camera.transform;
            t.SetPositionAndRotation(Position, Rotation);
            _camera.fieldOfView = FieldOfView;
            _camera.nearClipPlane = NearClip;
        }

        private void OnDestroy()
        {
            if (_ownsCamera && _camera != null) Destroy(_camera.gameObject);
        }
    }
}
