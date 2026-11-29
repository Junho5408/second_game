using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Origami.Tests.PlayMode.AssetPipeline
{
    /// <summary>
    /// ORIGAMI-017: proves the code-only import pipeline (gen_meta minimal metas + Editor/ArtImportRules) with the CC0
    /// samples in Art/_PipelineSample/Resources/_PipelineSample/ (credits: Art/_PipelineSample/CREDITS.md).
    /// ORIGAMI-019: the animated sample <c>_PipelineSample/CasualMale</c> was deleted (byte-identical duplicate, DECISIONS
    /// 2026-11-28) and the character checks used the game's <c>Characters/Crafter</c>. ORIGAMI-028 (ARCHITECTURE §14.2: clean the
    /// animation part up before the Crafter is deleted in ORIGAMI-032): the game has no animated model since first person
    /// (ORIGAMI-027), so the skinned-mesh and Legacy-clip checks are removed with the Crafter; a future animated model (e.g. hands,
    /// §14.6) brings its own test. The night-set model check (<see cref="NightSetModel_LoadsWithNamedStandardMaterials_AndImporterRules"/>)
    /// replaces the character as the second model of this regression test.
    /// Checks: load from Resources, mesh + material present, materials use the built-in "Standard" shader, the importer rules ran.
    /// Everything is synchronous (<c>[Test]</c>) — nothing depends on frame timing.
    /// </summary>
    public class AssetPipelineTests
    {
        private const string ChairKey = "_PipelineSample/Chair";
        private const string NightModelKey = "Props/Desk";
        private const string TextureKey = "_PipelineSample/PaperSwatch";
        private const string SampleFolder = "Assets/Game/Art/_PipelineSample/Resources/_PipelineSample/";
        private const string TexturePath = SampleFolder + "PaperSwatch.png";
        private const string NightModelPath = "Assets/Game/Art/Props/Resources/Props/Desk.fbx";

        // ArtImportRules kind values for the night sets (C-196): "Wood_Desk" → wood, smoothness 0.2, metallic 0.
        private const float WoodSmoothness = 0.2f;

        // Values forced by Editor/ArtImportRules (Version 2). They differ from Unity's import defaults
        // (smoothness from FBX shininess, e.g. 0.31; aniso 1; max size 2048), so passing proves the rules ran.
        private const float RuleSmoothness = 0.15f;
        private const int RuleAnisoLevel = 2;
        private const int RuleMaxTextureSize = 1024;

        private readonly List<Object> _spawned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _spawned)
            {
                if (o != null) Object.Destroy(o);
            }
            _spawned.Clear();
        }

        private GameObject Spawn(string key)
        {
            var prefab = Resources.Load<GameObject>(key);
            Assert.IsNotNull(prefab, $"Resources.Load<GameObject>(\"{key}\") returned null — model not imported as a model?");
            var go = Object.Instantiate(prefab);
            _spawned.Add(go);
            return go;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static void AssertMatteStandard(Material[] materials, string what, string folder = SampleFolder)
        {
            Assert.That(materials.Length, Is.GreaterThan(0), what + ": no materials");
            foreach (var m in materials)
            {
                Assert.IsNotNull(m, what + ": null material slot");
                Assert.IsNotNull(m.shader, what + ": material without shader");
                Assert.AreEqual("Standard", m.shader.name, what + ": ArtImportRules should set the built-in Standard shader");
                TestContext.WriteLine($"{what} material '{m.name}': shader {m.shader.name}, " +
                    $"_Metallic {(m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : float.NaN)}, " +
                    $"_Glossiness {(m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : float.NaN)}, " +
                    $"_GlossMapScale {(m.HasProperty("_GlossMapScale") ? m.GetFloat("_GlossMapScale") : float.NaN)}");
                Assert.IsTrue(m.HasProperty("_Metallic") && m.HasProperty("_Glossiness"), what + ": Standard material without _Metallic/_Glossiness");
                Assert.AreEqual(0f, m.GetFloat("_Metallic"), 1e-4f, what + " metallic");
                Assert.AreEqual(RuleSmoothness, m.GetFloat("_Glossiness"), 1e-4f, what + " smoothness (ArtImportRules sets exactly " + RuleSmoothness + ")");
#if UNITY_EDITOR
                // Embedded in the model (never extracted to new .mat assets).
                var path = UnityEditor.AssetDatabase.GetAssetPath(m);
                Assert.IsTrue(path.StartsWith(folder, System.StringComparison.Ordinal) && path.EndsWith(".fbx", System.StringComparison.Ordinal),
                    what + ": material should be a sub-asset of the model, was \"" + path + "\"");
#endif
            }
        }

        [Test]
        public void StaticModel_LoadsFromResources_WithMeshAndMaterial()
        {
            var go = Spawn(ChairKey);
            var filters = go.GetComponentsInChildren<MeshFilter>();
            Assert.That(filters.Length, Is.GreaterThan(0), "chair has no MeshFilter");
            foreach (var f in filters)
            {
                Assert.IsNotNull(f.sharedMesh, "MeshFilter without mesh");
                Assert.That(f.sharedMesh.vertexCount, Is.GreaterThan(0));
                var r = f.GetComponent<MeshRenderer>();
                Assert.IsNotNull(r, "MeshFilter without MeshRenderer");
                AssertMatteStandard(r.sharedMaterials, "chair");
            }
            AssertModelImporterRules(SampleFolder + "Chair.fbx");
            var b = RendererBounds(go);
            Assert.That(b.size.x > 0f && b.size.y > 0f && b.size.z > 0f, "chair bounds are empty: " + b);
            TestContext.WriteLine($"Chair bounds size (m, file scale): {b.size}, center {b.center}");
        }

        [Test]
        public void NightSetModel_LoadsWithNamedStandardMaterials_AndImporterRules()
        {
            var go = Spawn(NightModelKey);
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers.Length, Is.GreaterThan(0), "desk has no MeshRenderer");
            foreach (var r in renderers)
            {
                var mf = r.GetComponent<MeshFilter>();
                Assert.IsNotNull(mf != null ? mf.sharedMesh : null, r.name + ": no mesh");
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, "empty material slot");
                    Assert.AreEqual("Standard", m.shader.name, m.name + ": ArtImportRules sets the built-in Standard shader");
                    Assert.AreEqual(0f, m.GetFloat("_Metallic"), 1e-4f, m.name + " metallic (wood)");
                    Assert.AreEqual(WoodSmoothness, m.GetFloat("_Glossiness"), 1e-4f, m.name + " smoothness (wood kind)");
                    Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), m.name + ": <Model>_NormalGL bound with its keyword");
                    Assert.IsNotNull(m.mainTexture, m.name + ": <Model>_Albedo bound");
                }
            }
            AssertModelImporterRules(NightModelPath);
            var b = RendererBounds(go);
            Assert.That(b.size.x > 0f && b.size.y > 0f && b.size.z > 0f, "desk bounds are empty: " + b);
            TestContext.WriteLine($"Desk bounds size (m, file scale): {b.size}, center {b.center}");
        }

        [Test]
        public void Texture_LoadsFromResources_AsTexture2D()
        {
            var tex = Resources.Load<Texture2D>(TextureKey);
            if (tex == null)
            {
                // ORIGAMI-017 F-2: CI run 46089349441 returned null here although TextureImporter imported the PNG.
                // Print everything that can explain it before failing, so the next CI run settles the cause.
                var diag = TextureDiagnostics();
                Debug.LogWarning("[AssetPipelineTests] PaperSwatch diagnostics:\n" + diag);
                TestContext.WriteLine(diag);
                Assert.Fail($"Resources.Load<Texture2D>(\"{TextureKey}\") returned null.\n{diag}");
            }
            TestContext.WriteLine($"PaperSwatch: {tex.width}x{tex.height}, mips {tex.mipmapCount}, wrap {tex.wrapMode}, " +
                $"filter {tex.filterMode}, aniso {tex.anisoLevel}, format {tex.format}");
            Assert.AreEqual(256, tex.width);
            Assert.AreEqual(256, tex.height);
            Assert.That(tex.mipmapCount, Is.GreaterThan(1), "ArtImportRules enables mipmaps");
            Assert.AreEqual(TextureWrapMode.Repeat, tex.wrapMode);
            Assert.AreEqual(FilterMode.Bilinear, tex.filterMode);
            Assert.AreEqual(RuleAnisoLevel, tex.anisoLevel, "ArtImportRules sets anisoLevel (Unity default 1)");
#if UNITY_EDITOR
            var ti = UnityEditor.AssetImporter.GetAtPath(TexturePath) as UnityEditor.TextureImporter;
            Assert.IsNotNull(ti, "no TextureImporter for " + TexturePath);
            Assert.AreEqual(UnityEditor.TextureImporterType.Default, ti.textureType);
            Assert.AreEqual(UnityEditor.TextureImporterShape.Texture2D, ti.textureShape);
            Assert.AreEqual(RuleMaxTextureSize, ti.maxTextureSize, "ArtImportRules caps textures at 1024 (Unity default 2048)");
            Assert.AreEqual(RuleAnisoLevel, ti.anisoLevel);
#endif
        }

        // ---- helpers ----

        private static void AssertModelImporterRules(string path)
        {
#if UNITY_EDITOR
            var file = System.IO.Path.GetFileName(path);
            var mi = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.ModelImporter;
            Assert.IsNotNull(mi, "no ModelImporter for " + path);
            Assert.AreEqual(UnityEditor.ModelImporterAnimationType.Legacy, mi.animationType, file + " animationType");
            Assert.AreEqual(UnityEditor.ModelImporterMaterialImportMode.ImportViaMaterialDescription, mi.materialImportMode, file + " materialImportMode");
            Assert.AreEqual(UnityEditor.ModelImporterMaterialLocation.InPrefab, mi.materialLocation, file + " materialLocation");
            Assert.IsFalse(mi.addCollider, file + " addCollider");
            Assert.IsFalse(mi.importCameras || mi.importLights, file + " cameras/lights");
#endif
        }

        private static string TextureDiagnostics()
        {
            var sb = new System.Text.StringBuilder();
            var untyped = Resources.Load(TextureKey);
            sb.AppendLine($"Resources.Load(\"{TextureKey}\") = {Describe(untyped)}");
            sb.AppendLine($"Resources.Load<Texture>(...) = {Describe(Resources.Load<Texture>(TextureKey))}");
            sb.AppendLine($"Resources.Load<Sprite>(...) = {Describe(Resources.Load<Sprite>(TextureKey))}");
            var all = Resources.LoadAll("_PipelineSample");
            sb.AppendLine($"Resources.LoadAll(\"_PipelineSample\"): {all.Length} objects: " +
                string.Join(", ", all.Select(Describe)));
#if UNITY_EDITOR
            var full = System.IO.Path.GetFullPath(TexturePath);
            if (System.IO.File.Exists(full))
            {
                var bytes = System.IO.File.ReadAllBytes(full);
                var head = System.Text.Encoding.ASCII.GetString(bytes, 0, System.Math.Min(48, bytes.Length))
                    .Replace("\r", "\\r").Replace("\n", "\\n");
                sb.AppendLine($"file {full}: {bytes.Length} bytes, head \"{head}\"");
            }
            else
            {
                sb.AppendLine($"file {full}: MISSING");
            }
            var importer = UnityEditor.AssetImporter.GetAtPath(TexturePath);
            sb.AppendLine($"importer: {(importer == null ? "null" : importer.GetType().FullName)}");
            if (importer is UnityEditor.TextureImporter ti)
            {
                sb.AppendLine($"  textureType {ti.textureType}, shape {ti.textureShape}, spriteMode {ti.spriteImportMode}, " +
                    $"maxSize {ti.maxTextureSize}, aniso {ti.anisoLevel}, mips {ti.mipmapEnabled}, compression {ti.textureCompression}");
            }
            sb.AppendLine($"main asset type: {UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(TexturePath)}");
            var subs = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(TexturePath);
            sb.AppendLine($"LoadAllAssetsAtPath: {subs.Length} objects: " + string.Join(", ", subs.Select(Describe)));
            sb.AppendLine($"defaultBehaviorMode: {UnityEditor.EditorSettings.defaultBehaviorMode}");
            sb.AppendLine($"Application.isPlaying {Application.isPlaying}, graphics {SystemInfo.graphicsDeviceType}");
#endif
            return sb.ToString();
        }

        private static string Describe(Object o) => o == null ? "null" : $"{o.GetType().Name} '{o.name}'";
    }
}
