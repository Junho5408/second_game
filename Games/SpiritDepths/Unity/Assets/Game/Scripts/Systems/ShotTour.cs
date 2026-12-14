using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// CI player screen capture (ARCHITECTURE §9, AD-25, IC-18) — a debug tool, same argument and exit codes as Origami's
    /// (studio unity.yml "screenshots" job passes <c>-origami-shots &lt;dir&gt;</c> to the Windows player).
    /// <para>For each <see cref="AppServices.ShotPoses"/> entry: Prepare → wait <see cref="FirstPoseFrames"/> (first) /
    /// <see cref="PoseFrames"/> rendered frames → <c>ScreenCapture</c> "&lt;Name&gt;.png" (the real screen incl. IMGUI) → finally
    /// <see cref="ReportFile"/> and, when asked, <c>Application.Quit(ExitCode)</c>. Hard limit <see cref="TimeLimitSeconds"/>.
    /// The screen is captured only in a player (batch-mode editors draw no screen): in the editor the report lists the poses
    /// without files.</para>
    /// <para>Exceptions to CODING_CONVENTION (debug tool only, like Origami): runs its own coroutines, reads
    /// <c>Time.realtimeSinceStartup</c>, logs one <see cref="LogPrefix"/> line per step and an error on failure.</para>
    /// </summary>
    public sealed class ShotTour : MonoBehaviour
    {
        public const string Argument = "-origami-shots";
        public const string ReportFile = "shots.json";
        public const string LogPrefix = "[ShotTour]";
        public const int FirstPoseFrames = 10, PoseFrames = 5;
        public const float TimeLimitSeconds = 180f;

        public enum ExitCode
        {
            Ok = 0,
            Error = 2,
            Timeout = 3,
        }

        /// <summary>One pose in the report (JsonUtility).</summary>
        [Serializable]
        public sealed class Entry
        {
            public string name;
            public string file;
            public int frames;
            public string state;
        }

        /// <summary>The <see cref="ReportFile"/> content (JsonUtility).</summary>
        [Serializable]
        public sealed class Report
        {
            public string status = "running";
            public int exitCode;
            public string error = "";
            public string unity;
            public string platform;
            public string device;
            public int screenWidth;
            public int screenHeight;
            public bool captureScreen;
            public bool koreanFont;
            public float seconds;
            public List<Entry> shots = new List<Entry>();
        }

        private GameApp _app;
        private string _dir;
        private bool _captureScreen;
        private bool _quitWhenDone;
        private float _startTime;

        public bool IsDone { get; private set; }

        public Report Result { get; } = new Report();

        public string OutputDirectory => _dir;

        /// <summary>The folder after <see cref="Argument"/>; null when absent or followed by another option.</summary>
        public static string ParseArgument(string[] args)
        {
            if (args == null) return null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], Argument, StringComparison.Ordinal)) continue;
                string v = args[i + 1];
                return string.IsNullOrEmpty(v) || v.StartsWith("-", StringComparison.Ordinal) ? null : v;
            }
            return null;
        }

        /// <summary>
        /// Starts the tour on <paramref name="app"/> writing into <paramref name="outputDir"/> (created). The screen is captured
        /// only outside the editor; <paramref name="quitWhenDone"/> → Application.Quit(exit code) at the end.
        /// </summary>
        public static ShotTour Begin(GameApp app, string outputDir, bool quitWhenDone)
        {
            if (app == null) throw new ArgumentNullException(nameof(app));
            if (string.IsNullOrEmpty(outputDir)) throw new ArgumentException("output folder required", nameof(outputDir));
            var go = new GameObject("[ShotTour]");
            DontDestroyOnLoad(go);
            ShotTour tour = go.AddComponent<ShotTour>();
            tour._app = app;
            tour._dir = Path.GetFullPath(outputDir);
            tour._captureScreen = !Application.isEditor;
            tour._quitWhenDone = quitWhenDone;
            tour._startTime = Time.realtimeSinceStartup;
            tour.StartCoroutine(tour.Run());
            tour.StartCoroutine(tour.Watchdog());
            return tour;
        }

        private IEnumerator Run()
        {
            Log("start dir=" + _dir + " captureScreen=" + _captureScreen + " limit=" + TimeLimitSeconds.ToString(CultureInfo.InvariantCulture) + "s");
            yield return null;   // let Boot finish and the first frame render
            if (!Guard(Setup) || IsDone) yield break;
            IList<ShotPose> poses = _app.Services.ShotPoses;
            for (int i = 0; i < poses.Count; i++)
            {
                ShotPose pose = poses[i];
                var entry = new Entry { name = pose.Name };
                if (!Guard(() => Prepare(pose, entry))) yield break;
                int frames = i == 0 ? FirstPoseFrames : PoseFrames;
                // 062: a stage scene (a floor card mid-way) holds its clock while the tour waits — the app's Update does not run frames.
                bool hold = pose.KeepsStage && _app.Services.Options.AutoUpdate;
                if (hold) _app.Services.Options.AutoUpdate = false;
                try
                {
                    for (int k = 0; k < frames; k++)
                    {
                        yield return null;
                        if (IsDone) yield break;
                    }
                    entry.frames = frames;
                    if (_captureScreen)
                    {
                        yield return new WaitForEndOfFrame();
                        if (IsDone) yield break;
                        if (!Guard(() => entry.file = Capture(pose.Name))) yield break;
                    }
                }
                finally
                {
                    if (hold && _app != null && _app.Services != null) _app.Services.Options.AutoUpdate = true;
                }
                Result.shots.Add(entry);
                Log("shot " + entry.name + " frames=" + entry.frames + " file=" + (entry.file ?? "-") + " state=\"" + entry.state + "\"");
            }
            Finish(ExitCode.Ok, null);
        }

        private IEnumerator Watchdog()
        {
            while (!IsDone)
            {
                yield return null;
                if (!IsDone && Time.realtimeSinceStartup - _startTime > TimeLimitSeconds)
                    Finish(ExitCode.Timeout, "time limit exceeded after " + Result.shots.Count + " shots");
            }
        }

        private void Setup()
        {
            Directory.CreateDirectory(_dir);
            Report r = Result;
            r.unity = Application.unityVersion;
            r.platform = Application.platform.ToString();
            r.device = SystemInfo.graphicsDeviceType.ToString();
            r.screenWidth = Screen.width;
            r.screenHeight = Screen.height;
            r.captureScreen = _captureScreen;
            // The OS font is only asked for in the player (a batch-mode editor has no screen to draw on).
            r.koreanFont = _captureScreen && _app != null && _app.Services != null && _app.Services.Ui != null && _app.Services.Ui.Font != null;
            Log("env unity=" + r.unity + " platform=" + r.platform + " device=" + r.device + " screen=" + r.screenWidth + "x" + r.screenHeight +
                " koreanFont=" + r.koreanFont + " poses=" + (_app != null && _app.Services != null ? _app.Services.ShotPoses.Count : 0));
            if (_app == null || _app.Services == null) throw new InvalidOperationException("the app is gone");
        }

        /// <summary>Frames (1/60 s) a scene may spend finishing its screen fade (P-01 — the longest is 1.1 s).</summary>
        public const int SettleFrames = 180;

        private void Prepare(ShotPose pose, Entry entry)
        {
            if (_app == null) throw new InvalidOperationException("the app is gone");
            entry.state = PreparePose(_app, pose);
        }

        /// <summary>
        /// The tour's set-up of one scene before its waiting frames (073: public so tests check what the shot shows): Prepare →
        /// unless <see cref="ShotPose.KeepsStage"/>, let a screen fade finish (≤ <see cref="SettleFrames"/>) → one empty frame →
        /// FinishAll unless the scene keeps its stage or <see cref="ShotPose.HoldsClips"/> → UI refresh. Returns
        /// <see cref="GameApp.DescribeState"/>.
        /// </summary>
        public static string PreparePose(GameApp app, ShotPose pose)
        {
            if (app == null || app.Services == null) throw new InvalidOperationException("the app is gone");
            if (pose == null) throw new ArgumentNullException(nameof(pose));
            pose.Prepare?.Invoke(app);
            if (!pose.KeepsStage)
            {
                // P-01: a screen change fades; let it finish (at most 3 s of 1/60 s frames) so the shot shows the new screen.
                for (int i = 0; i < SettleFrames && app.Services.Fader != null && (app.Services.Fader.Busy || app.Services.Fader.Alpha > 0f); i++)
                    app.ProcessFrame(InputFrame.None, 1f / 60f);
            }
            app.ProcessFrame(InputFrame.Empty, 0f);
            // FinishAll ends creature clips too (BoardView.EndMotionEffects), so a clip-holding scene skips it (073).
            if (!pose.KeepsStage && !pose.HoldsClips) app.Services.Player?.FinishAll();
            app.Services.Ui.Refresh();
            return app.DescribeState();
        }

        private string Capture(string name)
        {
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                string file = name + ".png";
                File.WriteAllBytes(Path.Combine(_dir, file), tex.EncodeToPNG());
                return file;
            }
            finally
            {
                Destroy(tex);
            }
        }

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
            Report r = Result;
            r.exitCode = (int)code;
            r.status = code == ExitCode.Ok ? "ok" : code.ToString();
            r.error = error ?? "";
            r.seconds = Time.realtimeSinceStartup - _startTime;
            StopAllCoroutines();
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
            string msg = "done status=" + r.status + " exitCode=" + r.exitCode + " shots=" + r.shots.Count +
                         " seconds=" + r.seconds.ToString("F1", CultureInfo.InvariantCulture) + " dir=" + _dir;
            if (code == ExitCode.Ok) Log(msg);
            else Debug.LogError(LogPrefix + " " + msg + " error=" + r.error);
            if (_quitWhenDone) Application.Quit(r.exitCode);
        }

        private void OnDestroy()
        {
            if (!IsDone) Finish(ExitCode.Error, "ShotTour destroyed before the end");
        }

        private static void Log(string msg) => Debug.Log(LogPrefix + " " + msg);
    }
}
