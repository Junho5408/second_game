using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Origami.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Origami.Tests.ArtImport
{
    /// <summary>
    /// ORIGAMI-023: <see cref="ArtImportRules"/> wired into real imports, with tiny generated files under a temporary folder
    /// (<see cref="TempRoot"/>, deleted after each test). The folder contains an <c>/Art/&lt;Set&gt;/</c> segment so the set-based
    /// rules (size class) apply exactly as for <c>Assets/Game/Art/&lt;Set&gt;/…</c>.
    /// <list type="bullet">
    /// <item>Textures: suffix → TextureImporter type/sRGB, set → maxTextureSize, plus the ORIGAMI-017 constants.</item>
    /// <item>A two-material OBJ (wood + glass, text written by the test): per-material kind, name-based albedo/normal binding,
    /// <c>_NORMALMAP</c> on, glass = Fade with no model-name fallback.</item>
    /// </list>
    /// Every test prints its evidence with <c>TestContext.WriteLine</c>.
    /// </summary>
    public class ArtImportPipelineTests
    {
        public const string TempRoot = "Assets/Game/Tests/EditMode/ArtImport/_TempArtImport";

        [SetUp]
        public void SetUp()
        {
            DeleteTemp();
        }

        [TearDown]
        public void TearDown()
        {
            DeleteTemp();
        }

        private static void DeleteTemp()
        {
            if (AssetDatabase.IsValidFolder(TempRoot)) AssetDatabase.DeleteAsset(TempRoot);
            if (Directory.Exists(TempRoot)) Directory.Delete(TempRoot, true);
            if (File.Exists(TempRoot + ".meta")) File.Delete(TempRoot + ".meta");
        }

        private static string Folder(string set)
        {
            var dir = TempRoot + "/Art/" + set;
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static string WritePng(string dir, string file, Color color, int size = 8)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = color;
            tex.SetPixels(px);
            tex.Apply();
            var path = dir + "/" + file;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }

        private static void Import(params string[] paths)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var p in paths) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        }

        private static TextureImporter Importer(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.IsNotNull(ti, "TextureImporter for " + path);
            TestContext.WriteLine($"{path}: type {ti.textureType} sRGB {ti.sRGBTexture} max {ti.maxTextureSize} aniso {ti.anisoLevel} " +
                                  $"mips {ti.mipmapEnabled} wrap {ti.wrapMode} filter {ti.filterMode} sprite {ti.spriteImportMode}");
            return ti;
        }

        /// <summary>One evidence line; reads only properties the shader has (a missing property would log an error).</summary>
        private static string Describe(Material m)
        {
            string Tex(string p) => m.HasProperty(p) && m.GetTexture(p) != null ? m.GetTexture(p).name : "-";
            string F(string p) => m.HasProperty(p) ? m.GetFloat(p).ToString("F2") : "n/a";
            var alpha = m.HasProperty("_Color") ? m.color.a.ToString("F2") : "n/a";
            return $"material '{m.name}': shader {(m.shader != null ? m.shader.name : "null")}, main {Tex("_MainTex")}, bump {Tex("_BumpMap")}, " +
                   $"keywords [{string.Join(",", m.shaderKeywords)}], smooth {F("_Glossiness")}, metal {F("_Metallic")}, " +
                   $"queue {m.renderQueue}, alpha {alpha}";
        }

        [Test]
        public void Textures_GetTypeAndColourSpaceFromTheSuffix_AndSizeFromTheSet()
        {
            var props = Folder("Props");
            var small = Folder("PropsSmall");
            var surfaces = Folder("Surfaces");
            var paper = Folder("Paper");
            var albedo = WritePng(props, "Lamp_Albedo.png", new Color(0.6f, 0.4f, 0.2f));
            var normal = WritePng(props, "Lamp_NormalGL.png", new Color(0.5f, 0.5f, 1f));
            var norGl = WritePng(props, "Lamp2_nor_gl.png", new Color(0.5f, 0.5f, 1f));
            var mg = WritePng(props, "Lamp_MetalGloss.png", new Color(1f, 0f, 0f, 0.5f));
            var smallTex = WritePng(small, "Scissors_Albedo.png", Color.grey);
            var wall = WritePng(surfaces, "Brick_Albedo.png", Color.red);
            var paperTex = WritePng(paper, "Paper_Albedo.png", Color.white);
            Import(albedo, normal, norGl, mg, smallTex, wall, paperTex);

            var a = Importer(albedo);
            Assert.AreEqual(TextureImporterType.Default, a.textureType);
            Assert.IsTrue(a.sRGBTexture);
            Assert.AreEqual(512, a.maxTextureSize, "Props → 512");
            Assert.AreEqual(ArtImportRules.AnisoLevel, a.anisoLevel);
            Assert.AreEqual(TextureWrapMode.Repeat, a.wrapMode);
            Assert.AreEqual(FilterMode.Bilinear, a.filterMode);
            Assert.IsTrue(a.mipmapEnabled);
            Assert.AreEqual(SpriteImportMode.None, a.spriteImportMode);

            foreach (var n in new[] { normal, norGl })
            {
                var ti = Importer(n);
                Assert.AreEqual(TextureImporterType.NormalMap, ti.textureType, n);
                Assert.IsFalse(ti.sRGBTexture, n + " linear");
            }

            var m = Importer(mg);
            Assert.AreEqual(TextureImporterType.Default, m.textureType);
            Assert.IsFalse(m.sRGBTexture, "metal-gloss data is linear");

            Assert.AreEqual(256, Importer(smallTex).maxTextureSize, "PropsSmall → 256");
            Assert.AreEqual(1024, Importer(wall).maxTextureSize, "Surfaces → 1024");
            Assert.AreEqual(512, Importer(paperTex).maxTextureSize, "Paper → 512");
        }

        private const string ObjText =
            "mtllib Box.mtl\n" +
            "o Box\n" +
            "v -0.5 0 -0.5\nv 0.5 0 -0.5\nv 0.5 0 0.5\nv -0.5 0 0.5\n" +
            "v -0.5 1 -0.5\nv 0.5 1 -0.5\nv 0.5 1 0.5\nv -0.5 1 0.5\n" +
            "vt 0 0\nvt 1 0\nvt 1 1\nvt 0 1\n" +
            "vn 0 -1 0\nvn 0 1 0\n" +
            "usemtl wood_test\n" +
            "f 1/1/1 2/2/1 3/3/1\nf 1/1/1 3/3/1 4/4/1\n" +
            "usemtl glass_test\n" +
            "f 5/1/2 7/3/2 6/2/2\nf 5/1/2 8/4/2 7/3/2\n";

        private const string MtlText =
            "newmtl wood_test\nKd 0.6 0.4 0.2\nd 1.0\n\n" +
            "newmtl glass_test\nKd 0.8 0.9 1.0\nd 1.0\n";

        [Test]
        public void MultiMaterialModel_GetsOneRulePerMaterial_AndMapsBoundByName()
        {
            var dir = Folder("Props");
            var albedo = WritePng(dir, "wood_test_Albedo.png", new Color(0.6f, 0.4f, 0.2f));
            var normal = WritePng(dir, "wood_test_NormalGL.png", new Color(0.5f, 0.5f, 1f));
            var modelAlbedo = WritePng(dir, "Box_Albedo.png", Color.magenta);   // model-name fallback: must not reach the glass
            Import(albedo, normal, modelAlbedo);

            File.WriteAllText(dir + "/Box.mtl", MtlText);
            var obj = dir + "/Box.obj";
            File.WriteAllText(obj, ObjText);
            Import(obj);

            var mi = AssetImporter.GetAtPath(obj) as ModelImporter;
            Assert.IsNotNull(mi, "ModelImporter for the OBJ");
            Assert.AreEqual(ModelImporterMaterialImportMode.ImportViaMaterialDescription, mi.materialImportMode);
            Assert.IsFalse(mi.addCollider);

            var materials = AssetDatabase.LoadAllAssetsAtPath(obj).OfType<Material>().ToList();
            foreach (var mat in materials)
            {
                TestContext.WriteLine(Describe(mat));
            }
            var wood = materials.FirstOrDefault(m => m.name.ToLowerInvariant().Contains("wood"));
            var glass = materials.FirstOrDefault(m => m.name.ToLowerInvariant().Contains("glass"));
            Assert.IsNotNull(wood, "wood material embedded in the model");
            Assert.IsNotNull(glass, "glass material embedded in the model");

            Assert.AreEqual("Standard", wood.shader.name);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Texture2D>(albedo), wood.mainTexture, "albedo bound by material name");
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Texture2D>(normal), wood.GetTexture("_BumpMap"), "normal bound by material name");
            Assert.IsTrue(wood.IsKeywordEnabled("_NORMALMAP"), "EnableKeyword(_NORMALMAP) with the bound normal map");
            Assert.AreEqual(ArtImportRules.SmoothnessOf(MaterialKind.Wood), wood.GetFloat("_Glossiness"), 1e-4f, "wood smoothness");
            Assert.AreEqual(0f, wood.GetFloat("_Metallic"), 1e-4f);

            Assert.AreEqual("Standard", glass.shader.name);
            ArtImportRulesTests.AssertFade(glass);
            Assert.AreEqual(ArtImportRules.SmoothnessOf(MaterialKind.Glass), glass.GetFloat("_Glossiness"), 1e-4f, "glass smoothness");
            Assert.AreNotEqual(AssetDatabase.LoadAssetAtPath<Texture2D>(modelAlbedo), glass.mainTexture, "glass gets no model-name fallback map");
            Assert.IsFalse(glass.IsKeywordEnabled("_NORMALMAP"));
            Assert.Less(glass.color.a, 1f, "glass is translucent");
        }

        [Test]
        public void LegacySetModel_KeepsTheOrigami017Rule()
        {
            var dir = Folder("_PipelineSample");
            File.WriteAllText(dir + "/Box.mtl", MtlText);
            var obj = dir + "/Box.obj";
            File.WriteAllText(obj, ObjText);
            Import(obj);

            var materials = AssetDatabase.LoadAllAssetsAtPath(obj).OfType<Material>().ToList();
            Assert.That(materials.Count, Is.GreaterThanOrEqualTo(1), "embedded materials");
            foreach (var m in materials)
            {
                TestContext.WriteLine("legacy " + Describe(m));
                Assert.AreEqual("Standard", m.shader.name);
                Assert.AreEqual(ArtImportRules.Smoothness, m.GetFloat("_Glossiness"), 1e-4f, m.name);
                Assert.AreEqual(0f, m.GetFloat("_Metallic"), 1e-4f, m.name);
                Assert.IsFalse(m.IsKeywordEnabled("_ALPHABLEND_ON"), m.name + ": no Fade in a legacy set");
            }
        }
    }
}
