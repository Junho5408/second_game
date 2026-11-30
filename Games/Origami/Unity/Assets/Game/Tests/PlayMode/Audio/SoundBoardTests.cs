using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Screens;
using Origami.Runtime.Audio;
using Origami.Runtime.Gameplay;
using Origami.Runtime.Systems;
using Origami.Tests.PlayMode.Workshop;
using UnityEngine;

namespace Origami.Tests.PlayMode.Audio
{
    /// <summary>
    /// ORIGAMI-031: F-014 AC-01..AC-04 through the <see cref="SoundBoard"/> request log and the AudioSource settings (C-197) — no
    /// audio device needed: the app is driven by <c>ProcessFrame</c> with dt 0.02 (<see cref="WorkshopRig"/>), and real playback
    /// (<c>isPlaying</c>) is asserted only outside batch mode. AC-05 (size, credits) is the ORIGAMI-030 <c>AudioSet</c> suite.
    /// </summary>
    public class SoundBoardTests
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

        private SoundBoard Sound => _rig.App.Sound;
        private ScreenFlow Flow => _rig.Flow;

        private static readonly Vector2 Start = new Vector2(-1.6f, 0f);

        private void Frame() => _rig.Idle(WorkshopRig.Dt);

        private string Log => string.Join(" ", Sound.Requests.Select(r => r.ToString()));

        // ------------------------------------------------------------------ AC-01 loops

        [Test]
        public void F014_AC01_RoomAndFireLoopWithinOneSecond_FireIs3DAndLouderAt1mThan6m()
        {
            _rig.Idle(1f);
            var room = Sound.LoopSource(SoundIds.AmbRoom);
            var fire = Sound.LoopSource(SoundIds.AmbFire);
            Assert.IsNotNull(room, "room loop source");
            Assert.IsNotNull(fire, "fire loop source");
            Assert.IsNull(Sound.LoopSource(SoundIds.Step), "one-shots have no loop source");

            Assert.IsTrue(room.loop, "room loops");
            Assert.IsNotNull(room.clip, "Audio/amb_room loads");
            Assert.AreEqual(0f, room.spatialBlend, "room is 2D");
            Assert.AreEqual(0.20f, room.volume, 1e-4f, "room volume (CONTENT §6.9)");

            Assert.IsTrue(fire.loop, "fire loops");
            Assert.IsNotNull(fire.clip, "Audio/amb_fire loads");
            Assert.AreEqual(1f, fire.spatialBlend, "fire is 3D");
            Assert.AreEqual(AudioRolloffMode.Linear, fire.rolloffMode);
            Assert.AreEqual(SoundBoard.FireMinDistance, fire.minDistance, 1e-5f);
            Assert.AreEqual(SoundBoard.FireMaxDistance, fire.maxDistance, 1e-5f);
            Assert.AreEqual(1f, SoundBoard.FireMinDistance);
            Assert.AreEqual(8f, SoundBoard.FireMaxDistance);
            Assert.AreEqual(0.70f, fire.volume, 1e-4f, "fire volume (CONTENT §6.9)");
            Assert.Less(Vector3.Distance(NightLights.FirePosition, fire.transform.position), 1e-4f, "at the fireplace light");
            Assert.Less(Vector3.Distance(SoundBoard.FirePosition, NightLights.FirePosition), 1e-4f);
            Assert.IsFalse(fire.playOnAwake);
            Assert.IsFalse(room.playOnAwake);

            float near = SoundBoard.Attenuation(fire, 1f), far = SoundBoard.Attenuation(fire, 6f);
            Assert.Greater(near, far, "1 m louder than 6 m");
            Assert.AreEqual(1f, near, 1e-5f);
            Assert.AreEqual(1f - 5f / 7f, far, 1e-4f);
            Assert.AreEqual(1f, SoundBoard.Attenuation(room, 6f), 1e-5f, "2D: no distance attenuation");

            if (!Application.isBatchMode)
            {
                Assert.IsTrue(room.isPlaying, "room playing");
                Assert.IsTrue(fire.isPlaying, "fire playing");
            }
            Assert.AreEqual(0, Sound.Requests.Count, "loops are not logged; idling makes no one-shot: " + Log);
        }

        [Test]
        public void F014_AC01_ListenerIsExactlyOneOnTheRigCamera()
        {
            Frame();
            Frame();
            Assert.AreSame(_rig.Camera, Sound.ListenerCamera);
            Assert.AreEqual(1, _rig.Camera.GetComponents<AudioListener>().Length);
        }

