using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Origami.Runtime.Folding;
using Origami.Runtime.Gameplay;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// ORIGAMI-025 desk-corner slice (whole room: ORIGAMI-028), configuration level (the look itself is judged from the CI
    /// screenshots): night lights (count, types, shadowed lights, desk lamp aim, fire, ambient, quality settings), the runtime post
    /// volume, template materials (Runtime names = Editor <c>TemplateMaterials.All</c>, clones keep keywords, Fade alpha from the
    /// caller), the brick/plaster walls and plank floor with world-scaled UVs, the desk props, the hero paper materials (owned by
    /// FoldTable since ORIGAMI-028), the contact shadow and the HDR capture format of <see cref="ShotTour"/>. The closed room,
    /// fireplace, reflection probe, flicker and highlight are in <see cref="WorkshopRoomTests"/>.
    /// </summary>
    // Template materials are generated before every run by the ArtImport test assembly; naming the setup here keeps them present
    // when only this fixture runs (resolved by name: the setup class lives in an Editor-only assembly).
    [PrebuildSetup("Origami.Tests.ArtImport.TemplateMaterialsPrebuild")]
    public class WorkshopNightTests
    {
        private const string EditorTemplatesType = "Origami.EditorTools.TemplateMaterials, Origami.Editor";

        private WorkshopRig _rig;
        private readonly List<Object> _spawned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
            foreach (var o in _spawned)
                if (o != null) Object.Destroy(o);
            _spawned.Clear();
        }

        // ------------------------------------------------------------------ lights

        [Test]
        public void Lights_SixRealtime_TwoShadowedLocalDeskLights_UnshadowedFlickeringFire_DarkAmbient_QualitySettings()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            var lights = w.Lights;
            foreach (var l in lights)
                TestContext.WriteLine($"{l.name}: {l.type} {l.color} ×{l.intensity} range {l.range} angle {l.spotAngle} shadows {l.shadows} at {l.transform.position.ToString("F2")}");

            Assert.AreEqual(NightLights.PixelLightCount, lights.Count, "6 real-time lights (ARCHITECTURE §7)");
            Assert.AreEqual(lights.Count, w.GetComponentsInChildren<Light>(true).Length, "no other light in the workshop");
            Assert.AreEqual(2, lights.Count(l => l.type == LightType.Spot), "desk lamp + teal accent");
            Assert.AreEqual(4, lights.Count(l => l.type == LightType.Point), "lamp glow, fireplace, lantern, candle");
            Assert.AreEqual(0, lights.Count(l => l.type == LightType.Directional), "ORIGAMI-028: the moon is cards only (sky, disc, shaft)");
            var shadowed = lights.Where(l => l.shadows != LightShadows.None).ToList();
            Assert.AreEqual(NightLights.MaxShadowedLights, shadowed.Count, "exactly 2 shadowed lights");
            CollectionAssert.AreEquivalent(new[] { NightLights.DeskLampName, NightLights.LampGlowName }, shadowed.Select(l => l.name).ToArray(),
                "the shadowed pair stays at the desk (approved ORIGAMI-025 look)");
            foreach (var l in shadowed)
            {
                Assert.AreNotEqual(LightType.Directional, l.type, l.name + ": shadowed lights are local");
                Assert.AreEqual(NightLights.ShadowStrength, l.shadowStrength, 1e-5f, l.name + " shadow strength");
                Assert.AreEqual(LightRenderMode.ForcePixel, l.renderMode, l.name);
            }

            var lamp = w.DeskLamp;
            Assert.IsNotNull(lamp);
            Assert.AreEqual(LightShadows.Soft, lamp.shadows, "the desk lamp is the shadowed light on the paper");
            var toPaper = NightLights.PaperCentre - lamp.transform.position;
            Assert.Less(Vector3.Angle(lamp.transform.forward, toPaper), 0.5f, "aimed at the paper centre");
            Assert.Less(toPaper.magnitude, lamp.range, "paper inside the range");
            Assert.That(lamp.spotAngle, Is.InRange(60f, 90f));

            var fire = w.FireLight;
            Assert.IsNotNull(fire, "fireplace light");
            Assert.AreEqual(LightType.Point, fire.type);
            Assert.AreEqual(LightShadows.None, fire.shadows, "the fire is unshadowed (the 2 shadows stay at the desk)");
            Assert.AreEqual(NightLights.FirePosition.ToString("F3"), fire.transform.position.ToString("F3"), "in front of the firebox (CONTENT §6.4)");
            Assert.That(fire.color.r, Is.GreaterThan(fire.color.b), "warm");
            Assert.That(fire.range, Is.GreaterThanOrEqualTo(5f), "lights the west half");

            Assert.AreEqual(AmbientMode.Flat, RenderSettings.ambientMode);
            var a = RenderSettings.ambientLight;
            Assert.Less(Mathf.Max(a.r, Mathf.Max(a.g, a.b)), 0.08f, "dark ambient (#0A0806 ≈ 0.04)");
            Assert.IsFalse(RenderSettings.fog, "no fog");
            Assert.AreEqual(NightLights.PixelLightCount, QualitySettings.pixelLightCount);
            Assert.AreEqual(ShadowQuality.All, QualitySettings.shadows);
            Assert.AreEqual(ShadowResolution.High, QualitySettings.shadowResolution);
            Assert.AreEqual(NightLights.ShadowDistance, QualitySettings.shadowDistance, 1e-4f);
            Assert.AreEqual(1, QualitySettings.shadowCascades);
            Assert.IsTrue(QualitySettings.realtimeReflectionProbes, "the room probe is real-time");
        }

        [Test]
        public void DeskLamp_SitsAboveTheOilLampChimney_WhichCastsNoShadow()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            var oil = w.FindProp("OilLamp");
            Assert.IsNotNull(oil, "Props/OilLamp loaded");
            Assert.IsTrue(ModelFit.TryWorldBounds(oil, out var b));
            TestContext.WriteLine($"oil lamp bounds {b.min.ToString("F3")} – {b.max.ToString("F3")}, spot at {w.DeskLamp.transform.position.ToString("F3")}");
            Assert.AreEqual(WorkshopView.OilLampHeight, b.size.y, 0.01f);
            Assert.AreEqual(WorkshopView.DeskTop, b.min.y, 0.01f, "on the desk top");
            Assert.Greater(w.DeskLamp.transform.position.y, b.max.y, "spot above the chimney top (review 024 N-3)");
            Assert.Less(w.DeskLamp.transform.position.y - b.max.y, 0.05f, "but at the chimney");
            foreach (var r in oil.GetComponentsInChildren<Renderer>(true))
                Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, r.name + ": the lamp does not shadow its own light");
            Assert.That(w.GlowCards.Count, Is.GreaterThanOrEqualTo(2), "flame + chimney glow cards");
            var flame = w.GlowCards[0].transform.position;
            Assert.That(flame.y, Is.InRange(b.min.y, b.max.y), "flame card inside the lamp");
            foreach (var card in w.GlowCards)
                foreach (var r in card.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, card.name);
                    Assert.Greater(r.sharedMaterial.color.maxColorComponent, 1f, card.name + ": HDR colour for the bloom");
                }
        }

        [Test]
        public void DeskProps_StandOnTheDeskTop_ClearOfTheSheet_BackEdgeProps_NoModernClutter_DeskTinted()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            // Review ORIGAMI-025 F-1: the pencils (modern ballpoint pens) and notepads (yellow sticky block) are not placed.
            Assert.IsNull(w.FindProp("Pencils"), "no modern pens on the desk");
            Assert.IsNull(w.FindProp("Notepads"), "no yellow sticky block on the desk");
            foreach (var name in new[] { "OilLamp", "BrassJug", "PocketWatch", "Scissors", "Spectacles" })
            {
                var p = w.FindProp(name);
                Assert.IsNotNull(p, name + " loaded");
                Assert.IsTrue(ModelFit.TryWorldBounds(p, out var b));
                TestContext.WriteLine($"{name}: {b.min.ToString("F3")} – {b.max.ToString("F3")}");
                Assert.AreEqual(WorkshopView.DeskTop, b.min.y, 0.01f, name + " on the desk top");
                bool overSheet = b.max.x > 2.4f && b.min.x < 2.6f && b.max.z > 1.5f && b.min.z < 1.7f;
                Assert.IsFalse(overSheet, name + " must not overlap the 0.2 m sheet");
                Assert.That(b.min.x, Is.GreaterThan(1.8f), name + " on the desk (x)");
                Assert.That(b.max.x, Is.LessThan(3.2f), name + " on the desk (x)");
                Assert.That(b.max.z, Is.LessThan(2.05f), name + " on the desk (z)");
            }
            // CONTENT §6.7: watch, scissors and spectacles at the back edge (z ≥ 1.9), clear of the paper stack / desk book (029).
            foreach (var name in new[] { "PocketWatch", "Scissors", "Spectacles" })
            {
                Assert.IsTrue(ModelFit.TryWorldBounds(w.FindProp(name), out var b));
                Assert.That(b.min.z, Is.GreaterThanOrEqualTo(1.88f), name + " at the back edge");
            }
            // The OBJ scissors (ASSETS.md: re-scaled to a real 0.18 m, laid flat): long side along x after yaw 90°.
            Assert.IsTrue(ModelFit.TryWorldBounds(w.FindProp("Scissors"), out var sc));
            Assert.AreEqual(0.18f, sc.size.x, 0.03f, "scissors 0.18 m long");
            Assert.Less(sc.size.y, 0.02f, "lying flat");
            Assert.IsTrue(w.UsesModel("table"), "Props/Desk");
            Assert.IsTrue(w.UsesModel("chair"), "Props/Stool");

            // Review ORIGAMI-025 F-2: the desk is darkened and pulled away from red by a property-block tint on every renderer.
            Assert.AreEqual(WorkshopView.DeskTint, w.DeskTintApplied, "desk _Color tint");
            Assert.Less(WorkshopView.DeskTint.r, 0.9f, "darker");
            Assert.Less(WorkshopView.DeskTint.r - WorkshopView.DeskTint.b, 0.2f, "not pushed further to red");
            var mpb = new MaterialPropertyBlock();
            foreach (var r in w.transform.Find("Table").GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(mpb);
                Assert.AreEqual(WorkshopView.DeskTint, mpb.GetColor("_Color"), r.name + " tinted");
                mpb.Clear();
            }
            // ASSETS.md tints of the ORIGAMI-026 furniture (reviews 026 W-1/W-2).
            Assert.AreEqual(WorkshopView.BedTint, w.TintOf("bed"), "bed _Color (0.62, 0.55, 0.48)");
            Assert.AreEqual(WorkshopView.BookshelfTint, w.TintOf("bookshelf"), "bookshelf _Color (0.75, 0.62, 0.50)");
        }

        // ------------------------------------------------------------------ post volume

        [Test]
        public void PostVolume_GlobalOnLayer0_AcesBloomVignette_AoAtMostHalf()
        {
            _rig = new WorkshopRig();
            var post = _rig.App.Workshop.Post;
            Assert.IsNotNull(post, "WorkshopView creates the post volume");
            var v = post.Volume;
            Assert.IsNotNull(v);
            Assert.IsTrue(v.isGlobal);
            Assert.AreEqual(PostVolume.Layer, v.gameObject.layer, "layer 0 = StudioBuild.PostVolumeLayer");
            Assert.AreEqual(0, PostVolume.Layer);
            var profile = v.sharedProfile;
            Assert.IsNotNull(profile);

            Assert.IsTrue(profile.TryGetSettings<ColorGrading>(out var cg), "colour grading");
            Assert.IsTrue(cg.enabled.value);
            Assert.AreEqual(Tonemapper.ACES, cg.tonemapper.value);
            Assert.AreEqual(GradingMode.HighDefinitionRange, cg.gradingMode.value);
            Assert.IsTrue(cg.postExposure.overrideState);

            Assert.IsTrue(profile.TryGetSettings<Bloom>(out var bloom), "bloom");
            Assert.IsTrue(bloom.enabled.value);
            Assert.Greater(bloom.intensity.value, 0f);
            Assert.IsTrue(bloom.intensity.overrideState && bloom.threshold.overrideState);

            Assert.IsTrue(profile.TryGetSettings<Vignette>(out var vig), "vignette");
            Assert.IsTrue(vig.enabled.value);
            Assert.That(vig.intensity.value, Is.InRange(0.2f, 0.6f));
            Assert.AreEqual(PostVolume.VignetteColor, vig.color.value);

            if (profile.TryGetSettings<AmbientOcclusion>(out var ao) && ao.enabled.value)
            {
                Assert.LessOrEqual(ao.intensity.value, 0.5f, "AO ≤ 0.5 (Forward AO also darkens lit pixels)");
                Assert.AreEqual(AmbientOcclusionMode.ScalableAmbientObscurance, ao.mode.value);
            }
            Assert.IsFalse(RenderSettings.fog);
        }

        [UnityTest]
        public IEnumerator PostVolume_DestroysItsProfile()
        {
            var go = new GameObject("PostOwner");
            _spawned.Add(go);
            var post = PostVolume.Create(go.transform);
            var profile = post.Profile;
            var settings = profile.settings.ToList();
            Assert.AreEqual(4, settings.Count, "grading, bloom, vignette, AO");
            Object.Destroy(post.gameObject);
            yield return null;
            Assert.IsTrue(profile == null, "profile destroyed with the volume");
            foreach (var s in settings) Assert.IsTrue(s == null, "settings destroyed");
        }

        // ------------------------------------------------------------------ templates

        [Test]
        public void TemplateNames_MatchTheEditorTemplateMaterials_AndAllLoad()
        {
            var type = Type.GetType(EditorTemplatesType);
            Assert.IsNotNull(type, EditorTemplatesType + " (Editor assembly loaded in PlayMode tests)");
            var all = (IEnumerable)type.GetProperty("All", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var editorNames = new List<string>();
            foreach (var spec in all) editorNames.Add((string)spec.GetType().GetProperty("Name").GetValue(spec));
            var prefix = (string)type.GetField("ResourcesPrefix", BindingFlags.Public | BindingFlags.Static).GetValue(null);

            var runtimeNames = Enum.GetNames(typeof(MaterialTemplate)).ToList();
            TestContext.WriteLine("editor: " + string.Join(", ", editorNames) + " | runtime: " + string.Join(", ", runtimeNames));
            CollectionAssert.AreEquivalent(editorNames, runtimeNames, "MaterialTemplate names = TemplateMaterials.All names");
            Assert.AreEqual(prefix, Materials.TemplatePrefix);
            foreach (MaterialTemplate t in Enum.GetValues(typeof(MaterialTemplate)))
                Assert.IsTrue(Materials.HasTemplate(t), t + " generated into Resources (PrebuildSetup)");
        }

        [Test]
        public void FromTemplate_ClonesKeepKeywords_TakeTheCallersColourAndAlpha()
        {
            var normal = Track(Materials.FromTemplate(MaterialTemplate.Normal, new Color(1f, 0.86f, 0.64f)));
            Assert.AreEqual("Standard", normal.shader.name);
            Assert.IsTrue(normal.IsKeywordEnabled("_NORMALMAP"));
            Assert.AreEqual(new Color(1f, 0.86f, 0.64f), normal.color);

            var glass = Track(Materials.FromTemplate(MaterialTemplate.Fade, new Color(0.9f, 0.85f, 0.7f, 0.3f)));
            Assert.IsTrue(glass.IsKeywordEnabled("_ALPHABLEND_ON"));
            Assert.AreEqual(0.3f, glass.color.a, 1e-5f, "Fade alpha passed by the caller (review 023 W-4)");
            Assert.AreEqual((int)RenderQueue.Transparent, glass.renderQueue);

            var opaque = Track(Materials.FromTemplate(MaterialTemplate.Fade, Color.white));
            Assert.AreEqual(1f, opaque.color.a, "the template alpha is not forced");

            var paper = Track(Materials.FromTemplate(MaterialTemplate.Paper, Color.white));
            Assert.AreEqual(0.1f, paper.GetFloat("_Glossiness"), 1e-4f);
            Assert.AreNotSame(paper, Track(Materials.FromTemplate(MaterialTemplate.Paper, Color.white)), "a new clone per call");
        }

        // ------------------------------------------------------------------ surfaces

        [Test]
        public void Walls_BrickBandUnderPlaster_FloorPlanks_WorldScaledUvs()
        {
            _rig = new WorkshopRig();
            var root = _rig.App.Workshop.transform;
            var brick = Renderer(root, "WallNorthBrick");
            var plaster = Renderer(root, "WallNorthPlaster");
            var floor = Renderer(root, "Floor");
            Assert.IsNotNull(Renderer(root, "MouldingNorth"), "moulding at the band line");

            AssertSurface(brick, "RedBrick_Albedo", "RedBrick_NormalGL");
            AssertSurface(plaster, "OldPlaster_Albedo", "OldPlaster_NormalGL");
            AssertSurface(floor, "DarkPlanks_Albedo", "DarkPlanks_NormalGL");
            var pc = plaster.sharedMaterial.color;
            Assert.AreEqual(1.00f, pc.r, 0.02f, "plaster tint (1.00, 0.86, 0.64)");
            Assert.AreEqual(0.86f, pc.g, 0.02f);
            Assert.AreEqual(0.64f, pc.b, 0.02f);

            Assert.AreEqual(WorkshopView.BrickHeight, brick.bounds.max.y, 1e-3f, "brick band up to 1.0 m");
            Assert.AreEqual(0f, brick.bounds.min.y, 1e-3f);
            Assert.AreEqual(WorkshopView.BrickHeight, plaster.bounds.min.y, 1e-3f, "plaster above");
            Assert.AreEqual(2.5f, plaster.bounds.max.y, 1e-3f);

            // World-scaled UVs: the floor top face spans 8 m / 2.0 m = 4 repeats in u, 6 / 2.0 = 3 in v.
            var fm = floor.GetComponent<MeshFilter>().sharedMesh;
            var uv = new List<Vector2>();
            fm.GetUVs(0, uv);
            Assert.AreEqual(fm.vertexCount, uv.Count);
            Assert.AreEqual(8f / ArtKeys.DarkPlanksTile, uv.Max(u => u.x), 1e-3f, "u = metres / tile");
            Assert.AreEqual(fm.vertexCount, fm.tangents.Length, "tangents for the normal map");
            var bm = brick.GetComponent<MeshFilter>().sharedMesh;
            var buv = new List<Vector2>();
            bm.GetUVs(0, buv);
            Assert.AreEqual(WorkshopView.BrickHeight / ArtKeys.RedBrickTile, buv.Max(u => u.y), 1e-3f, "brick band uses v 0–0.5");
        }

        [Test]
        public void MeshFactory_UvBox_UvsAreMetresOverTile_Outward_WithTangents()
        {
            var m = TrackMesh(MeshFactory.Box(new Vector3(4f, 1f, 0.1f), 2f));
            Assert.AreEqual(24, m.vertexCount);
            Assert.AreEqual(36, m.triangles.Length);
            Assert.AreEqual(new Vector3(4f, 1f, 0.1f).ToString("F4"), m.bounds.size.ToString("F4"));
            var uv = new List<Vector2>();
            m.GetUVs(0, uv);
            Assert.AreEqual(2f, uv.Max(u => u.x), 1e-4f, "4 m / 2 m");
            Assert.AreEqual(0.5f, uv.Max(u => u.y), 1e-4f, "1 m / 2 m");
            Assert.AreEqual(24, m.tangents.Length);
            AssertOutward(m);
            Assert.Throws<ArgumentOutOfRangeException>(() => MeshFactory.Box(Vector3.one, 0f));

            var q = TrackMesh(MeshFactory.Quad(new Vector2(0.2f, 0.1f)));
            Assert.AreEqual(4, q.vertexCount);
            Assert.AreEqual(new Vector3(0.2f, 0.1f, 0f).ToString("F4"), q.bounds.size.ToString("F4"));
            var tri = q.triangles;
            var n = Vector3.Cross(q.vertices[tri[1]] - q.vertices[tri[0]], q.vertices[tri[2]] - q.vertices[tri[0]]);
            Assert.Greater(Vector3.Dot(n, Vector3.forward), 0f, "front face towards +z");
            Assert.AreEqual(Vector3.forward, q.normals[0]);
            Assert.AreEqual(4, q.colors.Length, "white vertex colours for the unlit card shader");
        }

        // ------------------------------------------------------------------ paper

        [Test]
        public void Paper_TableOwnsItsPaperMaterials_DisplayUsesPaperToo_ContactShadowFollowsTheSheet()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            _rig.Idle(0.02f);
            // ORIGAMI-028 (DECISIONS 2026-11-29): FoldTable makes its own paper materials; the workshop no longer swaps them by renderer name.
            Assert.IsNull(typeof(WorkshopView).GetMethod("ApplyPaperLook", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public),
                "no renderer-name coupling left in WorkshopView");
            var table = _rig.App.Table;
            foreach (var m in new[] { table.PaperFrontMaterial, table.PaperBackMaterial, w.PaperFrontMaterial, w.PaperBackMaterial })
            {
                Assert.IsNotNull(m);
                Assert.AreEqual("Standard", m.shader.name, m.name + ": Paper template clone");
                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), m.name);
                Assert.AreEqual("PaperFibre_Albedo", m.mainTexture != null ? m.mainTexture.name : null, m.name + " fibre albedo");
                var bump = m.GetTexture(Materials.BumpMapProperty);
                Assert.AreEqual("PaperFibre_NormalGL", bump != null ? bump.name : null, m.name + " fibre normal");
                Assert.AreEqual(0.1f, m.GetFloat(Materials.GlossinessProperty), 1e-4f, m.name + " smoothness 0.1");
            }
            foreach (var r in table.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name != FoldTable.SheetRendererStatic && r.name != FoldTable.SheetRendererFlap) continue;
                Assert.AreSame(table.PaperFrontMaterial, r.sharedMaterials[0], r.name + " front submesh");
                Assert.AreSame(table.PaperBackMaterial, r.sharedMaterials[1], r.name + " back submesh");
            }

            Assert.IsFalse(w.ContactShadow.activeSelf, "no sheet → no contact shadow");
            _rig.Sit();
            Assert.IsTrue(_rig.Flow.TakeSheet().Accepted);
            _rig.Idle(0.02f);
            Assert.IsTrue(w.ContactShadow.activeSelf, "sheet on the table → contact shadow");
            var c = w.ContactShadow.transform;
            Assert.That(c.position.y, Is.InRange(WorkshopView.DeskTop, WorkshopView.DeskTop + 0.0001f), "between desk top and paper bottom");
            Assert.AreEqual(2.5f, c.position.x, 1e-3f);
            Assert.AreEqual(1.6f, c.position.z, 1e-3f);
            Assert.AreEqual(0.2f + 2f * WorkshopView.ContactMargin, c.localScale.x, 1e-3f, "sheet width + margins");
            var r0 = w.ContactShadow.GetComponent<MeshRenderer>();
            Assert.AreEqual(ShadowCastingMode.Off, r0.shadowCastingMode);
            Assert.That(r0.sharedMaterial.color.a, Is.InRange(0.2f, 0.8f), "soft, not black");
            LogAssert.NoUnexpectedReceived();
        }

        // ------------------------------------------------------------------ shots

        [Test]
        public void ShotTour_CapturesIntoAnHdrTarget()
        {
            Assert.AreEqual(RenderTextureFormat.DefaultHDR, ShotTour.CaptureFormat, "HDR RT capture (review 022 W-1)");
            var f = ShotTour.CaptureTargetFormat();
            TestContext.WriteLine("capture target format on this device: " + f);
            Assert.IsTrue(f == ShotTour.CaptureFormat || f == RenderTextureFormat.ARGB32);
        }

        // ------------------------------------------------------------------ helpers

        private Material Track(Material m)
        {
            _spawned.Add(m);
            return m;
        }

        private Mesh TrackMesh(Mesh m)
        {
            _spawned.Add(m);
            return m;
        }

        private static MeshRenderer Renderer(Transform root, string name)
        {
            var t = root.Find(name);
            Assert.IsNotNull(t, name);
            var r = t.GetComponent<MeshRenderer>();
            Assert.IsNotNull(r, name + " renderer");
            return r;
        }

        private static void AssertSurface(MeshRenderer r, string albedo, string normal)
        {
            var m = r.sharedMaterial;
            Assert.AreEqual("Standard", m.shader.name, r.name + ": Normal template clone");
            Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), r.name);
            Assert.AreEqual(albedo, m.mainTexture != null ? m.mainTexture.name : null, r.name + " albedo");
            var bump = m.GetTexture(Materials.BumpMapProperty);
            Assert.AreEqual(normal, bump != null ? bump.name : null, r.name + " normal map");
            Assert.AreEqual(ShadowCastingMode.On, r.shadowCastingMode, r.name + " casts shadows (no light leaks)");
        }

        /// <summary>Every triangle's front face points away from the mesh centre.</summary>
        private static void AssertOutward(Mesh m)
        {
            var v = m.vertices;
            var t = m.triangles;
            var c = m.bounds.center;
            for (int i = 0; i < t.Length; i += 3)
            {
                var a = v[t[i]];
                var n = Vector3.Cross(v[t[i + 1]] - a, v[t[i + 2]] - a);
                var mid = (a + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                Assert.Greater(Vector3.Dot(n, mid - c), 0f, "triangle " + i / 3 + " faces outward");
            }
        }
    }
}
