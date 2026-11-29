using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Tests.PlayMode.AssetPipeline
{
    /// <summary>
    /// Every Resources key the workshop may load (<see cref="ArtKeys.Models"/>, <see cref="ArtKeys.Textures"/>) loads: models with at
    /// least one Renderer and measurable bounds, textures as Texture2D ≤ 1024 px with Repeat wrap. ORIGAMI-028 replaced the
    /// ORIGAMI-019 list (18 Kenney models, the Crafter, two old ambientCG surfaces) with the night-workshop sets, and checks that no
    /// key points into a removed legacy set (<see cref="ArtKeys.RemovedSetPrefixes"/>) — so ORIGAMI-032 can delete
    /// <c>Art/Workshop</c>, <c>Art/Characters</c> and the old surfaces without a code change. The keys are written out here as well
    /// (not only taken from <see cref="ArtKeys"/>) so a typo in either list fails. Synchronous <c>[Test]</c>s only.
    /// </summary>
    public class WorkshopAssetsTests
    {
        /// <summary>ASSETS.md "Night workshop" models (desk corner + rest of the room).</summary>
        public static readonly string[] ModelKeys =
        {
            "Props/Desk", "Props/Stool", "Props/OilLamp", "PropsSmall/Notepads", "PropsSmall/BrassJug", "PropsSmall/Pencils",
            "Props/Bed", "Props/Bookshelf", "Props/Counter", "Props/Lantern", "Props/Crate", "PropsSmall/PocketWatch",
            "PropsSmall/Spectacles", "PropsSmall/Scissors",
        };

        /// <summary>Surfaces, paper, code-built prop textures and the brass maps reused for code-built brass.</summary>
        public static readonly string[] TextureKeys =
        {
            "Surfaces/RedBrick_Albedo", "Surfaces/RedBrick_NormalGL", "Surfaces/OldPlaster_Albedo", "Surfaces/OldPlaster_NormalGL",
            "Surfaces/DarkPlanks_Albedo", "Surfaces/DarkPlanks_NormalGL", "Surfaces/DarkWood_Albedo", "Surfaces/DarkWood_NormalGL",
            "Surfaces/PineDoor_Albedo", "Surfaces/PineDoor_NormalGL", "Surfaces/HearthStone_Albedo", "Surfaces/HearthStone_NormalGL",
            "Surfaces/FireboxBrick_Albedo", "Surfaces/FireboxBrick_NormalGL", "Surfaces/LogBark_Albedo", "Surfaces/LogBark_NormalGL",
            "Surfaces/WroughtIron_Albedo", "Surfaces/WroughtIron_NormalGL", "Surfaces/RugWeave_Albedo", "Surfaces/RugWeave_NormalGL",
            "Paper/PaperFibre_Albedo", "Paper/PaperFibre_NormalGL",
            "Props/Chalkboard_Albedo", "Props/Chalkboard_NormalGL", "PropsSmall/BookClothRed_Albedo", "PropsSmall/BookClothGreen_Albedo",
            "PropsSmall/BookCloth_NormalGL", "PropsSmall/BookPages_Albedo",
            "PropsSmall/BrassJug_Albedo", "PropsSmall/BrassJug_NormalGL", "PropsSmall/BrassJug_MetalGloss",
        };

        private readonly List<Object> _spawned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _spawned)
                if (o != null) Object.Destroy(o);
            _spawned.Clear();
        }

        [Test]
        public void ArtKeys_ListsExactlyTheNightWorkshopKeys_NoLegacySet_NoDuplicates()
        {
            CollectionAssert.AreEqual(ModelKeys, ArtKeys.Models.ToArray());
            CollectionAssert.AreEqual(TextureKeys, ArtKeys.Textures.ToArray());
            var all = ArtKeys.Models.Concat(ArtKeys.Textures).ToList();
            CollectionAssert.AllItemsAreUnique(all);
            foreach (var key in all)
                foreach (var prefix in ArtKeys.RemovedSetPrefixes)
                    Assert.IsFalse(key.StartsWith(prefix), key + " points into a removed legacy set");
            CollectionAssert.AreEquivalent(new[] { "Workshop/", "Characters/", "Surfaces/WoodFloor", "Surfaces/PlasterWall" },
                ArtKeys.RemovedSetPrefixes.ToArray());
            Assert.AreEqual(2.0f, ArtKeys.OldPlasterTile, 1e-6f, "the ORIGAMI-026 plaster covers 2.0 m (review 026 W-4)");
        }

        [Test]
        public void ArtKeys_HasNoLegacyConstant()
        {
            foreach (var f in typeof(ArtKeys).GetFields())
            {
                if (f.FieldType != typeof(string)) continue;
                var value = (string)f.GetValue(null);
                foreach (var prefix in ArtKeys.RemovedSetPrefixes)
                    Assert.IsFalse(value.StartsWith(prefix), "ArtKeys." + f.Name + " = " + value);
            }
            Assert.IsNull(typeof(ArtKeys).GetField("Crafter"), "no character key (first person, ORIGAMI-027)");
        }

        [TestCaseSource(nameof(ModelKeys))]
        public void Model_LoadsFromResources_WithARenderer(string key)
        {
            var prefab = Resources.Load<GameObject>(key);
            Assert.IsNotNull(prefab, $"Resources.Load<GameObject>(\"{key}\") returned null");
            var go = Object.Instantiate(prefab);
            _spawned.Add(go);
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.GreaterThanOrEqualTo(1), key + ": no Renderer");
            foreach (var r in renderers)
            {
                Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0), key + ": renderer without materials");
                foreach (var m in r.sharedMaterials) Assert.IsNotNull(m, key + ": empty material slot");
            }
            Assert.IsTrue(ModelFit.TryWorldBounds(go, out var b), key + ": no measurable bounds");
            Assert.That(b.size.x > 0f && b.size.y > 0f && b.size.z > 0f, key + ": empty bounds " + b);
            TestContext.WriteLine($"{key}: {renderers.Length} renderer(s), native size {b.size.ToString("F3")}, min {b.min.ToString("F3")}");
        }

        [TestCaseSource(nameof(TextureKeys))]
        public void Texture_LoadsAsTexture2D_AtMost1024(string key)
        {
            var tex = Resources.Load<Texture2D>(key);
            if (tex == null)
            {
                var any = Resources.Load(key);
                Assert.Fail($"Resources.Load<Texture2D>(\"{key}\") returned null; untyped load = " +
                    (any == null ? "null" : any.GetType().Name + " '" + any.name + "'"));
            }
            TestContext.WriteLine($"{key}: {tex.width}x{tex.height}, format {tex.format}, wrap {tex.wrapMode}, mips {tex.mipmapCount}");
            Assert.That(tex.width, Is.InRange(1, 1024));
            Assert.That(tex.height, Is.InRange(1, 1024));
            Assert.AreEqual(TextureWrapMode.Repeat, tex.wrapMode, "ArtImportRules: Repeat");
        }
    }
}
