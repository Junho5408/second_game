using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Runtime.Boss;
using Origami.Runtime.Gameplay;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Tests.PlayMode.Boss
{
    /// <summary>
    /// v3 T12 (ORIGAMI-054) C-399 on a stand-alone room: a <see cref="WorkshopView"/> without an app (code furniture) whose
    /// <see cref="BossView"/> is bound to the room's <see cref="NightLights"/> only and shown Core snapshots of
    /// <c>new OrigamiGame(new RunSetup(…))</c> (C-360, PlayMode tests only) — the exact F-016 command lists (AC-01 Eve(150, {B1},
    /// {plane 10, house 3}) → demands [plane, house, envelope, hat]). Checks: the window shadow is the current demand's reference
    /// outline scaled without rotation (F-016 AC-11), the 12 HP scraps and their 0.5 s fall per ★, the lamps' 1 s fade in the
    /// CONTENT §6.10 order with the 6 lights / 2 shadows kept, phase 2 (shadow gone, ShadowModelId dragon, dragon body), the cuttable
    /// body (cut order 3), the dawn of a won night, and the day-13 shutter (F-015 AC-07).
    /// </summary>
    public class BossViewTests
    {
        private const float Dt = 0.02f;

        private GameObject _go;
        private WorkshopView _room;
        private OrigamiGame _game;

        private BossView View => _room.Boss;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("[BossViewTest]");
            _go.SetActive(false);
            _room = _go.AddComponent<WorkshopView>();
            _room.LoadModels = false;
            _go.SetActive(true);
            View.Bind(null, _room.NightLamps);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.Destroy(_go);
        }

        // ------------------------------------------------------------------ helpers (FEATURE "공통 표기")

        private static readonly KeyValuePair<string, int>[] AC01Sales =
            { new KeyValuePair<string, int>(ModelIds.Plane, 10), new KeyValuePair<string, int>(ModelIds.House, 3) };

        /// <summary>F-016 AC-01: Eve(150, {B1}, {plane 10, house 3}) → StartBoss.</summary>
        private void StartAc01()
        {
            _game = new OrigamiGame(new RunSetup(RuleConstants.BossDay, 150, new[] { BookIds.B1 }, AC01Sales));
            Show();
            Assert.IsTrue(_game.StartBoss().Accepted);
            Show();
        }

        private void Show() => View.Show(_game.Snapshot);

        private void Tick(float seconds)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) _room.Tick(Dt);
        }

        private void Ref(string id)
        {
            Assert.IsTrue(_game.TakeSheet().Accepted, "take");
            foreach (var step in ModelCatalog.Find(id).Steps)
            {
                CommandResult r = step.Kind == FoldStepKind.Crease ? _game.Crease(step.Grab, step.Drop, step.Layers)
                    : step.Kind == FoldStepKind.Flip ? _game.Flip()
                    : _game.Fold(step.Grab, step.Drop, step.Mountain, step.Layers);
                Assert.IsTrue(r.Accepted, id + " step");
            }
            Assert.IsTrue(_game.Finish().Accepted, "finish " + id);
            Show();
        }

        private void Var(double dy)
        {
            Assert.IsTrue(_game.TakeSheet().Accepted);
            Assert.IsTrue(_game.Fold(new Vec2(-1, 1), new Vec2(-1, -1), false, 0).Accepted);
            Assert.IsTrue(_game.Fold(new Vec2(-1, 0), new Vec2(-0.6, -0.8 + dy), false, 0).Accepted);
            Assert.IsTrue(_game.Fold(new Vec2(1, 0), new Vec2(0.6, -0.8 + dy), false, 0).Accepted);
            Assert.IsTrue(_game.Finish().Accepted);
            Show();
        }

        private Light LightNamed(string name) => _room.Lights.First(l => l.name == name);

        private int ActiveScraps() => Enumerable.Range(0, BossView.ScrapTotal).Count(i => View.Scrap(i).activeSelf);

        /// <summary>The fill points are the reference facets' world vertices under one uniform scale + offset (no rotation, no mirror).</summary>
        private void AssertShadowIs(string modelId)
        {
            Assert.AreEqual(modelId, View.ShadowModelId);
            Assert.IsTrue(View.ShadowVisible, "the plate is drawn");
            float s = View.ShadowScale;
            Assert.Greater(s, 0f);
            var o = View.ShadowPoint(new Vec2(0, 0));
            Assert.Less(Vector2.Distance(new Vector2(s, 0f), View.ShadowPoint(new Vec2(1, 0)) - o), 1e-5f, "paper +x → plate +x (no rotation)");
            Assert.Less(Vector2.Distance(new Vector2(0f, s), View.ShadowPoint(new Vec2(0, 1)) - o), 1e-5f, "paper +y → plate up (no mirror)");
            var expected = new List<Vector2>();
            foreach (var f in ModelCatalog.ReferenceState(modelId).Facets)
                foreach (var p in f.World)
                    expected.Add(View.ShadowPoint(p));
            Assert.AreEqual(expected.Count, View.ShadowFillPoints.Count, "one fill vertex per reference vertex");
            for (int i = 0; i < expected.Count; i++)
                Assert.Less(Vector2.Distance(expected[i], View.ShadowFillPoints[i]), 1e-5f, "vertex " + i);
            // Fitted into the 1.1 × 0.9 plate minus its margin, at least one side touching it.
            float hx = BossView.PlateSize.x * 0.5f - BossView.PlateMargin + 1e-4f, hy = BossView.PlateSize.y * 0.5f - BossView.PlateMargin + 1e-4f;
            float maxX = 0f, maxY = 0f;
            foreach (var p in View.ShadowFillPoints)
            {
                Assert.LessOrEqual(Mathf.Abs(p.x), hx);
                Assert.LessOrEqual(Mathf.Abs(p.y), hy);
                maxX = Mathf.Max(maxX, Mathf.Abs(p.x));
                maxY = Mathf.Max(maxY, Mathf.Abs(p.y));
            }
            Assert.IsTrue(maxX > hx - 0.01f || maxY > hy - 0.01f, "scaled up to the plate");
        }

        // ------------------------------------------------------------------ tests

        [Test]
        public void NoBoss_NothingShown_LampsBurning()
        {
            _game = new OrigamiGame(new RunSetup(RuleConstants.BossDay, 150, new[] { BookIds.B1 }));
            Show();
            Tick(0.1f);
            Assert.IsNull(View.ShadowModelId);
            Assert.IsFalse(View.ShadowVisible);
            Assert.AreEqual(0, View.ScrapCount);
            Assert.AreEqual(0, ActiveScraps());
            Assert.AreEqual(3, View.LampsLit);
            Assert.IsFalse(View.BodyVisible);
            Assert.IsFalse(View.DawnVisible);
            for (int i = 0; i < NightLights.LampCount; i++) Assert.AreEqual(1f, _room.NightLamps.LampLevel(i), "lamp " + i);
        }

        [Test]
        public void F016_AC11_Start_ThreeLamps_TwelveScraps_ShadowOfTheFirstDemand()
        {
            StartAc01();
            Tick(0.1f);
            CollectionAssert.AreEqual(new[] { ModelIds.Plane, ModelIds.House, ModelIds.Envelope, ModelIds.Hat }, _game.Snapshot.Boss.Demands.ToArray());
            AssertShadowIs(ModelIds.Plane);
            Assert.AreEqual(12, View.ScrapCount);
            Assert.AreEqual(12, ActiveScraps());
            Assert.AreEqual(3, View.LampsLit);
            for (int i = 0; i < 3; i++) Assert.AreEqual(1f, View.LampLevel(i), "lamp " + i + " lit");
            Assert.IsTrue(View.BodyVisible, "the dragon is at the window (behind the plate)");
            Assert.AreEqual(4, View.BodyPieceCount, "one strung piece per demand model");
            Assert.IsFalse(View.UsesFallbackBody);
            // Scraps on the inner frame: top 5, west 3, east 3, bottom 1 — all within the window hole's frame.
            for (int i = 0; i < BossView.ScrapTotal; i++)
            {
                var p = BossView.ScrapHome(i);
                Assert.That(p.x, Is.InRange(-2.4f, -1.2f), "scrap " + i);
                Assert.That(p.y, Is.InRange(1.0f, 2.0f), "scrap " + i);
            }
            Assert.AreEqual(5, Enumerable.Range(0, 12).Count(i => BossView.ScrapHome(i).y > 1.9f), "top 5");
            Assert.AreEqual(1, Enumerable.Range(0, 12).Count(i => BossView.ScrapHome(i).y < 1.1f), "bottom 1");
        }

        [Test]
        public void F016_AC04_HitsDropScrapsByStars_MissesPutOutLampsInOrder_SixLightsTwoShadowsKept()
        {
            StartAc01();
            var fire = LightNamed(NightLights.FireplaceName);
            var lantern = LightNamed(NightLights.LanternName);
            var candle = LightNamed(NightLights.CandleName);
            var desk = _room.DeskLamp;
            float deskBase = desk.intensity;

            // Ref(house) while plane is asked → miss: the fireplace (lamp 0) fades out in 1 s.
            Ref(ModelIds.House);
            Assert.AreEqual(2, View.LampsLit);
            AssertShadowIs(ModelIds.Plane);
            Tick(0.5f);
            Assert.That(View.LampLevel(0), Is.InRange(0.4f, 0.6f), "half way after 0.5 s");
            Assert.Greater(fire.intensity, 0f);
            Tick(0.56f);
            Assert.AreEqual(0f, View.LampLevel(0), "out after 1 s");
            Assert.AreEqual(0f, fire.intensity, 1e-6f, "the fireplace light is out");
            Assert.AreEqual(1f, View.LampLevel(1));
            Assert.Greater(lantern.intensity, 0f);
            Assert.AreEqual(deskBase, desk.intensity, 1e-6f, "the desk lamp never goes out");
            for (int i = 0; i < _room.FireCardCount; i++) Assert.IsFalse(_room.FireCard(i).gameObject.activeSelf, "flame card " + i + " hidden");

            // Ref(plane) → ★3 hit: HP 9, three scraps fall for 0.5 s, the shadow is the next demand.
            Ref(ModelIds.Plane);
            Assert.AreEqual(9, View.ScrapCount);
            Assert.AreEqual(3, View.FallingScraps);
            Assert.AreEqual(12, ActiveScraps(), "falling scraps are still drawn");
            Tick(0.3f);
            Assert.Less(View.Scrap(11).transform.localPosition.y, BossView.ScrapHome(11).y - 0.05f, "it drops");
            Tick(0.22f);
            Assert.AreEqual(0, View.FallingScraps);
            Assert.AreEqual(9, ActiveScraps());
            AssertShadowIs(ModelIds.House);

            // Var(0.06) = house ★2 → HP 7 (2 scraps).
            Var(0.06);
            Assert.AreEqual(7, View.ScrapCount);
            Assert.AreEqual(2, View.FallingScraps);
            AssertShadowIs(ModelIds.Envelope);

            // Var(0.15) = house ★1 while envelope is asked → miss: the counter lantern (lamp 1).
            Var(0.15);
            Tick(1.1f);
            Assert.AreEqual(1, View.LampsLit);
            Assert.AreEqual(0f, lantern.intensity, 1e-6f);
            Assert.Greater(candle.intensity, 0f);

            // Ref(dragon) in phase 1 → crumpled → the bedside candle (lamp 2) → lost (BAD-2).
            Ref(ModelIds.Dragon);
            Assert.IsTrue(_game.Snapshot.Boss.Lost);
            Tick(1.1f);
            Assert.AreEqual(0, View.LampsLit);
            Assert.AreEqual(0f, candle.intensity, 1e-6f);
            Assert.AreEqual(7, View.ScrapCount, "the lost night keeps its scraps");

            // A2-30: the lamps are only intensities — still 6 lights, 2 of them shadowed, none removed.
            var lights = _go.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(NightLights.PixelLightCount, lights.Length);
            Assert.AreEqual(NightLights.MaxShadowedLights, lights.Count(l => l.shadows != LightShadows.None));

            // 「마지막 밤 다시 하기」: the eve again — every lamp burns at once, no scraps, no shadow.
            Assert.IsTrue(_game.RestoreChapter().Accepted);
            Show();
            Tick(Dt);
            Assert.AreEqual(3, View.LampsLit);
            for (int i = 0; i < 3; i++) Assert.AreEqual(1f, View.LampLevel(i), "lamp " + i + " back");
            Assert.Greater(fire.intensity, 0f);
            Assert.IsTrue(_room.FireCard(0).gameObject.activeSelf);
            Assert.AreEqual(0, ActiveScraps());
            Assert.IsFalse(View.ShadowVisible);
            Assert.IsFalse(View.BodyVisible);
        }

        [Test]
        public void F016_AC11_Phase2_ShadowGone_DragonWaits_Win_DawnLight()
        {
            StartAc01();
            foreach (var id in new[] { ModelIds.Plane, ModelIds.House, ModelIds.Envelope, ModelIds.Hat }) Ref(id);
            Assert.AreEqual(BossPhase.Dragon, _game.Snapshot.Boss.Phase);
            Assert.AreEqual(ModelIds.Dragon, View.ShadowModelId, "C-399: phase 2 = dragon");
            Assert.IsFalse(View.ShadowVisible, "F-016 AC-11: the shadow disappears");
            Assert.IsTrue(View.BodyVisible, "the dragon waits in the window");
            Assert.AreEqual(0, View.ScrapCount);
            Tick(0.6f);
            Assert.AreEqual(0, ActiveScraps(), "every scrap has fallen");

            Ref(ModelIds.Dragon);
            Assert.IsTrue(_game.Snapshot.Boss.Won);
            Assert.AreEqual(RunEndReason.BossWon, _game.Snapshot.EndReason);
            Assert.IsNull(View.ShadowModelId);
            Assert.IsFalse(View.BodyVisible, "the dragon flew away");
            Assert.IsTrue(View.DawnVisible, "GOOD / TRUE: the dawn at the door");
            Assert.AreEqual(3, View.LampsLit);
        }

        [Test]
        public void CutOrder3_FallbackBody_IsOneOutlinePlate_AndBack()
        {
            StartAc01();
            Assert.IsFalse(View.UsesFallbackBody);
            View.ForceFallbackBody = true;
            Assert.IsTrue(View.UsesFallbackBody);
            Assert.AreEqual(0, View.BodyPieceCount);
            Assert.IsTrue(View.BodyVisible);
            View.ForceFallbackBody = false;
            Assert.IsFalse(View.UsesFallbackBody);
            Assert.AreEqual(4, View.BodyPieceCount);
        }

        [Test]
        public void NightLights_SetLampLevel_ClampsAndValidates_LevelOfOtherLightsIsOne()
        {
            var lamps = _room.NightLamps;
            Assert.AreEqual(NightLights.FireplaceName, NightLights.LampLightName(0));
            Assert.AreEqual(NightLights.LanternName, NightLights.LampLightName(1));
            Assert.AreEqual(NightLights.CandleName, NightLights.LampLightName(2));
            Assert.AreEqual(NightLights.CandlePosition, NightLights.LampPosition(2));
            lamps.SetLampLevel(1, 2f);
            Assert.AreEqual(1f, lamps.LampLevel(1));
            lamps.SetLampLevel(1, float.NaN);
            Assert.AreEqual(0f, lamps.LampLevel(1));
            Assert.AreEqual(0f, LightNamed(NightLights.LanternName).intensity, 1e-6f);
            lamps.SetLampLevel(1, 0.5f);
            Assert.AreEqual(NightLights.LanternIntensity * 0.5f, LightNamed(NightLights.LanternName).intensity, 1e-5f);
            Assert.AreEqual(1f, lamps.LevelOfLight(0), "row 0 = the desk lamp: never a boss lamp");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => lamps.SetLampLevel(3, 1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => lamps.LampLevel(-1));
            Assert.Throws<System.ArgumentNullException>(() => new NightLights(null));
        }

        [Test]
        public void F015_AC07_Shutter_ClosedDays1To12_OpenOnDay13()
        {
            Assert.IsFalse(_room.ShutterOpen, "no snapshot: closed");
            for (int day = 1; day <= RuleConstants.BossDay; day++)
            {
                _room.Refresh(new OrigamiGame(new RunSetup(day, 2000, new[] { BookIds.B1 })).Snapshot);
                Assert.AreEqual(day == RuleConstants.BossDay, _room.ShutterOpen, "day " + day);
            }
            Assert.AreEqual(-WorkshopView.ShutterOpenYaw, Mathf.DeltaAngle(0f, _room.ShutterWest.localEulerAngles.y), 0.01f, "west leaf swung out");
            Assert.AreEqual(WorkshopView.ShutterOpenYaw, Mathf.DeltaAngle(0f, _room.ShutterEast.localEulerAngles.y), 0.01f, "east leaf swung out");
            _room.Refresh(new OrigamiGame(new RunSetup(12, 2000, new[] { BookIds.B1 })).Snapshot);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, _room.ShutterWest.localEulerAngles.y), 0.01f, "closed over the hole");
            // Closed, the lattice lies just outside the wall over the hole (x −2.4..−1.2, z > 3.1).
            foreach (var r in _room.ShutterWest.GetComponentsInChildren<MeshRenderer>())
            {
                Assert.Greater(r.bounds.min.z, 3.1f, r.name);
                Assert.That(r.bounds.center.x, Is.InRange(-2.41f, -1.19f), r.name);
            }
        }
    }
}
