using System.Collections;
using System.IO;
using NUnit.Framework;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Origami.Tests.Render
{
    /// <summary>
    /// ORIGAMI-022 (critique B3): the fast screenshot probe. The Linux PlayMode run of GameCI has a real graphics device
    /// (CI run 46096898759: "OpenGL 4.5 … llvmpipe", no <c>-nographics</c>), so the runtime game is rendered here through the
    /// same <see cref="ShotTour"/> the Windows player uses, into RenderTextures only (batch-mode editors draw no OnGUI / screen).
    /// PNGs + <c>shots.json</c> go to <see cref="OutputFolder"/> (outside Assets/, uploaded by the workflow as
    /// <c>&lt;G&gt;-editor-shots</c>). Ignored when the device is Null.
    /// <para>
    /// PlayMode test assembly <c>Origami.Tests.PlayMode.Render</c> (moved from Tests/EditMode/Render/PlayModeShots/ to
    /// Tests/PlayMode/Render/ in ORIGAMI-023, .meta GUIDs kept — review ORIGAMI-022 W-4). Hard assertions: the tour finishes, every pose is saved, no shot is more than 5 %
    /// magenta (missing shader), and the PPv2 vignette darkens the corners of the desk shot compared with <c>desk_nopost</c>.
    /// Brightness and the other check_shots.py metrics are report-only in this task.
    /// </para>
    /// <para>
    /// v3 (ORIGAMI-054 = T12): the counter pose is day 1 with 3 pieces on the six-slot v3 counter (the debug hook folds B1 models;
    /// "display 3" in the state line); the two boss rows (C-399) are reached through the scripted 12-day run: <c>boss_window</c> =
    /// the boss night in phase 1 ("mode Boss" … "boss Demands hp 12 lamps 3"), <c>boss_dragon</c> = 4 ★3 hits later in phase 2
    /// ("boss Dragon hp 0").
    /// </para>
    /// </summary>
    // Template materials (ARCHITECTURE §14.5): the ArtImport test assembly already generates them before every run (assembly-level
    // PrebuildSetup); naming the setup here as well keeps them present when only this fixture is run. Resolved by name because the
    // setup class lives in an Editor-only assembly.
    [PrebuildSetup("Origami.Tests.ArtImport.TemplateMaterialsPrebuild")]
    public class EditorShotTourTests
    {
        /// <summary>Relative to the Unity project folder (Games/&lt;G&gt;/Unity/).</summary>
        public const string OutputFolder = "CIShots/editor";

        private static string OutputPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputFolder));

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Tour_SavesEveryPose_WithoutMagenta_AndWithAVisibleVignette()
        {
            var line = $"graphics device={SystemInfo.graphicsDeviceType} name=\"{SystemInfo.graphicsDeviceName}\" " +
                       $"version=\"{SystemInfo.graphicsDeviceVersion}\" colorSpace={QualitySettings.activeColorSpace} batch={Application.isBatchMode}";
            Debug.Log("[EditorShotTourTests] " + line);
            TestContext.WriteLine(line);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("No graphics device (-nographics): pixel test skipped. " + line);

            yield return null;
            var dir = OutputPath;
            if (Directory.Exists(dir))
            {
                foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            }

            var tour = ShotTour.Begin(dir, captureScreen: false, quitWhenDone: false);
            while (!tour.IsDone) yield return null;
            var r = tour.Result;
            var json = JsonUtility.ToJson(r, true);
            TestContext.WriteLine(json);
            Object.Destroy(tour.gameObject);

            Assert.AreEqual("ok", r.status, r.error);
            Assert.AreEqual(ShotPoses.All.Count, r.shots.Count, "every pose saved");
            Assert.IsTrue(r.ppLayer, "PostProcessLayer on Camera.main (added from the AssetDatabase in the editor)");
            Assert.AreNotEqual("null", r.ppResources, "layer resources");

            float deskCorner = -1f, nopostCorner = -1f;
            foreach (var shot in r.shots)
            {
                var path = Path.Combine(dir, shot.rtFile);
                Assert.IsTrue(File.Exists(path), path);
                var m = Measure(path);
                var msg = $"{shot.name}: mean {m.Mean:F3} corner {m.Corner:F3} centre {m.Centre:F3} vignette {m.Ratio:F3} " +
                          $"magenta {m.Magenta:P1} path {shot.path}/{shot.actualPath} post {shot.post} frameMs {shot.meanFrameMs:F1}";
                Debug.Log("[EditorShotTourTests] " + msg);
                TestContext.WriteLine(msg);
                Assert.Less(m.Magenta, 0.05f, shot.name + ": magenta = missing shader");
                Assert.Greater(m.StdDev, 0.005f, shot.name + ": not a blank image");
                if (shot.name == "counter")
                {
                    // ORIGAMI-029 W-2: the tour applies Pose.Display (3 finished pieces → price tags in the counter shot); v3: day 1
                    // of the 12-night run, walking, the six-slot counter.
                    Assert.AreEqual(3, shot.display, "counter: display pieces asked");
                    StringAssert.Contains("=> day 1 mode Walking", shot.state, "counter: the v3 day-1 morning");
                    StringAssert.Contains("display 3", shot.state, "counter: DebugApplyState put 3 pieces on the display");
                }
                if (shot.name == "boss_window")
                {
                    // T12 (C-399): the boss night, phase 1 — the demand shadow on the window plate, 12 scraps, 3 lamps.
                    StringAssert.Contains("=> day 13 mode Boss", shot.state, "boss_window: the boss night");
                    StringAssert.Contains("boss Demands hp 12 lamps 3", shot.state, "boss_window: phase 1, nothing lost");
                }
                if (shot.name == "boss_dragon")
                {
                    // T12 (C-399): 4 ★3 hits → HP 0 → phase 2 (the shadow gone, the dragon body in the window).
                    StringAssert.Contains("=> day 13 mode Boss", shot.state, "boss_dragon: still the boss night");
                    StringAssert.Contains("boss Dragon hp 0 lamps 3", shot.state, "boss_dragon: phase 2");
                }
                if (shot.name == "desk") deskCorner = m.Ratio;
                if (shot.name == "desk_nopost") nopostCorner = m.Ratio;
            }
            Assert.GreaterOrEqual(deskCorner, 0f, "desk shot measured");
            Assert.GreaterOrEqual(nopostCorner, 0f, "desk_nopost shot measured");
            Assert.Less(deskCorner, nopostCorner - 0.03f, "PPv2 vignette: corners/centre lower with post-processing than without");
        }

        private struct Metrics
        {
            public float Mean, Corner, Centre, Ratio, Magenta, StdDev;
        }

        /// <summary>Same definitions as studio/scripts/check_shots.py (Rec. 709 luma of the 8-bit sRGB values / 255).</summary>
        private static Metrics Measure(string path)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(path)), "PNG decodes: " + path);
                int w = tex.width, h = tex.height;
                var px = tex.GetPixels32();
                double sum = 0, sq = 0;
                int magenta = 0;
                foreach (var c in px)
                {
                    double y = Luma(c);
                    sum += y;
                    sq += y * y;
                    if (c.r > 200 && c.g < 60 && c.b > 200) magenta++;
                }
                double mean = sum / px.Length;
                int cw = Mathf.Max(1, w / 10), ch = Mathf.Max(1, h / 10);
                float corner = (Region(px, w, 0, 0, cw, ch) + Region(px, w, w - cw, 0, cw, ch) + Region(px, w, 0, h - ch, cw, ch) +
                                Region(px, w, w - cw, h - ch, cw, ch)) / 4f;
                int mw = Mathf.Max(1, w / 5), mh = Mathf.Max(1, h / 5);
                float centre = Region(px, w, (w - mw) / 2, (h - mh) / 2, mw, mh);
                return new Metrics
                {
                    Mean = (float)mean,
                    Corner = corner,
                    Centre = centre,
                    Ratio = centre > 1e-4f ? corner / centre : 0f,
                    Magenta = (float)magenta / px.Length,
                    StdDev = (float)System.Math.Sqrt(System.Math.Max(0, sq / px.Length - mean * mean)),
                };
            }
            finally
            {
                Object.Destroy(tex);
            }
        }

        private static double Luma(Color32 c) => (0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b) / 255.0;

        private static float Region(Color32[] px, int width, int x0, int y0, int w, int h)
        {
            double sum = 0;
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++) sum += Luma(px[y * width + x]);
            }
            return (float)(sum / (w * h));
        }
    }
}
