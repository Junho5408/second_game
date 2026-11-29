using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Tests.PlayMode.ArtSet
{
    /// <summary>
    /// ORIGAMI-024: the desk-corner vertical-slice art set (Art/ASSETS.md "Night workshop: desk-corner slice") imports as
    /// contract C-196 promises. Every key loads from Resources; models have renderers, the native size of the Poly Haven
    /// source (metres, ±15 %) with the bottom on y = 0, materials classified by name (Wood_/Brass_/Paper_/Glass_), maps bound by
    /// file name with <c>_NORMALMAP</c> / <c>_METALLICGLOSSMAP</c> on, glass as Standard Fade; textures stay within their set's
    /// size class. The keys are written out here (not taken from ArtKeys, which the slice scene task owns) so a typo in either
    /// list fails. Synchronous <c>[Test]</c>s only.
    /// </summary>
    public class DeskCornerArtTests
    {
        /// <summary>Expected native size of a model: height (y) and the two horizontal extents (larger, smaller) in metres.</summary>
        public sealed class ModelCase
        {
            public string Key;
            public float Height, Long, Short;
            public string[] Materials;
            public override string ToString() => Key;
        }

        public static readonly ModelCase[] Models =
        {
            new ModelCase { Key = "Props/Desk", Height = 0.800f, Long = 1.134f, Short = 0.706f, Materials = new[] { "Wood_Desk" } },
            new ModelCase { Key = "Props/Stool", Height = 0.631f, Long = 0.599f, Short = 0.506f, Materials = new[] { "Wood_Stool" } },
            new ModelCase
            {
                Key = "Props/OilLamp", Height = 0.802f, Long = 0.220f, Short = 0.220f,
                Materials = new[] { "Brass_OilLamp", "Glass_OilLampChimney" },
            },
            new ModelCase { Key = "PropsSmall/Notepads", Height = 0.032f, Long = 0.290f, Short = 0.210f, Materials = new[] { "Paper_Notepads" } },
            new ModelCase { Key = "PropsSmall/BrassJug", Height = 0.170f, Long = 0.082f, Short = 0.061f, Materials = new[] { "Brass_Jug" } },
            new ModelCase { Key = "PropsSmall/Pencils", Height = 0.014f, Long = 0.283f, Short = 0.157f, Materials = new[] { "Wood_Pencils" } },
        };

        /// <summary>Texture key → size-class cap (ARCHITECTURE §14.2: Surfaces 1024, Paper 512, Props 512, PropsSmall 256).</summary>
        public static readonly Dictionary<string, int> Textures = new Dictionary<string, int>
        {
            { "Surfaces/RedBrick_Albedo", 1024 }, { "Surfaces/RedBrick_NormalGL", 1024 },
            { "Surfaces/OldPlaster_Albedo", 1024 }, { "Surfaces/OldPlaster_NormalGL", 1024 },
            { "Surfaces/DarkPlanks_Albedo", 1024 }, { "Surfaces/DarkPlanks_NormalGL", 1024 },
            { "Paper/PaperFibre_Albedo", 512 }, { "Paper/PaperFibre_NormalGL", 512 },
            { "Props/Desk_Albedo", 512 }, { "Props/Desk_NormalGL", 512 },
            { "Props/Stool_Albedo", 512 }, { "Props/Stool_NormalGL", 512 },
            { "Props/OilLamp_Albedo", 512 }, { "Props/OilLamp_NormalGL", 512 }, { "Props/OilLamp_MetalGloss", 512 },
            { "PropsSmall/Notepads_Albedo", 256 }, { "PropsSmall/Notepads_NormalGL", 256 },
            { "PropsSmall/BrassJug_Albedo", 256 }, { "PropsSmall/BrassJug_NormalGL", 256 }, { "PropsSmall/BrassJug_MetalGloss", 256 },
            { "PropsSmall/Pencils_Albedo", 256 }, { "PropsSmall/Pencils_NormalGL", 256 },
        };

        public static IEnumerable<string> TextureKeys => Textures.Keys;

        /// <summary>Relative size tolerance of the native-size check.</summary>
        private const float Tolerance = 0.15f;

        private readonly List<Object> _spawned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _spawned)
                if (o != null) Object.Destroy(o);
            _spawned.Clear();
        }

        private GameObject Spawn(string key)
        {
            var prefab = Resources.Load<GameObject>(key);
            Assert.IsNotNull(prefab, $"Resources.Load<GameObject>(\"{key}\") returned null");
            var go = Object.Instantiate(prefab);
            go.transform.position = Vector3.zero;
            _spawned.Add(go);
            return go;
        }

        private static List<Material> MaterialsOf(GameObject go)
        {
            var list = new List<Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && !list.Contains(m)) list.Add(m);
            return list;
        }

        private static bool IsGlass(Material m) => m.name.StartsWith("Glass_", System.StringComparison.Ordinal);

        [Test]
        public void SetLists_SixModelsAndTwentyTwoTextures()
        {
            Assert.AreEqual(6, Models.Length);
            Assert.AreEqual(22, Textures.Count);
        }

        [TestCaseSource(nameof(Models))]
        public void Model_Loads_WithRenderers_AndNativeSize(ModelCase c)
        {
            var go = Spawn(c.Key);
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.GreaterThanOrEqualTo(1), c.Key + ": no Renderer");
            foreach (var r in renderers)
            {
                Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0), c.Key + ": renderer without materials");
                foreach (var m in r.sharedMaterials) Assert.IsNotNull(m, c.Key + ": empty material slot");
            }
            Assert.IsTrue(ModelFit.TryWorldBounds(go, out var b), c.Key + ": no measurable bounds");
            TestContext.WriteLine($"{c.Key}: {renderers.Length} renderer(s), native size {b.size.ToString("F3")}, min {b.min.ToString("F3")}");

            float longSide = Mathf.Max(b.size.x, b.size.z), shortSide = Mathf.Min(b.size.x, b.size.z);
            Assert.That(b.size.y, Is.InRange(c.Height * (1 - Tolerance), c.Height * (1 + Tolerance)), c.Key + ": height");
            Assert.That(longSide, Is.InRange(c.Long * (1 - Tolerance), c.Long * (1 + Tolerance)), c.Key + ": long horizontal side");
            Assert.That(shortSide, Is.InRange(c.Short * (1 - Tolerance), c.Short * (1 + Tolerance)), c.Key + ": short horizontal side");
            Assert.That(Mathf.Abs(b.min.y), Is.LessThan(0.01f), c.Key + ": bottom should rest on y = 0");
        }

        [TestCaseSource(nameof(Models))]
        public void Model_Materials_NamedByKind_WithBoundMaps(ModelCase c)
        {
            var go = Spawn(c.Key);
            var mats = MaterialsOf(go);
            var names = mats.Select(m => m.name).ToList();
            TestContext.WriteLine($"{c.Key} materials: {string.Join(", ", names)}");
            CollectionAssert.AreEquivalent(c.Materials, names, c.Key + ": material slots");

            foreach (var m in mats)
            {
                var main = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                var bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                var mg = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;
                TestContext.WriteLine($"  {m.name}: shader {m.shader.name}, queue {m.renderQueue}, main {main?.name}, bump {bump?.name}, " +
                    $"metalGloss {mg?.name}, smoothness {m.GetFloat("_Glossiness"):F2}, metallic {m.GetFloat("_Metallic"):F2}, " +
                    $"keywords [{string.Join(" ", m.shaderKeywords)}]");
                Assert.AreEqual("Standard", m.shader.name, m.name + ": shader");
                Assert.IsFalse(m.IsKeywordEnabled("_EMISSION"), m.name + ": emission must be off (new sets)");

                if (IsGlass(m))
                {
                    Assert.That(m.renderQueue, Is.GreaterThanOrEqualTo(3000), m.name + ": glass renders in the transparent queue");
                    Assert.IsTrue(m.IsKeywordEnabled("_ALPHABLEND_ON"), m.name + ": glass is Standard Fade");
                    Assert.That(m.color.a, Is.LessThan(0.99f), m.name + ": glass colour alpha");
                    Assert.That(m.GetFloat("_Glossiness"), Is.EqualTo(0.9f).Within(1e-3f), m.name + ": glass smoothness");
                    continue;
                }

                // Opaque, albedo + GL normal bound by the model file name (<Model>_Albedo / <Model>_NormalGL), _NORMALMAP on.
                var model = c.Key.Substring(c.Key.IndexOf('/') + 1);
                Assert.That(m.renderQueue, Is.LessThan(2500), m.name + ": non-glass material must stay opaque");
                Assert.IsFalse(m.IsKeywordEnabled("_ALPHABLEND_ON"), m.name + ": not Fade");
                Assert.IsNotNull(main, m.name + ": _MainTex not bound");
                Assert.AreEqual(model + "_Albedo", main.name, m.name + ": albedo map");
                Assert.IsNotNull(bump, m.name + ": _BumpMap not bound");
                Assert.AreEqual(model + "_NormalGL", bump.name, m.name + ": normal map");
                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), m.name + ": _NORMALMAP keyword");
                Assert.That(m.color.r, Is.GreaterThan(0.95f), m.name + ": FBX colour is white (the albedo is already graded)");

                if (m.name.StartsWith("Brass_", System.StringComparison.Ordinal))
                {
                    Assert.IsNotNull(mg, m.name + ": _MetallicGlossMap not bound");
                    Assert.AreEqual(model + "_MetalGloss", mg.name, m.name + ": metal-gloss map");
                    Assert.IsTrue(m.IsKeywordEnabled("_METALLICGLOSSMAP"), m.name + ": _METALLICGLOSSMAP keyword");
                    Assert.That(m.GetFloat("_Metallic"), Is.EqualTo(0.8f).Within(1e-3f), m.name + ": metal kind");
                    Assert.That(m.GetFloat("_Glossiness"), Is.EqualTo(0.55f).Within(1e-3f), m.name + ": metal smoothness");
                }
                else
                {
                    Assert.IsNull(mg, m.name + ": no metal-gloss map expected");
                    Assert.IsFalse(m.IsKeywordEnabled("_METALLICGLOSSMAP"), m.name + ": _METALLICGLOSSMAP off");
                    Assert.That(m.GetFloat("_Metallic"), Is.EqualTo(0f).Within(1e-3f), m.name + ": non-metal");
                    float expected = m.name.StartsWith("Paper_", System.StringComparison.Ordinal) ? 0.1f : 0.2f; // Paper_ / Wood_
                    Assert.That(m.GetFloat("_Glossiness"), Is.EqualTo(expected).Within(1e-3f), m.name + ": smoothness by name kind");
                }
            }
        }

        [TestCaseSource(nameof(TextureKeys))]
        public void Texture_Loads_WithinSizeClass(string key)
        {
            var tex = Resources.Load<Texture2D>(key);
            if (tex == null)
            {
                var any = Resources.Load(key);
                Assert.Fail($"Resources.Load<Texture2D>(\"{key}\") returned null; untyped load = " +
                    (any == null ? "null" : any.GetType().Name + " '" + any.name + "'"));
            }
            int cap = Textures[key];
            TestContext.WriteLine($"{key}: {tex.width}x{tex.height}, format {tex.format}, wrap {tex.wrapMode}, mips {tex.mipmapCount}, cap {cap}");
            Assert.That(tex.width, Is.InRange(1, cap), key + ": width over the size class");
            Assert.That(tex.height, Is.InRange(1, cap), key + ": height over the size class");
            Assert.AreEqual(TextureWrapMode.Repeat, tex.wrapMode, "ArtImportRules: Repeat");
            Assert.That(tex.mipmapCount, Is.GreaterThan(1), "ArtImportRules: mipmaps");
        }
    }
}
