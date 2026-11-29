using System.Linq;
using NUnit.Framework;
using Origami.Core.Folding;
using Origami.Core.Geometry;
using Origami.Runtime.Folding;
using Origami.Runtime.World;
using UnityEngine;

namespace Origami.Tests.PlayMode.WorldTests
{
    /// <summary>
    /// ORIGAMI-029 paper avoidance of the desk props (C-195, DECISIONS 2026-11-29, review ORIGAMI-021 W-6) and the C-191 paper
    /// helpers: a <see cref="FoldTable"/> bound to a test host that shows a given sheet, and a <see cref="WorldProps"/> bound to that
    /// table only (no flow). Three stages: new sheet → Home; paper reaching the stack / book → Slid outward at 3 m/s; paper up to
    /// the desk edge → Hidden (renderers off), back home when the paper is gone. Plus the pure <see cref="PropSlide"/> rule.
    /// </summary>
    public class WorldAvoidanceTests
    {
        private const float Dt = 0.02f;

        /// <summary>Test host: shows <see cref="Sheet"/>, a new reference bumps the serial (Replaced). No folding.</summary>
        private sealed class SheetHost : IFoldTableHost
        {
            private PaperState _sheet;
            private int _serial;

            public PaperState Sheet
            {
                get => _sheet;
                set
                {
                    _sheet = value;
                    _serial++;
                }
            }

            public bool InputEnabled => true;
            public bool TryGetGuide(out FoldTableGuide guide)
            {
                guide = default;
                return false;
            }

            public int ChangeSerial => _serial;
            public FoldTableChangeKind ChangeKind => FoldTableChangeKind.Replaced;
            public PaperState ChangePrevious => null;

            public bool Fold(Vec2 grab, Vec2 drop, bool mountain, int layers, out FoldError error)
            {
                error = FoldError.None;
                return false;
            }

            public bool Crease(Vec2 grab, Vec2 drop, int layers, out FoldError error)
            {
                error = FoldError.None;
                return false;
            }
        }

        private GameObject _root;
        private FoldTable _table;
        private SheetHost _host;
        private WorldProps _world;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("[WorldAvoidanceTest]");
            var t = new GameObject(FoldTable.ObjectName);
            t.transform.SetParent(_root.transform, false);
            _table = t.AddComponent<FoldTable>();
            _host = new SheetHost();
            _table.Bind(_host);
            var w = new GameObject("WorldProps");
            w.transform.SetParent(_root.transform, false);
            _world = w.AddComponent<WorldProps>();
            _world.Bind(null, _table);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
        }

        /// <summary>A one-facet sheet covering paper x ∈ [x0, x1], y ∈ [−1, 1] (world x = 2.5 + 0.1 x).</summary>
        private static PaperState SheetRect(double x0, double x1)
        {
            var pts = new[] { new Vec2(x0, -1), new Vec2(x1, -1), new Vec2(x1, 1), new Vec2(x0, 1) };
            return new PaperState(new[] { new Facet(pts, pts, 0, true) }, new CreaseSegment[0]);
        }

        private void Show(PaperState sheet, float seconds = Dt)
        {
            _host.Sheet = sheet;
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
            for (int i = 0; i < n; i++)
            {
                _table.ProcessFrame(new PointerFrame(), Dt);
                _world.Refresh(new PointerFrame(), null, Dt);
            }
        }

