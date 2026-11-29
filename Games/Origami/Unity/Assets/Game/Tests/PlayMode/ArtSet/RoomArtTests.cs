using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Tests.PlayMode.ArtSet
{
    /// <summary>
    /// ORIGAMI-026: the rest-of-room art set (Art/ASSETS.md "Night workshop: rest of the room") imports as contract C-196
    /// promises — the same checks as <see cref="DeskCornerArtTests"/> for the new keys: every key loads from Resources; models
    /// have renderers, the native size of the source (metres, ±15 %) with the bottom on y = 0, materials classified by name
    /// (Wood_/Fabric_/Iron_/Brass_/Glass_), maps bound by the model file name with <c>_NORMALMAP</c> / <c>_METALLICGLOSSMAP</c>
    /// following the maps, glass as Standard Fade; textures stay within their set's size class. Keys are written out here (not
    /// taken from ArtKeys, which the room scene task owns). Synchronous <c>[Test]</c>s only.
    /// </summary>
    public class RoomArtTests
    {
        public sealed class ModelCase
        {
            public string Key;
            public float Height, Long, Short;
            public string[] Materials;
            /// <summary>Opaque materials get <c>&lt;Model&gt;_NormalGL</c> (false only for the OBJ scissors, which has no normal map).</summary>
            public bool Normal = true;
            /// <summary>Metal materials get <c>&lt;Model&gt;_MetalGloss</c> (false: metal kind with flat values).</summary>
            public bool MetalGloss;
            /// <summary>Opaque materials whose FBX colour is deliberately dark (not white), e.g. the watch hands.</summary>
            public string[] Dark = new string[0];
            public override string ToString() => Key;
        }

        public static readonly ModelCase[] Models =
        {
            new ModelCase { Key = "Props/Bed", Height = 1.127f, Long = 1.973f, Short = 0.855f, Materials = new[] { "Fabric_DayBed" } },
            new ModelCase { Key = "Props/Bookshelf", Height = 2.063f, Long = 1.374f, Short = 0.581f, Materials = new[] { "Wood_Bookshelf" } },
            new ModelCase { Key = "Props/Counter", Height = 1.091f, Long = 1.715f, Short = 0.915f, Materials = new[] { "Wood_Counter" } },
            new ModelCase { Key = "Props/Crate", Height = 0.350f, Long = 0.825f, Short = 0.409f, Materials = new[] { "Wood_Crate" } },
            new ModelCase
            {
                Key = "Props/Lantern", Height = 0.530f, Long = 0.235f, Short = 0.221f, MetalGloss = true,
                Materials = new[] { "Iron_Lantern", "Glass_LanternPane" },
            },
            new ModelCase
            {
                Key = "PropsSmall/PocketWatch", Height = 0.014f, Long = 0.080f, Short = 0.061f, MetalGloss = true,
                Materials = new[] { "Brass_PocketWatch", "Glass_WatchCrystal", "Iron_WatchHands" }, Dark = new[] { "Iron_WatchHands" },
            },
            new ModelCase
            {
                Key = "PropsSmall/Spectacles", Height = 0.046f, Long = 0.158f, Short = 0.149f, MetalGloss = true,
                Materials = new[] { "Iron_Spectacles", "Glass_SpectacleLens" },
            },
            new ModelCase
            {
                Key = "PropsSmall/Scissors", Height = 0.0052f, Long = 0.180f, Short = 0.074f, Normal = false,
                Materials = new[] { "Iron_Scissors" },
            },
        };

        /// <summary>Texture key → size-class cap (ARCHITECTURE §14.2: Surfaces 1024, Props 512, PropsSmall 256).</summary>
        public static readonly Dictionary<string, int> Textures = new Dictionary<string, int>
        {
            // code-built room parts (Surfaces)
            { "Surfaces/DarkWood_Albedo", 1024 }, { "Surfaces/DarkWood_NormalGL", 1024 },
            { "Surfaces/PineDoor_Albedo", 1024 }, { "Surfaces/PineDoor_NormalGL", 1024 },
            { "Surfaces/HearthStone_Albedo", 1024 }, { "Surfaces/HearthStone_NormalGL", 1024 },
            { "Surfaces/FireboxBrick_Albedo", 1024 }, { "Surfaces/FireboxBrick_NormalGL", 1024 },
            { "Surfaces/LogBark_Albedo", 1024 }, { "Surfaces/LogBark_NormalGL", 1024 },
            { "Surfaces/WroughtIron_Albedo", 1024 }, { "Surfaces/WroughtIron_NormalGL", 1024 },
            { "Surfaces/RugWeave_Albedo", 1024 }, { "Surfaces/RugWeave_NormalGL", 1024 },
            // replaced in ORIGAMI-026 (seamless source), same keys as ORIGAMI-024
            { "Surfaces/OldPlaster_Albedo", 1024 }, { "Surfaces/OldPlaster_NormalGL", 1024 },
            // code-built chalkboard and books
            { "Props/Chalkboard_Albedo", 512 }, { "Props/Chalkboard_NormalGL", 512 },
            { "PropsSmall/BookClothRed_Albedo", 256 }, { "PropsSmall/BookClothGreen_Albedo", 256 },
            { "PropsSmall/BookCloth_NormalGL", 256 }, { "PropsSmall/BookPages_Albedo", 256 },
            // model maps
            { "Props/Bed_Albedo", 512 }, { "Props/Bed_NormalGL", 512 },
            { "Props/Bookshelf_Albedo", 512 }, { "Props/Bookshelf_NormalGL", 512 },
            { "Props/Counter_Albedo", 512 }, { "Props/Counter_NormalGL", 512 },
            { "Props/Crate_Albedo", 512 }, { "Props/Crate_NormalGL", 512 },
            { "Props/Lantern_Albedo", 512 }, { "Props/Lantern_NormalGL", 512 }, { "Props/Lantern_MetalGloss", 512 },
            { "PropsSmall/PocketWatch_Albedo", 256 }, { "PropsSmall/PocketWatch_NormalGL", 256 }, { "PropsSmall/PocketWatch_MetalGloss", 256 },
            { "PropsSmall/Spectacles_Albedo", 256 }, { "PropsSmall/Spectacles_NormalGL", 256 }, { "PropsSmall/Spectacles_MetalGloss", 256 },
            { "PropsSmall/Scissors_Albedo", 256 },
        };

        public static IEnumerable<string> TextureKeys => Textures.Keys;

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

        private static bool Starts(Material m, string prefix) => m.name.StartsWith(prefix, System.StringComparison.Ordinal);

        [Test]
        public void SetLists_EightModelsAndFortyTextures()
        {
            Assert.AreEqual(8, Models.Length);
            Assert.AreEqual(40, Textures.Count);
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
            TestContext.WriteLine($"{c.Key}: {renderers.Length} renderer(s), native size {b.size.ToString("F4")}, min {b.min.ToString("F4")}");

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
            var model = c.Key.Substring(c.Key.IndexOf('/') + 1);

            foreach (var m in mats)
            {
                var main = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                var bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                var mg = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;
                TestContext.WriteLine($"  {m.name}: shader {m.shader.name}, queue {m.renderQueue}, main {main?.name}, bump {bump?.name}, " +
                    $"metalGloss {mg?.name}, colour {m.color}, smoothness {m.GetFloat("_Glossiness"):F2}, metallic {m.GetFloat("_Metallic"):F2}, " +
                    $"keywords [{string.Join(" ", m.shaderKeywords)}]");
                Assert.AreEqual("Standard", m.shader.name, m.name + ": shader");
                Assert.IsFalse(m.IsKeywordEnabled("_EMISSION"), m.name + ": emission must be off (new sets)");

                if (Starts(m, "Glass_"))
                {
                    Assert.That(m.renderQueue, Is.GreaterThanOrEqualTo(3000), m.name + ": glass renders in the transparent queue");
                    Assert.IsTrue(m.IsKeywordEnabled("_ALPHABLEND_ON"), m.name + ": glass is Standard Fade");
                    Assert.That(m.color.a, Is.LessThan(0.99f), m.name + ": glass colour alpha");
                    Assert.That(m.GetFloat("_Glossiness"), Is.EqualTo(0.9f).Within(1e-3f), m.name + ": glass smoothness");
                    Assert.IsNull(main, m.name + ": glass never falls back to the model maps");
                    continue;
                }

                Assert.That(m.renderQueue, Is.LessThan(2500), m.name + ": non-glass material must stay opaque");
                Assert.IsFalse(m.IsKeywordEnabled("_ALPHABLEND_ON"), m.name + ": not Fade");
                Assert.IsNotNull(main, m.name + ": _MainTex not bound");
                Assert.AreEqual(model + "_Albedo", main.name, m.name + ": albedo map");
                if (c.Normal)
                {
                    Assert.IsNotNull(bump, m.name + ": _BumpMap not bound");
                    Assert.AreEqual(model + "_NormalGL", bump.name, m.name + ": normal map");
                    Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), m.name + ": _NORMALMAP keyword");
                }
                else
                {
                    Assert.IsNull(bump, m.name + ": no normal map expected");
                    Assert.IsFalse(m.IsKeywordEnabled("_NORMALMAP"), m.name + ": _NORMALMAP off without a map");
                }
                if (c.Dark.Contains(m.name))
                    Assert.That(m.color.r, Is.LessThan(0.2f), m.name + ": deliberately dark FBX colour");
                else
                    Assert.That(m.color.r, Is.GreaterThan(0.95f), m.name + ": FBX colour is white (the albedo is already graded)");

                bool metal = Starts(m, "Brass_") || Starts(m, "Iron_");
                if (metal)
                {
                    Assert.That(m.GetFloat("_Metallic"), Is.EqualTo(0.8f).Within(1e-3f), m.name + ": metal kind");
                    Assert.That(m.GetFloat("_Glossiness"), Is.EqualTo(0.55f).Within(1e-3f), m.name + ": metal smoothness");
                }
                else
                {
                    Assert.That(m.GetFloat("_Metallic"), Is.EqualTo(0f).Within(1e-3f), m.name + ": non-metal");
                    float expected = Starts(m, "Fabric_") ? 0.05f : 0.2f; // Fabric_ / Wood_
                    Assert.That(m.GetFloat("_Glossiness"), Is.EqualTo(expected).Within(1e-3f), m.name + ": smoothness by name kind");
                }

                if (metal && c.MetalGloss)
                {
                    Assert.IsNotNull(mg, m.name + ": _MetallicGlossMap not bound");
                    Assert.AreEqual(model + "_MetalGloss", mg.name, m.name + ": metal-gloss map");
                    Assert.IsTrue(m.IsKeywordEnabled("_METALLICGLOSSMAP"), m.name + ": _METALLICGLOSSMAP keyword");
                }
                else
                {
                    Assert.IsNull(mg, m.name + ": no metal-gloss map expected");
                    Assert.IsFalse(m.IsKeywordEnabled("_METALLICGLOSSMAP"), m.name + ": _METALLICGLOSSMAP off");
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
