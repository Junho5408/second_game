using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Origami.EditorTools;
using UnityEngine;

namespace Origami.Tests.ArtImport
{
    /// <summary>
    /// ORIGAMI-023: the pure rules of <see cref="ArtImportRules"/> (ARCHITECTURE §14.4) — normal/albedo/metal-gloss suffixes,
    /// art set → size class → maxTextureSize, material name → kind → smoothness/metallic, glass → Fade, keywords following the
    /// bound maps, name-based map lookup (files on disk only, no import). Editor-only assembly; the import wiring is covered by
    /// <see cref="ArtImportPipelineTests"/>.
    /// </summary>
    public class ArtImportRulesTests
    {
        private readonly List<Object> _created = new List<Object>();
        private string _tempDir;

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _created.Clear();
            if (_tempDir != null && Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
            _tempDir = null;
        }

        private Material NewStandard()
        {
            var shader = Shader.Find("Standard");
            Assert.IsNotNull(shader, "built-in Standard shader");
            var m = new Material(shader);
            _created.Add(m);
            return m;
        }

        [TestCase("Art/Props/Resources/Props/Lamp_NormalGL.jpg")]
        [TestCase("Art/Props/Resources/Props/Lamp_nor_gl.jpg")]
        [TestCase("Art/Props/Resources/Props/Lamp_Normal.png")]
        [TestCase("Art/Props/Resources/Props/Lamp_nrm.png")]
        [TestCase("Art/Props/Resources/Props/lamp_NORMALGL.JPG")]
        public void NormalSuffixes_AreNormalMaps(string path)
        {
            Assert.AreEqual(MapKind.Normal, ArtImportRules.ParseTextureName(path, out var baseName));
            Assert.AreEqual("lamp", baseName.ToLowerInvariant());
            Assert.IsTrue(ArtImportRules.IsNormalMapPath(path));
        }

        [TestCase("Brick_Albedo.jpg", MapKind.Albedo, "Brick")]
        [TestCase("Brick_diff.jpg", MapKind.Albedo, "Brick")]
        [TestCase("Brick_BaseColor.png", MapKind.Albedo, "Brick")]
        [TestCase("Brass_MetalGloss.png", MapKind.MetalGloss, "Brass")]
        [TestCase("Brick_nor_dx.jpg", MapKind.Unused, "Brick")]
        [TestCase("Brick_Rough.jpg", MapKind.Unused, "Brick")]
        [TestCase("Brick_Roughness.jpg", MapKind.Unused, "Brick")]
        [TestCase("PaperSwatch.png", MapKind.None, "PaperSwatch")]
        [TestCase("WoodFloor.jpg", MapKind.None, "WoodFloor")]
        [TestCase("_Normal.png", MapKind.None, "_Normal")]
        public void OtherSuffixes_AreClassified(string file, MapKind kind, string expectedBase)
        {
            Assert.AreEqual(kind, ArtImportRules.ParseTextureName("Assets/Game/Art/Surfaces/" + file, out var baseName));
            Assert.AreEqual(expectedBase, baseName);
            Assert.IsFalse(ArtImportRules.IsNormalMapPath(file), "not a normal map: " + file);
        }

        [TestCase("Assets/Game/Art/Surfaces/Resources/Surfaces/Brick_Albedo.jpg", TextureSizeClass.Surface, 1024)]
        [TestCase("Assets/Game/Art/Paper/Resources/Paper/Paper_Albedo.jpg", TextureSizeClass.Hero, 512)]
        [TestCase("Assets/Game/Art/Props/Resources/Props/Lamp_Albedo.jpg", TextureSizeClass.Prop, 512)]
        [TestCase("Assets/Game/Art/PropsSmall/Resources/PropsSmall/Scissors_Albedo.jpg", TextureSizeClass.SmallProp, 256)]
        [TestCase("Assets/Game/Art/_PipelineSample/Resources/_PipelineSample/PaperSwatch.png", TextureSizeClass.Default, 1024)]
        [TestCase("Assets/Game/Art/Workshop/Resources/Workshop/X.png", TextureSizeClass.Default, 1024)]
        [TestCase("Assets/Game/Data/X.png", TextureSizeClass.Default, 1024)]
        public void SizeClass_FromTheArtSet(string path, TextureSizeClass expected, int maxSize)
        {
            Assert.AreEqual(expected, ArtImportRules.SizeClassOf(path));
            Assert.AreEqual(maxSize, ArtImportRules.MaxTextureSizeFor(path));
        }

