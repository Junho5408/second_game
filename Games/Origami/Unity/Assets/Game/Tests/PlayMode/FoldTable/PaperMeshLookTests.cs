using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Folding;
using Origami.Core.Geometry;
using Origami.Runtime.Folding;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Origami.Tests.PlayMode.FoldTableTests
{
    /// <summary>
    /// ORIGAMI-025 (critique C2, the hero paper): <see cref="PaperMeshBuilder"/> gives every vertex a fibre UV (one repeat per sheet,
    /// from the unfolded-sheet point), normals + tangents for the Paper template's normal map, and turns each edge strip into a
    /// soft crease shade: full edge-colour alpha just outside the edge, fading to 0 at <see cref="PaperMeshBuilder.CreaseShadeWidth"/>
    /// inside the facet, for counter-clockwise and clockwise facets alike. Vertex counts stay those of ORIGAMI-012.
    /// </summary>
    public class PaperMeshLookTests
    {
        private static readonly Color Edge = new Color(0.12f, 0.13f, 0.2f, 0.6f);
        private Mesh _mesh;

        [TearDown]
        public void TearDown()
        {
            if (_mesh != null) Object.Destroy(_mesh);
            _mesh = null;
        }

        [Test]
        public void InitialSheet_HasOneFibreRepeat_AndTangents()
        {
            _mesh = PaperMeshBuilder.NewMesh("LookPaper");
            PaperMeshBuilder.Build(_mesh, PaperState.Initial.Facets, null, false, true, 0f, Edge);
            Assert.AreEqual(4 + 4 + 4 * 4, _mesh.vertexCount, "unchanged vertex count");
            var uv = new List<Vector2>();
            _mesh.GetUVs(0, uv);
            Assert.AreEqual(_mesh.vertexCount, uv.Count, "UV for every vertex");
            Assert.AreEqual(_mesh.vertexCount, _mesh.tangents.Length, "tangents for the normal map");
            var v = _mesh.vertices;
            for (int i = 0; i < 8; i++)
            {
                // Sheet faces: paper (x, y) = local (x, z) → UV ((x + 1) / 2, (y + 1) / 2).
                Assert.AreEqual((v[i].x + 1f) * 0.5f, uv[i].x, 1e-5f, "u of vertex " + i);
                Assert.AreEqual((v[i].z + 1f) * 0.5f, uv[i].y, 1e-5f, "v of vertex " + i);
                Assert.That(uv[i].x, Is.InRange(0f, 1f));
                Assert.That(uv[i].y, Is.InRange(0f, 1f));
            }
            Assert.AreEqual(new Vector2(0f, 0f), PaperMeshBuilder.PaperUv(-1, -1));
            Assert.AreEqual(new Vector2(1f, 1f), PaperMeshBuilder.PaperUv(1, 1));
        }

        [Test]
        public void EdgeStrips_ShadeFromTheEdgeInwards_AndFadeOut()
        {
            _mesh = PaperMeshBuilder.NewMesh("LookPaper");
            PaperMeshBuilder.Build(_mesh, PaperState.Initial.Facets, null, false, true, 0f, Edge);
            AssertStripsShadeInwards(_mesh, 8, 4);
        }

        [Test]
        public void EdgeStrips_ShadeInwards_ForAClockwiseFacetToo()
        {
            var cw = new[] { new Vec2(-1, -1), new Vec2(-1, 1), new Vec2(1, 1), new Vec2(1, -1) };
            var facet = new Facet(cw, cw, 0, true);
            _mesh = PaperMeshBuilder.NewMesh("LookPaperCw");
            PaperMeshBuilder.Build(_mesh, new List<Facet> { facet }, null, true, true, 0f, Edge);
            Assert.AreEqual(4 + 4 * 4, _mesh.vertexCount, "top only + 4 strips");
            AssertStripsShadeInwards(_mesh, 4, 4);
        }

        /// <summary>Strip k = vertices first + 4k … +3: (a, b) outside the square at the edge alpha, (b', a') inside at alpha 0.</summary>
        private static void AssertStripsShadeInwards(Mesh mesh, int first, int strips)
        {
            var v = mesh.vertices;
            var c = mesh.colors;
            float outer = 1f + PaperMeshBuilder.EdgeHalfWidth, inner = 1f - PaperMeshBuilder.CreaseShadeWidth;
            for (int k = 0; k < strips; k++)
            {
                int e = first + 4 * k;
                for (int j = 0; j < 2; j++)
                {
                    Assert.AreEqual(Edge.a, c[e + j].a, 1e-5f, $"strip {k} vertex {j}: full edge colour");
                    float m = Mathf.Max(Mathf.Abs(v[e + j].x), Mathf.Abs(v[e + j].z));
                    Assert.AreEqual(outer, m, 1e-4f, $"strip {k} vertex {j}: just outside the edge");
                }
                for (int j = 2; j < 4; j++)
                {
                    Assert.AreEqual(0f, c[e + j].a, 1e-5f, $"strip {k} vertex {j}: faded out");
                    float across = Mathf.Min(Mathf.Abs(Mathf.Abs(v[e + j].x) - inner), Mathf.Abs(Mathf.Abs(v[e + j].z) - inner));
                    Assert.Less(across, 1e-4f, $"strip {k} vertex {j}: {PaperMeshBuilder.CreaseShadeWidth} inside the facet");
                    Assert.LessOrEqual(Mathf.Abs(v[e + j].x), outer + 1e-4f);
                    Assert.LessOrEqual(Mathf.Abs(v[e + j].z), outer + 1e-4f);
                }
                // The inner pair is on the inside: its distance to the centre along the strip normal is smaller.
                var mid0 = (v[e] + v[e + 1]) * 0.5f;
                var mid1 = (v[e + 2] + v[e + 3]) * 0.5f;
                Assert.Less(new Vector2(mid1.x, mid1.z).magnitude, new Vector2(mid0.x, mid0.z).magnitude, $"strip {k} shades inwards");
            }
        }
    }
}
