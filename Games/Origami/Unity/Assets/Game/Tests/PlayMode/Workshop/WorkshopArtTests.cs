using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Economy;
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
    /// ORIGAMI-019 (desk/stool and night lights: ORIGAMI-025, whole room: ORIGAMI-028): the CC0 models in the workshop. Furniture models
    /// fill (or stay inside) the Core <c>RoomLayout</c> boxes (ASSETS.md fits, DECISIONS 2026-11-28 scale rule), the code-built bin, door
    /// and window, the evening band behind the window, lighting, and the code-mesh fallback.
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
            AssertBox(cb, counter, (float)counter.Height, "counter (chest of drawers)");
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
        public void OtherFurniture_BedModel_AndCodeBuiltBinDoorWindow_StayInsideTheirCoreBoxesOrOnTheWall()
        {
            _rig = new WorkshopRig();
            // ORIGAMI-028: the day bed, Scale(1), yaw 90° (long side along z), inside the 1.0 × 2.0 Core box.
            var bed = Spec("bed");
            var b = FurnitureBounds("bed");
            Assert.Greater(b.size.z, b.size.x, "yaw 90: long side along z");
            Assert.That(b.min.x, Is.GreaterThanOrEqualTo((float)(bed.Center.X - bed.Width * 0.5) - Tol), "inside the box (west)");
            Assert.That(b.max.x, Is.LessThanOrEqualTo((float)(bed.Center.X + bed.Width * 0.5) + Tol), "inside the box (east)");
            Assert.That(b.min.z, Is.GreaterThanOrEqualTo((float)(bed.Center.Y - bed.Depth * 0.5) - Tol), "inside the box (south)");
            Assert.That(b.max.z, Is.LessThanOrEqualTo((float)(bed.Center.Y + bed.Depth * 0.5) + Tol), "inside the box (north)");
            Assert.AreEqual(0f, b.min.y, Tol);
            Assert.AreEqual(1f, _rig.App.Workshop.transform.Find("Bed").localScale.x, 1e-5f, "Scale(1)");

            // The bin is code-built (iron), inside the 0.4 × 0.4 box, 0.42 high.
            var trash = Spec("trash");
            Assert.IsFalse(_rig.App.Workshop.UsesModel("trash"));
            Assert.IsTrue(_rig.App.Workshop.TryFurnitureBounds("trash", out var t));
            Assert.LessOrEqual(t.size.x, (float)trash.Width + Tol);
            Assert.LessOrEqual(t.size.z, (float)trash.Depth + Tol);
            Assert.AreEqual(WorkshopView.BinHeight, t.max.y, 1e-3f);
            Assert.AreEqual((float)trash.Center.X, t.center.x, Tol);
            Assert.AreEqual((float)trash.Center.Y, t.center.z, Tol);

            // The door: code-built pine leaf 1.0 × 2.1 in the south wall, frame ≤ 0.15 m into the room (CONTENT §6.1).
            var door = Spec("door");
            Assert.IsFalse(_rig.App.Workshop.UsesModel("door"));
            Assert.IsTrue(_rig.App.Workshop.TryFurnitureBounds("door", out var d));
            Assert.AreEqual((float)door.Center.X, d.center.x, Tol, "door centre x");
            Assert.AreEqual((float)door.Width + 2f * WorkshopView.DoorFrame, d.size.x, Tol, "leaf + frame");
            Assert.AreEqual((float)door.Height + WorkshopView.DoorFrame, d.max.y, Tol, "2.1 m leaf + head");
            Assert.That(d.max.z, Is.LessThanOrEqualTo((float)RoomLayout.MinZ + 0.15f), "≤ 0.15 m into the room");
            Assert.That(d.min.z, Is.GreaterThanOrEqualTo((float)RoomLayout.MinZ - 1e-3f), "in front of the wall plane");
            var leaf = _rig.App.Workshop.transform.Find("DoorLeaf").GetComponent<MeshRenderer>();
            Assert.AreEqual("PineDoor_Albedo", leaf.sharedMaterial.mainTexture != null ? leaf.sharedMaterial.mainTexture.name : null);

            // The window: frame lining the hole x ∈ [−2.4, −1.2], y ∈ [1.0, 2.0]; the sill board ≤ 0.15 m into the room.
            Assert.IsFalse(_rig.App.Workshop.UsesModel("window"));
            Assert.IsTrue(_rig.App.Workshop.TryFurnitureBounds("window", out var w));
            var window = Spec("window");
            Assert.AreEqual((float)window.Center.X, w.center.x, Tol, "window centre x");
            Assert.That(w.max.y, Is.LessThanOrEqualTo(WorkshopView.WindowBottom + WorkshopView.WindowHeight + 1e-3f));
            Assert.That(w.min.z, Is.GreaterThanOrEqualTo((float)RoomLayout.MaxZ - 0.15f - 1e-3f), "≤ 0.15 m into the room");
            Assert.That(w.max.z, Is.LessThanOrEqualTo((float)RoomLayout.MaxZ + WorkshopView.WallThickness + 1e-3f), "inside the wall");
        }

        [Test]
        public void Props_Load_AndTrashBallsSitInTheBin()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            TestContext.WriteLine("props: " + w.PropCount + ", books: " + w.BookCount);
            // ORIGAMI-028: oil lamp, jug, pocket watch, scissors, spectacles, lantern, two crates (models); books, rug, candle,
            // chalkboard and bin are code-built.
            foreach (var name in new[] { "OilLamp", "BrassJug", "PocketWatch", "Scissors", "Spectacles", "Lantern", "CrateCorner", "CrateShelf" })
                Assert.IsNotNull(w.FindProp(name), name + " loaded");
            Assert.AreEqual(8, w.PropCount);
            Assert.Greater(w.BookCount, 30, "the bookshelf is filled with books");
            Assert.IsTrue(w.TryFurnitureBounds("trash", out var t));
            var ball = w.Ball(0).transform.position;
            Assert.That(ball.y, Is.InRange(t.max.y - 0.1f, t.max.y + 0.05f), "first ball at the rim");
            Assert.AreEqual(t.center.x, ball.x, 0.05f);
        }

        [Test]
        public void Window_EveningBandFades_WithTheSheetsUsedToday()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            _rig.Idle(0.02f);
            Assert.AreEqual(1f, w.DuskAlpha, 1e-4f, "no sheet used → full evening band (CONTENT §6.6)");

            _rig.Sit();
            Assert.IsTrue(_rig.Flow.TakeSheet().Accepted);
            _rig.Idle(0.02f);
            // CONTENT §6.6: opacity = 1 − sheets used today / DailySheets (0..6 sheets in v3; ARCHITECTURE §15.9 rule 3).
            float oneUsed = 1f - 1f / RuleConstants.DailySheets;
            Assert.AreEqual(oneUsed, w.DuskAlpha, 1e-4f, "one of DailySheets sheets used → 1 − 1/DailySheets");
            var band = w.transform.Find("DuskBand").GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual(oneUsed, band.color.a, 1e-4f, "the band card's opacity");
            Assert.IsNotNull(w.transform.Find("NightSky"), "the night sky card behind the window");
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
            Assert.AreEqual(0, w.BookCount, "no code books without the bookshelf model");
            Assert.AreEqual(0, w.LoadedModelKeys.Count, "nothing loaded from Resources");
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
            Assert.IsNull(ModelFit.Spawn("Props/DoesNotExist", parent.transform, "X", FitSpec.Scale(1f), Vector3.zero, 0f));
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
            child.transform.localPosition = new Vector3(10f, 5f, -3f);   // pivot far from the mesh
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
