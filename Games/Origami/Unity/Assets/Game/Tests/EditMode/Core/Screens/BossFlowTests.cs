using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Core.Texts;
using static Origami.Tests.Screens.FlowScenarios;

namespace Origami.Tests.Screens
{
    // C-371 boss part [T6, ORIGAMI-047]: the boss keys (Walking E on the day-13 table = StartBoss, the boss-mode row), pause in the
    // boss night (A3-18), the S9·S10·S11 overlays and Result after them (A3-16), Result at once after a BossLost without a beat,
    // Enter on Result (A3-17: BAD-2 → RestoreChapter, GOOD → new run), the lamp-oil button, BossEveHintVisible (F-013) and the
    // "아직 모자라" Info message (F-016). ScreenFlow always starts a real run, so the day-13 eve is reached by a scripted 12-day run
    // through the flow (B1 → B6 bought on day 6; only models present at T6: B1, dog, tulip, cicada — A3-15).
    public class BossFlowTests
    {
        private static void Day(ScreenFlow f, params string[] models)
        {
            Sit(f);
            foreach (var m in models) Ref(f, m);
            Night(f);
            Assert.IsFalse(f.Snapshot.IsEnded, "day " + f.Snapshot.Day);
        }

        private static readonly string[] B1Day =
            { ModelIds.House, ModelIds.Plane, ModelIds.Envelope, ModelIds.Hat, ModelIds.House, ModelIds.Plane };

        private static readonly string[] B6Day =
            { ModelIds.Cicada, ModelIds.Tulip, ModelIds.Cicada, ModelIds.Tulip, ModelIds.House, ModelIds.Plane };

        /// <summary>A scripted run through the flow to the day-13 morning (the boss eve), all four quotas paid.</summary>
        internal static ScreenFlow ToBossEve()
        {
            var f = NewFlow();
            for (int d = 1; d <= 5; d++) Day(f, B1Day);
            Assert.AreEqual(6, f.Snapshot.Day);
            Ok(f.Interact(InteractTargets.Bookshelf), "Shelf");
            Ok(f.BuyBook(BookIds.B6), "BuyBook(B6)");
            Ok(f.CloseBook(), "CloseBook");
            for (int d = 6; d <= 12; d++) Day(f, B6Day);
            var s = f.Snapshot;
            Assert.AreEqual(RuleConstants.BossDay, s.Day);
            Assert.AreEqual(4, s.QuotasPaidCount);
            Assert.AreEqual(RuleConstants.DebtTotal, s.QuotasPaidTotal);
            Assert.AreEqual(5, s.RetryChapter, "boss-eve snapshot");
            Assert.AreEqual(WorkshopMode.Walking, s.Mode);
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.GreaterOrEqual(s.Money, RuleConstants.LampOilPrice, "the scripted run can afford the oil");
            return f;
        }

        [Test]
        public void F013_BossEveHint_AndTheDay13Walking_Keys()
        {
            var f = ToBossEve();
            Assert.IsTrue(f.BossEveHintVisible);
            Assert.IsFalse(f.WalkHintVisible, "sat before");
            var before = f.Snapshot;
            Assert.IsTrue(f.ProcessKeys(GameKeys.Interact, InteractTargets.Bed), "bed E means something (rejected, silent)");
            Assert.AreSame(before, f.Snapshot, "no sleeping on day 13");

            // the counter: lamp oil
            Assert.IsTrue(f.ProcessKeys(GameKeys.Interact, InteractTargets.Counter));
            Assert.AreEqual(WorkshopMode.Counter, f.Snapshot.Mode);
            Assert.IsFalse(f.BossEveHintVisible, "not walking");
            Assert.AreEqual("등불 기름 " + RuleConstants.LampOilPrice + "원", GameTexts.CounterLines(f.Snapshot).Last());
            int money = f.Snapshot.Money;
            Ok(f.BuyLampOil(), "BuyLampOil");
            Assert.AreEqual(money - 100, f.Snapshot.Money);
            Assert.AreEqual(RejectReason.AlreadyOwned, f.BuyLampOil().Reason);
            Assert.AreEqual(MessageKind.Reject, f.Message.Kind);
            Assert.AreEqual("이미 가지고 있어요", f.Message.Text);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Escape, null));
            Assert.AreEqual(WorkshopMode.Walking, f.Snapshot.Mode);
            Assert.IsTrue(f.BossEveHintVisible, "back to walking before the table");

            // pause and overlays block the boss commands without Core
            f.OpenPause();
            Assert.AreEqual(RejectReason.WrongMode, f.StartBoss().Reason);
            Assert.AreEqual(RejectReason.WrongMode, f.BuyLampOil().Reason);
            f.ClosePause();