        private void Frames(float seconds)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++)
            {
                _table.ProcessFrame(new PointerFrame(), Dt);
                _world.Refresh(new PointerFrame(), null, Dt);
            }
        }

        private static bool AllOn(Component c) => c.GetComponentsInChildren<MeshRenderer>(true).All(r => r.enabled);
        private static bool AllOff(Component c) => c.GetComponentsInChildren<MeshRenderer>(true).All(r => !r.enabled);

        [Test]
        public void C191_PaperToWorld_AndPaperBounds_OfTheInitialSheet()
        {
            var p = _table.PaperToWorld(new Vector2(1f, -1f));
            Assert.AreEqual(2.6f, p.x, 1e-4f);
            Assert.AreEqual(1.5f, p.z, 1e-4f);
            Assert.AreEqual(0.75f + PaperMeshBuilder.LayerTop(0) * FoldTable.PaperScale, p.y, 1e-5f);
            Assert.IsFalse(_table.TryGetPaperWorldBounds(out _), "no sheet → false");
            Show(PaperState.Initial);
            Assert.IsTrue(_table.TryGetPaperWorldBounds(out var b));
            Assert.AreEqual(2.4f, b.min.x, 1e-4f);
            Assert.AreEqual(2.6f, b.max.x, 1e-4f);
            Assert.AreEqual(1.5f, b.min.z, 1e-4f);
            Assert.AreEqual(1.7f, b.max.z, 1e-4f);
            Assert.AreEqual(0.75f + PaperMeshBuilder.LayerBottom(0) * FoldTable.PaperScale, b.min.y, 1e-5f);
        }

        [Test]
        public void Avoid_NoSheetOrNewSheet_PropsStayHome()
        {
            Frames(0.1f);
            Assert.AreEqual(PropPlacement.Home, _world.DeskBook.Placement);
            Assert.AreEqual(PropPlacement.Home, _world.PaperStack.Placement);
            Show(PaperState.Initial, 0.2f);
            Assert.AreEqual(PropPlacement.Home, _world.DeskBook.Placement, "new sheet x ∈ [2.4, 2.6] + 0.01 vs book ≤ 2.355");
            Assert.AreEqual(PropPlacement.Home, _world.PaperStack.Placement, "vs stack ≥ 2.62");
            Assert.AreEqual(0f, _world.DeskBook.Offset);
            Assert.AreEqual(0f, _world.PaperStack.Offset);
            Assert.IsTrue(AllOn(_world.DeskBook));
        }

        [Test]
        public void Avoid_PaperReachingTheStack_SlidesItOutward_AtSlideSpeed_ThenBack()
        {
            Show(PaperState.Initial);
            _world.PaperStack.Show(5);
            Show(SheetRect(-1, 2.6));   // world x up to 2.76
            Assert.AreEqual(PropPlacement.Slid, _world.PaperStack.Placement);
            Assert.AreEqual(PropPlacement.Home, _world.DeskBook.Placement, "the other side is clear");
            Assert.AreEqual(WorldProps.SlideSpeed * Dt, _world.PaperStack.Offset, 1e-4f, "moves at 3 m/s, not at once");
            Frames(0.2f);
            float expected = 2.76f + WorldProps.PaperMargin - 2.62f;
            Assert.AreEqual(expected, _world.PaperStack.Offset, 1e-4f, "smallest outward move that clears the paper + margin");
            Assert.AreEqual(2.72f + expected, _world.PaperStack.Bounds.center.x, 1e-4f);
            Assert.AreEqual(2.72f + expected, _world.PaperStack.TagCenter.x, 1e-4f, "the tag moves with it");
            Assert.IsTrue(AllOn(_world.PaperStack));

            Show(PaperState.Initial);
            Assert.AreEqual(PropPlacement.Home, _world.PaperStack.Placement);
            Assert.Greater(_world.PaperStack.Offset, 0f, "slides back, not a jump");
            Frames(0.2f);
            Assert.AreEqual(0f, _world.PaperStack.Offset, 1e-5f);
        }

        [Test]
        public void Avoid_PaperReachingTheBook_SlidesItLeft()
        {
            Show(SheetRect(-2.5, 1), 0.3f);   // world x from 2.25
            Assert.AreEqual(PropPlacement.Slid, _world.DeskBook.Placement);
            Assert.AreEqual(2.25f - WorldProps.PaperMargin - 2.355f, _world.DeskBook.Offset, 1e-4f);
            Assert.Less(_world.DeskBook.Bounds.max.x, 2.25f - WorldProps.PaperMargin + 1e-4f);
            Assert.GreaterOrEqual(_world.DeskBook.Center.x, WorldProps.BookMinX - 1e-4f, "inside the desk");
            Assert.AreEqual(PropPlacement.Home, _world.PaperStack.Placement);
        }

        [Test]
        public void Avoid_PaperToTheDeskEdge_HidesTheProp_AtOnce_AndTheBookCannotBeHit()
        {
            Show(SheetRect(-1, 7));   // world x up to 3.2 = the desk's east edge
            Assert.AreEqual(PropPlacement.Hidden, _world.PaperStack.Placement);
            Assert.IsTrue(AllOff(_world.PaperStack), "renderers off in the same frame, tag included");
            Show(SheetRect(-6, 1));   // world x from 1.9
            Assert.AreEqual(PropPlacement.Hidden, _world.DeskBook.Placement);
            Assert.IsTrue(AllOff(_world.DeskBook));
            var book = _world.DeskBook;
            var ray = new Ray(book.Center + Vector3.up, Vector3.down);
            Assert.IsFalse(book.HitTest(ray), "a hidden book cannot be clicked");
            Assert.AreEqual(PropPlacement.Home, _world.PaperStack.Placement, "stack free again");
            Assert.IsTrue(AllOn(_world.PaperStack), "renderers back on");

            Show(PaperState.Initial);
            Assert.AreEqual(PropPlacement.Home, _world.DeskBook.Placement);
            Assert.IsTrue(AllOn(_world.DeskBook));
            Frames(0.2f);
            Assert.AreEqual(0f, _world.DeskBook.Offset, 1e-5f, "back home at the slide speed");
            Assert.IsTrue(book.HitTest(new Ray(book.Center + Vector3.up, Vector3.down)));
        }

        [Test]
        public void PropSlide_Rule()
        {
            var home = UnityEngine.Rect.MinMaxRect(2.62f, 1.455f, 2.82f, 1.7f);
            Assert.AreEqual(PropPlacement.Home, PropSlide.Target(null, home, 1, 0.38f, out float o0));
            Assert.AreEqual(0f, o0);
            Assert.AreEqual(PropPlacement.Home, PropSlide.Target(UnityEngine.Rect.MinMaxRect(2.39f, 1.49f, 2.62f, 1.71f), home, 1, 0.38f, out _),
                "touching edges do not overlap");
            Assert.AreEqual(PropPlacement.Home, PropSlide.Target(UnityEngine.Rect.MinMaxRect(2.39f, 1.0f, 2.9f, 1.4f), home, 1, 0.38f, out _),
                "no z overlap");
            Assert.AreEqual(PropPlacement.Slid, PropSlide.Target(UnityEngine.Rect.MinMaxRect(2.39f, 1.49f, 2.77f, 1.71f), home, 1, 0.38f, out float o1));
            Assert.AreEqual(0.15f, o1, 1e-5f);
            Assert.AreEqual(PropPlacement.Hidden, PropSlide.Target(UnityEngine.Rect.MinMaxRect(2.39f, 1.49f, 3.21f, 1.71f), home, 1, 0.38f, out float o2));
            Assert.AreEqual(0.38f, o2, 1e-5f);
            var book = UnityEngine.Rect.MinMaxRect(2.205f, 1.495f, 2.355f, 1.705f);
            Assert.AreEqual(PropPlacement.Slid, PropSlide.Target(UnityEngine.Rect.MinMaxRect(2.24f, 1.49f, 2.61f, 1.71f), book, -1, -0.405f, out float o3));
            Assert.AreEqual(-0.115f, o3, 1e-5f);
            Assert.AreEqual(0.06f, PropSlide.Step(0f, 0.15f, 3f, 0.02f), 1e-6f);
            Assert.AreEqual(0f, PropSlide.Step(0f, 0.15f, 3f, float.NaN));
            Assert.AreEqual(0.15f, PropSlide.Step(0f, 0.15f, 3f, float.PositiveInfinity));
        }
    }
}
