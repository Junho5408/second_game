using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Origami.Core.Economy;
using Origami.Runtime.Systems;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

namespace Origami.Tests.Render
{
    /// <summary>
    /// ORIGAMI-022 render spike, Editor-only checks (critique A2/A3/A7): the build camera that <c>StudioBuild</c> writes into the
    /// player scene, the PPv2 resources it references, the colour-space policy (logged, not forced in the editor), the
    /// <c>ShotPoses</c> table and the <c>-origami-shots</c> argument. One pixel test renders a grey card through PPv2 in edit mode
    /// and is ignored when the editor has no graphics device. Each test prints its evidence with <c>TestContext.WriteLine</c>
    /// (kept in the test-results XML) and a <c>[RenderSetupTests]</c> log line.
    /// </summary>
    public class RenderSetupTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _created.Clear();
        }

        private static void Report(string line)
        {
            Debug.Log("[RenderSetupTests] " + line);
            TestContext.WriteLine(line);
        }

        [Test]
        public void ColorSpace_DefaultIsLogged_AndTheBuildTargetsLinear()
        {
            // Critique A3: the default of 6000.3 without a committed ProjectSettings.asset is read from this line in CI.
            // The editor is not switched here (no mid-run reimport); StudioBuild.Build switches the player only.
            Report($"PlayerSettings.colorSpace={PlayerSettings.colorSpace} QualitySettings.activeColorSpace={QualitySettings.activeColorSpace} " +
                   $"graphics={SystemInfo.graphicsDeviceType} \"{SystemInfo.graphicsDeviceName}\" unity={Application.unityVersion}");
            Assert.AreEqual(ColorSpace.Linear, StudioBuild.TargetColorSpace);
        }

        [Test]
        public void PostProcessResources_LoadFromThePackage_AndTheRuntimeFallbackUsesTheSamePath()
        {
            Assert.AreEqual(StudioBuild.PostProcessResourcesPath, ShotTour.EditorResourcesPath);
            var res = AssetDatabase.LoadAssetAtPath<PostProcessResources>(StudioBuild.PostProcessResourcesPath);
            Assert.IsNotNull(res, "com.unity.postprocessing resources asset");
            Assert.IsNotNull(res.shaders, "shaders block");
            Assert.IsNotNull(res.shaders.uber, "uber shader");
            Assert.IsNotNull(res.shaders.bloom, "bloom shader");
            Assert.IsNotNull(res.shaders.subpixelMorphologicalAntialiasing, "SMAA shader");
            Assert.IsNotNull(res.smaaLuts, "SMAA lookup textures");
            Report($"resources={AssetDatabase.GetAssetPath(res)} uber={res.shaders.uber.name} supported={res.shaders.uber.isSupported}");
        }

        [Test]
        public void BuildCamera_IsHdrForwardMainCamera_WithSmaaPostProcessLayerAndResources()
        {
            var cam = StudioBuild.CreateMainCamera();
            _created.Add(cam.gameObject);

            Assert.AreEqual(StudioBuild.MainCameraName, cam.name);
            Assert.AreEqual("MainCamera", cam.tag);
            Assert.IsTrue(cam.allowHDR, "HDR (bloom needs values above 1)");
            Assert.IsFalse(cam.allowMSAA, "SMAA on the layer instead of MSAA");
            Assert.AreEqual(RenderingPath.Forward, cam.renderingPath);

            var layer = cam.GetComponent<PostProcessLayer>();
            Assert.IsNotNull(layer, "PostProcessLayer");
            Assert.AreEqual(PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing, layer.antialiasingMode);
            Assert.AreEqual(1 << StudioBuild.PostVolumeLayer, layer.volumeLayer.value);
            Assert.AreSame(cam.transform, layer.volumeTrigger);

            var res = StudioBuild.SerializedResources(layer);
            Assert.IsNotNull(res, "m_Resources is serialized into the scene (puts the PPv2 shaders into the player, plan R1)");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<PostProcessResources>(StudioBuild.PostProcessResourcesPath), res);
            Report($"camera hdr={cam.allowHDR} path={cam.renderingPath} aa={layer.antialiasingMode} volumeLayer={layer.volumeLayer.value} " +
                   $"resources={AssetDatabase.GetAssetPath(res)}");
        }

        [Test]
        public void ShotPoses_CoverTheFiveViews_WithValidRows()
        {
            var names = new HashSet<string>();
            foreach (var p in ShotPoses.All)
            {
                Assert.IsTrue(Regex.IsMatch(p.Name, "^[a-z0-9_]+$"), p.Name);
                Assert.IsTrue(names.Add(p.Name), "unique " + p.Name);
                // v3 (BUG-ORIGAMI-054-1): a run has days 1..RuleConstants.BossDay; only the boss night shots (C-399) use the boss day.
                Assert.That(p.Day, Is.InRange(1, RuleConstants.BossDay), p.Name);
                if (p.Day == RuleConstants.BossDay) Assert.IsTrue(p.Name.StartsWith("boss_"), p.Name + ": only boss_* rows use the boss day");
                if (p.Name.StartsWith("boss_")) Assert.AreEqual(RuleConstants.BossDay, p.Day, p.Name + ": boss rows are on the boss day");
                if (p.Sheet) Assert.IsTrue(p.Seated, p.Name + ": a sheet needs the seated state");
                if (p.SeatedCamera) Assert.IsTrue(p.Seated, p.Name + ": the fold view needs the seated state");
                if (!p.SeatedCamera) Assert.Greater((p.LookAt - p.Position).sqrMagnitude, 0.01f, p.Name);
            }
            foreach (var required in new[] { "door", "desk", "seated", "counter", "bed" }) Assert.IsTrue(names.Contains(required), required);
            foreach (var n in names)
            {
                if (n.EndsWith("_nopost")) Assert.IsTrue(names.Contains(n.Substring(0, n.Length - "_nopost".Length)), n + " pairs with its base shot");
            }
            Assert.AreEqual("door", ShotPoses.All[0].Name, "first pose (longest warm-up) is the door view");
        }

        [Test]
        public void ShotTourArgument_IsOnlyOurOwnFlagWithAValue()
        {
            Assert.AreEqual("shots", ShotTour.ParseArgument(new[] { "Origami.exe", "-origami-shots", "shots" }));
            Assert.AreEqual(@"D:\a\b", ShotTour.ParseArgument(new[] { "x", "-logFile", "l", "-origami-shots", @"D:\a\b", "-force-d3d11" }));
            Assert.IsNull(ShotTour.ParseArgument(new[] { "Origami.exe" }));
            Assert.IsNull(ShotTour.ParseArgument(new[] { "Origami.exe", "-origami-shots" }), "no value");
            Assert.IsNull(ShotTour.ParseArgument(new[] { "Origami.exe", "-origami-shots", "-force-d3d11" }), "next token is a flag");
            Assert.IsNull(ShotTour.ParseArgument(new[] { "Origami.exe", "-capture-shots", "shots" }), "not a Unity/other flag");
            Assert.IsNull(ShotTour.ParseArgument(null));
        }

        [Test]
        public void StereoStripping_TargetsOnlyPostProcessingShaders()
        {
            Assert.AreEqual("Hidden/PostProcessing/", Origami.EditorTools.PostProcessShaderStripping.ShaderPrefix);
            CollectionAssert.AreEquivalent(new[] { "STEREO_INSTANCING_ENABLED", "STEREO_DOUBLEWIDE_TARGET" },
                Origami.EditorTools.PostProcessShaderStripping.StereoKeywords);
            var res = AssetDatabase.LoadAssetAtPath<PostProcessResources>(StudioBuild.PostProcessResourcesPath);
            StringAssert.StartsWith(Origami.EditorTools.PostProcessShaderStripping.ShaderPrefix, res.shaders.uber.name);
        }

        [Test]
        public void Pixels_VignetteDarkensTheCorners_OfAGreyCard()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("No graphics device (-nographics): pixel test skipped.");

            var cam = StudioBuild.CreateMainCamera();
            _created.Add(cam.gameObject);
            cam.tag = "Untagged";
            cam.transform.SetPositionAndRotation(new Vector3(0f, 0f, -100f), Quaternion.identity);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;

            var mesh = MeshFactory.Box(new Vector3(40f, 40f, 0.1f));
            var colors = new Color[mesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            mesh.colors = colors;
            _created.Add(mesh);
            var mat = Materials.Unlit(new Color(0.6f, 0.6f, 0.6f, 1f));
            _created.Add(mat);
            var card = new GameObject("GreyCard");
            _created.Add(card);
            card.transform.position = new Vector3(0f, 0f, -95f);
            card.AddComponent<MeshFilter>().sharedMesh = mesh;
            card.AddComponent<MeshRenderer>().sharedMaterial = mat;

            var vignette = ScriptableObject.CreateInstance<Vignette>();
            _created.Add(vignette);
            vignette.enabled.Override(true);
            vignette.intensity.Override(0.6f);
            vignette.smoothness.Override(0.4f);
            var volume = PostProcessManager.instance.QuickVolume(StudioBuild.PostVolumeLayer, 100f, vignette);
            _created.Add(volume.profile);
            _created.Add(volume.gameObject);

            var layer = cam.GetComponent<PostProcessLayer>();
            var withPost = RenderRatio(cam, out var centreWith);
            layer.enabled = false;
            var without = RenderRatio(cam, out var centreWithout);
            layer.enabled = true;

            Report($"grey card corner/centre ratio with PPv2={withPost:F3} (centre {centreWith:F3}) without={without:F3} (centre {centreWithout:F3}) " +
                   $"device={SystemInfo.graphicsDeviceType} colorSpace={QualitySettings.activeColorSpace}");
            Assert.Greater(centreWithout, 0.2f, "the grey card fills the view without post-processing");
            Assert.Greater(without, 0.9f, "a flat card has no vignette of its own");
            Assert.Less(withPost, without - 0.05f, "PPv2 vignette darkens the corners");
        }

        /// <summary>Renders <paramref name="cam"/> into a 256×144 sRGB target; corner (10 %) mean / centre (20 %) mean luminance.</summary>
        private static float RenderRatio(Camera cam, out float centre)
        {
            const int w = 256, h = 144;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false, false);
            var prev = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply(false);
                var px = tex.GetPixels32();
                int cw = w / 10, ch = h / 10;
                float corners = (Mean(px, w, 0, 0, cw, ch) + Mean(px, w, w - cw, 0, cw, ch) + Mean(px, w, 0, h - ch, cw, ch) +
                                 Mean(px, w, w - cw, h - ch, cw, ch)) / 4f;
                int mw = w / 5, mh = h / 5;
                centre = Mean(px, w, (w - mw) / 2, (h - mh) / 2, mw, mh);
                return centre > 1e-4f ? corners / centre : 0f;
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
            }
        }

        private static float Mean(Color32[] px, int width, int x0, int y0, int w, int h)
        {
            double sum = 0;
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    var c = px[y * width + x];
                    sum += (0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b) / 255.0;
                }
            }
            return (float)(sum / (w * h));
        }
    }
}
