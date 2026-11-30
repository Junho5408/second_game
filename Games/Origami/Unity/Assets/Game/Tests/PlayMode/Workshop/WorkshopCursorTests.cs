using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Runtime.Gameplay;
using UnityEngine;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// F-002 AC-08 (cursor-lock table and the lock in real play) and AC-09 (focus loss), ORIGAMI-027, C-193. The lock is read
    /// from <see cref="OrigamiApp.CursorLocked"/> (the value applied this frame); focus loss is simulated with
    /// <see cref="InputFrame.Unfocused"/> (batch mode may report <c>Application.isFocused</c> false, so InputReader is not used).
    /// Driven by ProcessFrame with dt 0.02 — no frame timing.
    /// </summary>
    public class WorkshopCursorTests
    {
        private static readonly WorkshopMode[] Modes =
        {
            WorkshopMode.Walking, WorkshopMode.Seated, WorkshopMode.Bookshelf, WorkshopMode.Counter, WorkshopMode.SleepConfirm,
            WorkshopMode.Ended,
        };

        private static readonly Overlay[] Overlays =
        {
            Overlay.None, Overlay.PauseMenu, Overlay.ConfirmNewRun, Overlay.Settlement, Overlay.Result, Overlay.Story, Overlay.Letters,
        };

        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        [Test]
        public void F002_AC08_CursorPolicy_TruthTable_42Cells_OnlyWalkingWithoutOverlayLocks()
        {
            int locked = 0;
            foreach (var mode in Modes)
            {
                foreach (var overlay in Overlays)
                {
                    bool expected = mode == WorkshopMode.Walking && overlay == Overlay.None;
                    Assert.AreEqual(expected, CursorPolicy.Locked(mode, overlay), $"{mode} × {overlay}");
                    if (CursorPolicy.Locked(mode, overlay)) locked++;
                }
            }
            Assert.AreEqual(1, locked, "exactly one locked cell of " + Modes.Length * Overlays.Length + " (story / letters unlock, C-393)");
            Assert.IsFalse(CursorPolicy.Locked((WorkshopMode)0, Overlay.None), "undefined mode → false");
            Assert.IsFalse(CursorPolicy.Locked((WorkshopMode)99, Overlay.None));
            Assert.IsFalse(CursorPolicy.Locked(WorkshopMode.Walking, (Overlay)99), "undefined overlay → false");
        }

        [Test]
        public void F002_AC08_LockInRealPlay_PauseSitStandAndPanels()
        {
            _rig = new WorkshopRig();
            var app = _rig.App;
            _rig.Idle(0.02f);
            Assert.IsTrue(app.CursorLocked, "new run, walking");

            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.PauseMenu, _rig.Flow.Overlay);
            Assert.IsFalse(app.CursorLocked, "pause menu → unlocked in the same frame");
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.IsTrue(app.CursorLocked, "continue → locked in the same frame");

            _rig.Sit();
            Assert.AreEqual(WorkshopMode.Seated, _rig.Mode);
            Assert.IsFalse(app.CursorLocked, "E to sit → unlocked in the same frame");
            _rig.FinishBlend();
            Assert.IsFalse(app.CursorLocked, "seated");

            // Q: locked from the accepting frame; look input during the 0.6 s blend is ignored, after it it counts.
            _rig.Frame(new InputFrame { Keys = GameKeys.StandUp, Look = new Vector2(30f, 20f) });
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.IsTrue(app.CursorLocked, "Stand accepted → locked in that frame");
            Assert.IsTrue(app.CameraRig.Blending);
            float yaw = app.CharacterYaw, pitch = app.CharacterPitch;
            Assert.AreEqual(180f, yaw, 0.01f);
            Assert.AreEqual(0f, pitch, 0.01f);
            int guard = 0;
            while (app.CameraRig.Blending && guard++ < 100) _rig.Look(30f, 20f);
            Assert.Less(guard, 40, "the blend ends after 0.6 s");
            Assert.AreEqual(yaw, app.CharacterYaw, 0.01f, "look ignored during the stand-up blend");
            Assert.AreEqual(pitch, app.CharacterPitch, 0.01f);
            Assert.IsTrue(app.CursorLocked);
            _rig.Look(30f, 20f);
            Assert.AreEqual(210f, app.CharacterYaw, 0.01f, "look counts after the blend");
            Assert.AreEqual(20f, app.CharacterPitch, 0.01f);

            // Panels.
            _rig.Place(0.0, 1.5);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Bookshelf, _rig.Mode);
            Assert.IsFalse(app.CursorLocked, "bookshelf");
            _rig.Key(GameKeys.Escape);
            Assert.IsTrue(app.CursorLocked, "closed → walking");

            _rig.Place(2.5, -1.0);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Counter, _rig.Mode);
            Assert.IsFalse(app.CursorLocked, "counter");
            _rig.Key(GameKeys.Escape);

            _rig.Place(-1.5, 1.5);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.SleepConfirm, _rig.Mode);
            Assert.IsFalse(app.CursorLocked, "sleep confirm");
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Settlement, _rig.Flow.Overlay);
            Assert.IsFalse(app.CursorLocked, "settlement");
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.IsTrue(app.CursorLocked, "next morning, walking");

            // Result: sleep through the rest of the run (v3: the 3rd night's quota 30 > 20 ends it).
            var f = _rig.Flow;
            for (int i = 0; i < 10 && !f.Snapshot.IsEnded; i++)
            {
                Assert.IsTrue(f.Interact(InteractTargets.Bed).Accepted);
                Assert.IsTrue(f.Sleep(true).Accepted);
                _rig.Idle(0.02f);
                Assert.IsFalse(app.CursorLocked, "settlement of day " + f.Snapshot.Day);
                f.AcknowledgeSettlement();
                _rig.Idle(0.02f);
            }
            Assert.IsTrue(f.Snapshot.IsEnded);
            Assert.AreEqual(Overlay.Result, f.Overlay);
            Assert.IsFalse(app.CursorLocked, "result");
            Assert.IsFalse(app.CrosshairVisible);
            _rig.Key(GameKeys.Enter);   // BAD-1: the first button = RestoreChapter (A3-17), no story card
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.IsTrue(app.CursorLocked, "chapter retry → locked again");
        }

        [Test]
        public void F002_AC09_FocusLoss_UnlocksTheSameFrame_StopsMovement_RelocksOnFocus()
        {
            _rig = new WorkshopRig();
            var app = _rig.App;
            _rig.Hold(0f, 1f, 0.2f);
            Assert.IsTrue(app.CursorLocked);
            var p = app.CharacterPosition;
            float yaw = app.CharacterYaw;

            var unfocused = new InputFrame { Unfocused = true, Move = new Vector2(0f, 1f), Look = new Vector2(30f, 20f) };
            _rig.Frame(unfocused);
            Assert.IsFalse(app.CursorLocked, "unlocked in the same frame");
            for (int i = 0; i < 49; i++) _rig.Frame(unfocused);   // 1 s with W held
            Assert.IsFalse(app.CursorLocked);
            Assert.AreEqual(p.x, app.CharacterPosition.x, 0.01f, "no movement without focus");
            Assert.AreEqual(p.y, app.CharacterPosition.y, 0.01f);
            Assert.AreEqual(yaw, app.CharacterYaw, 0.01f, "no look without focus");

            _rig.Frame(new InputFrame { Move = new Vector2(0f, 1f) });
            Assert.IsTrue(app.CursorLocked, "focus back (walking, no overlay) → locked");
            Assert.Greater(app.CharacterPosition.x, p.x, "walking resumes");
        }

        [Test]
        public void F002_AC09_FocusLossWhilePaused_StaysUnlocked_KeysStillWork()
        {
            _rig = new WorkshopRig();
            _rig.Key(GameKeys.Escape);
            _rig.Frame(new InputFrame { Unfocused = true, Keys = GameKeys.Escape });
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "keys are still processed without focus");
            Assert.IsFalse(_rig.App.CursorLocked, "but the cursor stays unlocked until focus returns");
            _rig.Idle(0.02f);
            Assert.IsTrue(_rig.App.CursorLocked);
        }
    }
}