        [Test]
        public void Attenuation_FollowsTheSourceSettings()
        {
            var go = new GameObject("AttenuationProbe");
            try
            {
                var src = go.AddComponent<AudioSource>();
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 1f;
                src.maxDistance = 8f;
                Assert.AreEqual(1f, SoundBoard.Attenuation(src, 0.5f), 1e-5f);
                Assert.AreEqual(0.5f, SoundBoard.Attenuation(src, 4.5f), 1e-5f);
                Assert.AreEqual(0f, SoundBoard.Attenuation(src, 8f), 1e-5f);
                Assert.AreEqual(0f, SoundBoard.Attenuation(src, 20f), 1e-5f);
                Assert.AreEqual(1f, SoundBoard.Attenuation(src, float.NaN), 1e-5f, "NaN → 0 m");
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                Assert.AreEqual(0.5f, SoundBoard.Attenuation(src, 2f), 1e-5f);
                Assert.Greater(SoundBoard.Attenuation(src, 1f), SoundBoard.Attenuation(src, 6f));
                Assert.AreEqual(0f, SoundBoard.Attenuation(null, 1f));
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        // ------------------------------------------------------------------ AC-02 footsteps

        [Test]
        public void F014_AC02_W1SecondFromTheStart_4StepsPlusMinus1()
        {
            _rig.Place(Start.x, Start.y, 90f);
            Frame();
            Sound.ClearRequests();
            _rig.Hold(0f, 1f, 1f);
            Assert.AreEqual(3.0f, Vector2.Distance(Start, _rig.App.CharacterPosition), 0.15f, "moved 3 m");
            int steps = Sound.Count(SoundIds.Step);
            Assert.That(steps, Is.InRange(3, 5), Log);
            Assert.AreEqual(4, steps, "3.0 m / 0.7 m = 4 (rest carried): " + Log);
            Assert.AreEqual(steps, Sound.Requests.Count, "only steps: " + Log);
        }

        [Test]
        public void F014_AC02_PushingTheWestWall_NoStep()
        {
            _rig.Place(Start.x, Start.y, 270f);
            _rig.Hold(0f, 1f, 5f);   // F-002 AC-04 end state: at the west wall
            Sound.ClearRequests();
            var before = _rig.App.CharacterPosition;
            _rig.Hold(0f, 1f, 1f);
            Assert.Less(Vector2.Distance(before, _rig.App.CharacterPosition), 0.01f, "blocked");
            Assert.AreEqual(0, Sound.Count(SoundIds.Step), Log);
        }

        [Test]
        public void F014_Steps_RotateVariantsInTurn_AndEveryClipLoads()
        {
            _rig.Place(Start.x, Start.y, 90f);
            Frame();
            Sound.ClearRequests();
            _rig.Hold(0f, 1f, 2f);   // 6 m → 8 steps (stops short of the east side)
            var steps = Sound.Requests.Where(r => r.Id == SoundIds.Step).ToList();
            Assert.That(steps.Count, Is.InRange(6, 9), Log);
            for (int i = 0; i < steps.Count; i++)
            {
                Assert.AreEqual(i % 4 + 1, steps[i].Variant, "variant turn: " + Log);
                Assert.IsTrue(steps[i].Played, "Audio/step_" + steps[i].Variant + " loaded and played");
            }
        }

        [Test]
        public void F014_SittingDown_TeleportIsNoStep()
        {
            Frame();   // first Observe takes the base values (C-197)
            Sound.ClearRequests();
            _rig.SitAndSettle();
            _rig.Stand();
            Assert.AreEqual(0, Sound.Count(SoundIds.Step), Log);
            Assert.AreEqual(2, Sound.Count(SoundIds.Chair), "sit and stand: " + Log);
        }

        // ------------------------------------------------------------------ AC-03 sheet sounds

        [Test]
        public void F014_AC03_SitTakeFoldFinishCrumpled_EachOnce_ThenRejectedUndoIsSilent()
        {
            Frame();
            Sound.ClearRequests();
            _rig.SitAndSettle();
            Assert.AreEqual(1, Sound.Count(SoundIds.Chair), Log);

            Assert.IsTrue(Flow.TakeSheet().Accepted);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperTake), Log);

            // Fold((−1,1),(−1,−1)) by dragging on the table: the sound waits for the 0.4 s animation.
            _rig.Drag(new Vec2(-1, 1), new Vec2(-1, -1));
            Assert.AreEqual(SheetChangeKind.Folded, Flow.LastSheetChange.Kind, "fold accepted");
            Assert.IsTrue(_rig.App.Table.IsAnimating, "fold animation running");
            Assert.AreEqual(0, Sound.Count(SoundIds.PaperFold), "not before the animation end: " + Log);
            _rig.Settle();
            Assert.IsFalse(_rig.App.Table.IsAnimating);
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperFold), Log);

            var finish = Flow.Finish();
            Assert.IsTrue(finish.Accepted);
            Assert.IsFalse(finish.Recognition.IsPiece, "crumpled sheet");
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperCrumple), Log);
            Assert.AreEqual(0, Sound.Count(SoundIds.FinishChime), Log);
            Assert.AreEqual(4, Sound.Requests.Count, "chair, take, fold, crumple only: " + Log);

            int before = Sound.Requests.Count;
            var undo = Flow.Undo();
            Assert.IsFalse(undo.Accepted);
            Assert.AreEqual(RejectReason.NoSheet, undo.Reason);
            _rig.Idle(0.2f);
            Assert.AreEqual(before, Sound.Requests.Count, "rejected Undo: no sound: " + Log);
        }

        [Test]
        public void F014_FoldTimingFollowsTheAnimationEnd()
        {
            _rig.SitAndSettle();
            Assert.IsTrue(Flow.TakeSheet().Accepted);
            Frame();
            Sound.ClearRequests();
            _rig.Drag(new Vec2(-1, 1), new Vec2(-1, -1));
            Assert.AreEqual(0, Sound.Requests.Count, "nothing at release: " + Log);
            int frames = 0;
            while (frames < 60 && Sound.Count(SoundIds.PaperFold) == 0)
            {
                Frame();
                frames++;
            }
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperFold), Log);
            // FoldTable.FoldDuration 0.4 s at dt 0.02 = 20 frames after the release frame (±1 for float sums).
            Assert.That(frames, Is.InRange(19, 22), "requested when the animation ends");
            Assert.IsFalse(_rig.App.Table.IsAnimating);
        }

        [Test]
        public void F014_CreaseGuideStep_CreaseSoundAfterItsAnimation()
        {
            _rig.SitAndSettle();
            Assert.IsTrue(Flow.TakeSheet().Accepted);
            Frame();
            Sound.ClearRequests();
            var g = _rig.Snap.Sheet.Guide;
            Assert.AreEqual(FoldStepKind.Crease, g.Kind, "plane step 1 is a crease (CONTENT §2)");
            _rig.Drag(g.Grab, g.Drop, ctrl: true);
            Assert.AreEqual(SheetChangeKind.Creased, Flow.LastSheetChange.Kind, "crease accepted");
            Assert.AreEqual(0, Sound.Count(SoundIds.PaperCrease), Log);
            _rig.Settle();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperCrease), Log);
            Assert.AreEqual(0, Sound.Count(SoundIds.PaperFold), Log);
        }

        [Test]
        public void F014_CancelledDrag_NoSound()
        {
            _rig.SitAndSettle();
            Assert.IsTrue(Flow.TakeSheet().Accepted);
            Frame();
            Sound.ClearRequests();
            var down = WorkshopRig.At(new Vec2(-1, 1));
            down.LeftDown = true;
            down.LeftHeld = true;
            _rig.Frame(new InputFrame { Pointer = down });
            var mid = WorkshopRig.At(new Vec2(-1, 0));
            mid.LeftHeld = true;
            _rig.Frame(new InputFrame { Pointer = mid });
            var esc = WorkshopRig.At(new Vec2(-1, -1));
            esc.LeftHeld = true;
            esc.Escape = true;
            _rig.Frame(new InputFrame { Pointer = esc });
            _rig.Settle();
            Assert.AreEqual(SheetChangeKind.Taken, Flow.LastSheetChange.Kind, "no fold");
            Assert.AreEqual(0, Sound.Requests.Count, Log);
        }

        [Test]
        public void F014_FlipUndoDiscardAndAPiece()
        {
            _rig.SitAndSettle();
            Assert.IsTrue(Flow.TakeSheet().Accepted);
            Frame();
            Sound.ClearRequests();

            Assert.IsTrue(Flow.Flip().Accepted);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperFlip), "flip on acceptance: " + Log);
            Assert.IsTrue(Flow.Fold(new Vec2(-1, 1), new Vec2(-1, -1), false, 0).Accepted);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperFold), "flow fold without animation: at once: " + Log);
            Assert.IsTrue(Flow.Undo().Accepted);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperUnfold), Log);
            Assert.IsTrue(Flow.Discard().Accepted);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperCrumple), "discard: " + Log);

            Ref(ModelIds.House);
            Assert.AreEqual(1, Sound.Count(SoundIds.FinishChime), "a piece: chime: " + Log);
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperCrumple), "no crumple for a piece: " + Log);
        }

        // ------------------------------------------------------------------ AC-04 coins

        [Test]
        public void F014_AC04_F011AC01Settlement_6Coins120msApart_AndSleep()
        {
            _rig.SitAndSettle();
            for (int i = 0; i < 6; i++) Ref(ModelIds.Plane);
            Assert.AreEqual(10, _rig.Snap.Money, "F-011 AC-01 money before the night");
            Assert.AreEqual(6, _rig.Snap.Display.Count);
            Sound.ClearRequests();

            Night();
            Assert.AreEqual(6, Flow.PendingSettlement.Lines.Count);
            _rig.Idle(0.8f);
            Assert.AreEqual(6, Sound.Count(SoundIds.Coin), Log);
            Assert.AreEqual(1, Sound.Count(SoundIds.Sleep), Log);
            var coins = Sound.Requests.Where(r => r.Id == SoundIds.Coin).ToList();
            for (int i = 1; i < coins.Count; i++)
                Assert.AreEqual(SoundBoard.CoinInterval, coins[i].Time - coins[i - 1].Time, WorkshopRig.Dt + 1e-4, "0.12 s apart");
            Assert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, coins.Select(c => c.Variant).ToArray(), "variant turn");

            // F-011 AC-06: a night with nothing on display → no coin.
            Flow.AcknowledgeSettlement();
            Frame();
            Sound.ClearRequests();
            Night();
            Assert.AreEqual(0, Flow.PendingSettlement.Lines.Count);
            _rig.Idle(0.6f);
            Assert.AreEqual(0, Sound.Count(SoundIds.Coin), Log);
            Assert.AreEqual(1, Sound.Count(SoundIds.Sleep), Log);
        }

        [Test]
        public void F014_AC04_BuyBookAccepted1Coin_RejectedNone()
        {
            // F-008 AC-02: day 1 Ref(plane) × 6, Night → 42 on day 2.
            _rig.SitAndSettle();
            for (int i = 0; i < 6; i++) Ref(ModelIds.Plane);
            Night();
            Flow.AcknowledgeSettlement();
            _rig.Idle(1f);
            Assert.AreEqual(42, _rig.Snap.Money);
            Assert.IsTrue(Flow.Interact(InteractTargets.Bookshelf).Accepted);
            Frame();
            Sound.ClearRequests();

            var rejected = Flow.BuyBook(BookIds.B3);   // 60 > 42
            Assert.IsFalse(rejected.Accepted);
            Assert.AreEqual(RejectReason.NotEnoughMoney, rejected.Reason);
            _rig.Idle(0.1f);
            Assert.AreEqual(0, Sound.Count(SoundIds.Coin), "rejected purchase: no coin: " + Log);

            Assert.IsTrue(Flow.BuyBook(BookIds.B2).Accepted, "30 ≤ 42");
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.Coin), "one coin for the whole book (C-397): " + Log);
            Assert.AreEqual(12, _rig.Snap.Money);
            var again = Flow.BuyBook(BookIds.B2);
            Assert.AreEqual(RejectReason.AlreadyOwned, again.Reason);
            _rig.Idle(0.2f);
            Assert.AreEqual(1, Sound.Count(SoundIds.Coin), Log);
            Assert.AreEqual(1, Sound.Requests.Count, "the purchase changes no page and no book visibility: " + Log);
        }

        [Test]
        public void F014_SpineClick_OpensAnotherBook_BookSoundNotPageTurn()
        {
            Assert.IsTrue(Flow.Interact(InteractTargets.Bookshelf).Accepted);
            Frame();
            Assert.IsTrue(Flow.TurnPageBy(2).Accepted);
            Frame();
            Sound.ClearRequests();
            _rig.App.Book.Prepare();
            _rig.App.Book.ClickSpine(BookIds.B2);   // C-392 spine → OpenBook(B2): page 0 of another book
            Frame();
            Assert.AreEqual(BookIds.B2, _rig.Snap.CurrentBookId);
            Assert.AreEqual(1, Sound.Count(SoundIds.Book), Log);
            Assert.AreEqual(1, Sound.Requests.Last().Variant, "book_1 (opening a book)");
            Assert.AreEqual(0, Sound.Count(SoundIds.PageTurn), Log);
            _rig.App.Book.ClickSpine(BookIds.B2);   // the same book again: Core accepts, nothing changes
            Frame();
            Assert.AreEqual(1, Sound.Requests.Count, Log);
        }

        // ------------------------------------------------------------------ book, pause, rejections, debug, determinism

        [Test]
        public void F014_BookshelfOpenTurnClose()
        {
            Frame();   // first Observe takes the base values (C-197)
            Sound.ClearRequests();
            Assert.IsTrue(Flow.Interact(InteractTargets.Bookshelf).Accepted);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.Book), Log);
            Assert.AreEqual(1, Sound.Requests.Last().Variant, "open = book_1");
            Assert.AreEqual(0, Sound.Count(SoundIds.PageTurn), "opening is not a page turn");
            Assert.IsTrue(Flow.TurnPageBy(2).Accepted);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PageTurn), Log);
            Assert.IsTrue(Flow.CloseBook().Accepted);
            Frame();
            Assert.AreEqual(2, Sound.Count(SoundIds.Book), Log);
            Assert.AreEqual(2, Sound.Requests.Last().Variant, "close = book_2");
        }

        [Test]
        public void F014_PauseMenu_ScalesAllVolumesBy0Point3()
        {
            Frame();
            Assert.AreEqual(1f, Sound.MasterVolume);
            Flow.OpenPause();
            Frame();
            Assert.AreEqual(SoundBoard.PauseVolumeScale, Sound.MasterVolume);
            Assert.AreEqual(0.20f * 0.3f, Sound.LoopSource(SoundIds.AmbRoom).volume, 1e-4f);
            Assert.AreEqual(0.70f * 0.3f, Sound.LoopSource(SoundIds.AmbFire).volume, 1e-4f);
            Assert.AreEqual(0.3f, Sound.OneShotSource.volume, 1e-4f);
            Flow.RequestNewRun();
            Frame();
            Assert.AreEqual(SoundBoard.PauseVolumeScale, Sound.MasterVolume, "new-run confirmation is a pause overlay too");
            Flow.ClosePause();
            Frame();
            Assert.AreEqual(1f, Sound.MasterVolume);
            Assert.AreEqual(0.20f, Sound.LoopSource(SoundIds.AmbRoom).volume, 1e-4f);
        }

        [Test]
        public void F014_RejectedCommands_NoRequest()
        {
            Frame();
            Sound.ClearRequests();
            // Walking: sheet commands and the book are refused.
            Assert.IsFalse(Flow.TakeSheet().Accepted);
            Frame();
            Assert.IsFalse(Flow.Finish().Accepted);
            Frame();
            Assert.IsFalse(Flow.Undo().Accepted);
            Frame();
            Assert.IsFalse(Flow.StandUp().Accepted);
            Frame();
            Assert.IsFalse(Flow.BuyBook(BookIds.B3).Accepted);   // walking: WrongMode
            Frame();
            // Seated with a sheet: the bed is refused (F-001 AC-04), a second TakeSheet too.
            _rig.SitAndSettle();
            Assert.IsTrue(Flow.TakeSheet().Accepted);
            Frame();
            Sound.ClearRequests();
            Assert.IsFalse(Flow.TakeSheet().Accepted);
            Frame();
            Assert.IsFalse(Flow.Fold(new Vec2(5, 5), new Vec2(-1, -1), false, 0).Accepted);
            Frame();
            Assert.IsTrue(Flow.StandUp().Accepted);
            Frame();
            Sound.ClearRequests();
            Assert.IsFalse(Flow.Interact(InteractTargets.Bed).Accepted);
            _rig.Idle(0.5f);
            Assert.AreEqual(0, Sound.Requests.Count, Log);
        }

        [Test]
        public void F014_NewRunAndDebugState_OnlyTakeBaseValues_ExceptTheS1LetterUnfold()
        {
            _rig.SitAndSettle();
            Assert.IsTrue(Flow.TakeSheet().Accepted);
            Frame();
            _rig.Stand();
            Assert.IsTrue(Flow.Interact(InteractTargets.Table).Accepted);
            Frame();
            Assert.IsTrue(Flow.Discard().Accepted);
            Assert.IsTrue(Flow.StandUp().Accepted);
            _rig.FinishBlend();
            Sound.ClearRequests();

            Flow.OpenPause();
            Flow.RequestNewRun();
            Flow.ConfirmNewRun();
            Assert.AreEqual(Overlay.Story, Flow.Overlay, "the new run opens the S1 letter");
            _rig.Idle(0.2f);
            // Review 052 W-1: the S1 letter is a story card opening (F-014 / CONTENT §6.9) → exactly one paper_unfold, nothing else.
            Assert.AreEqual(1, Sound.Requests.Count, "new run: only the S1 letter: " + Log);
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperUnfold), Log);
            Flow.AcknowledgeStory();
            _rig.Idle(0.2f);
            Assert.AreEqual(1, Sound.Requests.Count, "closing the letter is silent: " + Log);
            Sound.ClearRequests();

            _rig.App.DebugApplyState(true, true, 2, 1);
            _rig.Idle(0.6f);
            Assert.AreEqual(0, Sound.Requests.Count, "debug jump: no sound: " + Log);
        }

        [Test]
        public void F014_W1_BootS1Letter_UnfoldsOnce()
        {
            // Review 052 W-1: the S1 letter on screen at boot (first observation after Bind) is a story card opening.
            var rig = new WorkshopRig(ackStory: false);
            try
            {
                Assert.AreEqual(Overlay.Story, rig.Flow.Overlay);
                rig.Idle(0.2f);
                Assert.AreEqual(1, rig.App.Sound.Count(SoundIds.PaperUnfold), "boot letter: " + string.Join(" ", rig.App.Sound.Requests));
                rig.Idle(0.2f);
                Assert.AreEqual(1, rig.App.Sound.Count(SoundIds.PaperUnfold), "once");
                rig.App.Sound.Rebaseline();
                rig.Idle(0.2f);
                Assert.AreEqual(1, rig.App.Sound.Count(SoundIds.PaperUnfold), "a debug rebaseline stays silent");
            }
            finally
            {
                rig.Destroy();
            }
        }

        [Test]
        public void F014_SameInputs_SameRequestLog()
        {
            var a = Script(_rig);
            var other = new WorkshopRig();
            List<string> b;
            try
            {
                b = Script(other);
            }
            finally
            {
                other.Destroy();
            }
            Assert.Greater(a.Count, 10);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void SoundIds_TableAndKeys()
        {
            Assert.AreEqual(17, SoundIds.All.Count, "v3 (C-397): + hit, lamp_out");
            Assert.AreEqual(17, SoundIds.All.Distinct().Count());
            var variants = new Dictionary<string, int>
            {
                { "amb_room", 1 }, { "amb_fire", 1 }, { "step", 4 }, { "chair", 2 }, { "paper_take", 1 }, { "paper_fold", 3 },
                { "paper_crease", 2 }, { "paper_flip", 1 }, { "paper_unfold", 2 }, { "paper_crumple", 2 }, { "finish_chime", 1 },
                { "book", 2 }, { "page_turn", 2 }, { "coin", 3 }, { "sleep", 1 }, { "hit", 2 }, { "lamp_out", 1 },
            };
            CollectionAssert.AreEqual(variants.Keys.ToList(), SoundIds.All.ToList(), "CONTENT §6.9 order");
            foreach (var kv in variants)
            {
                Assert.AreEqual(kv.Value, SoundIds.Variants(kv.Key), kv.Key);
                Assert.That(SoundIds.Volume(kv.Key), Is.InRange(0.01f, 1f), kv.Key);
                Assert.That(SoundIds.PlayVolume(kv.Key), Is.InRange(SoundIds.Volume(kv.Key), 1f), kv.Key);
                if (SoundIds.IsLoop(kv.Key))
                {
                    Assert.IsNotNull(Resources.Load<AudioClip>(SoundBoard.ClipKey(kv.Key, 0)), kv.Key);
                    continue;
                }
                for (int v = 1; v <= kv.Value; v++)
                    Assert.IsNotNull(Resources.Load<AudioClip>(SoundBoard.ClipKey(kv.Key, v)), SoundBoard.ClipKey(kv.Key, v));
            }
            Assert.AreEqual("Audio/step_3", SoundBoard.ClipKey(SoundIds.Step, 3));
            Assert.AreEqual("Audio/amb_fire", SoundBoard.ClipKey(SoundIds.AmbFire, 0));
            Assert.AreEqual(0, SoundIds.Variants("unicorn"));
            Assert.AreEqual(0, SoundIds.Variants(null));
            // Level trim (ORIGAMI-030 file levels): coins −23.5 dBFS get +3.5 dB, steps −22 get +2 dB, −20 ids unchanged.
            Assert.AreEqual(0.60f * Mathf.Pow(10f, 3.5f / 20f), SoundIds.PlayVolume(SoundIds.Coin), 1e-4f);
            Assert.AreEqual(0.35f * Mathf.Pow(10f, 2f / 20f), SoundIds.PlayVolume(SoundIds.Step), 1e-4f);
            Assert.AreEqual(0.50f, SoundIds.PlayVolume(SoundIds.Chair), 1e-6f);
            // v3 (CONTENT §6.9, ORIGAMI-053 files at −20 dBFS): hit 0.60, lamp_out 0.70; only lamp_out is a 3D one-shot (1–8 m).
            Assert.AreEqual(0.60f, SoundIds.PlayVolume(SoundIds.Hit), 1e-6f);
            Assert.AreEqual(0.70f, SoundIds.PlayVolume(SoundIds.LampOut), 1e-6f);
            Assert.IsTrue(SoundIds.IsSpatial(SoundIds.LampOut));
            Assert.IsFalse(SoundIds.IsSpatial(SoundIds.Hit));
            Assert.IsFalse(SoundIds.IsLoop(SoundIds.LampOut));
            Assert.AreEqual(1f, SoundIds.LampOutMinDistance);
            Assert.AreEqual(8f, SoundIds.LampOutMaxDistance);
        }

        [Test]
        public void Play_IgnoresNullAndLoops_LogsUnknownUnplayed()
        {
            Sound.ClearRequests();
            Sound.Play(null);
            Sound.Play("");
            Sound.Play(SoundIds.AmbFire);
            Assert.AreEqual(0, Sound.Requests.Count);
            Sound.Play("unicorn");
            Assert.AreEqual(1, Sound.Requests.Count);
            Assert.AreEqual(0, Sound.Requests[0].Variant);
            Assert.IsFalse(Sound.Requests[0].Played);
            Sound.Play(SoundIds.Sleep);
            Assert.IsTrue(Sound.Requests[1].Played, "Audio/sleep_1 loads");
            Sound.Observe(float.NaN);
            Sound.Tick(float.NaN);
            Sound.Tick(-1f);
            Assert.AreEqual(2, Sound.Requests.Count);
        }

        [Test]
        public void RequestLog_KeepsTheLastMaxRequests_AndCountsAll()
        {
            Sound.ClearRequests();
            int n = SoundBoard.MaxRequests + 5;
            for (int i = 0; i < n; i++) Sound.Play(SoundIds.Coin);
            Assert.AreEqual(SoundBoard.MaxRequests, Sound.Requests.Count, "oldest dropped");
            Assert.AreEqual(n, Sound.TotalRequests);
            Assert.AreEqual(SoundBoard.MaxRequests, Sound.Count(SoundIds.Coin));
            Assert.AreEqual(5 % 3 + 1, Sound.Requests[0].Variant, "first kept = the 6th request (variant turn 1,2,3)");
            Sound.ClearRequests();
            Assert.AreEqual(0, Sound.Requests.Count);
            Assert.AreEqual(0, Sound.TotalRequests);
        }

        // ------------------------------------------------------------------ T11 (ORIGAMI-052): quota coin, story cards, letters

        [Test]
        public void F014_AC04_F001AC08_Night3_QuotaCoinOnce_ThenTheS3ReceiptUnfoldsOnce()
        {
            // F-011 AC-01 (day 1 Ref(plane) × 6), then nights 1 and 2 → day 3 with 42; night 3 sells nothing and pays the quota 30.
            _rig.SitAndSettle();
            for (int i = 0; i < 6; i++) Ref(ModelIds.Plane);
            Night();
            Flow.AcknowledgeSettlement();
            _rig.Idle(1f);   // the six sale coins of night 1 play out
            Night();
            Flow.AcknowledgeSettlement();
            Frame();
            Assert.AreEqual(3, _rig.Snap.Day);
            Assert.AreEqual(Overlay.None, Flow.Overlay);
            Sound.ClearRequests();

            Night();
            Assert.AreEqual(Origami.Core.Run.QuotaStatus.Paid, Flow.PendingSettlement.Quota.Status);
            Assert.AreEqual(0, Flow.PendingSettlement.Lines.Count, "nothing sold on night 3");
            _rig.Idle(0.6f);
            Assert.AreEqual(1, Sound.Count(SoundIds.Coin), "the quota coin (C-397 T11): " + Log);
            Assert.AreEqual(1, Sound.Count(SoundIds.Sleep), Log);
            Assert.AreEqual(0, Sound.Count(SoundIds.PaperUnfold), "no card yet: " + Log);

            Flow.AcknowledgeSettlement();
            Frame();
            Assert.AreEqual(Overlay.Story, Flow.Overlay);
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperUnfold), "the S3 receipt card opens: " + Log);
            _rig.Idle(0.2f);
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperUnfold), "once: " + Log);
            Flow.AcknowledgeStory();
            _rig.Idle(0.2f);
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperUnfold), "closing is silent: " + Log);
            Assert.AreEqual(1, Sound.Count(SoundIds.Coin), Log);
        }

        [Test]
        public void F014_SalesAndAPaidQuota_SaleCoinsPlusOne()
        {
            // Day 1–2 to day 3 with 42 (F-011 AC-01), then sell two planes on night 3 (quota 30 paid).
            _rig.SitAndSettle();
            for (int i = 0; i < 6; i++) Ref(ModelIds.Plane);
            Night();
            Flow.AcknowledgeSettlement();
            _rig.Idle(1f);   // the six sale coins of night 1 play out
            Night();
            Flow.AcknowledgeSettlement();
            Frame();
            Assert.IsTrue(Flow.Interact(InteractTargets.Table).Accepted);
            _rig.FinishBlend();
            Ref(ModelIds.Plane);
            Ref(ModelIds.Plane);
            Sound.ClearRequests();
            Night();
            Assert.AreEqual(2, Flow.PendingSettlement.Lines.Count);
            Assert.AreEqual(Origami.Core.Run.QuotaStatus.Paid, Flow.PendingSettlement.Quota.Status);
            _rig.Idle(0.6f);
            Assert.AreEqual(3, Sound.Count(SoundIds.Coin), "2 sale coins + 1 quota coin: " + Log);
        }

        [Test]
        public void F014_Letters_PickingALetterUnfoldsOnce_OpeningTheListIsSilent()
        {
            var door = Origami.Core.Room.RoomLayout.InteractPoint(InteractTargets.Door);
            _rig.Place(door.X, door.Y + 0.5, 180f);
            Frame();
            Sound.ClearRequests();
            Flow.OpenLetters();
            Frame();
            Assert.AreEqual(Overlay.Letters, Flow.Overlay);
            Assert.AreEqual(0, Sound.Requests.Count, "the list is no card: " + Log);
            Flow.SelectLetter(Origami.Core.Story.StoryBeatIds.S1);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperUnfold), Log);
            Flow.SelectLetter(Origami.Core.Story.StoryBeatIds.S1);
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperUnfold), "the same letter again: " + Log);
            Flow.SelectLetter("S9");   // not in the list → ignored by the flow
            Frame();
            Assert.AreEqual(1, Sound.Count(SoundIds.PaperUnfold), Log);
            Flow.CloseLetters();
            Frame();
            Flow.OpenLetters();
            Frame();
            Flow.SelectLetter(Origami.Core.Story.StoryBeatIds.S1);
            Frame();
            Assert.AreEqual(2, Sound.Count(SoundIds.PaperUnfold), "re-reading after re-opening the list: " + Log);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A fixed walk / sit / fold / finish / night script; returns "id_variant@frame" per request.</summary>
        private static List<string> Script(WorkshopRig rig)
        {
            var f = rig.Flow;
            rig.App.Sound.ClearRequests();
            rig.Hold(0f, 1f, 1f);
            rig.SitAndSettle();
            f.TakeSheet();
            rig.Idle(0.02f);
            rig.Drag(new Vec2(-1, 1), new Vec2(-1, -1));
            rig.Settle();
            f.Undo();
            rig.Idle(0.02f);
            f.Flip();
            rig.Idle(0.02f);
            f.Finish();
            rig.Idle(0.02f);
            f.StandUp();
            rig.FinishBlend();
            f.Interact(InteractTargets.Bookshelf);
            rig.Idle(0.02f);
            f.TurnPageBy(2);
            rig.Idle(0.02f);
            f.CloseBook();
            rig.Idle(0.02f);
            f.Interact(InteractTargets.Bed);
            rig.Idle(0.02f);
            f.Sleep(true);
            rig.Idle(0.6f);
            return rig.App.Sound.Requests.Select(r => $"{r.Id}_{r.Variant}@{r.Frame}:{r.Time:F2}").ToList();
        }

        /// <summary>FEATURE_SPECS <c>Ref(m)</c> through the flow (seated), one frame after each command.</summary>
        private void Ref(string modelId)
        {
            Assert.IsTrue(Flow.TakeSheet().Accepted, "TakeSheet");
            Frame();
            foreach (var step in ModelCatalog.Find(modelId).Steps)
            {
                CommandResult r;
                switch (step.Kind)
                {
                    case FoldStepKind.Crease: r = Flow.Crease(step.Grab, step.Drop, step.Layers); break;
                    case FoldStepKind.Flip: r = Flow.Flip(); break;
                    default: r = Flow.Fold(step.Grab, step.Drop, step.Mountain, step.Layers); break;
                }
                Assert.IsTrue(r.Accepted, modelId + " step");
                Frame();
            }
            Assert.IsTrue(Flow.Finish().Accepted, "Finish");
            Frame();
        }

        /// <summary>FEATURE_SPECS <c>Night</c> (stand if seated → bed → Sleep(yes)), one frame after each command; settlement left open.</summary>
        private void Night()
        {
            if (Flow.Snapshot.Mode == WorkshopMode.Seated)
            {
                Assert.IsTrue(Flow.StandUp().Accepted);
                _rig.FinishBlend();
            }
            Assert.IsTrue(Flow.Interact(InteractTargets.Bed).Accepted);
            Frame();
            Assert.IsTrue(Flow.Sleep(true).Accepted);
        }
    }
}
