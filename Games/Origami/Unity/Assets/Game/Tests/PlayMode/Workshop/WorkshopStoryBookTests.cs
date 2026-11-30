using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Room;
using Origami.Core.Screens;
using Origami.Core.Story;
using Origami.Core.Texts;
using Origami.Runtime.Audio;
using Origami.Runtime.Book;
using Origami.Runtime.Gameplay;
using Origami.Runtime.UI;
using Origami.Tests.PlayMode.WorldTests;
using UnityEngine;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// v3 T10 (ORIGAMI-051) in the integrated app: F-015 AC-06 (the S1 letter card at the start of a run, E / Esc close it and the
    /// walking cursor lock returns; the S3 receipt card after the F-001 AC-08 quota settlement), the minimal C-394 story card
    /// (paper, text, close hint) and letters list, F-007 AC-08 (the spine row of the book screen, a locked spine opens page 0),
    /// F-008 AC-06 + F-014 AC-04 (buying on the locked cover: the spine brightens and page 1 opens on the next frame, one coin).
    /// Driven by ProcessFrame with dt 0.02.
    /// </summary>
    public class WorkshopStoryBookTests
    {
        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        private static string Text(string beat) => StoryCatalog.Find(beat).Text;

        /// <summary>F-011 AC-01 through the rig: day 1 Sit, Ref(plane) × 6, Night → day 2, money 42.</summary>
        private void To42()
        {
            _rig.Sit();
            for (int i = 0; i < 6; i++) _rig.Ref(ModelIds.Plane);
            _rig.Night();
            Assert.AreEqual(2, _rig.Snap.Day);
            Assert.AreEqual(42, _rig.Snap.Money);
        }

        // ------------------------------------------------------------------ F-015 AC-06

        [Test]
        public void F015_AC06_S1LetterWithin1s_CursorFree_EClosesAndTheWalkingLockReturns()
        {
            _rig = new WorkshopRig(ackStory: false);
            var app = _rig.App;
            _rig.Idle(0.02f);
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay, "the S1 letter opens with the run (A3-16)");
            Assert.AreEqual(StoryBeatIds.S1, _rig.Flow.CurrentBeatId);
            Assert.IsTrue(_rig.Gui.StoryCardShown, "drawn as the paper card (C-394)");
            Assert.AreEqual(Text(StoryBeatIds.S1), _rig.Gui.StoryText);
            Assert.IsTrue(_rig.Shows(Text(StoryBeatIds.S1)), "the letter text");
            Assert.IsTrue(_rig.Shows(WorkshopTexts.StoryCloseHint), "\"E / Esc: 닫기\"");
            Assert.AreEqual("E / Esc: 닫기", WorkshopTexts.StoryCloseHint);
            Assert.IsFalse(app.CursorLocked, "the cursor is free under the card");
            Assert.IsFalse(app.CrosshairVisible);
            Assert.AreEqual("", _rig.Gui.HudMoneyText, "no HUD under an overlay");

            var p = app.CharacterPosition;
            _rig.Hold(0f, 1f, 0.5f);
            Assert.AreEqual(p, app.CharacterPosition, "no walking while the letter is open");
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay, "moving does not close it");

            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "E closes the card");
            Assert.IsTrue(app.CursorLocked, "walking lock in the same frame");
            Assert.IsFalse(_rig.Gui.StoryCardShown);
            Assert.IsFalse(_rig.Shows(Text(StoryBeatIds.S1)));
            Assert.AreEqual("20", _rig.Gui.HudMoneyText);
            Assert.IsTrue(_rig.Shows(GameTexts.WalkHint));
        }

        [Test]
        public void F015_AC06_EscAndTheButtonCloseTheLetterToo_ANewRunOpensItAgain()
        {
            _rig = new WorkshopRig(ackStory: false);
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "Esc closes the card (C-371), it does not open the pause menu");
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.PauseMenu, _rig.Flow.Overlay);
            _rig.Key(GameKeys.Enter);
            _rig.Key(GameKeys.Enter);   // confirm the new run
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay, "S1 again after a new run");
            Assert.IsTrue(_rig.Gui.Press(WorkshopTexts.Close), "the card's close button");
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            _rig.Idle(0.02f);
            Assert.IsTrue(_rig.App.CursorLocked);
        }

        [Test]
        public void F015_AC06_F001AC08_Night3Settlement_ThenTheS3Receipt_ThenDay4()
        {
            _rig = new WorkshopRig();
            To42();
            _rig.Night();
            Assert.AreEqual(3, _rig.Snap.Day);
            _rig.Place(-1.5, 1.5);
            _rig.Key(GameKeys.Interact);
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Settlement, _rig.Flow.Overlay);
            Assert.IsTrue(_rig.Shows("빚 30원 냄 → 남은 돈 12원"), "F-011 AC-09 paid quota line");
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay, "the receipt card after the settlement (A3-16)");
            Assert.AreEqual(StoryBeatIds.S3, _rig.Flow.CurrentBeatId);
            Assert.IsTrue(_rig.Gui.StoryCardShown);
            Assert.IsTrue(_rig.Shows(Text(StoryBeatIds.S3)));
            Assert.IsFalse(_rig.App.CursorLocked);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.AreEqual(4, _rig.Snap.Day);
            Assert.AreEqual(12, _rig.Snap.Money);
            Assert.IsTrue(_rig.App.CursorLocked, "walking on the 4th morning");
            Assert.AreEqual(-1.6f, _rig.App.CharacterPosition.x, 0.05f, "morning position (F-003 AC-07: after the receipt)");
        }

        [Test]
        public void C394_Letters_DoorPromptOpensTheList_PickShowsTheLetter_EscCloses()
        {
            _rig = new WorkshopRig();
            var door = RoomLayout.InteractPoint(InteractTargets.Door);
            _rig.Place(door.X, door.Y + 0.5, 180f);
            _rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Door, _rig.App.InteractCandidate);
            Assert.IsTrue(_rig.Shows("E: 편지 보기"));
            var before = _rig.Snap;
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(Overlay.Letters, _rig.Flow.Overlay);
            Assert.AreSame(before, _rig.Snap, "no rule state change (R-004 door)");
            var labels = _rig.Gui.PanelButtons.Select(b => b.Label).ToArray();
            CollectionAssert.AreEqual(new[] { WorkshopTexts.LetterLabel(StoryBeatIds.S1, 0), WorkshopTexts.Close }, labels, "S1 only on day 1");
            Assert.IsTrue(_rig.Gui.Press("첫 편지"));
            Assert.AreEqual(StoryBeatIds.S1, _rig.Flow.SelectedLetterId);
            Assert.AreEqual(Text(StoryBeatIds.S1), _rig.Gui.StoryText);
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
        }

        // ------------------------------------------------------------------ F-007 AC-08 / F-008 AC-06

        [Test]
        public void F007_AC08_BookScreen_SixSpines_LockedHavePadlocks_ALockedSpineOpensItsPage0()
        {
            _rig = new WorkshopRig();
            var p = RoomLayout.InteractPoint(InteractTargets.Bookshelf);
            _rig.Place(p.X, p.Y);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Bookshelf, _rig.Mode);
            Assert.AreEqual(OrigamiGui.BookPlacement.Full, _rig.Gui.Book);
            var book = _rig.App.Book;
            book.Prepare();
            CollectionAssert.AreEqual(BookIds.Shelf.ToArray(), book.SpineBookIds.ToArray(), "six spines on top");
            CollectionAssert.AreEqual(new[] { false, true, true, true, true, true }, book.Spines.Select(s => s.Locked).ToArray(), "padlocks");

            book.ClickSpine(BookIds.B3);
            _rig.Idle(0.02f);
            Assert.AreEqual(BookIds.B3, _rig.Snap.CurrentBookId);
            Assert.AreEqual(0, _rig.Snap.BookPage, "a locked book opens on page 0");
            book.Prepare();
            Assert.AreEqual(BookIds.B3, book.ShownBookId);
            Assert.AreEqual(0, book.LeftPage.Index);
            Assert.IsFalse(book.LeftPage.Book.Owned);
            CollectionAssert.Contains(_rig.Snap.StoryLog.ToArray(), StoryBeatIds.S4, "F-007 AC-07: the first look at B3");
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "S4 is a margin note, not a card");
            Assert.IsTrue(book.LeftView.HasMargin);
            Assert.AreEqual(BookIds.B3, _rig.App.Workshop.WorldProps.DeskBook.ShownBookId, "the desk book = the last opened book");

            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode, "Esc closes the bookshelf");
        }

        [Test]
        public void F008_AC06_BuyOnTheLockedCover_NextFrameSpineBright_Page1Opens_OneCoin()
        {
            _rig = new WorkshopRig();
            To42();
            var p = RoomLayout.InteractPoint(InteractTargets.Bookshelf);
            _rig.Place(p.X, p.Y);
            _rig.Key(GameKeys.Interact);
            var book = _rig.App.Book;
            book.Prepare();
            book.ClickSpine(BookIds.B2);
            _rig.Idle(0.02f);
            book.Prepare();
            Assert.IsTrue(book.Spines[1].Locked);
            Assert.IsTrue(book.RightPage.Sealed, "page 1 sealed before");
            _rig.App.Sound.ClearRequests();

            book.Press(book.LeftView.Buttons.Single(b => b.Kind == BookButtonKind.Buy));
            _rig.Idle(0.02f);   // the next frame
            book.Prepare();     // what Draw does in that frame
            Assert.AreEqual(12, _rig.Snap.Money);
            Assert.IsFalse(book.Spines[1].Locked, "spine bright, padlock gone");
            Assert.IsFalse(book.RightPage.Sealed, "\"봉인됨\" → the page");
            Assert.IsNotNull(book.DiagramTexture(1));
            Assert.AreEqual(1, _rig.App.Sound.Count(SoundIds.Coin), "F-014 AC-04: one coin per BuyBook");
            Assert.IsTrue(_rig.App.Workshop.WorldProps.Shelf.SpineOwned[1], "the shelf spine brightens too (C-395)");
        }
    }
}
