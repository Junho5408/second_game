using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Origami.Runtime.Gameplay;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// CI screenshot tour (ORIGAMI-022, Docs/research/2026-11-29-artdir-plan.md + -critique.md B1–B4). Debug tool, not gameplay.
    /// <para>
    /// <b>Activation:</b> only with our own player argument <c>-origami-shots &lt;dir&gt;</c> (<see cref="Argument"/>; Unity has no
    /// built-in screenshot argument), or from a PlayMode test through <see cref="Begin"/>. Without it nothing is created.
    /// The argument ships in the release player (critique B4, accepted and recorded in DECISIONS by the Orchestrator).
    /// </para>
    /// <para>
    /// <b>Tour:</b> for each <see cref="ShotPoses.All"/> row: drive the game state with <c>OrigamiApp.DebugApplyState</c>
    /// (seated, sheet, day, overlays closed), with <c>OrigamiApp.CameraRigSuspended</c> set so the rig does not move the camera,
    /// place <c>Camera.main</c>, wait a number of <b>rendered frames</b> (<see cref="FirstPoseFrames"/>, then <see cref="PoseFrames"/>),
    /// then save <c>&lt;name&gt;.png</c> (the real screen incl. IMGUI, <c>ScreenCapture</c>, player only) and <c>&lt;name&gt;_rt.png</c>
    /// (camera rendered into a <see cref="Width"/>×<see cref="Height"/> RenderTexture, no IMGUI). Finally writes
    /// <see cref="ReportFile"/> and, in the player, quits with an <see cref="ExitCode"/>. Hard limit <see cref="TimeLimitSeconds"/>
    /// (WARP software rendering is slow, critique B2).
    /// </para>
    /// <para>
    /// <b>Post-processing (critique A7):</b> uses the <c>PostProcessLayer</c> already on <c>Camera.main</c> (the build scene's camera from
    /// <c>StudioBuild</c>) and puts a temporary global <c>QuickVolume</c> (Bloom + Vignette only) on that layer's volume layer, plus
    /// one small unlit HDR "bloom probe" box on the desk so bloom has something above 1.0 to pick up. Both are removed by 026's
    /// real <c>PostVolume</c>. In the editor (PlayMode tests, no build scene) a missing layer is added with AssetDatabase-loaded
    /// resources and removed again afterwards.
    /// </para>
    /// <para>
    /// <b>Observability:</b> every step logs one <see cref="LogPrefix"/> line: graphics device type/name/version, colour space, HDR,
    /// PPv2 layer/resources/shader support, the state trace of each pose, frame times, files, and the final status.
    /// </para>
    /// Exceptions to CODING_CONVENTION (debug tool only): runs its own coroutine (no Update), reads <c>Time.unscaledDeltaTime</c> for frame-time
    /// metrics, and lives in <c>Systems/</c> although it uses <c>Gameplay.OrigamiApp</c> (nothing references ShotTour back, so no cycle of use).
    /// </summary>
    public sealed class ShotTour : MonoBehaviour
    {
        public const string Argument = "-origami-shots";
        public const string LogPrefix = "[ShotTour]";
        public const string ReportFile = "shots.json";
        public const string RenderTextureSuffix = "_rt";
        public const int Width = 1280, Height = 720;
        public const int FirstPoseFrames = 10, PoseFrames = 5;
        public const float TimeLimitSeconds = 180f;

        /// <summary>Same path as <c>StudioBuild.PostProcessResourcesPath</c> (editor fallback only; an EditMode test keeps them equal).</summary>
        public const string EditorResourcesPath = "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset";

        // Spike volume values (plan D2 starting values for the two effects of this task).
        public const float BloomIntensity = 2f, BloomThreshold = 1f, BloomSoftKnee = 0.5f;
        public const float VignetteIntensity = 0.4f, VignetteSmoothness = 0.4f;
        public static readonly Color VignetteColor = new Color(0x09 / 255f, 0x06 / 255f, 0x04 / 255f);
        public static readonly Color ProbeColor = new Color(4f, 2.4f, 1.2f);
        public static readonly Vector3 ProbePosition = new Vector3(3.0f, 0.85f, 1.95f);
        public const float ProbeSize = 0.1f;

        public enum ExitCode
        {
            Ok = 0,
            Error = 2,
            Timeout = 3,
            NoCamera = 4,
        }

        /// <summary>One saved shot (JsonUtility-serialisable).</summary>
        [Serializable]
        public sealed class Entry
        {
            public string name;
            public string file;
            public string rtFile;
            public string state;
            public string path;
            public string actualPath;
            public bool post;
            public int frames;
            public float meanFrameMs;
        }

        /// <summary>The <see cref="ReportFile"/> content (JsonUtility-serialisable).</summary>
        [Serializable]
        public sealed class Report
        {
            public string status = "running";
            public int exitCode;
            public string error = "";
            public string unity;
            public string platform;
            public string device;
            public string deviceName;
            public string deviceVersion;
            public string colorSpace;
            public int screenWidth;
            public int screenHeight;
            public bool captureScreen;
            public bool hdr;
            public bool ppLayer;
            public bool ppLayerAddedInEditor;
            public string ppResources = "";
            public bool uberSupported;
            public bool bloomShaderSupported;
            public string antialiasing = "";
            public int volumeLayer = -1;
            public float seconds;
            public List<Entry> shots = new List<Entry>();
        }

        private static readonly FieldInfo ResourcesField =
            typeof(PostProcessLayer).GetField("m_Resources", BindingFlags.NonPublic | BindingFlags.Instance);

        private string _dir;
        private bool _captureScreen;
        private bool _quitWhenDone;
        private float _startTime;
        private OrigamiApp _app;
        private Camera _cam;
        private PostProcessLayer _layer;
        private bool _addedLayer;
        private PostProcessVolume _volume;
        private Bloom _bloom;
        private Vignette _vignette;
        private GameObject _probe;
        private Material _probeMat;
        private Mesh _probeMesh;
        private RenderingPath _savedPath;
        private float _savedFov, _savedNear, _savedFar;
        private Vector3 _savedPos;
        private Quaternion _savedRot;
        private readonly List<float> _frameMs = new List<float>();

        /// <summary>True once the tour has finished (successfully or not).</summary>
        public bool IsDone { get; private set; }

        /// <summary>The report (also written to <see cref="ReportFile"/>).</summary>
        public Report Result { get; } = new Report();

        /// <summary>Absolute output folder.</summary>
        public string OutputDirectory => _dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            var dir = ParseArgument(Environment.GetCommandLineArgs());
            if (dir == null) return;
            Begin(dir, captureScreen: true, quitWhenDone: true);
        }

        /// <summary>The value after <see cref="Argument"/>; null if the argument is absent or has no value.</summary>
        public static string ParseArgument(string[] args)
        {
            if (args == null) return null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], Argument, StringComparison.Ordinal))
                {
                    var v = args[i + 1];
                    return string.IsNullOrEmpty(v) || v.StartsWith("-", StringComparison.Ordinal) ? null : v;
                }
            }
            return null;
        }

        /// <summary>
        /// Starts a tour writing into <paramref name="dir"/> (created). <paramref name="captureScreen"/>: also save the real screen
        /// (player only; batch-mode editors draw no screen). <paramref name="quitWhenDone"/>: <c>Application.Quit(code)</c> at the end.
        /// </summary>
        public static ShotTour Begin(string dir, bool captureScreen, bool quitWhenDone)
        {
            var go = new GameObject("[ShotTour]");
            DontDestroyOnLoad(go);
            var tour = go.AddComponent<ShotTour>();
            tour._dir = Path.GetFullPath(dir);
            tour._captureScreen = captureScreen;
            tour._quitWhenDone = quitWhenDone;
            tour._startTime = Time.realtimeSinceStartup;
            tour.StartCoroutine(tour.Run());
            tour.StartCoroutine(tour.Watchdog());
            return tour;
        }

        // ------------------------------------------------------------------ tour

        private IEnumerator Run()
        {
            Log($"start dir={_dir} captureScreen={_captureScreen} poses={ShotPoses.All.Count} limit={TimeLimitSeconds}s");
            yield return null;   // let the AfterSceneLoad hooks (OrigamiApp, Bootstrap) and the first frame run
            if (!Guard(Setup) || IsDone) yield break;

            var poses = ShotPoses.All;
            for (int i = 0; i < poses.Count; i++)
            {
                var pose = poses[i];
                var entry = new Entry { name = pose.Name, post = pose.Post };
                if (!Guard(() => ApplyPose(pose, entry))) yield break;

                int frames = i == 0 ? FirstPoseFrames : PoseFrames;
                _frameMs.Clear();
                for (int k = 0; k < frames; k++)
                {
                    yield return null;
                    if (IsDone) yield break;
                    _frameMs.Add(Time.unscaledDeltaTime * 1000f);
                    if (!Guard(() => PlaceCamera(pose))) yield break;
                }
                entry.frames = frames;
                entry.meanFrameMs = Mean(_frameMs);

                if (_captureScreen)
                {
                    yield return new WaitForEndOfFrame();
                    if (IsDone) yield break;
                    if (!Guard(() => entry.file = CaptureScreen(pose.Name))) yield break;
                }
                if (!Guard(() => entry.rtFile = CaptureRenderTexture(pose.Name))) yield break;
                entry.actualPath = _cam.actualRenderingPath.ToString();
                Result.shots.Add(entry);
                Log($"shot {entry.name} frames={entry.frames} meanFrameMs={entry.meanFrameMs.ToString("F1", CultureInfo.InvariantCulture)} " +
                    $"path={entry.path} actual={entry.actualPath} post={entry.post} file={entry.file ?? "-"} rt={entry.rtFile} state=\"{entry.state}\"");
                RestorePoseSettings();
            }
            Finish(ExitCode.Ok, null);
        }

        private IEnumerator Watchdog()
        {
            while (!IsDone)
            {
                yield return null;
                if (!IsDone && Time.realtimeSinceStartup - _startTime > TimeLimitSeconds)
                    Finish(ExitCode.Timeout, $"time limit {TimeLimitSeconds}s exceeded after {Result.shots.Count} shots");
            }
        }

        private void Setup()
        {
            Directory.CreateDirectory(_dir);
            var r = Result;
            r.unity = Application.unityVersion;
            r.platform = Application.platform.ToString();
            r.device = SystemInfo.graphicsDeviceType.ToString();
            r.deviceName = SystemInfo.graphicsDeviceName;
            r.deviceVersion = SystemInfo.graphicsDeviceVersion;
            r.colorSpace = QualitySettings.activeColorSpace.ToString();
            r.screenWidth = Screen.width;
            r.screenHeight = Screen.height;
            r.captureScreen = _captureScreen;
            Log($"env unity={r.unity} platform={r.platform} device={r.device} name=\"{r.deviceName}\" version=\"{r.deviceVersion}\" " +
                $"colorSpace={r.colorSpace} screen={r.screenWidth}x{r.screenHeight} batch={Application.isBatchMode}");

            _app = OrigamiApp.EnsureInstance();
            _cam = Camera.main;
            if (_cam == null)
            {
                Finish(ExitCode.NoCamera, "no Camera.main");
                return;
            }
            _savedPath = _cam.renderingPath;
            _savedFov = _cam.fieldOfView;
            _savedNear = _cam.nearClipPlane;
            _savedFar = _cam.farClipPlane;
            _savedPos = _cam.transform.position;
            _savedRot = _cam.transform.rotation;
            _app.CameraRigSuspended = true;

            EnsureLayer();
            r.hdr = _cam.allowHDR;
            r.ppLayer = _layer != null;
            r.ppLayerAddedInEditor = _addedLayer;
            var res = _layer != null && ResourcesField != null ? ResourcesField.GetValue(_layer) as PostProcessResources : null;
            r.ppResources = res != null ? res.name : "null";
            r.uberSupported = res != null && res.shaders != null && res.shaders.uber != null && res.shaders.uber.isSupported;
            r.bloomShaderSupported = res != null && res.shaders != null && res.shaders.bloom != null && res.shaders.bloom.isSupported;
            r.antialiasing = _layer != null ? _layer.antialiasingMode.ToString() : "-";
            r.volumeLayer = _layer != null ? LowestBit(_layer.volumeLayer.value) : -1;
            Log($"camera name={_cam.name} hdr={r.hdr} path={_cam.renderingPath} ppLayer={r.ppLayer} addedInEditor={r.ppLayerAddedInEditor} " +
                $"resources={r.ppResources} uberSupported={r.uberSupported} bloomShaderSupported={r.bloomShaderSupported} " +
                $"aa={r.antialiasing} volumeLayer={r.volumeLayer}");

            if (_layer != null) CreateVolume(Math.Max(0, r.volumeLayer));
            CreateProbe();
        }

        private void EnsureLayer()
        {
            _layer = _cam.GetComponent<PostProcessLayer>();
            if (_layer != null) return;
#if UNITY_EDITOR
            var res = UnityEditor.AssetDatabase.LoadAssetAtPath<PostProcessResources>(EditorResourcesPath);
            _layer = _cam.gameObject.AddComponent<PostProcessLayer>();
            _layer.Init(res);
            _layer.volumeTrigger = _cam.transform;
            _layer.volumeLayer = 1;   // built-in layer 0 (Default), as StudioBuild.PostVolumeLayer
            _layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
            _addedLayer = true;
#else
            Debug.LogWarning($"{LogPrefix} Camera.main has no PostProcessLayer — shots are taken without post-processing");
#endif
        }

        private void CreateVolume(int layerIndex)
        {
            _bloom = ScriptableObject.CreateInstance<Bloom>();
            _bloom.enabled.Override(true);
            _bloom.intensity.Override(BloomIntensity);
            _bloom.threshold.Override(BloomThreshold);
            _bloom.softKnee.Override(BloomSoftKnee);
            _vignette = ScriptableObject.CreateInstance<Vignette>();
            _vignette.enabled.Override(true);
            _vignette.intensity.Override(VignetteIntensity);
            _vignette.smoothness.Override(VignetteSmoothness);
            _vignette.color.Override(VignetteColor);
            _volume = PostProcessManager.instance.QuickVolume(layerIndex, 100f, _bloom, _vignette);
            Log($"volume layer={layerIndex} bloom={BloomIntensity}/{BloomThreshold} vignette={VignetteIntensity}/{VignetteSmoothness}");
        }

        private void CreateProbe()
        {
            _probeMesh = MeshFactory.Box(Vector3.one * ProbeSize);
            var colors = new Color[_probeMesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            _probeMesh.colors = colors;
            _probeMat = Materials.Unlit(ProbeColor);
            _probe = new GameObject("[ShotTour] BloomProbe");
            _probe.transform.SetParent(transform, false);
            _probe.transform.position = ProbePosition;
            _probe.AddComponent<MeshFilter>().sharedMesh = _probeMesh;
            _probe.AddComponent<MeshRenderer>().sharedMaterial = _probeMat;
            Log($"probe shader={_probeMat.shader.name} color={ProbeColor} at {ProbePosition}");
        }

        private void ApplyPose(ShotPoses.Pose pose, Entry entry)
        {
            entry.state = _app.DebugApplyState(pose.Seated, pose.Sheet, pose.Day);
            _cam.renderingPath = pose.Deferred ? RenderingPath.DeferredShading : RenderingPath.Forward;
            entry.path = _cam.renderingPath.ToString();
            if (_layer != null) _layer.enabled = pose.Post;
            PlaceCamera(pose);
        }

        private void PlaceCamera(ShotPoses.Pose pose)
        {
            Vector3 pos;
            Quaternion rot;
            float near;
            if (pose.SeatedCamera && _app.Table != null)
            {
                _app.Table.GetSeatedCameraPose(out pos, out rot);
                near = CameraRig.SeatedNearClip;
            }
            else
            {
                pos = pose.Position;
                var dir = pose.LookAt - pose.Position;
                rot = dir.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.identity;
                near = CameraRig.WalkNearClip;
            }
            _cam.transform.SetPositionAndRotation(pos, rot);
            _cam.fieldOfView = ShotPoses.FieldOfView;
            _cam.nearClipPlane = near;
            _cam.farClipPlane = 60f;
        }

        private void RestorePoseSettings()
        {
            if (_cam != null) _cam.renderingPath = _savedPath;
            if (_layer != null) _layer.enabled = true;
        }

        private string CaptureScreen(string name)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                return Save(name + ".png", tex);
            }
            finally
            {
                Destroy(tex);
            }
        }

        private string CaptureRenderTexture(string name)
        {
            var rt = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prevTarget = _cam.targetTexture;
            var prevActive = RenderTexture.active;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            try
            {
                _cam.targetTexture = rt;
                _cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply(false);
                return Save(name + RenderTextureSuffix + ".png", tex);
            }
            finally
            {
                _cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(tex);
            }
        }

        private string Save(string file, Texture2D tex)
        {
            var path = Path.Combine(_dir, file);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            return file;
        }

        // ------------------------------------------------------------------ end

        private bool Guard(Action step)
        {
            if (IsDone) return false;
            try
            {
                step();
                return true;
            }
            catch (Exception e)
            {
                Finish(ExitCode.Error, e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
                return false;
            }
        }

        private void Finish(ExitCode code, string error)
        {
            if (IsDone) return;
            IsDone = true;
            var r = Result;
            r.exitCode = (int)code;
            r.status = code == ExitCode.Ok ? "ok" : code.ToString();
            r.error = error ?? "";
            r.seconds = Time.realtimeSinceStartup - _startTime;
            try
            {
                Cleanup();
            }
            catch (Exception e)
            {
                r.error += " | cleanup: " + e.Message;
            }
            try
            {
                if (!string.IsNullOrEmpty(_dir))
                {
                    Directory.CreateDirectory(_dir);
                    File.WriteAllText(Path.Combine(_dir, ReportFile), JsonUtility.ToJson(r, true));
                }
            }
            catch (Exception e)
            {
                r.error += " | report: " + e.Message;
            }
            var msg = $"done status={r.status} exitCode={r.exitCode} shots={r.shots.Count} " +
                      $"seconds={r.seconds.ToString("F1", CultureInfo.InvariantCulture)} dir={_dir}";
            if (code == ExitCode.Ok) Log(msg);
            else Debug.LogError($"{LogPrefix} {msg} error={r.error}");
            if (_quitWhenDone) Application.Quit(r.exitCode);
        }

        private void Cleanup()
        {
            StopAllCoroutines();
            if (_volume != null)
            {
                var profile = _volume.profile;
                Destroy(_volume.gameObject);
                if (profile != null) Destroy(profile);
                _volume = null;
            }
            if (_bloom != null) Destroy(_bloom);
            if (_vignette != null) Destroy(_vignette);
            if (_probe != null) Destroy(_probe);
            if (_probeMat != null) Destroy(_probeMat);
            if (_probeMesh != null) Destroy(_probeMesh);
            if (_cam != null)
            {
                RestorePoseSettings();
                _cam.fieldOfView = _savedFov;
                _cam.nearClipPlane = _savedNear;
                _cam.farClipPlane = _savedFar;
                _cam.transform.SetPositionAndRotation(_savedPos, _savedRot);
            }
            if (_addedLayer && _layer != null) Destroy(_layer);
            _layer = null;
            if (_app != null)
            {
                // Back to a fresh walking day 1 so a PlayMode run continues from the usual state.
                _app.DebugApplyState(false, false, 1);
                _app.CameraRigSuspended = false;
            }
        }

        private void OnDestroy()
        {
            if (!IsDone) Finish(ExitCode.Error, "ShotTour destroyed before the end");
        }

        private static void Log(string msg) => Debug.Log(LogPrefix + " " + msg);

        private static int LowestBit(int mask)
        {
            for (int i = 0; i < 32; i++)
            {
                if ((mask & (1 << i)) != 0) return i;
            }
            return -1;
        }

        private static float Mean(List<float> values)
        {
            if (values.Count == 0) return 0f;
            float sum = 0f;
            foreach (var v in values) sum += v;
            return sum / values.Count;
        }
    }
}