            // walking E on the day-13 table = StartBoss → the S9 story overlay
            Assert.IsTrue(f.ProcessKeys(GameKeys.Interact, InteractTargets.Table));
            Assert.AreEqual(WorkshopMode.Boss, f.Snapshot.Mode);
            Assert.AreEqual(11, f.Snapshot.Boss.SheetsLeft, "with oil");
            Assert.AreEqual(Overlay.Story, f.Overlay);
            Assert.AreEqual("S9", f.CurrentBeatId);
            Assert.IsFalse(f.BossEveHintVisible);
            Assert.IsFalse(f.ProcessKeys(GameKeys.Enter, null), "Enter does nothing on a story card");
            Assert.IsTrue(f.ProcessKeys(GameKeys.Interact, null));
            Assert.AreEqual(Overlay.None, f.Overlay);
        }

        [Test]
        public void N1_RejectedStartBoss_KeepsTheBossEveHint()
        {
            // review ORIGAMI-047 N-1: a StartBoss that Core rejects (here: at the counter, WrongMode) is not "the table E done".
            var f = ToBossEve();
            Assert.IsTrue(f.ProcessKeys(GameKeys.Interact, InteractTargets.Counter));
            Assert.AreEqual(WorkshopMode.Counter, f.Snapshot.Mode);
            Assert.AreEqual(RejectReason.WrongMode, f.StartBoss().Reason);
            Assert.IsNull(f.Snapshot.Boss);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Escape, null));
            Assert.AreEqual(WorkshopMode.Walking, f.Snapshot.Mode);
            Assert.IsTrue(f.BossEveHintVisible, "the rejected StartBoss must not hide the hint");
        }

        [Test]
        public void C371_BossModeKeys()
        {
            var f = ToBossEve();
            Ok(f.StartBoss(), "StartBoss");
            CollectionAssert.AreEqual(new[] { "S9" }, AckStory(f));

            Assert.IsFalse(f.ProcessKeys(GameKeys.StandUp, null), "no Q in the boss night");
            Assert.IsFalse(f.ProcessKeys(GameKeys.SkipGuide, null));
            Assert.IsFalse(f.ProcessKeys(GameKeys.Interact, InteractTargets.Table));
            Assert.IsFalse(f.ProcessKeys(GameKeys.PageRight, null), "book closed");
            Assert.AreEqual(WorkshopMode.Boss, f.Snapshot.Mode);

            Assert.IsTrue(f.ProcessKeys(GameKeys.Book, null));
            Assert.IsTrue(f.Snapshot.BookOpen);
            Assert.IsTrue(f.ProcessKeys(GameKeys.PageRight, null));
            Assert.AreEqual(2, f.Snapshot.BookPage);
            Assert.IsTrue(f.ProcessKeys(GameKeys.PageLeft, null));
            Assert.AreEqual(0, f.Snapshot.BookPage);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Book, null));
            Assert.IsFalse(f.Snapshot.BookOpen);

            Assert.IsTrue(f.ProcessKeys(GameKeys.TakeSheet, null));
            Assert.IsNotNull(f.Snapshot.Sheet);
            Assert.AreEqual(SheetChangeKind.Taken, f.LastSheetChange.Kind);
            Assert.AreEqual(8, f.Snapshot.Boss.SheetsLeft);
            Ok(f.Fold(V(-1, 1), V(-1, -1), false, 0));
            Assert.IsTrue(f.ProcessKeys(GameKeys.Flip, null));
            Assert.IsTrue(f.ProcessKeys(GameKeys.Undo, null));
            Assert.IsTrue(f.ProcessKeys(GameKeys.Unfold, null));
            Assert.IsTrue(f.ProcessKeys(GameKeys.Enter, null), "Enter = Finish (rejected: no folds)");
            Assert.AreEqual("아직 접지 않았어요", f.Message.Text);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Discard, null));
            Assert.IsNull(f.Snapshot.Sheet);
            Assert.AreEqual(SheetChangeKind.Removed, f.LastSheetChange.Kind);

            // Esc = pause (A3-18); Esc closes it; the boss goes on
            Assert.IsTrue(f.ProcessKeys(GameKeys.Escape, null));
            Assert.AreEqual(Overlay.PauseMenu, f.Overlay);
            Assert.AreEqual(RejectReason.WrongMode, f.TakeSheet().Reason, "pause blocks the boss commands");
            Assert.IsTrue(f.ProcessKeys(GameKeys.Escape, null));
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.AreEqual(WorkshopMode.Boss, f.Snapshot.Mode);
        }

        [Test]
        public void A3_16_A3_17_LoseThenRestore_ThenWin_ThenNewRun()
        {
            var f = ToBossEve();
            var eve = f.Snapshot;
            Ok(f.StartBoss(), "StartBoss");
            AckStory(f);
            for (int i = 0; i < 9; i++)
            {
                Take(f);
                Ok(f.Discard(), "Discard");
            }
            // BossLost without a story beat → Result at once
            Assert.AreEqual(RunEndReason.BossLost, f.Snapshot.EndReason);
            Assert.AreEqual(Overlay.Result, f.Overlay);
            CollectionAssert.AreEqual(new[] { "마지막 밤 다시 하기", "처음부터" }, GameTexts.ResultButtons(f.Snapshot));
            Assert.IsTrue(f.ProcessKeys(GameKeys.Enter, null), "Enter = the first button: RestoreChapter (BAD-2)");
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.AreEqual(WorkshopMode.Walking, f.Snapshot.Mode);
            Assert.AreEqual(13, f.Snapshot.Day);
            Assert.IsNull(f.Snapshot.Boss);
            Assert.AreEqual(eve.Money, f.Snapshot.Money);
            Assert.AreEqual(1, f.Snapshot.RetryCount);
            Assert.AreEqual(SheetChangeKind.Reset, f.LastSheetChange.Kind);
            Assert.IsTrue(f.BossEveHintVisible, "a restored eve is a new morning");

            // win: S9, four hits (S10 on the last), the dragon (S11), then Result; Enter there = new run (no retry after a win)
            Assert.IsTrue(f.ProcessKeys(GameKeys.Interact, InteractTargets.Table));
            CollectionAssert.AreEqual(new[] { "S9" }, AckStory(f));
            var demands = f.Snapshot.Boss.Demands;
            for (int i = 0; i < 3; i++) Ref(f, demands[i]);
            Assert.AreEqual(Overlay.None, f.Overlay);
            var last = Ref(f, demands[3]);
            Assert.AreEqual(BossPhase.Dragon, f.Snapshot.Boss.Phase, "the four ★3 hits bring HP 12 to 0 (R-025)");
            CollectionAssert.AreEqual(new[] { "S10" }, last.Beats);
            Assert.AreEqual(Overlay.Story, f.Overlay);
            Assert.AreEqual("S10", f.CurrentBeatId);
            Assert.AreEqual(RejectReason.WrongMode, f.TakeSheet().Reason, "the S10 card blocks commands");
            CollectionAssert.AreEqual(new[] { "S10" }, AckStory(f));
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.IsTrue(f.Snapshot.BossPageAvailable);
            Ok(f.OpenBook(BookIds.Boss), "OpenBook(BOSS)");

            // dragon ★1 → "아직 모자라" (Info), lamps unchanged
            Take(f);
            var dragon = ModelCatalog.Find(ModelIds.Dragon);
            for (int i = 0; i < 7; i++) Apply(f, dragon.Steps[i]);
            Ok(f.Fold(V(1, 1), V(-0.1, -0.1), false, 0));
            int lamps = f.Snapshot.Boss.Lamps;
            Ok(f.Finish(), "Finish dragon ★1");
            Assert.AreEqual(MessageKind.Info, f.Message.Kind);
            Assert.AreEqual(GameTexts.DragonTooWeak, f.Message.Text);
            Assert.AreEqual(lamps, f.Snapshot.Boss.Lamps);
            Assert.AreEqual(Overlay.None, f.Overlay);

            var win = Ref(f, ModelIds.Dragon);
            Assert.AreEqual(MessageKind.Recognition, f.Message.Kind, "a dragon ★3 shows the recognition line");
            CollectionAssert.AreEqual(new[] { "S11" }, win.Beats);
            Assert.AreEqual(Overlay.Story, f.Overlay);
            Assert.AreEqual("S11", f.CurrentBeatId);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Escape, null));
            Assert.AreEqual(Overlay.Result, f.Overlay, "S11 → Result (A3-16)");
            Assert.AreEqual(RunEndReason.BossWon, f.Snapshot.EndReason);
            Assert.AreEqual(EndingIds.Dawn, f.Snapshot.EndingId, "two books → GOOD");
            Assert.AreEqual(RejectReason.NoRetry, f.RestoreChapter().Reason);
            Assert.AreEqual(Overlay.Result, f.Overlay);
            Assert.IsTrue(f.ProcessKeys(GameKeys.Enter, null), "Enter = 처음부터 (A3-17)");
            Assert.AreEqual(1, f.Snapshot.Day);
            Assert.AreEqual(0, f.Snapshot.RetryCount);
            Assert.AreEqual(Overlay.Story, f.Overlay);
            Assert.AreEqual("S1", f.CurrentBeatId);
            Assert.IsFalse(f.BossEveHintVisible);
        }

        [Test]
        public void F013_BossNoSheetsLeftWording_IsUsedForRejectionsInBossMode()
        {
            // NoSheetsLeft cannot happen in a real boss night (the last sheet ends it); the flow passes the mode to the text
            // function, checked here with a Seated rejection for contrast.
            var f = NewFlow();
            Sit(f);
            for (int i = 0; i < 6; i++)
            {
                Take(f);
                Ok(f.Discard());
            }
            Assert.AreEqual(RejectReason.NoSheetsLeft, f.TakeSheet().Reason);
            Assert.AreEqual("오늘은 종이를 다 썼어요. 침대에서 쉬세요", f.Message.Text);
            Assert.AreEqual("종이가 더 없어요",
                GameTexts.RejectMessage(RejectReason.NoSheetsLeft, Origami.Core.Folding.FoldError.None, WorkshopMode.Boss));
        }
    }
}
