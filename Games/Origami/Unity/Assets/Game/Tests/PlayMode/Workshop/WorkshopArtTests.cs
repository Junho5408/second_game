using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Screens;
using Origami.Core.Game;
using Origami.Core.Room;
using Origami.Runtime.Gameplay;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// ORIGAMI-019 (desk/stool and night lights: ORIGAMI-025): the CC0 models in the workshop. Furniture models fill the Core <c>RoomLayout</c> boxes (ASSETS.md fits,
    /// DECISIONS 2026-11-28 scale rule), the window glass is tinted by MaterialPropertyBlock, lighting, and the code-mesh fallback.
    /// ORIGAMI-027 (first person) removed the character model tests (CharacterView/CharacterClips deleted) and the door cut-away test.
    /// Everything runs through synchronous <see cref="OrigamiApp.ProcessFrame"/> calls with dt 0.02 (no frame timing).
    /// Native sizes are printed for the report.
    /// </summary>
    public class WorkshopArtTests
    {
        private const float Tol = 0.02f;

        private WorkshopRig _rig;
        private readonly List<Object> _spawned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
            foreach (var o in _spawned)
                if (o != null) Object.Destroy(o);
            _spawned.Clear();
        }

        private static FurnitureSpec Spec(string id)
        {
            foreach (var f in RoomLayout.Furniture)
                if (f.Id == id) return f;
            Assert.Fail("no furniture " + id);
            return null;
        }

        private Bounds FurnitureBounds(string id)
        {
            var w = _rig.App.Workshop;
            Assert.IsTrue(w.UsesModel(id), id + " should be drawn with its model");
            Assert.IsTrue(w.TryFurnitureBounds(id, out var b), id + " bounds");
            TestContext.WriteLine($"{id}: size {b.size.ToString("F3")}, centre {b.center.ToString("F3")}, min y {b.min.y:F3}, max y {b.max.y:F3}");
            return b;
        }

        private static void AssertBox(Bounds b, FurnitureSpec f, float height, string what)
        {
            Assert.AreEqual((float)f.Width, b.size.x, Tol, what + " width (x)");
            Assert.AreEqual((float)f.Depth, b.size.z, Tol, what + " depth (z)");
            Assert.AreEqual(height, b.size.y, Tol, what + " height");
            Assert.AreEqual((float)f.Center.X, b.center.x, Tol, what + " centre x");
            Assert.AreEqual((float)f.Center.Y, b.center.z, Tol, what + " centre z");
            Assert.AreEqual(0f, b.min.y, Tol, what + " stands on the floor");
        }

        // ------------------------------------------------------------------ furniture

        [Test]
        public void WorkFurniture_ModelsFillTheCoreBoxes_TableTopAndCounterTopKeepTheirHeights()
        {
            _rig = new WorkshopRig();
            var table = Spec("table");
            AssertBox(FurnitureBounds("table"), table, (float)table.Height, "table");
            var space = _rig.App.Table.transform.Find("PaperSpace");
            Assert.IsNotNull(space, "FoldTable paper space");
            Assert.AreEqual(space.position.y, FurnitureBounds("table").max.y, Tol, "table top right under the paper (FoldTable 0.75)");

            var shelf = Spec("bookshelf");
            AssertBox(FurnitureBounds("bookshelf"), shelf, (float)shelf.Height, "bookshelf");

            var counter = Spec("counter");
            var cb = FurnitureBounds("counter");
            AssertBox(cb, counter, (float)counter.Height, "counter (two display shelves)");
            Assert.AreEqual(WorkshopView.CounterTop, cb.max.y, Tol, "counter top = display slot height");
            Assert.AreEqual(WorkshopView.CounterTop, _rig.App.Workshop.Slot(0).transform.position.y, 1e-4f);

            // ORIGAMI-025: the chair is the CC0 stool, uniform Height(0.46), inside the 0.5 × 0.5 Core box, bottom centred on it.
            var chair = Spec("chair");
            var sb = FurnitureBounds("chair");
            Assert.AreEqual(WorkshopView.ChairHeight, sb.size.y, Tol, "stool height = seat height 0.46");
            Assert.LessOrEqual(sb.size.x, (float)chair.Width + Tol, "stool inside the Core box (x)");
            Assert.LessOrEqual(sb.size.z, (float)chair.Depth + Tol, "stool inside the Core box (z)");
            Assert.AreEqual((float)chair.Center.X, sb.center.x, Tol, "stool centre x");
            Assert.AreEqual((float)chair.Center.Y, sb.center.z, Tol, "stool centre z");
            Assert.AreEqual(0f, sb.min.y, Tol, "stool stands on the floor");
        }

        [Test]
        public void OtherFurniture_UniformFits_StayInsideTheirCoreBoxes()
        {
            _rig = new WorkshopRig();
            var bed = Spec("bed");
            var b = FurnitureBounds("bed");
            Assert.AreEqual((float)bed.Width, b.size.x, Tol, "bed width fills the box (uniform)");
            Assert.LessOrEqual(b.size.z, (float)bed.Depth + Tol);
            Assert.AreEqual((float)bed.Center.X, b.center.x, Tol);
            Assert.AreEqual((float)bed.Center.Y, b.center.z, Tol);
            Assert.AreEqual(0f, b.min.y, Tol);

            var trash = Spec("trash");
            var t = FurnitureBounds("trash");
            Assert.LessOrEqual(t.size.x, (float)trash.Width + Tol);
            Assert.LessOrEqual(t.size.z, (float)trash.Depth + Tol);
            Assert.That(Mathf.Min(Mathf.Abs(t.size.x - (float)trash.Width), Mathf.Abs(t.size.z - (float)trash.Depth)), Is.LessThan(Tol),
                "one footprint side fills the box");
            Assert.AreEqual((float)trash.Center.X, t.center.x, Tol);
            Assert.AreEqual((float)trash.Center.Y, t.center.z, Tol);
            AssertUniform("trash");

            var door = Spec("door");
            var d = FurnitureBounds("door");
            Assert.AreEqual((float)door.Width, d.size.x, Tol, "door width 1.0");
            Assert.That(d.size.y, Is.InRange(1.9f, 2.2f), "door ~2.08 m");
            Assert.AreEqual((float)door.Center.X, d.center.x, Tol);
            Assert.AreEqual((float)RoomLayout.MinZ, d.center.z, Tol, "door depth centred on the south wall plane");
            AssertUniform("door");

            var window = Spec("window");
            var w = FurnitureBounds("window");
            Assert.AreEqual(WorkshopView.WindowBottom, w.min.y, Tol, "window bottom");
            Assert.AreEqual(WorkshopView.WindowHeight, w.size.y, Tol, "window height");
            Assert.AreEqual((float)window.Center.X, w.center.x, Tol, "window centre x");
            Assert.LessOrEqual(w.size.x, (float)window.Width + Tol, "two frames within the 1.2 m opening");
            Assert.That(w.max.z, Is.LessThan((float)RoomLayout.MaxZ), "in front of the north wall");
        }

        private void AssertUniform(string id)
        {
            var obj = _rig.App.Workshop.transform.Find(id == "trash" ? "TrashCan" : "Door");
            Assert.IsNotNull(obj, id + " wrapper");
            var s = obj.localScale;
            Assert.AreEqual(s.x, s.y, 1e-5f, id + " uniform scale");
            Assert.AreEqual(s.x, s.z, 1e-5f, id + " uniform scale");
        }

        [Test]
        public void Props_Load_AndTrashBallsSitOnTheBin()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            TestContext.WriteLine("props: " + w.PropCount);
            // ORIGAMI-025 fix 1 (F-1): pencils and notepads removed from the desk. Expected 15 = nightstand, bedside lamp, rug, box,
            // coat rack, small plant (6) + 7 book sets + oil lamp and brass jug (2), so the old bound of 10 still holds with margin.
            Assert.That(w.PropCount, Is.GreaterThanOrEqualTo(10), "rug, bedside lamp, nightstand, box, coat rack, small plant, books, oil lamp, jug");
            Assert.IsTrue(w.TryFurnitureBounds("trash", out var t));
            var ball = w.Ball(0).transform.position;
            Assert.That(ball.y, Is.InRange(t.max.y - 0.1f, t.max.y + 0.05f), "first ball at the rim");
            Assert.AreEqual(t.center.x, ball.x, 0.05f);
        }

        [Test]
        public void Window_GlassTintedByPropertyBlock_FollowsTheEveningToNightColour()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            _rig.Idle(0.02f);
            Assert.AreEqual(2, w.GlassSlotCount, "one glass slot per casement");
            var day = w.WindowColor;
            AssertTint(w, day);

            _rig.Sit();
            Assert.IsTrue(_rig.Flow.TakeSheet().Accepted);
            _rig.Idle(0.02f);
            var later = w.WindowColor;
            Assert.AreNotEqual(day, later, "one sheet used → towards deep night");
            AssertTint(w, later);
        }

        private static void AssertTint(WorkshopView w, Color expected)
        {
            for (int i = 0; i < w.GlassSlotCount; i++)
            {
                var c = w.GlassTint(i);
                Assert.AreEqual(expected.r, c.r, 1e-3f, "glass " + i + " r");
                Assert.AreEqual(expected.g, c.g, 1e-3f, "glass " + i + " g");
                Assert.AreEqual(expected.b, c.b, 1e-3f, "glass " + i + " b");
            }
        }

        [Test]
        public void Lighting_NightDeskLamp_NoFog()
        {
            // ORIGAMI-025: the warm daylight sun and trilight ambient are replaced by the night lights (WorkshopNightTests checks the table).
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            var lamp = w.DeskLamp;
            Assert.IsNotNull(lamp, "desk lamp spot");
            Assert.AreEqual(LightType.Spot, lamp.type);
            Assert.AreEqual(LightShadows.Soft, lamp.shadows);
            Assert.That(lamp.color.r, Is.GreaterThanOrEqualTo(lamp.color.b), "warm");
            Assert.AreEqual(AmbientMode.Flat, RenderSettings.ambientMode);
            Assert.IsFalse(RenderSettings.fog, "no fog (ARCHITECTURE §14.5)");
        }

        // ------------------------------------------------------------------ fallback

        [Test]
        public void Fallback_WithoutModels_DrawsTheCodeMeshes_AndKeepsWorking()
        {
            var go = new GameObject("FallbackWorkshop");
            _spawned.Add(go);
            go.SetActive(false);
            var w = go.AddComponent<WorkshopView>();
            w.LoadModels = false;
            go.SetActive(true);

            foreach (var f in RoomLayout.Furniture) Assert.IsFalse(w.UsesModel(f.Id), f.Id);
            Assert.IsNotNull(go.transform.Find("TableTop"), "code table");
            Assert.IsNull(go.transform.Find("Table"));
            Assert.AreEqual(0, w.PropCount);
            Assert.AreEqual(0, w.GlassSlotCount);
            Assert.IsTrue(w.TryFurnitureBounds("table", out var tb));
            Assert.AreEqual(0.75f, tb.max.y, Tol);
            w.Refresh(null);
            Assert.AreEqual(0, w.DisplayedPieceCount);
            Assert.IsTrue(w.TryGetTargetBounds("table", out var target), "target boxes come from Core, not the renderers");
            Assert.AreEqual(0.75f, target.max.y, 1e-5f);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ModelFit_MissingKey_ReturnsNull_WithoutThrowingOrLogging()
        {
            var parent = new GameObject("FitParent");
            _spawned.Add(parent);
            Assert.IsNull(ModelFit.Load(null));
            Assert.IsNull(ModelFit.Load(""));
            Assert.IsNull(ModelFit.Spawn("Workshop/DoesNotExist", parent.transform, "X", FitSpec.Scale(1f), Vector3.zero, 0f));
            Assert.IsNull(ModelFit.Place(null, parent.transform, "X", FitSpec.Scale(1f), Vector3.zero, 0f));
            var empty = new GameObject("NoRenderer");
            _spawned.Add(empty);
            Assert.IsNull(ModelFit.Place(empty, parent.transform, "X", FitSpec.Scale(1f), Vector3.zero, 0f), "no renderer → fallback");
            Assert.AreEqual(0, parent.transform.childCount, "nothing attached on failure");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ModelFit_BoxFitsPerAxis_WithinTheRule_ElseUniform_HeightAndOrigin()
        {
            var mesh = MeshFactory.Box(new Vector3(2f, 4f, 1f));
            _spawned.Add(mesh);
            var mat = Materials.Lit(Color.white);
            _spawned.Add(mat);
            var src = new GameObject("Src");
            _spawned.Add(src);
            var child = new GameObject("Part");
            child.transform.SetParent(src.transform, false);
            child.transform.localPosition = new Vector3(10f, 5f, -3f);   // pivot far from the mesh, like Kenney
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var parent = new GameObject("FitParent");
            _spawned.Add(parent);
            parent.transform.position = new Vector3(1f, 2f, 3f);

            // Box within ±40 %: exact per-axis fill, bottom centre on the target.
            var a = ModelFit.Place(src, parent.transform, "A", FitSpec.Box(new Vector3(0.5f, 0.75f, 0.2f)), new Vector3(0.5f, 0f, -1f), 0f);
            Assert.IsNotNull(a);
            Assert.IsTrue(ModelFit.TryWorldBounds(a, out var ab));
            Assert.AreEqual(new Vector3(0.5f, 0.75f, 0.2f).ToString("F4"), ab.size.ToString("F4"));
            Assert.AreEqual(1.5f, ab.center.x, 1e-4f);
            Assert.AreEqual(2f, ab.min.y, 1e-4f);
            Assert.AreEqual(2f, ab.center.z, 1e-4f);

            // Box breaking the rule (y scale 4× the others): uniform = the smallest, still bottom-centred.
            var scale = ModelFit.ScaleFor(FitSpec.Box(new Vector3(1f, 8f, 0.5f)), new Vector3(2f, 4f, 1f), out bool fellBack);
            Assert.IsTrue(fellBack);
            Assert.AreEqual(new Vector3(0.5f, 0.5f, 0.5f), scale);
            var b = ModelFit.Place(src, parent.transform, "B", FitSpec.Box(new Vector3(1f, 8f, 0.5f)), Vector3.zero, 90f);
            Assert.IsTrue(ModelFit.TryWorldBounds(b, out var bb));
            Assert.AreEqual(2f, bb.size.y, 1e-4f, "uniform 0.5");
            Assert.AreEqual(1f, bb.center.x, 1e-4f, "rotation keeps the bottom centre");
            Assert.AreEqual(3f, bb.center.z, 1e-4f);
            Assert.AreEqual(0.5f, bb.size.x, 1e-3f, "yaw 90 swaps the footprint (native depth 1 × 0.5)");
            Assert.AreEqual(1f, bb.size.z, 1e-3f, "native width 2 × 0.5");

            // Height and origin anchoring.
            var h = ModelFit.Place(src, parent.transform, "H", FitSpec.Height(1f), Vector3.zero, 0f, anchorOrigin: true);
            Assert.AreEqual(0.25f, h.transform.localScale.y, 1e-5f);
            Assert.AreEqual(Vector3.zero, h.transform.GetChild(0).localPosition, "origin anchor keeps the model's own origin on the target");
            LogAssert.NoUnexpectedReceived();
        }
    }
}
