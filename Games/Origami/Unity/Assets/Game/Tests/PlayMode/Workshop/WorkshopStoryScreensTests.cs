using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Room;
using Origami.Core.Screens;
using Origami.Core.Story;
using Origami.Core.Texts;
using Origami.Runtime.Audio;
using Origami.Runtime.UI;
using Origami.Tests.PlayMode.WorldTests;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// v3 T11 (ORIGAMI-052) in the integrated app: the finished story card (C-394: title + mark for the letter / receipts), the
    /// letters list at the door (F-015 AC-06: S1 and S3 after the F-001 AC-08 quota), the settlement's emphasised quota line
    /// (F-011 AC-09, paid and failed), the result title (F-012 AC-09), the counter receipt of a quota morning (CONTENT §6.8) and the
    /// day-13 boss eve (F-003 AC-09 prompts "E: 마지막 밤" at the table and none at the bed, the <c>BossEveHint</c>, the counter's
    /// lamp-oil button F-016 AC-08 with one coin, F-014 AC-04). Driven by ProcessFrame with dt 0.02; the 12-day run to the boss eve
    /// goes through the public <see cref="ScreenFlow"/> commands (the same script as the Core <c>BossFlowTests.ToBossEve</c>).
    /// </summary>
    public class WorkshopStoryScreensTests
    {
        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        private static string Text(string beat) => StoryCatalog.Find(beat).Text;

        private string[] PanelLabels => _rig.Gui.PanelButtons.Select(b => b.Label).ToArray();

        /// <summary>F-001 AC-08 through the rig up to the open night-3 settlement (day 1 Ref(plane) × 6, Night, Night, Sleep(yes)).</summary>
        private void ToNight3Settlement()
        {
            _rig.Sit();
            for (int i = 0; i < 6; i++) _rig.Ref(ModelIds.Plane);
            _rig.Night();
            _rig.Night();
            Assert.AreEqual(3, _rig.Snap.Day);
            _rig.Place(-1.5, 1.5);
            _rig.Key(GameKeys.Interact);
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Settlement, _rig.Flow.Overlay);
        }

        // ------------------------------------------------------------------ story card, letters (C-394, F-015 AC-06)

        [Test]
        public void C394_S1Card_TitleLetter_WithTheWaxSeal()
        {
            _rig = new WorkshopRig(ackStory: false);
            _rig.Idle(0.02f);
            Assert.IsTrue(_rig.Gui.StoryCardShown);
            Assert.AreEqual(WorkshopTexts.LetterTitle, _rig.Gui.PanelTitle);
            Assert.AreEqual("편지", WorkshopTexts.LetterTitle);
            Assert.AreEqual(OrigamiGui.StoryMark.Seal, _rig.Gui.StoryCardMark);
            Assert.IsTrue(_rig.Shows(Text(StoryBeatIds.S1)));
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(OrigamiGui.StoryMark.None, _rig.Gui.StoryCardMark);
            Assert.AreEqual("", _rig.Gui.PanelTitle);
        }

        [Test]
        public void StoryTitles_PerBeat()
        {
            Assert.AreEqual("편지", OrigamiGui.StoryTitle(StoryBeatIds.S1));
            Assert.AreEqual("영수증 · 30원", OrigamiGui.StoryTitle(StoryBeatIds.S3));
            Assert.AreEqual("영수증 · 100원", OrigamiGui.StoryTitle(StoryBeatIds.S5));
            Assert.AreEqual("영수증 · 260원", OrigamiGui.StoryTitle(StoryBeatIds.S7));
            Assert.AreEqual("영수증 · 610원", OrigamiGui.StoryTitle(StoryBeatIds.S8));
            Assert.AreEqual("밤손님", OrigamiGui.StoryTitle(StoryBeatIds.S9));
            Assert.AreEqual(StoryCatalog.LastPageTitle, OrigamiGui.StoryTitle(StoryBeatIds.S10));
            Assert.AreEqual("밤손님", OrigamiGui.StoryTitle(StoryBeatIds.S11));
            Assert.AreEqual("", OrigamiGui.StoryTitle(StoryBeatIds.S2), "a prop beat has no card");
            Assert.AreEqual("", OrigamiGui.StoryTitle(null));
            Assert.AreEqual("", OrigamiGui.StoryTitle("S99"));
        }

        [Test]
        public void F011_AC09_F015_AC06_PaidQuotaLineInGold_ThenTheS3Receipt_ThenTheDoorListsS1AndS3()
        {
            _rig = new WorkshopRig();
            ToNight3Settlement();
            CollectionAssert.AreEqual(new[] { "빚 30원 냄 → 남은 돈 12원" }, _rig.Gui.EmphasizedLines.ToArray(), "F-011 AC-09 quota line stands out");
            Assert.IsTrue(_rig.Shows("빚 30원 냄 → 남은 돈 12원"));

            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay);
            Assert.AreEqual(StoryBeatIds.S3, _rig.Flow.CurrentBeatId);
            Assert.AreEqual("영수증 · 30원", _rig.Gui.PanelTitle, "the receipt card's title");
            Assert.AreEqual(OrigamiGui.StoryMark.Coin, _rig.Gui.StoryCardMark);
            CollectionAssert.IsEmpty(_rig.Gui.EmphasizedLines.ToArray());
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(4, _rig.Snap.Day);

            // F-015 AC-06: at the door (1.1 m) "E: 편지 보기", E → the list has S1 and S3.
            var door = RoomLayout.InteractPoint(InteractTargets.Door);
            _rig.Place(door.X, door.Y + 1.05, 180f);
            _rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Door, _rig.App.InteractCandidate, "inside 1.1 m");
            Assert.IsTrue(_rig.Shows("E: 편지 보기"));
            var before = _rig.Snap;
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(Overlay.Letters, _rig.Flow.Overlay);
            Assert.AreSame(before, _rig.Snap, "no rule state change");
            CollectionAssert.AreEqual(new[] { StoryBeatIds.S1, StoryBeatIds.S3 }, _rig.Flow.LetterIds.ToArray());
            CollectionAssert.AreEqual(new[] { "첫 편지", "영수증 1", WorkshopTexts.Close }, PanelLabels);
            Assert.AreEqual(WorkshopTexts.LettersTitle, _rig.Gui.PanelTitle);
            Assert.IsFalse(_rig.Gui.StoryCardShown, "the list itself is not a card");

            Assert.IsTrue(_rig.Gui.Press("영수증 1"));
            Assert.AreEqual(StoryBeatIds.S3, _rig.Flow.SelectedLetterId);
            Assert.IsTrue(_rig.Gui.StoryCardShown);
            Assert.AreEqual(Text(StoryBeatIds.S3), _rig.Gui.StoryText);
            Assert.AreEqual("영수증 · 30원", _rig.Gui.PanelTitle);
            Assert.AreEqual(OrigamiGui.StoryMark.Coin, _rig.Gui.StoryCardMark);
            Assert.IsTrue(_rig.Gui.Press("첫 편지"));
            Assert.AreEqual(Text(StoryBeatIds.S1), _rig.Gui.StoryText);
            Assert.AreEqual("편지", _rig.Gui.PanelTitle);
            Assert.AreEqual(OrigamiGui.StoryMark.Seal, _rig.Gui.StoryCardMark);
            Assert.AreSame(before, _rig.Snap, "reading changes no rule state");
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "E closes the list");
        }

        [Test]
        public void CounterOnAQuotaMorning_ShowsTheReceiptSentence_NotOnOtherDays()
        {
            _rig = new WorkshopRig();
            var counter = RoomLayout.InteractPoint(InteractTargets.Counter);
            _rig.Place(counter.X, counter.Y);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Counter, _rig.Mode);
            Assert.IsFalse(_rig.Shows(Text(StoryBeatIds.S3)), "day 1: no receipt");
            CollectionAssert.AreEqual(new[] { WorkshopTexts.Close }, PanelLabels, "no oil button before day 13");
            _rig.Key(GameKeys.Escape);

            ToNight3Settlement();
            _rig.Key(GameKeys.Enter);
            _rig.CloseStories();
            Assert.AreEqual(4, _rig.Snap.Day);
            _rig.Place(counter.X, counter.Y);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Counter, _rig.Mode);
            foreach (var line in GameTexts.CounterLines(_rig.Snap)) Assert.IsTrue(_rig.Shows(line), line);
            Assert.IsTrue(_rig.Shows("영수증 · 30원"), "CONTENT §6.8 receipt on the counter screen");
            Assert.IsTrue(_rig.Shows(Text(StoryBeatIds.S3)));
            Assert.IsTrue(_rig.World().StoryProps.ReceiptVisible, "the receipt prop on the counter");
        }

        // ------------------------------------------------------------------ failed quota, result (F-011 AC-09, F-012 AC-09)

        [Test]
        public void F011_AC09_F012_AC09_FailedQuotaLineInGold_ThenTheResultTitledWithTheEnding()
        {
            _rig = new WorkshopRig();
            for (int day = 1; day <= 3; day++)
            {
                _rig.Place(-1.5, 1.5);
                _rig.Key(GameKeys.Interact);
                _rig.Key(GameKeys.Enter);
                Assert.AreEqual(Overlay.Settlement, _rig.Flow.Overlay);
                if (day < 3)
                {
                    CollectionAssert.IsEmpty(_rig.Gui.EmphasizedLines.ToArray(), "no quota on night " + day);
                    _rig.Key(GameKeys.Enter);
                }
            }
            CollectionAssert.AreEqual(new[] { "빚 30원 — 모자람 10원" }, _rig.Gui.EmphasizedLines.ToArray());
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Result, _rig.Flow.Overlay);
            var bad1 = EndingCatalog.Find(EndingIds.Debt);
            Assert.AreEqual(bad1.DisplayName, _rig.Gui.PanelTitle, "F-012 AC-09: the ending name is the title");
            Assert.IsTrue(_rig.Shows(bad1.Text));
            Assert.IsTrue(_rig.Shows("1장 " + GameTexts.ChapterName(1) + "에서 멈췄어요"));
            CollectionAssert.AreEqual(GameTexts.ResultButtons(_rig.Snap).ToArray(), PanelLabels);
            Assert.AreEqual("이 장 다시 하기 (1장)", PanelLabels[0]);
            Assert.IsTrue(_rig.Gui.Press(PanelLabels[0]), "「이 장 다시 하기」");
            _rig.Idle(0.02f);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.AreEqual(1, _rig.Snap.Day);
            Assert.AreEqual(1, _rig.Snap.RetryCount);
            Assert.AreEqual(-1.6f, _rig.App.CharacterPosition.x, 0.05f, "the chapter's first morning: start position");
            Assert.AreEqual(90f, _rig.App.CharacterYaw, 0.01f, "yaw 90°");
            Assert.AreEqual("", _rig.Gui.PanelTitle);
        }

        // ------------------------------------------------------------------ day 13 (F-003 AC-09, F-013, F-016 AC-08, F-014 AC-04)

        private static readonly string[] B1Day =
            { ModelIds.House, ModelIds.Plane, ModelIds.Envelope, ModelIds.Hat, ModelIds.House, ModelIds.Plane };

        private static readonly string[] B6Day =
            { ModelIds.Cicada, ModelIds.Tulip, ModelIds.Cicada, ModelIds.Tulip, ModelIds.House, ModelIds.Plane };

        private static void Ok(CommandResult r, string what) => Assert.IsTrue(r.Accepted, what + ": " + r.Reason);

        private static void FlowDay(ScreenFlow f, string[] models)
        {
            Ok(f.Interact(InteractTargets.Table), "sit");
            foreach (var m in models)
            {
                Ok(f.TakeSheet(), "take");
                foreach (var step in ModelCatalog.Find(m).Steps)
                {
                    var r = step.Kind == FoldStepKind.Crease ? f.Crease(step.Grab, step.Drop, step.Layers)
                        : step.Kind == FoldStepKind.Flip ? f.Flip()
                        : f.Fold(step.Grab, step.Drop, step.Mountain, step.Layers);
                    Ok(r, m);
                }
                Ok(f.Finish(), "finish " + m);
            }
            Ok(f.StandUp(), "stand");
            Ok(f.Interact(InteractTargets.Bed), "bed");
            Ok(f.Sleep(true), "sleep");
            f.AcknowledgeSettlement();
            for (int i = 0; i < 8 && f.Overlay == Overlay.Story; i++) f.AcknowledgeStory();
            Assert.IsFalse(f.Snapshot.IsEnded, "day " + f.Snapshot.Day);
        }

        /// <summary>The 12 scripted days (B1 days 1–5, buy B6 on day 6, B6 days 6–12) to the boss eve, then one app frame.</summary>
        private void ToBossEve()
        {
            var f = _rig.Flow;
            for (int d = 1; d <= 5; d++) FlowDay(f, B1Day);
            Ok(f.Interact(InteractTargets.Bookshelf), "shelf");
            Ok(f.BuyBook(BookIds.B6), "B6");
            Ok(f.CloseBook(), "close");
            for (int d = 6; d <= 12; d++) FlowDay(f, B6Day);
            _rig.Idle(1f);   // the first observation after the script, then any scheduled sound plays out
            Assert.AreEqual(RuleConstants.BossDay, _rig.Snap.Day);
            Assert.AreEqual(4, _rig.Snap.QuotasPaidCount);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.GreaterOrEqual(_rig.Snap.Money, RuleConstants.LampOilPrice);
        }

        [Test]
        public void Day13_BossEveHint_TablePromptLastNight_BedNoPrompt_CounterOilButtonOneCoin()
        {
            _rig = new WorkshopRig();
            ToBossEve();

            // F-013 / C-394: the boss-eve hint while walking.
            Assert.IsTrue(_rig.Flow.BossEveHintVisible);
            Assert.IsTrue(_rig.Shows(GameTexts.BossEveHint), "\"테이블에서 E: 마지막 밤\"");

            // F-003 AC-09: table range → "E: 마지막 밤"; bed range → no prompt.
            var table = RoomLayout.InteractPoint(InteractTargets.Table);
            _rig.Place(table.X, table.Y - 0.5, 0f);
            _rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Table, _rig.App.InteractCandidate);
            Assert.IsTrue(_rig.Shows("E: 마지막 밤"));
            Assert.IsFalse(_rig.Shows("E: 앉기"), "not the day-1..12 prompt");
            var bed = RoomLayout.InteractPoint(InteractTargets.Bed);
            _rig.Place(bed.X, bed.Y);
            _rig.Idle(0.02f);
            Assert.AreNotEqual(InteractTargets.Bed, _rig.App.InteractCandidate, "day 13: the bed is no candidate");
            Assert.IsFalse(_rig.Shows(GameTexts.InteractPrompt(InteractTargets.Bed, 1)), "no bed prompt");
            Assert.AreEqual("", GameTexts.InteractPrompt(InteractTargets.Bed, RuleConstants.BossDay));

            // Counter: the S8 receipt of the 13th morning and the oil button (F-016 AC-08).
            var counter = RoomLayout.InteractPoint(InteractTargets.Counter);
            _rig.Place(counter.X, counter.Y);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Counter, _rig.Mode);
            Assert.IsTrue(_rig.Shows("마지막 밤 판매대"));
            Assert.IsTrue(_rig.Shows("등불 기름 100원"));
            Assert.IsTrue(_rig.Shows("영수증 · 610원"));
            Assert.IsTrue(_rig.Shows(Text(StoryBeatIds.S8)));
            CollectionAssert.AreEqual(new[] { "기름 사기 (100)", WorkshopTexts.Close }, PanelLabels);
            var props = _rig.World().StoryProps;
            Assert.IsTrue(props.OilVisible);
            Assert.IsTrue(props.OilPriceVisible);

            int money = _rig.Snap.Money;
            _rig.App.Sound.ClearRequests();
            Assert.IsTrue(_rig.Gui.Press(WorkshopTexts.BuyLampOil));
            _rig.Idle(0.02f);
            Assert.IsTrue(_rig.Snap.LampOil, "BuyLampOil accepted");
            Assert.AreEqual(money - RuleConstants.LampOilPrice, _rig.Snap.Money);
            Assert.AreEqual(RuleConstants.LampOilPrice, _rig.Snap.TotalOilCost);
            Assert.AreEqual(1, _rig.App.Sound.Count(SoundIds.Coin), "F-014 AC-04: one coin per BuyLampOil");
            CollectionAssert.AreEqual(new[] { WorkshopTexts.Close }, PanelLabels, "bought: the button is gone");
            Assert.IsTrue(_rig.Shows("등불 기름 있음"));
            Assert.IsFalse(props.OilPriceVisible, "the price card leaves the bottle");
            Assert.IsTrue(props.OilVisible);

            // A second purchase is refused by Core (AlreadyOwned): no coin.
            var again = _rig.Flow.BuyLampOil();
            Assert.AreEqual(RejectReason.AlreadyOwned, again.Reason);
            _rig.Idle(0.1f);
            Assert.AreEqual(1, _rig.App.Sound.Count(SoundIds.Coin));
            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
        }
    }
}
