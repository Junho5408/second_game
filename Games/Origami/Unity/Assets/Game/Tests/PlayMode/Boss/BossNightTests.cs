using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Core.Story;
using Origami.Runtime.Audio;
using Origami.Runtime.Boss;
using Origami.Runtime.Gameplay;
using Origami.Runtime.Systems;
using Origami.Runtime.UI;
using Origami.Tests.PlayMode.Workshop;
using Origami.Tests.PlayMode.WorldTests;
using UnityEngine;

namespace Origami.Tests.PlayMode.Boss
{
    /// <summary>
    /// v3 T12 (ORIGAMI-054) in the integrated app (driven by ProcessFrame, dt 0.02; the 12 days by <see cref="BossScript"/>):
    /// F-003 AC-09 (day-13 table "E: 마지막 밤" → E = boss mode), F-016 AC-11 (fold view within 0.6 (+0.1) s, 3 lamps, 12 scraps, the
    /// demand's shadow; hits drop scraps by ★ with one <c>hit</c>, misses put out a lamp with one 3D <c>lamp_out</c>; phase 2: the
    /// shadow goes, BOSS on the spine row), F-014 AC-04b (the F-016 AC-04 list: 2 hits, 3 lamps out), C-393 (boss camera, cursor free,
    /// folding through the table), C-394 (boss HUD: paper icon + boss sheets in the money place, no stand-up button), F-015 AC-07
    /// (the shutter is open on day 13), BAD-2 → 「마지막 밤 다시 하기」 → the eve with every lamp burning, GOOD → the dawn at the door.
    /// </summary>
    public class BossNightTests
    {
        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        private BossView View => _rig.App.Workshop.Boss;
        private SoundBoard Sound => _rig.App.Sound;
        private string Log => string.Join(" ", Sound.Requests.Select(r => r.ToString()));

        private int ActiveScraps() => Enumerable.Range(0, BossView.ScrapTotal).Count(i => View.Scrap(i).activeSelf);

