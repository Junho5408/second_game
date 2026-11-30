using System;
using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Screens;
using static Origami.Tests.Screens.FlowScenarios;

namespace Origami.Tests.Screens
{
    // C-371 [T5] story overlays and letters (A3-5, A3-16, F-015 AC-02/AC-06 Core part, F-003 AC-09 door): the overlay queue,
    // acknowledging, the door's letter list, and that story overlays block game commands (A2-11).
    public class StoryFlowTests
    {
        [Test]
        public void A3_16_S1AtStart_ClosesToWalking()
        {
            var f = new ScreenFlow();
            Assert.AreEqual(Overlay.Story, f.Overlay);
            Assert.AreEqual("S1", f.CurrentBeatId);
            var before = f.Snapshot;
            Assert.AreEqual(RejectReason.WrongMode, f.Interact(InteractTargets.Table).Reason, "story overlay blocks commands");
            Assert.AreSame(before, f.Snapshot);
            f.OpenPause();
            f.OpenLetters();
            Assert.AreEqual(Overlay.Story, f.Overlay, "no pause / letters over a story card");
            f.AcknowledgeStory();
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.IsNull(f.CurrentBeatId);
            f.AcknowledgeStory();
            Assert.AreEqual(Overlay.None, f.Overlay, "acknowledge outside Story does nothing");
        }

        [Test]
        public void F015_AC02_ReceiptAfterTheSettlement_ThenWalking()
        {
            var f = NewFlow();
            Sit(f);
            for (int i = 0; i < 6; i++) Ref(f, ModelIds.Plane);
            Night(f);
            Night(f);
            Ok(f.Interact(InteractTargets.Bed));
            var r = Ok(f.Sleep(true));
            CollectionAssert.AreEqual(new[] { "S3" }, r.Beats);
            Assert.AreEqual(Overlay.Settlement, f.Overlay);
            Assert.IsNull(f.CurrentBeatId);
            CollectionAssert.AreEqual(new[] { "S3" }, f.PendingBeatIds);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Enter, null));
            Assert.AreEqual(Overlay.Story, f.Overlay);
            Assert.AreEqual("S3", f.CurrentBeatId);
            CollectionAssert.IsEmpty(f.PendingBeatIds);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Interact, null), "E closes the receipt");
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.AreEqual(4, f.Snapshot.Day);
        }

        [Test]
        public void F015_PropAndMarginBeats_OpenNoOverlay()
        {
            var f = NewFlow();
            Ok(f.Interact(InteractTargets.Bookshelf));
            var r = Ok(f.OpenBook(BookIds.B3));
            CollectionAssert.AreEqual(new[] { "S4" }, r.Beats);
            Assert.AreEqual(Overlay.None, f.Overlay, "S4 is the B3 margin note (Margin), not a card");
            CollectionAssert.IsEmpty(f.PendingBeatIds);
        }

        [Test]
        public void F015_Letters_DoorListsTheRereadableLog()
        {
            var f = NewFlow();
            CollectionAssert.AreEqual(new[] { "S1" }, f.LetterIds);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Interact, InteractTargets.Door));
            Assert.AreEqual(Overlay.Letters, f.Overlay);
            var before = f.Snapshot;
            Assert.IsNull(f.SelectedLetterId);
            f.SelectLetter("S3");
            Assert.IsNull(f.SelectedLetterId, "not in the log yet");
            f.SelectLetter("S2");
            Assert.IsNull(f.SelectedLetterId, "a prop is not a letter");
            f.SelectLetter(null);
            f.SelectLetter("S1");
            Assert.AreEqual("S1", f.SelectedLetterId);
            Assert.AreEqual(RejectReason.WrongMode, f.Interact(InteractTargets.Table).Reason, "letters block commands");
            Assert.AreSame(before, f.Snapshot, "no Core command");
            Assert.IsTrue(f.ProcessKeys(GameKeys.Escape, null));
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.IsNull(f.SelectedLetterId);
            f.SelectLetter("S1");
            Assert.IsNull(f.SelectedLetterId, "selecting only inside the list");

            // after S3 and S4 the list is S1, S3 (S4 is a margin note)
            Ok(f.Interact(InteractTargets.Bookshelf));
            Ok(f.OpenBook(BookIds.B3));
            Ok(f.CloseBook());
            Sit(f);
            for (int i = 0; i < 6; i++) Ref(f, ModelIds.Plane);
            for (int d = 0; d < 3; d++) Night(f);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S4", "S3" }, f.Snapshot.StoryLog);
            CollectionAssert.AreEqual(new[] { "S1", "S3" }, f.LetterIds, "F-015 AC-06: S1 · S3");
            Assert.Throws<NotSupportedException>(() => ((IList<string>)f.LetterIds).Add("S5"));
        }

        [Test]
        public void F015_OpenLetters_OnlyWhileWalkingWithoutOverlay()
        {
            var f = NewFlow();
            Sit(f);
            f.OpenLetters();
            Assert.AreEqual(Overlay.None, f.Overlay, "seated");
            Stand(f);
            f.OpenPause();
            f.OpenLetters();
            Assert.AreEqual(Overlay.PauseMenu, f.Overlay);
            f.ClosePause();
            f.OpenLetters();
            Assert.AreEqual(Overlay.Letters, f.Overlay);
            f.OpenPause();
            Assert.AreEqual(Overlay.Letters, f.Overlay, "no pause over the letters");
            f.CloseLetters();
            f.CloseLetters();
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.AreEqual(RejectReason.UnknownTarget, f.Interact(InteractTargets.Door).Reason, "the door is not a Core target");
        }

        [Test]
        public void A3_16_RestoreClearsTheQueue_NewRunShowsS1Again()
        {
            var f = NewFlow();
            for (int d = 0; d < 2; d++) Night(f);
            Ok(f.Interact(InteractTargets.Bed));
            Ok(f.Sleep(true));                 // night 3 fails
            f.AcknowledgeSettlement();
            Assert.AreEqual(Overlay.Result, f.Overlay);
            Ok(f.RestoreChapter());
            Assert.AreEqual(Overlay.None, f.Overlay, "RestoreChapter fires nothing (no S1 card)");
            Assert.IsNull(f.CurrentBeatId);
            CollectionAssert.IsEmpty(f.PendingBeatIds);
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, f.Snapshot.StoryLog);
            f.OpenPause();
            f.RequestNewRun();
            f.ConfirmNewRun();
            Assert.AreEqual(Overlay.Story, f.Overlay);
            Assert.AreEqual("S1", f.CurrentBeatId);
        }

        [Test]
        public void A2_11_StoryOverlay_BlocksEveryCommand()
        {
            var f = new ScreenFlow();
            var before = f.Snapshot;
            foreach (var c in new Func<CommandResult>[]
                     {
                         () => f.Interact(InteractTargets.Bookshelf), () => f.StandUp(), () => f.ToggleBook(), () => f.OpenBook(null),
                         () => f.CloseBook(), () => f.TurnPage(2), () => f.BuyBook(BookIds.B2), () => f.CloseCounter(), () => f.Sleep(true),
                         () => f.TakeSheet(), () => f.Finish(), () => f.Discard(), () => f.RestoreChapter(),
                     })
                Assert.AreEqual(RejectReason.WrongMode, c().Reason);
            Assert.AreSame(before, f.Snapshot);
            Assert.AreEqual(0, f.Message.Serial);
        }
    }
}
