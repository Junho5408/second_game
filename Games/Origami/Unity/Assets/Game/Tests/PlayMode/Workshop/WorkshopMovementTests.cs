using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Room;
using Origami.Core.Screens;
using Origami.Core.Texts;
using Origami.Runtime.Folding;
using Origami.Runtime.Gameplay;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// F-002 first-person movement and look (ORIGAMI-027, C-193) through <see cref="OrigamiApp.ProcessFrame"/> with dt 0.02 — no
    /// frame timing, no InputReader (the numbers themselves are Core <c>RoomMotion</c>, verified by dotnet). Moves are view-relative
    /// (x = right, y = forward). Tolerances: FEATURE_SPECS 공통 표기 (position ±0.05, movement ±0.15) and the AC texts.
    /// The cursor-lock table (AC-08) and focus loss (AC-09) are in <see cref="WorkshopCursorTests"/>.
    /// </summary>
    public class WorkshopMovementTests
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
        private float Yaw => _rig.App.CharacterYaw;
        private float Pitch => _rig.App.CharacterPitch;

        private static readonly Vector2 Start = new Vector2(-1.6f, 0f);

        [Test]
        public void F002_AC01_StartAtEyeHeightFacingEast_NoBody_NoInteractPrompt()
        {
            _rig.Idle(0.1f);
            Assert.AreEqual(-1.6f, Pos.x, 0.05f);
            Assert.AreEqual(0.0f, Pos.y, 0.05f);
            var cam = _rig.Camera.transform;
            Assert.AreEqual(-1.6f, cam.position.x, 0.05f);
            Assert.AreEqual(1.55f, cam.position.y, 0.05f);
            Assert.AreEqual(0.0f, cam.position.z, 0.05f);
            Assert.AreEqual(90f, Yaw, 1f, "east");
            Assert.AreEqual(0f, Pitch, 1f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(90f, cam.eulerAngles.y), 1f, "camera yaw");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, cam.eulerAngles.x), 1f, "camera pitch");

            // No body, hands or body shadow: no character object and no skinned/animated renderer anywhere under the app.
            Assert.IsNull(_rig.Root.transform.Find("Character"), "no character object");
            var children = new System.Collections.Generic.List<string>();
            foreach (Transform c in _rig.Root.transform) children.Add(c.name);
            CollectionAssert.AreEquivalent(new[] { "Workshop", FoldTable.ObjectName, "BookPanel", "CameraRig" }, children,
                "the app has no body child (room, table, book, rig only)");
            Assert.AreEqual(0, _rig.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, "no body/hand renderers");

            Assert.IsNull(_rig.App.InteractCandidate, "nearest point = bed (−2.0, 2.0) at 2.04 m > 1.2 m");
            foreach (var line in _rig.Gui.VisibleLines) StringAssert.DoesNotStartWith("E: ", line);
            Assert.IsTrue(_rig.Shows(GameTexts.WalkHint));
        }

        [Test]
        public void F002_AC02_W1Second_EastPlus3_ZKept()
        {
            _rig.Hold(0f, 1f, 1.0f);
            Assert.AreEqual(Start.x + 3.0f, Pos.x, 0.15f);
            Assert.AreEqual(0.0f, Pos.y, 0.05f);
            Assert.AreEqual(90f, Yaw, 0.01f, "moving does not turn the view");
        }

        [Test]
        public void F002_AC02_D_HalfSecond_IsRightHandSouth()
        {
            _rig.Hold(1f, 0f, 0.5f);
            Assert.AreEqual(-1.5f, Pos.y - Start.y, 0.1f, "right of east = south");
            Assert.AreEqual(Start.x, Pos.x, 0.05f);
        }

        [Test]
        public void F002_AC02_Yaw45_W_HalfSecond_MovesAlongTheView()
        {
            _rig.Place(Start.x, Start.y, 45f);
            _rig.Hold(0f, 1f, 0.5f);
            Assert.AreEqual(1.06f, Pos.x - Start.x, 0.1f);
            Assert.AreEqual(1.06f, Pos.y - Start.y, 0.1f);
        }

        [TestCase(60f)]
        [TestCase(-60f)]
        public void F002_AC02_PitchDoesNotChangeTheSpeed(float pitch)
        {
            _rig.Place(Start.x, Start.y, 90f, pitch);
            _rig.Hold(0f, 1f, 1.0f);
            Assert.AreEqual(3.0f, Vector2.Distance(Start, Pos), 0.15f);
            Assert.AreEqual(0.0f, Pos.y, 0.05f, "still level, east");
            Assert.AreEqual(pitch, Pitch, 0.01f);
        }

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(225f)]
        public void F002_AC03_WPlusD_HalfSecond_Is1Point5Metres_AtAnyYaw(float yaw)
        {
            _rig.Place(Start.x, Start.y, yaw);
            _rig.Hold(1f, 1f, 0.5f);
            Assert.AreEqual(1.5f, Vector2.Distance(Start, Pos), 0.1f, "diagonal normalised by Core");
            Assert.AreEqual(yaw, Yaw, 0.01f);
        }

        [Test]
        public void F002_AC04_Yaw270_W5Seconds_StopsAtTheWestWall()
        {
            _rig.Place(Start.x, Start.y, 270f);
            _rig.Hold(0f, 1f, 5f);
            Assert.That(Pos.x, Is.InRange(-3.75f, -3.65f));
            Assert.AreEqual(0.0f, Pos.y, 0.05f);
        }

        [Test]
        public void F002_AC04_Yaw90_S5Seconds_StopsAtTheWestWall()
        {
            _rig.Hold(0f, -1f, 5f);
            Assert.That(Pos.x, Is.InRange(-3.75f, -3.65f));
            Assert.AreEqual(0.0f, Pos.y, 0.05f);
        }

        [Test]
        public void F002_AC04b_BedAndBookshelfBlock()
        {
            _rig.Place(-1.6, 2.0, 270f);
            _rig.Hold(0f, 1f, 2f);
            Assert.AreEqual(-2.2f, Pos.x, 0.05f, "bed east face −2.5 + radius 0.3");
            _rig.Place(0.0, 1.0, 0f);
            _rig.Hold(0f, 1f, 2f);
            Assert.AreEqual(2.25f, Pos.y, 0.05f, "bookshelf south face 2.55 − 0.3");
        }

        [Test]
        public void F002_OppositeKeysOrZeroMove_DoNotMove()
        {
            var start = Pos;
            _rig.Hold(0f, 0f, 0.5f);   // what InputReader gives for W+S
            Assert.AreEqual(start, Pos);
            _rig.Frame(new InputFrame { Move = new Vector2(float.NaN, float.PositiveInfinity) });
            Assert.AreEqual(start, Pos, "NaN/infinite input counts as 0");
        }

        [Test]
        public void F002_AC05_NoMovementOrLookOutsideWalking()
        {
            var moveAndLook = new InputFrame { Move = new Vector2(1f, 1f), Look = new Vector2(30f, 20f) };

            void AssertFrozen(string what)
            {
                var p = Pos;
                float yaw = Yaw, pitch = Pitch;
                for (int i = 0; i < 50; i++) _rig.Frame(moveAndLook);   // 1 s
                Assert.AreEqual(p.x, Pos.x, 0.01f, what);
                Assert.AreEqual(p.y, Pos.y, 0.01f, what);
                Assert.AreEqual(yaw, Yaw, 0.01f, what + " yaw");
                Assert.AreEqual(pitch, Pitch, 0.01f, what + " pitch");
            }

            _rig.SitAndSettle();
            Assert.AreEqual(WorkshopMode.Seated, _rig.Mode);
            AssertFrozen("seated");
            _rig.Stand();

            _rig.Place(0.0, 1.5);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Bookshelf, _rig.Mode);
            AssertFrozen("bookshelf");
            _rig.Key(GameKeys.Escape);

            _rig.Place(2.5, -1.0);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Counter, _rig.Mode);
            AssertFrozen("counter");
            _rig.Key(GameKeys.Escape);

            _rig.Place(-1.5, 1.5);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.SleepConfirm, _rig.Mode);
            AssertFrozen("sleep confirm");
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);

            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.PauseMenu, _rig.Flow.Overlay);
            AssertFrozen("walking behind the pause menu");
        }

        [Test]
        public void F002_AC06_EyeCameraEveryFrame_NoBobNoLag_Fov60_Roll0()
        {
            _rig.Idle(0.02f);
            var cam = _rig.Camera;
            for (int i = 0; i < 50; i++)   // W for 1 s, with a little look so the rotation is checked off-axis too
            {
                _rig.Frame(new InputFrame { Move = new Vector2(0f, 1f), Look = new Vector2(0.4f, -0.3f) });
                var p = Pos;
                var t = cam.transform;
                Assert.AreEqual(1.55f, t.position.y, 0.001f, "no bob, frame " + i);
                Assert.AreEqual(p.x, t.position.x, 0.01f, "no lag, frame " + i);
                Assert.AreEqual(p.y, t.position.z, 0.01f, "no lag, frame " + i);
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, t.eulerAngles.z), 0.01f, "roll, frame " + i);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(-Pitch, Yaw, 0f), t.rotation), 0.01f, "looks along yaw/pitch, frame " + i);
                Assert.AreEqual(60f, cam.fieldOfView, 0.1f);
            }
            Assert.Greater(Pos.x - Start.x, 2f, "it really walked");
            Assert.AreEqual(CameraRig.WalkNearClip, cam.nearClipPlane, 1e-6f);
            Assert.IsFalse(cam.orthographic);
            Assert.Less(Vector3.Distance(_rig.App.CameraRig.Position, cam.transform.position), 1e-4f, "the camera gets the rig pose");
        }

        [Test]
        public void F002_AC06_RightDragAndWheel_DoNotMoveTheWalkingCamera()
        {
            _rig.Idle(0.02f);
            var before = _rig.Camera.transform.rotation;
            for (int i = 0; i < 20; i++)
            {
                var p = new PointerFrame { RightHeld = true, RightDragDelta = new Vector2(40f, 25f), Wheel = 1f };
                _rig.Frame(new InputFrame { Pointer = p });
            }
            Assert.Less(Quaternion.Angle(before, _rig.Camera.transform.rotation), 0.01f, "only Look turns the view");
            Assert.AreEqual(60f, _rig.Camera.fieldOfView, 0.1f, "no zoom while walking");
        }

        [Test]
        public void F002_AC07_LookYawAndPitch_PitchClampedAt80_YawWraps()
        {
            _rig.Look(30f, 0f);
            Assert.AreEqual(120f, Yaw, 0.01f, "+30° from east");
            _rig.Look(0f, 100f);
            Assert.AreEqual(80f, Pitch, 0.01f, "upper limit");
            _rig.Look(0f, 10f);
            Assert.AreEqual(80f, Pitch, 0.01f, "stays at the limit");
            _rig.Look(0f, -200f);
            Assert.AreEqual(-80f, Pitch, 0.01f, "lower limit");
            _rig.Place(Start.x, Start.y, 350f);
            _rig.Look(20f, 0f);
            Assert.AreEqual(10f, Yaw, 0.01f, "350 + 20 wraps to 10");
            _rig.Look(-30f, 0f);
            Assert.AreEqual(340f, Yaw, 0.01f, "negative wraps to [0, 360)");
        }

        [Test]
        public void F002_AC07_YawPast360_MovementContinues()
        {
            _rig.Place(Start.x, Start.y, 350f);
            _rig.Look(20f, 0f);   // yaw 10
            var p = Pos;
            _rig.Hold(0f, 1f, 0.5f);
            var d = Pos - p;
            Assert.AreEqual(1.5f, d.magnitude, 0.1f);
            Assert.AreEqual(Mathf.Sin(10f * Mathf.Deg2Rad), d.normalized.x, 0.01f, "forward = (sin 10°, cos 10°)");
        }

        [Test]
        public void ViewToWorld_ForwardAndRight_MatchTheContract()
        {
            AssertVec(new Vector2(1f, 0f), OrigamiApp.ViewToWorld(new Vector2(0f, 1f), 90f), "yaw 90 forward = east");
            AssertVec(new Vector2(0f, -1f), OrigamiApp.ViewToWorld(new Vector2(1f, 0f), 90f), "yaw 90 right = south");
            AssertVec(new Vector2(0f, 1f), OrigamiApp.ViewToWorld(new Vector2(0f, 1f), 0f), "yaw 0 forward = north");
            AssertVec(new Vector2(-1f, 0f), OrigamiApp.ViewToWorld(new Vector2(1f, 0f), 180f), "yaw 180 right = west");
            Assert.AreEqual(0f, OrigamiApp.WrapYaw(360f), 1e-6f);
            Assert.AreEqual(0f, OrigamiApp.WrapYaw(float.NaN), 1e-6f);
        }

        [Test]
        public void ShotTour_StandingShotsPlaceTheBodyUnderTheEye_WalkStartIsTheStartView()
        {
            ShotPoses.Pose walk = null;
            foreach (var p in ShotPoses.All)
                if (p.Name == "walk_start") walk = p;
            Assert.IsNotNull(walk, "first-person start view row (C-198)");
            ShotTour.BodyPose(walk, out var xz, out float yaw, out float pitch);
            Assert.AreEqual(Start.x, xz.x, 1e-4f);
            Assert.AreEqual(Start.y, xz.y, 1e-4f);
            Assert.AreEqual(90f, yaw, 0.01f, "east, as at the start");
            Assert.AreEqual(0f, pitch, 0.01f);
            Assert.AreEqual(CameraRig.EyeHeight, walk.Position.y, 1e-6f);

            var desk = new ShotPoses.Pose("x", new Vector3(2.5f, 1.55f, 0.15f), new Vector3(2.5f, 0.8f, 1.6f));
            ShotTour.BodyPose(desk, out xz, out yaw, out pitch);
            Assert.AreEqual(0f, yaw, 0.01f, "looking north");
            Assert.AreEqual(-Mathf.Atan2(0.75f, 1.45f) * Mathf.Rad2Deg, pitch, 0.01f, "looking down");

            // The pose maps back to the same camera rotation the tour uses (LookRotation), so the game state matches the shot.
            CameraRig.EyePose(xz, yaw, pitch, out var eye, out var rot);
            Assert.Less(Quaternion.Angle(Quaternion.LookRotation(desk.LookAt - desk.Position, Vector3.up), rot), 0.05f);
            Assert.Less(Vector3.Distance(desk.Position, eye), 1e-4f);
        }

        [Test]
        public void DebugApplyState_SeatedOrWalking_NeverLeavesABlend()
        {
            _rig.App.DebugApplyState(true, true, 1);
            Assert.AreEqual(WorkshopMode.Seated, _rig.Mode);
            Assert.IsFalse(_rig.App.CameraRig.Blending);
            _rig.Idle(0.02f);
            Assert.IsTrue(_rig.App.CameraRig.InSeatedView, "fold view at once");
            _rig.App.DebugApplyState(false, false, 2);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.IsFalse(_rig.App.CameraRig.Blending);
            _rig.Hold(0f, 1f, 0.2f);
            Assert.Greater(Pos.x, Start.x, "walking right away (no blend to wait for)");
        }

        [Test]
        public void CameraRig_AcquiresTheMainCameraLazily_OrCreatesOne()
        {
            var rigNoCam = new WorkshopRig(ownCamera: false);
            try
            {
                var main = Camera.main;
                rigNoCam.Idle(0.02f);
                var cam = rigNoCam.App.CameraRig.Camera;
                Assert.IsNotNull(cam, "camera obtained on the first Tick (review ORIGAMI-008 N-2)");
                if (main != null) Assert.AreSame(main, cam, "uses the existing MainCamera (Bootstrap) instead of creating one");
                else Assert.AreEqual("MainCamera", cam.tag);
                Assert.IsFalse(cam.orthographic, "made perspective");
            }
            finally
            {
                rigNoCam.Destroy();
            }
        }

        private static void AssertVec(Vector2 expected, Vector2 actual, string what)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-5f, what + " x");
            Assert.AreEqual(expected.y, actual.y, 1e-5f, what + " y");
        }
    }
}
