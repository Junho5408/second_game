using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Room;
using Origami.Core.Screens;
using Origami.Runtime.Folding;
using Origami.Runtime.Gameplay;
using Origami.Runtime.UI;
using UnityEngine;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// An independent <see cref="OrigamiApp"/> + <see cref="OrigamiGui"/> (not the runtime singleton) with its own camera, driven
    /// only by synchronous <see cref="OrigamiApp.ProcessFrame"/> calls with a fixed dt (CODING_CONVENTION PlayMode rules, A2-5).
    /// The test camera's aspect is fixed to 16:9 (the reference aspect of the viewport ACs), so no test depends on the Game view
    /// size. First person (ORIGAMI-027): <see cref="Hold"/> is view-relative (x = right, y = forward), <see cref="Look"/> feeds
    /// look degrees, and <see cref="Stand"/>/<see cref="SitAndSettle"/> wait for the 0.6 s blend (move/look are ignored during it).
    /// v3 (ARCHITECTURE §15.9, ORIGAMI-051): a new run opens the S1 letter overlay (A3-16); the rig closes it at construction
    /// (<c>ackStory</c> = true, the default — no frame is run) so the v2-era tests start walking; F-015 tests pass false.
    /// <see cref="CloseStories"/> closes any story overlay (receipts after a quota night, S1 after a new run).
    /// </summary>
    internal sealed class WorkshopRig
    {
        public const float Dt = 0.02f;
        public const float Aspect = 16f / 9f;

        /// <summary>Frames that certainly cover the 0.6 s sit/stand blend (0.62 s).</summary>
        public const int BlendFrames = 31;

        public readonly GameObject Root;
        public readonly OrigamiApp App;
        public readonly OrigamiGui Gui;
        public readonly Camera Camera;
        private readonly GameObject _cameraGo;

        public WorkshopRig(bool ownCamera = true, bool ackStory = true)
        {
            Root = new GameObject("[OrigamiTest]");
            App = Root.AddComponent<OrigamiApp>();
            Gui = Root.AddComponent<OrigamiGui>();
            Gui.Bind(App);
            if (ackStory)
            {
                Assert.AreEqual(Overlay.Story, App.Flow.Overlay, "a new run opens the S1 letter (A3-16)");
                App.Flow.AcknowledgeStory();
            }
            if (ownCamera)
            {
                _cameraGo = new GameObject("TestCamera");
                Camera = _cameraGo.AddComponent<Camera>();
                Camera.aspect = Aspect;
                App.CameraRig.UseCamera(Camera);
            }
        }

        public ScreenFlow Flow => App.Flow;
        public GameSnapshot Snap => App.Flow.Snapshot;
        public WorkshopMode Mode => App.Flow.Snapshot.Mode;

        public void Destroy()
        {
            if (Root != null) Object.Destroy(Root);
            if (_cameraGo != null) Object.Destroy(_cameraGo);
        }

        public void Frame(InputFrame f, float dt = Dt) => App.ProcessFrame(f, dt);

        /// <summary>While a story card is open, E closes it (one frame each); returns how many were closed.</summary>
        public int CloseStories()
        {
            int n = 0;
            for (int guard = 0; guard < 8 && App.Flow.Overlay == Overlay.Story; guard++)
            {
                Key(GameKeys.Interact);
                n++;
            }
            return n;
        }

        public void Idle(float seconds)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) Frame(new InputFrame());
        }

        /// <summary>Idles over the whole sit/stand blend (<see cref="BlendFrames"/> frames).</summary>
        public void FinishBlend()
        {
            for (int i = 0; i < BlendFrames; i++) Frame(new InputFrame());
        }

        /// <summary>Holds a view-relative move (x = right, y = forward) for <paramref name="seconds"/> in frames of 0.02 s.</summary>
        public void Hold(float x, float y, float seconds)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) Frame(new InputFrame { Move = new Vector2(x, y) });
        }

        /// <summary>One frame with look input (Δyaw°, Δpitch°).</summary>
        public void Look(float yaw, float pitch) => Frame(new InputFrame { Look = new Vector2(yaw, pitch) });

        /// <summary>One frame with <paramref name="keys"/> pressed.</summary>
        public void Key(GameKeys keys) => Frame(new InputFrame { Keys = keys });

        public void Place(double x, double z, float yaw = 90f, float pitch = 0f) =>
            App.SetCharacterPose(new Vector2((float)x, (float)z), yaw, pitch);

        /// <summary>Q, then waits for the stand-up blend (the body is at (2.5, 0.2) facing south).</summary>
        public void Stand()
        {
            Key(GameKeys.StandUp);
            FinishBlend();
        }

        /// <summary><see cref="Sit"/>, then waits for the sit blend (camera at the fold view).</summary>
        public void SitAndSettle()
        {
            Sit();
            FinishBlend();
        }

        /// <summary>Stand 0.5 m south of the chair point and press E (F-003).</summary>
        public void Sit()
        {
            var p = RoomLayout.InteractPoint(InteractTargets.Table);
            Place(p.X, p.Y - 0.5, 0f);
            Key(GameKeys.Interact);
        }

        public static PointerFrame At(Vec2 p) =>
            new PointerFrame { HasPaperPoint = true, PaperPoint = new Vector2((float)p.X, (float)p.Y) };

        /// <summary>Drag on the table through the app: press at grab, move to drop, release at drop (Ctrl → crease).</summary>
        public void Drag(Vec2 grab, Vec2 drop, bool ctrl = false, bool shift = false)
        {
            var down = At(grab);
            down.LeftDown = true;
            down.LeftHeld = true;
            Frame(new InputFrame { Pointer = down });
            for (int i = 1; i <= 3; i++)
            {
                var mid = At(Vec2.Lerp(grab, drop, i / 3.0));
                mid.LeftHeld = true;
                mid.Ctrl = ctrl;
                mid.Shift = shift;
                Frame(new InputFrame { Pointer = mid });
            }
            var up = At(drop);
            up.LeftUp = true;
            up.Ctrl = ctrl;
            up.Shift = shift;
            Frame(new InputFrame { Pointer = up });
        }

        /// <summary>Lets any fold / crease / flip animation finish.</summary>
        public void Settle() => Idle(0.8f);

        /// <summary>Performs the visible tutorial guide step by dragging exactly from its grab to its drop.</summary>
        public void DoGuideStep()
        {
            var g = Snap.Sheet.Guide;
            Drag(g.Grab, g.Drop, g.Kind == FoldStepKind.Crease);
            Settle();
        }

        public bool Shows(string line)
        {
            foreach (var l in Gui.VisibleLines)
                if (l == line) return true;
            return false;
        }
    }
}
