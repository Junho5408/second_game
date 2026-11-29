using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Origami.Tests.ArtImport
{
    /// <summary>
    /// ORIGAMI-023 (critique A1): the build-time Standard template materials (ARCHITECTURE §14.5, C-190) — the five specs and their
    /// keywords, generation into a folder (idempotent, GUID kept), and the real Resources folder that the player build and the
    /// test-run prebuild step fill (<c>Resources.Load&lt;Material&gt;("MatTemplates/&lt;Name&gt;")</c>).
    /// </summary>
    public class TemplateMaterialsTests
    {
        public const string TempFolder = "Assets/Game/Tests/EditMode/ArtImport/_TempTemplates";

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _created.Clear();
            if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
        }

        private static readonly string[] ExpectedNames =
        {
            TemplateMaterials.Plain, TemplateMaterials.Normal, TemplateMaterials.MetalGloss, TemplateMaterials.Fade, TemplateMaterials.Paper,
        };

        [Test]
        public void Specs_AreTheFiveTemplates_WithTheirKeywords()
        {
            CollectionAssert.AreEqual(ExpectedNames, TemplateMaterials.All.Select(s => s.Name).ToArray());
            foreach (var spec in TemplateMaterials.All)
            {
                var m = TemplateMaterials.Create(spec);
                Assert.IsNotNull(m, spec.Name);
                _created.Add(m);
                AssertTemplate(m, spec);
            }
            Assert.AreEqual("MatTemplates/Normal", TemplateMaterials.ResourcesKey(TemplateMaterials.Normal));
        }

        private static void AssertTemplate(Material m, TemplateMaterials.Spec spec)
        {
            Assert.AreEqual("Standard", m.shader.name, spec.Name);
            var enabled = m.shaderKeywords.OrderBy(k => k).ToArray();
            TestContext.WriteLine($"{spec.Name}: keywords [{string.Join(",", enabled)}] queue {m.renderQueue} smooth {m.GetFloat("_Glossiness"):F2}");
            CollectionAssert.AreEquivalent(spec.Keywords.ToArray(), enabled, spec.Name + " keywords");
            Assert.IsFalse(m.IsKeywordEnabled("_EMISSION"), spec.Name + ": glow = unlit cards, no Standard emission");
            Assert.AreEqual(spec.Smoothness, m.GetFloat("_Glossiness"), 1e-5f);
            if (spec.IsFade) ArtImportRulesTests.AssertFade(m);
            else Assert.AreEqual(0f, m.GetFloat("_Mode"), spec.Name + " opaque");
        }

        [Test]
        public void Keywords_CarryTheStrippableVariants()
        {
            var byName = TemplateMaterials.All.ToDictionary(s => s.Name);
            CollectionAssert.Contains(byName[TemplateMaterials.Normal].Keywords.ToArray(), "_NORMALMAP");
            CollectionAssert.Contains(byName[TemplateMaterials.MetalGloss].Keywords.ToArray(), "_METALLICGLOSSMAP");
            CollectionAssert.Contains(byName[TemplateMaterials.MetalGloss].Keywords.ToArray(), "_NORMALMAP");
            CollectionAssert.Contains(byName[TemplateMaterials.Fade].Keywords.ToArray(), "_ALPHABLEND_ON");
            Assert.IsTrue(byName[TemplateMaterials.Fade].IsFade);
            Assert.AreEqual(0.1f, byName[TemplateMaterials.Paper].Smoothness, 1e-5f, "paper smoothness (CONTENT_SPECS §6.5)");
            Assert.AreEqual(0, byName[TemplateMaterials.Plain].Keywords.Count, "plain = base variant");
        }

        [Test]
        public void EnsureGenerated_WritesEveryTemplate_AndIsIdempotent()
        {
            Assert.AreEqual(ExpectedNames.Length, TemplateMaterials.EnsureGenerated(TempFolder));
            var guids = new Dictionary<string, string>();
            foreach (var spec in TemplateMaterials.All)
            {
                var path = TemplateMaterials.AssetPath(TempFolder, spec.Name);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(m, path);
                AssertTemplate(m, spec);
                guids[spec.Name] = AssetDatabase.AssetPathToGUID(path);
            }

            // Tamper with one, regenerate: same GUID, settings restored.
            var normalPath = TemplateMaterials.AssetPath(TempFolder, TemplateMaterials.Normal);
            var normal = AssetDatabase.LoadAssetAtPath<Material>(normalPath);
            normal.DisableKeyword("_NORMALMAP");
            normal.EnableKeyword("_EMISSION");
            Assert.AreEqual(ExpectedNames.Length, TemplateMaterials.EnsureGenerated(TempFolder));
            foreach (var spec in TemplateMaterials.All)
            {
                var path = TemplateMaterials.AssetPath(TempFolder, spec.Name);
                Assert.AreEqual(guids[spec.Name], AssetDatabase.AssetPathToGUID(path), spec.Name + " GUID kept");
                AssertTemplate(AssetDatabase.LoadAssetAtPath<Material>(path), spec);
            }
        }

        [Test]
        public void ProjectTemplates_LoadFromResources_LikeThePlayer()
        {
            // The same call StudioBuild.Build makes before BuildPlayer, and the assembly-level PrebuildSetup makes before every run.
            Assert.AreEqual(ExpectedNames.Length, StudioBuild.PrepareGeneratedAssets());
            StringAssert.Contains("/Resources/", TemplateMaterials.Folder + "/", "inside a Resources folder → shipped with every player");
            foreach (var spec in TemplateMaterials.All)
            {
                var m = Resources.Load<Material>(TemplateMaterials.ResourcesKey(spec.Name));
                Assert.IsNotNull(m, "Resources.Load<Material>(\"" + TemplateMaterials.ResourcesKey(spec.Name) + "\")");
                AssertTemplate(m, spec);
                var clone = new Material(m);   // the runtime pattern (C-190): clone, never Shader.Find("Standard")
                _created.Add(clone);
                CollectionAssert.AreEquivalent(m.shaderKeywords, clone.shaderKeywords, spec.Name + ": a clone keeps the keywords");
            }
        }
    }
}