        [Test]
        public void LegacySets_AreThePipelineSampleAndTheKenneyQuaterniusKits()
        {
            Assert.IsTrue(ArtImportRules.IsLegacySet("Assets/Game/Art/_PipelineSample/Resources/_PipelineSample/Chair.fbx"));
            Assert.IsTrue(ArtImportRules.IsLegacySet("Assets/Game/Art/Workshop/Resources/Workshop/Window.fbx"));
            Assert.IsTrue(ArtImportRules.IsLegacySet("Assets/Game/Art/Characters/Resources/Characters/Crafter.fbx"));
            Assert.IsFalse(ArtImportRules.IsLegacySet("Assets/Game/Art/Props/Resources/Props/Lantern.fbx"));
            Assert.IsFalse(ArtImportRules.IsLegacySet("Assets/Game/Data/Thing.fbx"));
            Assert.AreEqual("Props", ArtImportRules.ArtSetOf("Assets/Game/Art/Props/Resources/Props/Lantern.fbx"));
            Assert.IsNull(ArtImportRules.ArtSetOf("Assets/Game/Data/Thing.fbx"));
        }

        [TestCase("lantern_chandelier_01_glass", MaterialKind.Glass)]
        [TestCase("Glass", MaterialKind.Glass)]
        [TestCase("brass_trim", MaterialKind.Metal)]
        [TestCase("metalDark", MaterialKind.Metal)]
        [TestCase("WoodenTable_01", MaterialKind.Wood)]
        [TestCase("dark_wooden_planks", MaterialKind.Wood)]
        [TestCase("carpetWhite", MaterialKind.Fabric)]
        [TestCase("fabric_pattern_05", MaterialKind.Fabric)]
        [TestCase("office_notepads", MaterialKind.Paper)]
        [TestCase("red_brick_03", MaterialKind.Stone)]
        [TestCase("plastered_wall_02", MaterialKind.Stone)]
        [TestCase("Skin", MaterialKind.Default)]
        [TestCase("environment", MaterialKind.Default)]
        [TestCase("", MaterialKind.Default)]
        [TestCase(null, MaterialKind.Default)]
        public void MaterialKind_FromTheMaterialName(string name, MaterialKind expected)
        {
            Assert.AreEqual(expected, ArtImportRules.ClassifyMaterial(name));
        }

        [TestCase(MaterialKind.Default, 0.15f, 0f)]
        [TestCase(MaterialKind.Wood, 0.2f, 0f)]
        [TestCase(MaterialKind.Stone, 0.05f, 0f)]
        [TestCase(MaterialKind.Fabric, 0.05f, 0f)]
        [TestCase(MaterialKind.Paper, 0.1f, 0f)]
        [TestCase(MaterialKind.Metal, 0.55f, 0.8f)]
        [TestCase(MaterialKind.Glass, 0.9f, 0f)]
        public void KindRule_SetsSmoothnessAndMetallic(MaterialKind kind, float smoothness, float metallic)
        {
            var m = NewStandard();
            m.SetFloat("_Glossiness", 0.77f);
            m.SetFloat("_Metallic", 0.33f);
            ArtImportRules.ApplyMaterialRules(m, kind, legacy: false);
            Assert.AreEqual("Standard", m.shader.name);
            Assert.AreEqual(smoothness, m.GetFloat("_Glossiness"), 1e-5f, "smoothness");
            Assert.AreEqual(smoothness, m.GetFloat("_GlossMapScale"), 1e-5f, "gloss map scale");
            Assert.AreEqual(metallic, m.GetFloat("_Metallic"), 1e-5f, "metallic");
            Assert.IsFalse(m.IsKeywordEnabled("_EMISSION"), "emission off");
        }

        [Test]
        public void LegacyRule_IsTheOrigami017MatteLook_WhateverTheKind()
        {
            var m = NewStandard();
            m.color = new Color(0.2f, 0.4f, 0.6f, 1f);
            ArtImportRules.ApplyMaterialRules(m, MaterialKind.Glass, legacy: true);
            Assert.AreEqual(ArtImportRules.Smoothness, m.GetFloat("_Glossiness"), 1e-5f);
            Assert.AreEqual(0f, m.GetFloat("_Metallic"), 1e-5f);
            Assert.IsFalse(m.IsKeywordEnabled("_ALPHABLEND_ON"), "legacy glass is not switched to Fade");
            Assert.AreEqual(1f, m.color.a, 1e-5f);

            var old = NewStandard();
            ArtImportRules.ApplyMaterialRules(old);
            Assert.AreEqual(0.15f, old.GetFloat("_Glossiness"), 1e-5f, "the one-argument overload keeps the ORIGAMI-017 value");
        }

