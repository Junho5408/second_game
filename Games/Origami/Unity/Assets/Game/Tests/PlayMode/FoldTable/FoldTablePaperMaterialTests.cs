using System.Collections;
using NUnit.Framework;
using Origami.Runtime.Folding;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.TestTools;

namespace Origami.Tests.PlayMode.FoldTableTests
{
    /// <summary>
    /// ORIGAMI-028 (DECISIONS 2026-11-29: the paper material moves into FoldTable): the table itself gives its sheet renderers
    /// (static sheet + folding flap) the hero paper materials — Paper-template clones with the fibre maps, smoothness 0.1, front =
    /// coloured side, back = white side — without any help from the workshop, and destroys them with itself.
    /// </summary>
    [PrebuildSetup("Origami.Tests.ArtImport.TemplateMaterialsPrebuild")]
    public class FoldTablePaperMaterialTests
    {
        private TableRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        [Test]
        public void SheetRenderers_UseTheTablesOwnFibrePaperMaterials()
        {
            _rig = new TableRig();
            _rig.DiamondBase();
            var front = _rig.Table.PaperFrontMaterial;
            var back = _rig.Table.PaperBackMaterial;
            foreach (var m in new[] { front, back })
            {
                Assert.IsNotNull(m);
                Assert.AreEqual("Standard", m.shader.name, m.name + ": Paper template clone");
                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"), m.name);
                Assert.AreEqual("PaperFibre_Albedo", m.mainTexture != null ? m.mainTexture.name : null, m.name + " fibre albedo");
                var bump = m.GetTexture(Materials.BumpMapProperty);
                Assert.AreEqual("PaperFibre_NormalGL", bump != null ? bump.name : null, m.name + " fibre normal");
                Assert.AreEqual(Materials.PaperSmoothness, m.GetFloat(Materials.GlossinessProperty), 1e-4f, m.name + " smoothness 0.1");
            }
            Assert.AreNotEqual(front.color, back.color, "two-sided colour");
            Assert.Greater(back.color.grayscale, 0.85f, "the white side stays the brightest surface");
            Assert.Greater(front.color.b, front.color.r, "the coloured side keeps FoldTable's blue");

            int sheets = 0;
            foreach (var r in _rig.Root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name != FoldTable.SheetRendererStatic && r.name != FoldTable.SheetRendererFlap) continue;
                sheets++;
                Assert.AreSame(front, r.sharedMaterials[0], r.name + " front submesh");
                Assert.AreSame(back, r.sharedMaterials[1], r.name + " back submesh");
                Assert.AreEqual(3, r.sharedMaterials.Length, r.name + ": front, back, edge shade");
            }
            Assert.AreEqual(2, sheets, "static sheet + flap");
        }

        [UnityTest]
        public IEnumerator PaperMaterials_DestroyedWithTheTable()
        {
            _rig = new TableRig();
            var front = _rig.Table.PaperFrontMaterial;
            var back = _rig.Table.PaperBackMaterial;
            Assert.IsNotNull(front);
            _rig.Destroy();
            _rig = null;
            yield return null;
            Assert.IsTrue(front == null, "front material destroyed by FoldTable.OnDestroy");
            Assert.IsTrue(back == null, "back material destroyed by FoldTable.OnDestroy");
        }

        [Test]
        public void PaperSheet_IsAPaperTemplateClone_WithTheCallersColour()
        {
            var c = new Color(0.9f, 0.3f, 0.2f);
            var m = Materials.PaperSheet(c);
            var m2 = Materials.PaperSheet(c);
            try
            {
                Assert.AreEqual(c, m.color);
                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"));
                Assert.AreEqual("PaperFibre_Albedo", m.mainTexture != null ? m.mainTexture.name : null);
                Assert.AreNotSame(m, m2, "a new clone per call (caller owns it)");
            }
            finally
            {
                Object.Destroy(m);
                Object.Destroy(m2);
            }
        }
    }
}