        /// <summary>Boss eve → table → E → boss mode (S9 open).</summary>
        private void StartBoss()
        {
            _rig = new WorkshopRig();
            BossScript.ToBossEve(_rig);
            Assert.IsTrue(_rig.App.Workshop.ShutterOpen, "F-015 AC-07: the shutter is open on the morning of day 13");
            BossScript.ToTable(_rig);
            Assert.IsTrue(_rig.Shows("E: 마지막 밤"), "F-003 AC-09");
            Sound.ClearRequests();
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Boss, _rig.Mode, "F-003 AC-09: E → boss mode");
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay);
            Assert.AreEqual(StoryBeatIds.S9, _rig.Flow.CurrentBeatId);
        }

        [Test]
        public void F016_AC11_TableE_FoldViewIn06s_ThreeLamps_TwelveScraps_DemandShadow_BossHud()
        {
            StartBoss();
            Assert.AreEqual(1, Sound.Count(SoundIds.Chair), "sitting down for the night: " + Log);

            // Within 0.6 (+0.1) s: the fold view (the same blend as sitting).
            Assert.IsTrue(_rig.App.CameraRig.Blending, "the 0.6 s blend started");
            _rig.Idle(0.68f);
            Assert.IsTrue(_rig.App.CameraRig.InSeatedView, "fold view within 0.7 s");
            Assert.IsFalse(_rig.App.CursorLocked, "C-393: the cursor is free in the boss night");

            var boss = _rig.Snap.Boss;
            CollectionAssert.AreEqual(new[] { ModelIds.Plane, ModelIds.House }, boss.Demands.Take(2).ToArray(), "script sales: plane = house 17");
            Assert.AreEqual(3, View.LampsLit);
            for (int i = 0; i < NightLights.LampCount; i++) Assert.AreEqual(1f, _rig.App.Workshop.NightLamps.LampLevel(i), "lamp " + i + " lit");
            Assert.AreEqual(12, View.ScrapCount);
            Assert.AreEqual(12, ActiveScraps());
            Assert.IsTrue(View.ShadowVisible);
            Assert.AreEqual(boss.CurrentDemandId, View.ShadowModelId);
            Assert.AreEqual(ModelIds.Plane, View.ShadowModelId);

            // S9 closed → the boss HUD: the paper icon + the boss sheets (9, no oil) in the money place, no stand-up button.
            _rig.CloseStories();
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.IsTrue(_rig.Gui.HudShowsBossSheets);
            Assert.AreEqual("9", _rig.Gui.HudMoneyText);
            var labels = _rig.Gui.SideButtons.Select(b => b.Label).ToArray();
            CollectionAssert.Contains(labels, WorkshopTexts.TakeSheet);
            CollectionAssert.DoesNotContain(labels, WorkshopTexts.StandUp);
            _rig.Key(GameKeys.StandUp);
            Assert.AreEqual(WorkshopMode.Boss, _rig.Mode, "Q does nothing in the boss night");
            _rig.App.Book.Prepare();
            CollectionAssert.DoesNotContain(_rig.App.Book.SpineBookIds.ToArray(), BookIds.Boss, "phase 1: no BOSS spine");

            // A sheet: the desk stack shows the boss sheets, the table takes folds (C-393 FoldHostAdapter Seated ∨ Boss).
            _rig.Key(GameKeys.TakeSheet);
            Assert.IsNotNull(_rig.Snap.Sheet);
            Assert.AreEqual(8, _rig.World().PaperStack.SheetCount, "C-395: boss sheets on the stack");
            Assert.AreEqual("8", _rig.Gui.HudMoneyText);
            var g = new Core.Geometry.Vec2(-1, 1);
            var d = new Core.Geometry.Vec2(-1, -1);
            _rig.Drag(g, d);
            _rig.Settle();
            Assert.AreEqual(1, _rig.Snap.Sheet.FoldCount, "the table folds in the boss night");
        }

        [Test]
        public void F014_AC04b_F016_AC04List_TwoHits_ThreeLampsOut_ScrapsAndLamps_ThenBad2Retry()
        {
            StartBoss();
            _rig.CloseStories();
            Sound.ClearRequests();
            var workshop = _rig.App.Workshop;
            var fire = workshop.FireLight;

            // Ref(house) while plane is asked → miss: lamp 0 (fireplace) out, one lamp_out at the fireplace.
            _rig.Ref(ModelIds.House);
            Assert.AreEqual(2, _rig.Snap.Boss.Lamps);
            Assert.AreEqual(1, Sound.Count(SoundIds.LampOut), Log);
            Assert.AreEqual(0, Sound.Count(SoundIds.Hit), Log);
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperCrumple) + Sound.Count(SoundIds.FinishChime), "one removal sound: " + Log);
            Assert.AreEqual(1, Sound.Count(SoundIds.FinishChime), "house is a piece: " + Log);
            _rig.Idle(1.1f);
            Assert.AreEqual(0f, workshop.NightLamps.LampLevel(0), "faded out in 1 s");
            Assert.AreEqual(0f, fire.intensity, 1e-6f);

            // Ref(plane) → ★3: HP 9, three scraps fall, one hit.
            _rig.Ref(ModelIds.Plane);
            Assert.AreEqual(9, _rig.Snap.Boss.Hp);
            Assert.AreEqual(9, View.ScrapCount);
            Assert.AreEqual(3, View.FallingScraps);
            Assert.AreEqual(1, Sound.Count(SoundIds.Hit), Log);
            _rig.Idle(0.6f);
            Assert.AreEqual(9, ActiveScraps());
            Assert.AreEqual(ModelIds.House, View.ShadowModelId);

            // Var(0.06) = house ★2 → HP 7, one more hit.
            _rig.Var(0.06);
            Assert.AreEqual(7, _rig.Snap.Boss.Hp);
            Assert.AreEqual(2, Sound.Count(SoundIds.Hit), Log);

            // Var(0.15) = house ★1 (another demand) → miss; Ref(dragon) in phase 1 = crumpled → miss → BAD-2.
            _rig.Var(0.15);
            Assert.AreEqual(1, _rig.Snap.Boss.Lamps);
            _rig.Ref(ModelIds.Dragon);
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperCrumple), "the crumpled dragon: " + Log);
            Assert.IsTrue(_rig.Snap.Boss.Lost);
            Assert.AreEqual(EndingIds.FoldedNight, _rig.Snap.EndingId);

            // F-014 AC-04b: hit 2, lamp_out 3 — each on its lamp's 3D source.
            Assert.AreEqual(2, Sound.Count(SoundIds.Hit), Log);
            Assert.AreEqual(3, Sound.Count(SoundIds.LampOut), Log);
            for (int i = 0; i < NightLights.LampCount; i++)
            {
                var src = Sound.LampOutSource(i);
                Assert.AreEqual(NightLights.LampPosition(i), src.transform.position, "lamp_out " + i + " at its lamp");
                Assert.AreEqual(1f, src.spatialBlend);
                Assert.AreEqual(AudioRolloffMode.Linear, src.rolloffMode);
                Assert.AreEqual(1f, src.minDistance);
                Assert.AreEqual(8f, src.maxDistance);
                Assert.Greater(SoundBoard.Attenuation(src, 1f), SoundBoard.Attenuation(src, 6f));
            }

            _rig.Idle(1.1f);
            Assert.AreEqual(0, View.LampsLit);
            Assert.AreEqual(Overlay.Result, _rig.Flow.Overlay);
            Assert.AreEqual(6, workshop.Lights.Count, "6 lights kept");
            Assert.AreEqual(2, workshop.Lights.Count(l => l.shadows != LightShadows.None), "2 shadowed kept");

            // 「마지막 밤 다시 하기」 (Enter): the eve again, start pose, every lamp lit at once, no boss props.
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual(RuleConstants.BossDay, _rig.Snap.Day);
            Assert.IsNull(_rig.Snap.Boss);
            Assert.AreEqual(new Vector2(-1.6f, 0f), _rig.App.CharacterPosition);
            _rig.Idle(0.02f);
            for (int i = 0; i < NightLights.LampCount; i++) Assert.AreEqual(1f, workshop.NightLamps.LampLevel(i), "lamp " + i);
            Assert.Greater(fire.intensity, 0f);
            Assert.AreEqual(0, ActiveScraps());
            Assert.IsFalse(View.ShadowVisible);
            Assert.IsTrue(workshop.ShutterOpen);
        }

        [Test]
        public void F016_AC11_Phase2_ShadowGoes_BossSpine_DragonWins_DawnAndTheBodyTurnsToTheDoor()
        {
            StartBoss();
            _rig.CloseStories();
            Sound.ClearRequests();
            for (int i = 0; i < 4; i++) _rig.Ref(_rig.Snap.Boss.CurrentDemandId);
            Assert.AreEqual(BossPhase.Dragon, _rig.Snap.Boss.Phase);
            Assert.AreEqual(4, Sound.Count(SoundIds.Hit), Log);
            Assert.AreEqual(0, Sound.Count(SoundIds.LampOut), Log);
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay, "S10");
            Assert.IsFalse(View.ShadowVisible, "the shadow disappears");
            Assert.AreEqual(ModelIds.Dragon, View.ShadowModelId);
            Assert.IsTrue(View.BodyVisible, "the dragon waits");
            _rig.CloseStories();
            _rig.App.Book.Prepare();
            CollectionAssert.Contains(_rig.App.Book.SpineBookIds.ToArray(), BookIds.Boss, "BOSS on the spine row");
            Assert.AreEqual("5", _rig.Gui.HudMoneyText, "9 − 4 boss sheets");

            _rig.Ref(ModelIds.Dragon);
            Assert.IsTrue(_rig.Snap.Boss.Won);
            Assert.AreEqual(RunEndReason.BossWon, _rig.Snap.EndReason);
            Assert.AreEqual(5, Sound.Count(SoundIds.FinishChime), "4 demand pieces + the dragon: " + Log);
            _rig.CloseStories();   // S11
            _rig.FinishBlend();
            Assert.IsTrue(View.DawnVisible, "GOOD / TRUE: dawn at the door");
            Assert.IsFalse(View.BodyVisible);
            Assert.AreEqual(Overlay.Result, _rig.Flow.Overlay);
            float toDoor = OrigamiApp.YawTowards(_rig.App.CharacterPosition, OrigamiApp.DoorPoint);
            Assert.AreEqual(0f, Mathf.DeltaAngle(toDoor, _rig.App.CharacterYaw), 0.01f, "looking at the opened door");
        }

        [Test]
        public void C198_BossShots_DebugApplyState_Day13_Phase1Then2()
        {
            _rig = new WorkshopRig();
            var trace = _rig.App.DebugApplyState(true, false, RuleConstants.BossDay, 0);
            TestContext.WriteLine(trace);
            Assert.AreEqual(WorkshopMode.Boss, _rig.Mode, trace);
            Assert.AreEqual(BossPhase.Demands, _rig.Snap.Boss.Phase);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            StringAssert.Contains("boss Demands hp 12 lamps 3", trace);
            Assert.IsTrue(View.ShadowVisible);
            Assert.IsTrue(_rig.App.CameraRig.InSeatedView || !_rig.App.CameraRig.Blending, "a debug state never blends");

            var trace2 = _rig.App.DebugApplyState(true, false, RuleConstants.BossDay, 4);
            TestContext.WriteLine(trace2);
            StringAssert.DoesNotContain("newRun", trace2, "continues the same night");
            Assert.AreEqual(BossPhase.Dragon, _rig.Snap.Boss.Phase, trace2);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.IsFalse(View.ShadowVisible);
            Assert.IsTrue(View.BodyVisible);

            var names = ShotPoses.All.Select(p => p.Name).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "boss_window", "boss_dragon" }, names);
            var w = ShotPoses.All.First(p => p.Name == "boss_window");
            var dr = ShotPoses.All.First(p => p.Name == "boss_dragon");
            Assert.IsTrue(w.Seated && dr.Seated);
            Assert.AreEqual(RuleConstants.BossDay, w.Day);
            Assert.AreEqual(0, w.Display);
            Assert.AreEqual(4, dr.Display);
            Assert.AreEqual(3, ShotPoses.All.First(p => p.Name == "counter").Display, "the counter shot keeps 3 pieces");
        }
    }
}
