using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Room;
using Origami.Core.Screens;
using Origami.Core.Story;
using Origami.Runtime.Audio;
using Origami.Runtime.UI;
using Origami.Tests.PlayMode.WorldTests;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// QA ORIGAMI-052: the integrated app on paths the implementation tests leave to Core only — A3-16 "paid then bankrupt"
    /// (F-001 AC-09: settlement → S3 receipt card → result BAD-1, with the quota coin and one paper_unfold) and the door prompt
    /// outside the interact range (F-003 AC-09 / F-015: no "E: 편지 보기", E opens nothing).
    /// </summary>
    public class QaStoryScreens052Tests
    {
        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        [Test]
        public void A3_16_F001_AC09_PaidThenBankrupt_SettlementThenReceiptCardThenResult()
        {
            _rig = new WorkshopRig();
            _rig.Sit();
            _rig.Ref(ModelIds.House);                     // free first sheet, day-1 popular ★3 = 18
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(_rig.Flow.TakeSheet().Accepted, "Waste take " + i);
                Assert.IsTrue(_rig.Flow.Discard().Accepted, "Waste discard " + i);
            }
            _rig.Idle(0.02f);
            Assert.AreEqual(12, _rig.Snap.Money, "F-001 AC-09: money 12 after Waste × 4");
            _rig.Night();
            _rig.Night();
            Assert.AreEqual(3, _rig.Snap.Day);
            Assert.AreEqual(30, _rig.Snap.Money);

            _rig.Place(-1.5, 1.5);
            _rig.Key(GameKeys.Interact);
            _rig.App.Sound.ClearRequests();
            _rig.Key(GameKeys.Enter);                     // Sleep(yes)
            Assert.AreEqual(Overlay.Settlement, _rig.Flow.Overlay, "A3-16: settlement first");
            Assert.IsTrue(_rig.Snap.IsEnded, "bankrupt on the 4th morning");
            Assert.AreEqual(1, _rig.Gui.EmphasizedLines.Count, "F-011 AC-09: the quota line stands out");
            StringAssert.StartsWith("빚 30원 냄", _rig.Gui.EmphasizedLines[0]);
            _rig.Idle(0.1f);
            Assert.AreEqual(1, _rig.App.Sound.Count(SoundIds.Coin), "F-014 AC-04: paid quota = one coin (no sales)");

            _rig.Key(GameKeys.Enter);                     // close the settlement
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay, "A3-16: then the receipt");
            Assert.AreEqual(StoryBeatIds.S3, _rig.Flow.CurrentBeatId);
            _rig.Idle(0.02f);
            Assert.IsTrue(_rig.Gui.StoryCardShown);
            Assert.AreEqual("영수증 · 30원", _rig.Gui.PanelTitle);
            Assert.AreEqual(StoryCatalog.Find(StoryBeatIds.S3).Text, _rig.Gui.StoryText);
            Assert.AreEqual(1, _rig.App.Sound.Count(SoundIds.PaperUnfold), "receipt card opens: one paper_unfold");

            _rig.Key(GameKeys.Interact);                  // close the receipt
            Assert.AreEqual(Overlay.Result, _rig.Flow.Overlay, "A3-16: then the result (run ended)");
            _rig.Idle(0.02f);
            var bad1 = EndingCatalog.Find(EndingIds.Debt);
            Assert.AreEqual(bad1.DisplayName, _rig.Gui.PanelTitle, "F-012 AC-09: ending name as title");
            Assert.AreEqual(RunEndReason.Bankrupt, _rig.Snap.EndReason);
            Assert.AreEqual(1, _rig.App.Sound.Count(SoundIds.PaperUnfold), "closing the receipt is silent");

            _rig.Key(GameKeys.Enter);                     // A3-17: Enter = first button = RestoreChapter (chapter 1)
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.AreEqual(1, _rig.Snap.Day, "F-012 AC-05: back to the day-1 morning");
            Assert.AreEqual(1, _rig.Snap.RetryCount);
            Assert.AreEqual(-1.6f, _rig.App.CharacterPosition.x, 0.05f);
            Assert.AreEqual(90f, _rig.App.CharacterYaw, 0.01f);
        }

        [Test]
        public void F003_AC09_DoorOutsideTheRange_NoPrompt_EOpensNoLetters()
        {
            _rig = new WorkshopRig();
            var door = RoomLayout.InteractPoint(InteractTargets.Door);
            _rig.Place(door.X, door.Y + RoomLayout.InteractRange + 0.15, 180f);
            _rig.Idle(0.02f);
            Assert.AreNotEqual(InteractTargets.Door, _rig.App.InteractCandidate, "outside the range");
            Assert.IsFalse(_rig.Shows("E: 편지 보기"));
            _rig.Key(GameKeys.Interact);
            Assert.AreNotEqual(Overlay.Letters, _rig.Flow.Overlay);

            _rig.Place(door.X, door.Y + 1.1, 180f);
            _rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Door, _rig.App.InteractCandidate, "1.1 m is inside");
            Assert.IsTrue(_rig.Shows("E: 편지 보기"));
            Assert.IsTrue(_rig.Flow.Snapshot.Day == 1 && _rig.Flow.Overlay == Overlay.None);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(Overlay.Letters, _rig.Flow.Overlay);
            CollectionAssert.AreEqual(new[] { StoryBeatIds.S1 }, _rig.Flow.LetterIds.ToArray());
        }
    }
}