        [Test]
        public void GlassRule_IsStandardFade_WithTranslucentColour()
        {
            var m = NewStandard();
            m.color = new Color(0.8f, 0.9f, 1f, 1f);
            ArtImportRules.ApplyMaterialRules(m, MaterialKind.Glass, legacy: false);
            AssertFade(m);
            Assert.AreEqual(ArtImportRules.GlassAlpha, m.color.a, 1e-5f, "opaque source colour → GlassAlpha");
            Assert.AreEqual(0.8f, m.color.r, 1e-5f, "colour kept");

            var tinted = NewStandard();
            tinted.color = new Color(1f, 1f, 1f, 0.5f);
            ArtImportRules.ApplyMaterialRules(tinted, MaterialKind.Glass, legacy: false);
            Assert.AreEqual(0.5f, tinted.color.a, 1e-5f, "an authored alpha is kept");
        }

        internal static void AssertFade(Material m)
        {
            Assert.IsTrue(m.IsKeywordEnabled("_ALPHABLEND_ON"), "_ALPHABLEND_ON");
            Assert.IsFalse(m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"), "not premultiplied (Transparent)");
            Assert.IsFalse(m.IsKeywordEnabled("_ALPHATEST_ON"), "not cutout");
            Assert.AreEqual(2f, m.GetFloat("_Mode"), "_Mode Fade");
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.SrcAlpha, m.GetFloat("_SrcBlend"));
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, m.GetFloat("_DstBlend"));
            Assert.AreEqual(0f, m.GetFloat("_ZWrite"));
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent, m.renderQueue);
            Assert.AreEqual("Transparent", m.GetTag("RenderType", false));
        }

        [Test]
        public void Keywords_FollowTheBoundMaps()
        {
            var tex = new Texture2D(4, 4);
            _created.Add(tex);
            var m = NewStandard();
            m.EnableKeyword("_NORMALMAP");   // stale keyword without a map
            ArtImportRules.ApplyMaterialRules(m, MaterialKind.Wood, legacy: false);
            Assert.IsFalse(m.IsKeywordEnabled("_NORMALMAP"), "no _BumpMap → keyword off");
            Assert.IsFalse(m.IsKeywordEnabled("_METALLICGLOSSMAP"));

            m.SetTexture("_BumpMap", tex);
            m.SetTexture("_MetallicGlossMap", tex);
            ArtImportRules.ApplyMaterialRules(m, MaterialKind.Metal, legacy: false);
            Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), "_BumpMap alone does nothing: EnableKeyword(_NORMALMAP)");
            Assert.IsTrue(m.IsKeywordEnabled("_METALLICGLOSSMAP"));

            ArtImportRules.ApplyMaterialRules(m, MaterialKind.Metal, legacy: false);
            Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), "idempotent");
        }

        [Test]
        public void FindMap_BindsByMaterialName_ThenModelName_CaseInsensitive()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "OrigamiArtImport_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            foreach (var f in new[] { "lantern_glass_Albedo.png", "Lantern_albedo.jpg", "Lantern_NormalGL.jpg", "wood_Rough.jpg", "notes.txt", "Brass_MetalGloss.png" })
                File.WriteAllBytes(Path.Combine(_tempDir, f), new byte[] { 0 });

            string Name(string p) => p != null ? Path.GetFileName(p) : null;

            Assert.AreEqual("lantern_glass_Albedo.png", Name(ArtImportRules.FindMap(_tempDir, "Lantern_Glass", "Lantern", MapKind.Albedo, true)), "material name first");
            Assert.AreEqual("Lantern_albedo.jpg", Name(ArtImportRules.FindMap(_tempDir, "frame", "Lantern", MapKind.Albedo, true)), "model fallback");
            Assert.IsNull(ArtImportRules.FindMap(_tempDir, "frame", "Lantern", MapKind.Albedo, false), "no fallback (glass)");
            Assert.AreEqual("Lantern_NormalGL.jpg", Name(ArtImportRules.FindMap(_tempDir, "frame", "Lantern", MapKind.Normal, true)));
            Assert.IsNull(ArtImportRules.FindMap(_tempDir, "wood", "X", MapKind.Normal, true), "roughness is never bound");
            Assert.AreEqual("Brass_MetalGloss.png", Name(ArtImportRules.FindMap(_tempDir, "Brass", "X", MapKind.MetalGloss, false)));
            Assert.IsNull(ArtImportRules.FindMap(_tempDir, "Lantern", "Lantern", MapKind.None, true));
            Assert.IsNull(ArtImportRules.FindMap(Path.Combine(_tempDir, "missing"), "Lantern", "Lantern", MapKind.Albedo, true));
            Assert.AreEqual("Material__25", ArtImportRules.SanitizeName("Material #25"));
        }
    }
}
