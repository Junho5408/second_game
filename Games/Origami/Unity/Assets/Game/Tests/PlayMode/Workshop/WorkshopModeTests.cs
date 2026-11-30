using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Room;
using Origami.Core.Screens;
using Origami.Core.Texts;
using Origami.Runtime.Gameplay;
using Origami.Runtime.UI;
using UnityEngine;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// ORIGAMI-014: interaction and mode changes in the integrated workshop — F-003 AC-05~07, F-007 AC-06, the F-003 dialog texts
    /// (verbatim, review ORIGAMI-011 W-2) and F-013 AC-04 (walk hint; it was AC-03 before design revision 3). ORIGAMI-027 (first
    /// person): F-003 AC-05 centre dot + highlight with the 1.1/1.3 m test points west of the chair point (DECISIONS 2026-11-29),
    /// AC-06 0.6 s sit/stand blend, AC-07 morning pose incl. pitch. Driven by ProcessFrame with dt 0.02, camera aspect 16:9.
    /// </summary>
    public class WorkshopModeTests
    {
        private WorkshopRig _rig;

        [SetUp]
        public void SetUp() => _rig = new WorkshopRig();

        [TearDown]
        public void TearDown()
        {
            _rig.Destroy();
            _rig = null;
        }

        private Vector2 Pos => _rig.App.CharacterPosition;

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(180f)]
        [TestCase(270f)]
        public void F003_AC05_At1Point1mWest_PromptAndHighlight_AnyLookDirection_ESits(float yaw)
        {
            var chair = RoomLayout.InteractPoint(InteractTargets.Table);
            _rig.Place(chair.X - 1.1, chair.Y, yaw);   // (1.4, 0.8): west of the chair point (DECISIONS 2026-11-29)
            _rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Table, _rig.App.InteractCandidate);
            Assert.IsTrue(_rig.Shows("E: 앉기"));
            Assert.AreEqual(InteractTargets.Table, _rig.App.Workshop.Highlighted, "table (+ chair) highlighted, nothing else");
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Seated, _rig.Mode);
            Assert.AreEqual((float)RoomLayout.ChairPosition.X, Pos.x, 0.05f, "moved onto the chair");
            Assert.AreEqual((float)RoomLayout.ChairPosition.Y, Pos.y, 0.05f);
            Assert.IsFalse(_rig.Shows("E: 앉기"));
            Assert.IsNull(_rig.App.Workshop.Highlighted, "no highlight outside walking");
        }

        [Test]
        public void F003_AC05_CentreDot_VisibleOnlyWalkingWithoutOverlay_4pxAt1080()
        {
            var app = _rig.App;
            _rig.Idle(0.02f);
            Assert.IsTrue(app.CrosshairVisible);
            Assert.IsTrue(_rig.Gui.CrosshairShown);
            Assert.IsFalse(_rig.Gui.CrosshairGold, "nothing in range at the start");
            var r = OrigamiGui.CrosshairRect(1920f, 1080f, false);
            Assert.AreEqual(4f, r.width, 1e-4f);
            Assert.AreEqual(4f, r.height, 1e-4f);
            Assert.AreEqual(960f, r.center.x, 1e-4f, "screen centre");
            Assert.AreEqual(540f, r.center.y, 1e-4f);
            Assert.AreEqual(8f, OrigamiGui.CrosshairRect(1920f, 1080f, true).width, 1e-4f, "gold dot 8 px");
            Assert.AreEqual(8f / 1080f * 720f, OrigamiGui.CrosshairRect(1280f, 720f, true).width, 1e-4f, "scales with the screen height");
            AssertColor(new Color32(0xE9, 0xE7, 0xE1, 255), OrigamiGui.CrosshairColor, "dot #E9E7E1");
            Assert.AreEqual(0.8f, OrigamiGui.CrosshairColor.a, 1e-4f, "opacity 0.8");
            AssertColor(new Color32(0xF9, 0xCA, 0x20, 255), OrigamiGui.CrosshairTargetColor, "gold #F9CA20");

            _rig.Key(GameKeys.Escape);
            Assert.IsFalse(app.CrosshairVisible, "pause menu");
            Assert.IsFalse(_rig.Gui.CrosshairShown);
            _rig.Key(GameKeys.Escape);
            Assert.IsTrue(_rig.Gui.CrosshairShown);
            _rig.Sit();
            Assert.IsFalse(app.CrosshairVisible, "seated");
            Assert.IsFalse(_rig.Gui.CrosshairShown);
            _rig.Stand();
            Assert.IsTrue(_rig.Gui.CrosshairShown, "walking again");
            _rig.Place(0.0, 1.5);
            _rig.Key(GameKeys.Interact);
            Assert.IsFalse(_rig.Gui.CrosshairShown, "bookshelf");
        }

        [Test]
        public void F003_AC05_DotTurnsGold_OnlyWhileTheCentreRayMeetsTheTargetBox()
        {
            var app = _rig.App;
            var chair = RoomLayout.InteractPoint(InteractTargets.Table);
            _rig.Place(chair.X - 1.1, chair.Y, 90f, 0f);   // level view over the 0.75 m desk
            _rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Table, app.InteractCandidate);
            Assert.IsFalse(app.CrosshairOnTarget, "level ray at 1.55 m passes over the table box (max y 0.75)");
            Assert.IsFalse(_rig.Gui.CrosshairGold);

            _rig.Look(0f, -30f);   // down onto the desk: hits y 0.75 at x ≈ 2.79, 1.6 m away
            Assert.IsTrue(app.CrosshairOnTarget);
            Assert.IsTrue(_rig.Gui.CrosshairGold);
            AssertColor(new Color32(0xF9, 0xCA, 0x20, 255), _rig.Gui.CrosshairDrawColor, "gold");

            _rig.Look(180f, 0f);   // facing west, away from the desk: still the candidate (R-004), but not aimed at
            Assert.AreEqual(InteractTargets.Table, app.InteractCandidate);
            Assert.IsFalse(app.CrosshairOnTarget);
            AssertColor(new Color32(0xE9, 0xE7, 0xE1, 255), _rig.Gui.CrosshairDrawColor, "default dot");
        }

        [Test]
        public void F003_AC05_TargetBounds_AreTheCoreBoxes_TableIncludesTheChair()
        {
            var w = _rig.App.Workshop;
            Assert.IsTrue(w.TryGetTargetBounds(InteractTargets.Table, out var t));
            AssertVec3(new Vector3(1.8f, 0f, 0.55f), t.min, "table ∪ chair min");
            AssertVec3(new Vector3(3.2f, 0.75f, 2.05f), t.max, "table ∪ chair max");
            Assert.IsTrue(w.TryGetTargetBounds(InteractTargets.Bookshelf, out var b));
            AssertVec3(new Vector3(-0.8f, 0f, 2.55f), b.min, "bookshelf min");
            AssertVec3(new Vector3(0.8f, 2.0f, 2.95f), b.max, "bookshelf max");
            Assert.IsTrue(w.TryGetTargetBounds(InteractTargets.Counter, out _));
            Assert.IsTrue(w.TryGetTargetBounds(InteractTargets.Bed, out _));
            Assert.IsFalse(w.TryGetTargetBounds(null, out _));
            Assert.IsFalse(w.TryGetTargetBounds("door", out _), "not an interaction target");
            Assert.IsFalse(w.TryGetTargetBounds("nope", out _));
            w.SetHighlight("nope");
            Assert.IsNull(w.Highlighted);
        }

        [Test]
        public void F003_AC05_At1Point3mWest_NoPromptNoHighlight_ENothing()
        {
            var chair = RoomLayout.InteractPoint(InteractTargets.Table);
            _rig.Place(chair.X - 1.3, chair.Y, 90f, -30f);   // (1.2, 0.8), even looking at the desk
            _rig.Idle(0.02f);
            Assert.IsNull(_rig.App.InteractCandidate);
            Assert.IsFalse(_rig.Shows("E: 앉기"));
            Assert.IsNull(_rig.App.Workshop.Highlighted);
            Assert.IsFalse(_rig.App.CrosshairOnTarget, "no candidate → default dot");
            var before = _rig.Snap;
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreSame(before, _rig.Snap, "nothing was sent to Core");
        }

        [Test]
        public void R004_PromptTextsForEachTarget()
        {
            void Check(string target, string text)
            {
                var p = RoomLayout.InteractPoint(target);
                _rig.Place(p.X, p.Y);
                _rig.Idle(0.02f);
                Assert.IsTrue(_rig.Shows(text), text);
            }
            Check(InteractTargets.Table, "E: 앉기");
            Check(InteractTargets.Bookshelf, "E: 책 읽기");
            Check(InteractTargets.Counter, "E: 판매대 보기");
            Check(InteractTargets.Bed, "E: 잠자기");
            Check(InteractTargets.Door, "E: 편지 보기");   // v3 door (C-393 Nearest(position, day))
        }

        [Test]
        public void F003_AC06_Sit_SmoothstepTo0Point6s_FoldViewFov50_PaperCentred()
        {
            var rig = _rig.App.CameraRig;
            var cam = _rig.Camera;
            _rig.Place(2.5, 0.3, 0f);
            _rig.Idle(0.02f);
            var start = cam.transform.position;
            Assert.AreEqual(1.55f, start.y, 1e-4f, "eye before sitting");

            _rig.Key(GameKeys.Interact);   // blend t = 0.02
            Assert.AreEqual(WorkshopMode.Seated, _rig.Mode);
            Assert.IsTrue(rig.Blending, "the blend starts in the frame the mode changes");
            _rig.Key(GameKeys.TakeSheet);  // t = 0.04
            Assert.IsNotNull(_rig.Snap.Sheet);
            for (int i = 0; i < 13; i++) _rig.Frame(new InputFrame());   // t = 0.30
            _rig.App.Table.GetSeatedCameraPose(out var seatPos, out var seatRot);
            Assert.IsTrue(rig.Blending);
            Assert.IsFalse(rig.InSeatedView, "still moving at 0.3 s");
            Assert.Greater(Vector3.Distance(start, cam.transform.position), 0.05f, "not a teleport: left the eye");
            Assert.Greater(Vector3.Distance(seatPos, cam.transform.position), 0.05f, "not yet at the fold view");
            Assert.AreEqual(CameraRig.SeatedNearClip, cam.nearClipPlane, 1e-6f, "near clip 0.01 from the start of the blend");

            for (int i = 0; i < 16; i++) _rig.Frame(new InputFrame());   // t = 0.62 ≤ 0.6 + 0.1
            Assert.IsFalse(rig.Blending);
            Assert.IsTrue(rig.InSeatedView);
            _rig.App.Table.GetSeatedCameraPose(out seatPos, out seatRot);
            Assert.Less(Vector3.Distance(seatPos, cam.transform.position), 0.01f);
            Assert.Less(Quaternion.Angle(seatRot, cam.transform.rotation), 0.5f);
            Assert.AreEqual(CameraRig.SeatedFieldOfView, cam.fieldOfView, 0.1f, "FOV 50");
            Assert.AreEqual(50f, cam.fieldOfView, 0.1f);
            var vp = cam.WorldToViewportPoint(new Vector3(2.5f, 0.75f, 1.6f));   // sheet centre (FoldTable root)
            Assert.Greater(vp.z, 0f, "in front of the camera");
            Assert.AreEqual(0.5f, vp.x, 0.15f, "the sheet is in the screen centre (16:9)");
            Assert.AreEqual(0.5f, vp.y, 0.15f);
            Assert.AreEqual(WorkshopRig.Aspect, cam.aspect, 1e-4f);
        }

        [Test]
        public void F003_AC06_Stand_BlendsBackToTheEyeAt2Point5_0Point2_Facing180_InputIgnored()
        {
            var rig = _rig.App.CameraRig;
            var cam = _rig.Camera;
            _rig.SitAndSettle();
            _rig.Key(GameKeys.TakeSheet);
            var seated = cam.transform.position;

            _rig.Key(GameKeys.StandUp);   // t = 0.02
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual(2.5f, Pos.x, 0.05f, "stands at (2.5, 0.2)");
            Assert.AreEqual(0.2f, Pos.y, 0.05f);
            Assert.AreEqual(180f, _rig.App.CharacterYaw, 0.01f, "faces south");
            Assert.AreEqual(0f, _rig.App.CharacterPitch, 0.01f);
            Assert.IsTrue(rig.Blending);
            Assert.IsFalse(rig.InSeatedView);

            var input = new InputFrame { Move = new Vector2(1f, 1f), Look = new Vector2(30f, 20f) };
            for (int i = 0; i < 14; i++) _rig.Frame(input);   // t = 0.30, moving and looking the whole time
            var eye = new Vector3(2.5f, 1.55f, 0.2f);
            Assert.Greater(Vector3.Distance(seated, cam.transform.position), 0.05f, "not a teleport");
            Assert.Greater(Vector3.Distance(eye, cam.transform.position), 0.05f, "not yet at the eye");
            for (int i = 0; i < 10; i++) _rig.Frame(input);   // t = 0.50, still inside the blend
            Assert.IsTrue(rig.Blending);
            int frames = 25;
            while (rig.Blending && frames < 60)
            {
                _rig.Frame(input);   // a frame that starts in the blend ignores move/look, also the one that ends it
                frames++;
            }
            Assert.LessOrEqual(frames * WorkshopRig.Dt, 0.7f + 1e-4f, "arrived within 0.6 s (+0.1)");

            Assert.IsFalse(rig.Blending);
            Assert.AreEqual(2.5f, Pos.x, 0.05f, "input during the blend did not move the body");
            Assert.AreEqual(0.2f, Pos.y, 0.05f);
            Assert.AreEqual(180f, _rig.App.CharacterYaw, 0.01f, "nor turn it");
            Assert.AreEqual(0f, _rig.App.CharacterPitch, 0.01f);
            var t = cam.transform;
            Assert.Less(Vector3.Distance(eye, t.position), 0.05f, "camera at (2.5, 1.55, 0.2)");
            Assert.AreEqual(0f, Mathf.DeltaAngle(180f, t.eulerAngles.y), 1f, "yaw 180");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, t.eulerAngles.x), 1f, "pitch 0");
            Assert.AreEqual(60f, cam.fieldOfView, 0.1f);
            Assert.AreEqual(CameraRig.WalkNearClip, cam.nearClipPlane, 1e-6f);
            Assert.IsNotNull(_rig.Snap.Sheet, "the sheet stays on the table");
        }

        [Test]
        public void F003_AC07_SleepEnter_Settlement_Enter_NewDayAtStart()
        {
            _rig.Place(-1.5, 1.5, 30f, 25f);   // any look; the morning resets it
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.SleepConfirm, _rig.Mode);
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Settlement, _rig.Flow.Overlay);
            Assert.IsTrue(_rig.Shows("1일차 정산"));
            Assert.IsTrue(_rig.Shows("팔린 작품이 없어요"));
            Assert.AreEqual(1, _rig.Gui.PanelButtons.Count);
            Assert.AreEqual("다음 날", _rig.Gui.PanelButtons[0].Label);
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.AreEqual(2, _rig.Snap.Day);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual(-1.6f, Pos.x, 0.05f);
            Assert.AreEqual(0.0f, Pos.y, 0.05f);
            Assert.AreEqual(90f, _rig.App.CharacterYaw, 0.01f);
            Assert.AreEqual(0f, _rig.App.CharacterPitch, 0.01f);
            Assert.IsFalse(_rig.App.CameraRig.Blending, "a new day jumps, no blend");
            var t = _rig.Camera.transform;
            Assert.Less(Vector3.Distance(new Vector3(-1.6f, 1.55f, 0f), t.position), 0.05f, "camera at the morning eye");
            Assert.AreEqual(0f, Mathf.DeltaAngle(90f, t.eulerAngles.y), 1f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, t.eulerAngles.x), 1f);
            Assert.AreEqual(2, _rig.App.Workshop.WorldProps.Calendar.ShownDay, "day 2 on the wall calendar (ORIGAMI-029)");
        }

        [Test]
        public void F003_SleepConfirm_TextsVerbatim_EscIsNo()
        {
            _rig.Place(-1.5, 1.5);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual("잠자기 확인", _rig.Gui.PanelTitle);
            Assert.IsTrue(_rig.Shows("잠자기 확인"));
            Assert.IsTrue(_rig.Shows("Enter = 예, Esc = 아니오"));
            CollectionAssert.AreEqual(new[] { "예", "아니오" }, Labels(_rig.Gui.PanelButtons));
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual(1, _rig.Snap.Day);
            Assert.AreEqual("", _rig.Gui.PanelTitle);

            // The "예" button is the same command as Enter.
            _rig.Key(GameKeys.Interact);
            Assert.IsTrue(_rig.Gui.Press("예"));
            Assert.AreEqual(Overlay.Settlement, _rig.Flow.Overlay);
        }

        [Test]
        public void F003_PauseAndNewRunConfirm_TextsVerbatim()
        {
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.PauseMenu, _rig.Flow.Overlay);
            Assert.AreEqual("일시정지", _rig.Gui.PanelTitle);
            Assert.IsTrue(_rig.Shows("일시정지"));
            Assert.IsTrue(_rig.Shows("Esc = 계속, Enter = 새로 시작"));
            CollectionAssert.AreEqual(new[] { "계속", "새로 시작" }, Labels(_rig.Gui.PanelButtons));

            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "Esc = 계속");
            Assert.IsTrue(_rig.Gui.PanelTitle.Length == 0);

            _rig.Key(GameKeys.Escape);
            Assert.IsTrue(_rig.Gui.Press("새로 시작"));
            Assert.AreEqual(Overlay.ConfirmNewRun, _rig.Flow.Overlay);
            Assert.AreEqual("새로 시작할까요?", _rig.Gui.PanelTitle);
            Assert.IsTrue(_rig.Shows("새로 시작할까요?"));
            Assert.IsTrue(_rig.Shows("Enter = 예, Esc = 아니오"));
            CollectionAssert.AreEqual(new[] { "예", "아니오" }, Labels(_rig.Gui.PanelButtons));

            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "아니오");

            _rig.Hold(1f, 0f, 0.5f);
            _rig.Key(GameKeys.Escape);
            _rig.Key(GameKeys.Enter);
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay, "v3: the new run opens the S1 letter (A3-16)");
            Assert.AreEqual(SheetChangeKind.Reset, _rig.Flow.LastSheetChange.Kind, "new run");
            Assert.AreEqual(-1.6f, Pos.x, 0.05f, "back at the start position");
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "E closes the letter");
        }

        [Test]
        public void F007_AC06_BookshelfDoesNotMove_EscCloses()
        {
            _rig.Place(0.0, 1.5);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Bookshelf, _rig.Mode);
            Assert.AreEqual(OrigamiGui.BookPlacement.Full, _rig.Gui.Book);
            var p = Pos;
            _rig.Hold(1f, 1f, 1f);
            Assert.AreEqual(p, Pos);
            _rig.Key(GameKeys.PageRight);
            Assert.AreEqual(2, _rig.Snap.BookPage, "→ turns the page");
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual(OrigamiGui.BookPlacement.None, _rig.Gui.Book);
        }

        [Test]
        public void F007_AC06_SeatedBookOnTheLeft_FoldingContinues()
        {
            _rig.Sit();
            _rig.Key(GameKeys.TakeSheet);
            _rig.Key(GameKeys.Book);
            Assert.IsTrue(_rig.Snap.BookOpen);
            Assert.AreEqual(OrigamiGui.BookPlacement.Left, _rig.Gui.Book);
            Assert.AreEqual(0.45f, OrigamiGui.SeatedBookFraction, 1e-6f);
            var space = GuiLayout.Space(1280f, 720f);
            Assert.AreEqual(0.45f * space.x, GuiLayout.BookArea(space, false).width, 1e-3f, "45 % of the screen width");
            _rig.Drag(new Vec2(-1, 1), new Vec2(1, -1));
            Assert.AreEqual(1, _rig.Snap.Sheet.ActionCount, "the drag folded with the book open");
            _rig.Settle();
            Assert.IsTrue(_rig.Snap.BookOpen);
            _rig.Key(GameKeys.Book);
            Assert.AreEqual(OrigamiGui.BookPlacement.None, _rig.Gui.Book);
        }

        [Test]
        public void F013_AC04_WalkHintOnlyBeforeTheFirstSit_WithTheMouseLookLine()
        {
            _rig.Idle(0.1f);
            Assert.IsTrue(_rig.Shows(GameTexts.WalkHint));
            Assert.IsTrue(_rig.Shows("마우스: 둘러보기"), "second walk-hint line (F-013)");
            Assert.AreEqual("마우스: 둘러보기", WorkshopTexts.LookHint);
            _rig.Sit();
            Assert.IsFalse(_rig.Shows(GameTexts.WalkHint));
            Assert.IsFalse(_rig.Shows(WorkshopTexts.LookHint));
            Assert.IsTrue(_rig.Shows(GameTexts.TakeSheetHint), "first sheet hint while seated");
            _rig.Stand();
            Assert.IsFalse(_rig.Shows(GameTexts.WalkHint));
            Assert.IsFalse(_rig.Shows(WorkshopTexts.LookHint));
        }

        [Test]
        public void F013_SeatedButtons_AreTheSameCommandsAsKeys()
        {
            _rig.Sit();
            CollectionAssert.AreEqual(new[] { "종이 꺼내기", "책", "일어나기" }, Labels(_rig.Gui.SideButtons));
            Assert.IsTrue(_rig.Gui.Press("종이 꺼내기"));
            Assert.IsNotNull(_rig.Snap.Sheet);
            CollectionAssert.AreEqual(new[] { "완성", "버리기", "되돌리기", "처음으로", "뒤집기", "책", "일어나기", "가이드 끄기" },
                Labels(_rig.Gui.SideButtons));
            Assert.IsTrue(_rig.Gui.Press("뒤집기"));
            Assert.AreEqual(SheetChangeKind.Flipped, _rig.Flow.LastSheetChange.Kind);
            Assert.IsTrue(_rig.Snap.Sheet.CanUndo);
            Assert.IsTrue(_rig.Gui.Press("가이드 끄기"));
            Assert.IsFalse(_rig.Snap.Sheet.GuideVisible);
            Assert.IsTrue(_rig.Gui.Press("버리기"));
            Assert.IsNull(_rig.Snap.Sheet);
            Assert.AreEqual(1, _rig.Snap.FailureCount);
            Assert.IsTrue(_rig.Gui.Press("일어나기"));
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            _rig.Idle(0.02f);
            Assert.AreEqual(2.5f, Pos.x, 0.05f, "a button stand-up also moves the character");
            Assert.AreEqual(0.2f, Pos.y, 0.05f);
        }

        private static void AssertColor(Color32 expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r / 255f, actual.r, 1e-3f, what + " r");
            Assert.AreEqual(expected.g / 255f, actual.g, 1e-3f, what + " g");
            Assert.AreEqual(expected.b / 255f, actual.b, 1e-3f, what + " b");
        }

        private static void AssertVec3(Vector3 expected, Vector3 actual, string what)
        {
            Assert.Less(Vector3.Distance(expected, actual), 1e-4f, $"{what}: expected {expected.ToString("F3")}, got {actual.ToString("F3")}");
        }

        private static string[] Labels(System.Collections.Generic.IReadOnlyList<OrigamiGui.GuiButton> buttons)
        {
            var a = new string[buttons.Count];
            for (int i = 0; i < a.Length; i++) a[i] = buttons[i].Label;
            return a;
        }
    }
}
