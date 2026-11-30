using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Game;
using Origami.Core.Recognition;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // F-016 AC-01~AC-10 at game level (R-025, R-026, C-350 "보스"), F-008 AC-05 (boss part), F-012 AC-01·AC-02 at game level
    // (TRUE / GOOD / epilogue / BAD-2), F-015 AC-05 (S9·S10·S11), A3-6 (a boss sheet is not the tutorial sheet) and
    // R-025 "다른 점" 5 (the boss never changes completions, sales or failures). [T6, ORIGAMI-047]
    public class F016BossTests
    {
        private static readonly string[] OnlyB1 = { BookIds.B1 };

        /// <summary>F-016 AC-01 start state: Eve(150, {B1}, {plane 10, house 3}).</summary>
        private static OrigamiGame Ac01Eve() => Eve(150, OnlyB1, (ModelIds.Plane, 10), (ModelIds.House, 3));

        private static CommandResult StartBoss(OrigamiGame g) => Ok(g, g.StartBoss(), "StartBoss");

        private static OrigamiGame Ac01()
        {
            var g = Ac01Eve();
            StartBoss(g);
            return g;
        }

        /// <summary>AC-02 phase 1: four ★3 hits (plane, house, envelope, hat) — the last one returns [S10].</summary>
        private static CommandResult FourHits(OrigamiGame g)
        {
            CommandResult r = null;
            foreach (var m in new[] { ModelIds.Plane, ModelIds.House, ModelIds.Envelope, ModelIds.Hat }) r = Ref(g, m);
            return r;
        }

        /// <summary>CONTENT §4.3 T-02: dragon steps 1~7, the tail to (−0.1, −0.1) → dragon ★1 (0.888).</summary>
        private static CommandResult DragonStar1(OrigamiGame g)
        {
            Take(g);
            FoldSteps(g, ModelIds.Dragon, 1, 7);
            Fold(g, V(1, 1), V(-0.1, -0.1));
            return Finish(g);
        }

        /// <summary>Dragon steps 1~7, the tail to (0, 0) → dragon ★2 (0.945).</summary>
        private static CommandResult DragonStar2(OrigamiGame g)
        {
            Take(g);
            FoldSteps(g, ModelIds.Dragon, 1, 7);
            Fold(g, V(1, 1), V(0, 0));
            return Finish(g);
        }

        private static void AssertRecordsUnchanged(GameSnapshot before, GameSnapshot after)
        {
            Assert.IsTrue(before.Completions.Equals(after.Completions), "completions unchanged");
            Assert.IsTrue(before.Sales.Equals(after.Sales), "sales unchanged");
            Assert.AreEqual(before.FailureCount, after.FailureCount, "failures unchanged");
            Assert.AreEqual(before.Money, after.Money, "money unchanged");
            Assert.AreEqual(before.TotalPaperCost, after.TotalPaperCost, "boss sheets are free");
            Assert.AreEqual(0, after.Display.Count, "nothing displayed");
        }

        // ------------------------------------------------------------------------------------------------ AC-01

        [Test]
        public void F016_AC01_StartBoss()
        {
            var g = Ac01Eve();
            Assert.IsNull(g.Snapshot.Boss, "before StartBoss");
            Assert.IsFalse(g.Snapshot.BossPageAvailable);
            var r = StartBoss(g);
            CollectionAssert.AreEqual(new[] { "S9" }, r.Beats, "F-015 AC-05");
            var s = g.Snapshot;
            Assert.AreEqual(WorkshopMode.Boss, s.Mode);
            Assert.IsFalse(s.BookOpen, "book closed");
            Assert.IsFalse(s.BookVisible);
            var b = s.Boss;
            Assert.AreEqual(BossPhase.Demands, b.Phase);
            Assert.AreEqual(12, b.Hp);
            Assert.AreEqual(3, b.Lamps);
            Assert.AreEqual(9, b.SheetsLeft);
            Assert.AreEqual(9, b.SheetsTotal);
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, b.Demands);
            Assert.AreEqual("plane", b.CurrentDemandId);
            Assert.IsFalse(s.BossPageAvailable);
            Assert.AreEqual(0, s.SheetsLeft, "day 13: no work sheets");
            Assert.AreEqual(13, s.Day);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7", "S8", "S9" }, s.StoryLog);
        }

        // ------------------------------------------------------------------------------------------------ AC-02 / AC-03

        [Test]
        public void F016_AC02_WinGood()
        {
            var g = Ac01Eve();
            var before = g.Snapshot;
            StartBoss(g);
            Ref(g, ModelIds.Plane);
            Assert.AreEqual((9, 8, "house"), (g.Snapshot.Boss.Hp, g.Snapshot.Boss.SheetsLeft, g.Snapshot.Boss.CurrentDemandId));
            Ref(g, ModelIds.House);
            Assert.AreEqual(6, g.Snapshot.Boss.Hp);
            Ref(g, ModelIds.Envelope);
            Assert.AreEqual(3, g.Snapshot.Boss.Hp);
            var hit = Ref(g, ModelIds.Hat);
            CollectionAssert.AreEqual(new[] { "S10" }, hit.Beats, "F-015 AC-05: the Finish that brought HP to 0");
            var s = g.Snapshot;
            Assert.AreEqual(0, s.Boss.Hp);
            Assert.AreEqual(BossPhase.Dragon, s.Boss.Phase);
            Assert.IsNull(s.Boss.CurrentDemandId);
            Assert.IsTrue(s.BossPageAvailable, "BOSS readable");
            Assert.AreEqual(WorkshopMode.Boss, s.Mode);

            var win = Ref(g, ModelIds.Dragon);
            Assert.AreEqual(ModelIds.Dragon, win.Recognition.ModelId);
            Assert.AreEqual(Grade.Star3, win.Recognition.Grade);
            CollectionAssert.AreEqual(new[] { "S11" }, win.Beats, "F-015 AC-05: the winning Finish");
            s = g.Snapshot;
            Assert.AreEqual(RunEndReason.BossWon, s.EndReason);
            Assert.AreEqual(WorkshopMode.Ended, s.Mode);
            Assert.AreEqual(EndingIds.Dawn, s.EndingId, "GOOD (one book)");
            Assert.IsFalse(s.Epilogue, "money 150 < 300");
            Assert.AreEqual(Grade.Star3, s.Boss.DragonGrade);
            Assert.AreEqual(5, s.Boss.SheetsUsed);
            Assert.AreEqual(0, s.Boss.LampsLost);
            Assert.AreEqual(4, s.Boss.Hits);
            Assert.IsTrue(s.Boss.Won);
            Assert.IsFalse(s.BossPageAvailable, "the boss night is over");
            Assert.IsFalse(s.CanRestore);
            Assert.AreEqual(150, s.Money);
            AssertRecordsUnchanged(before, s);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7", "S8", "S9", "S10", "S11" }, s.StoryLog);
        }

        [Test]
        public void F016_AC03_WinTrue_WithEpilogue()
        {
            var g = Eve(400, BookIds.Shelf.ToArray(), (ModelIds.Plane, 10), (ModelIds.House, 3));
            StartBoss(g);
            FourHits(g);
            Ref(g, ModelIds.Dragon);
            var s = g.Snapshot;
            Assert.AreEqual(EndingIds.RisingDragon, s.EndingId, "TRUE: dragon ★3 + 6 books");
            Assert.IsTrue(s.Epilogue, "money 400 ≥ 300");
            Assert.AreEqual(400, s.Money);
        }

        [Test]
        public void F012_AC01_AC02_GameLevel_GoodWithStar2_EpilogueThreshold()
        {
            // (BossWon, 300, 5, ★2) → GOOD + line; (BossWon, 299, 5, ★2) → GOOD, no line; dragon ★2 with six books → GOOD, not TRUE.
            foreach (var (money, books, epilogue) in new[] { (300, 5, true), (299, 5, false), (300, 6, true) })
            {
                var g = Eve(money, BookIds.Shelf.Take(books).ToArray());
                StartBoss(g);
                FourHits(g);
                var win = DragonStar2(g);
                Assert.AreEqual(Grade.Star2, win.Recognition.Grade);
                var s = g.Snapshot;
                Assert.AreEqual(RunEndReason.BossWon, s.EndReason, money + "/" + books);
                Assert.AreEqual(EndingIds.Dawn, s.EndingId, money + "/" + books);
                Assert.AreEqual(epilogue, s.Epilogue, money + "/" + books);
                Assert.AreEqual(Grade.Star2, s.Boss.DragonGrade);
            }
        }

        [Test]
        public void F012_AC01_AC02_GameLevel_LampsLostDoNotChangeTheEnding()
        {
            // TRUE + line with two lamps out before the win (F-012 AC-02 "꺼진 등불 0과 2로 바꿔도 결과가 같다").
            var g = Eve(300, BookIds.Shelf.ToArray());
            StartBoss(g);
            Ref(g, ModelIds.Hat);       // demand plane → miss
            Ref(g, ModelIds.Hat);       // still plane → miss
            FourHits(g);
            Ref(g, ModelIds.Dragon);
            var s = g.Snapshot;
            Assert.AreEqual(2, s.Boss.LampsLost);
            Assert.AreEqual(EndingIds.RisingDragon, s.EndingId);
            Assert.IsTrue(s.Epilogue);
        }

        // ------------------------------------------------------------------------------------------------ AC-04

        [Test]
        public void F016_AC04_WrongAndGradedDamage_LoseBad2()
        {
            var g = Ac01();
            var before = g.Snapshot;
            Ref(g, ModelIds.House);
            var b = g.Snapshot.Boss;
            Assert.AreEqual((2, 12, "plane", 8), (b.Lamps, b.Hp, b.CurrentDemandId, b.SheetsLeft));
            Ref(g, ModelIds.Plane);
            Assert.AreEqual((9, "house"), (g.Snapshot.Boss.Hp, g.Snapshot.Boss.CurrentDemandId));
            Assert.AreEqual(Grade.Star2, Var(g, 0.06).Recognition.Grade);
            Assert.AreEqual(7, g.Snapshot.Boss.Hp);
            var weak = Var(g, 0.15);
            Assert.AreEqual((ModelIds.House, Grade.Star1), (weak.Recognition.ModelId, weak.Recognition.Grade));
            Assert.AreEqual((1, 7), (g.Snapshot.Boss.Lamps, g.Snapshot.Boss.Hp));
            var dragon = Ref(g, ModelIds.Dragon);
            Assert.IsFalse(dragon.Recognition.IsPiece, "phase 1: the dragon is not a candidate → crumpled paper");
            CollectionAssert.IsEmpty(dragon.Beats);
            var s = g.Snapshot;
            Assert.AreEqual(0, s.Boss.Lamps);
            Assert.AreEqual(RunEndReason.BossLost, s.EndReason);
            Assert.AreEqual(EndingIds.FoldedNight, s.EndingId, "BAD-2");
            Assert.AreEqual(3, s.Boss.LampsLost);
            Assert.IsTrue(s.CanRestore);
            Assert.AreEqual(5, s.RetryChapter, "the boss eve");
            AssertRecordsUnchanged(before, s);
        }

        // ------------------------------------------------------------------------------------------------ AC-05

        [Test]
        public void F016_AC05_PhaseTwoRules()
        {
            var g = Ac01();
            Rejected(g, x => x.OpenBook(BookIds.Boss), RejectReason.NotAvailable, "phase 1");
            FourHits(g);
            Ok(g, g.OpenBook(BookIds.Boss));
            Assert.AreEqual(BookIds.Boss, g.Snapshot.CurrentBookId);
            Assert.IsTrue(g.Snapshot.BookOpen);
            Assert.IsTrue(g.Snapshot.BookVisible);
            Ok(g, g.TurnPage(5));
            Assert.AreEqual(4, g.Snapshot.PageOf(BookIds.Boss), "BOSS readable: the page turns");
            Ok(g, g.CloseBook());

            Ref(g, ModelIds.Plane);
            Assert.AreEqual(2, g.Snapshot.Boss.Lamps, "another model → one lamp out");
            int sheets = g.Snapshot.Boss.SheetsLeft;
            var weak = DragonStar1(g);
            Assert.AreEqual((ModelIds.Dragon, Grade.Star1), (weak.Recognition.ModelId, weak.Recognition.Grade));
            Assert.AreEqual(0.888, weak.Recognition.Score, 0.01, "CONTENT §4.3 T-02");
            Assert.AreEqual(2, g.Snapshot.Boss.Lamps, "★1: lamps unchanged");
            Assert.AreEqual(sheets - 1, g.Snapshot.Boss.SheetsLeft);
            Assert.IsFalse(g.Snapshot.IsEnded);
            Waste(g);
            Assert.AreEqual(2, g.Snapshot.Boss.Lamps, "Waste: lamps unchanged");
            Assert.IsFalse(g.Snapshot.IsEnded);
        }

        // ------------------------------------------------------------------------------------------------ AC-06 / AC-07

        [Test]
        public void F016_AC06_NineWastes_LoseOnSheets()
        {
            var g = Ac01();
            var before = g.Snapshot;
            Times(8, () => Waste(g));
            Assert.IsFalse(g.Snapshot.IsEnded, "after 8 wastes");
            Assert.AreEqual(1, g.Snapshot.Boss.SheetsLeft);
            Waste(g);
            var s = g.Snapshot;
            Assert.AreEqual(0, s.Boss.SheetsLeft);
            Assert.IsNull(s.Sheet);
            Assert.AreEqual(RunEndReason.BossLost, s.EndReason);
            Assert.AreEqual(EndingIds.FoldedNight, s.EndingId);
            Assert.AreEqual(9, s.Boss.SheetsUsed);
            AssertRecordsUnchanged(before, s);
        }

        [Test]
        public void F016_AC07_LastSheetHitToZero_EntersPhaseTwoThenLoses()
        {
            var g = Ac01();
            Times(5, () => Waste(g));
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Envelope);
            var r = Ref(g, ModelIds.Hat);
            CollectionAssert.AreEqual(new[] { "S10" }, r.Beats);
            var s = g.Snapshot;
            Assert.AreEqual(0, s.Boss.Hp);
            Assert.AreEqual(0, s.Boss.SheetsLeft);
            Assert.AreEqual(BossPhase.Dragon, s.Boss.Phase);
            Assert.AreEqual(RunEndReason.BossLost, s.EndReason);
            Assert.AreEqual(EndingIds.FoldedNight, s.EndingId);
        }

        // ------------------------------------------------------------------------------------------------ AC-08 (lamp oil)

        [Test]
        public void F016_AC08_LampOil()
        {
            var g = Eve(150, OnlyB1);
            Ok(g, g.Interact(InteractTargets.Counter));
            Ok(g, g.BuyLampOil());
            var s = g.Snapshot;
            Assert.AreEqual(50, s.Money);
            Assert.AreEqual(100, s.TotalOilCost);
            Assert.IsTrue(s.LampOil);
            Rejected(g, x => x.BuyLampOil(), RejectReason.AlreadyOwned);
            Ok(g, g.CloseCounter());
            StartBoss(g);
            Assert.AreEqual(11, g.Snapshot.Boss.SheetsLeft);
            Assert.AreEqual(11, g.Snapshot.Boss.SheetsTotal);
            Rejected(g, x => x.BuyLampOil(), RejectReason.WrongMode, "boss mode");

            var poor = Eve(99, OnlyB1);
            Ok(poor, poor.Interact(InteractTargets.Counter));
            Rejected(poor, x => x.BuyLampOil(), RejectReason.NotEnoughMoney);
            Assert.AreEqual(99, poor.Snapshot.Money);

            var exact = Eve(100, OnlyB1);
            Ok(exact, exact.Interact(InteractTargets.Counter));
            Ok(exact, exact.BuyLampOil());
            Assert.AreEqual(0, exact.Snapshot.Money, "R-026: money = 100 is allowed");
            Assert.AreEqual(100, exact.Snapshot.TotalOilCost);

            var day5 = Day(5, 500);
            Ok(day5, day5.Interact(InteractTargets.Counter));
            Rejected(day5, x => x.BuyLampOil(), RejectReason.WrongMode, "day ≠ 13");
            Assert.AreEqual(500, day5.Snapshot.Money);

            var walking = Eve(150, OnlyB1);
            Rejected(walking, x => x.BuyLampOil(), RejectReason.WrongMode, "not at the counter");
            Assert.AreEqual(150, walking.Snapshot.Money);
        }

        [Test]
        public void R026_BuyLampOil_RejectionOrder()
        {
            // RunEnded → WrongMode → AlreadyOwned → NotEnoughMoney: owning oil is reported before the money check.
            var g = Eve(100, OnlyB1);
            Ok(g, g.Interact(InteractTargets.Counter));
            Ok(g, g.BuyLampOil());
            Assert.AreEqual(0, g.Snapshot.Money);
            Rejected(g, x => x.BuyLampOil(), RejectReason.AlreadyOwned, "AlreadyOwned before NotEnoughMoney");
            var ended = Ac01();
            Times(9, () => Waste(ended));
            Rejected(ended, x => x.BuyLampOil(), RejectReason.RunEnded);
            Rejected(ended, x => x.StartBoss(), RejectReason.RunEnded);
        }

        // ------------------------------------------------------------------------------------------------ AC-09 (rejections)

        [Test]
        public void F016_AC09_Rejections()
        {
            Rejected(Day(12, 50), x => x.StartBoss(), RejectReason.WrongMode, "day 12");
            var eve = Eve(150, OnlyB1);
            Rejected(eve, x => x.Interact(InteractTargets.Table), RejectReason.WrongMode);
            Rejected(eve, x => x.Interact(InteractTargets.Bed), RejectReason.WrongMode);
            Shelf(eve);
            Rejected(eve, x => x.StartBoss(), RejectReason.WrongMode, "bookshelf, not walking");
            Ok(eve, eve.CloseBook());
            Ok(eve, eve.Interact(InteractTargets.Counter));
            Rejected(eve, x => x.StartBoss(), RejectReason.WrongMode, "counter, not walking");

            var g = Ac01();
            Rejected(g, x => x.StandUp(), RejectReason.WrongMode);
            Rejected(g, x => x.Interact(InteractTargets.Table), RejectReason.WrongMode);
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.WrongMode);
            Rejected(g, x => x.StartBoss(), RejectReason.WrongMode);
            Rejected(g, x => x.SkipGuide(), RejectReason.WrongMode);
            Rejected(g, x => x.CloseCounter(), RejectReason.WrongMode);
            Rejected(g, x => x.Sleep(true), RejectReason.WrongMode);
            Rejected(g, x => x.Finish(), RejectReason.NoSheet);
            Rejected(g, x => x.Discard(), RejectReason.NoSheet);
            Rejected(g, x => x.Flip(), RejectReason.NoSheet);
            Take(g);
            Rejected(g, x => x.TakeSheet(), RejectReason.SheetOnTable);
            Rejected(g, x => x.Finish(), RejectReason.NoFolds);
            Rejected(g, x => x.Undo(), RejectReason.NothingToUndo);
        }

        [Test]
        public void R025_BossModeAllowsTheFoldingAndBookCommands()
        {
            var g = Ac01();
            Ok(g, g.OpenBook(null));
            Assert.IsTrue(g.Snapshot.BookOpen);
            Ok(g, g.OpenBook(BookIds.B3));
            Assert.AreEqual(BookIds.B3, g.Snapshot.CurrentBookId, "unowned books can be opened");
            Ok(g, g.TurnPage(6));
            Assert.AreEqual(0, g.Snapshot.PageOf(BookIds.B3), "a locked book stays on its cover");
            Rejected(g, x => x.BuyBook(BookIds.B3), RejectReason.WrongMode, "no buying during the boss");
            Ok(g, g.CloseBook());
            Assert.IsFalse(g.Snapshot.BookOpen);
            Assert.AreEqual(WorkshopMode.Boss, g.Snapshot.Mode, "CloseBook keeps the boss mode");
            Take(g);
            Fold(g, V(-1, 1), V(-1, -1));
            Ok(g, g.Flip());
            Ok(g, g.Undo());
            Crease(g, V(-1, 0), V(1, 0));
            Ok(g, g.Unfold());
            Assert.AreEqual(0, g.Snapshot.Sheet.ActionCount);
        }

        // ------------------------------------------------------------------------------------------------ A3-6, F-008 AC-05

        [Test]
        public void A3_6_BossSheet_IsNotTheTutorialSheet()
        {
            var g = Ac01();
            Assert.IsTrue(g.Snapshot.FreeSheetAvailable, "Eve = NewRun values: the free sheet is still there");
            Take(g);
            var s = g.Snapshot;
            Assert.IsFalse(s.Sheet.IsTutorial);
            Assert.IsFalse(s.Sheet.GuideVisible);
            Assert.IsNull(s.Sheet.Guide);
            Assert.IsTrue(s.FreeSheetAvailable, "the boss sheet does not use the free sheet");
            Assert.AreEqual(150, s.Money);
            Assert.AreEqual(8, s.Boss.SheetsLeft);
            Rejected(g, x => x.SkipGuide(), RejectReason.WrongMode);
            Ok(g, g.Discard());
            Assert.IsFalse(g.Snapshot.TutorialFinished, "discarding a boss sheet does not end the tutorial");
            Assert.AreEqual(0, g.Snapshot.FailureCount);
        }

        [Test]
        public void F008_AC05_BuyTheSixthBookOnTheEve_ThenNoBuyingDuringTheBoss()
        {
            var g = Eve(250, new[] { BookIds.B1, BookIds.B2, BookIds.B3, BookIds.B4, BookIds.B5 });
            Shelf(g);
            Ok(g, g.BuyBook(BookIds.B6));
            Assert.AreEqual(50, g.Snapshot.Money);
            Rejected(g, x => x.StartBoss(), RejectReason.WrongMode, "bookshelf: not walking");
            Assert.AreEqual(WorkshopMode.Bookshelf, g.Snapshot.Mode);
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.AlreadyOwned, "still on the bookshelf");
            Ok(g, g.CloseBook());
            StartBoss(g);
            Assert.AreEqual(WorkshopMode.Boss, g.Snapshot.Mode);
            Assert.IsFalse(g.Snapshot.BookOpen);
            Ok(g, g.OpenBook(null));
            Assert.IsTrue(g.Snapshot.BookOpen);
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.WrongMode, "boss mode before AlreadyOwned");
            Assert.AreEqual(50, g.Snapshot.Money);
            Assert.AreEqual(6, g.Snapshot.OwnedBookIds.Count);
        }

        [Test]
        public void R013_PhaseTwoCandidates_AreOwnedModelsPlusDragon()
        {
            // Phase 2 still recognises owned models (they are misses, not crumpled), and an unowned book's model stays crumpled.
            var g = Ac01();
            FourHits(g);
            var plane = Ref(g, ModelIds.Plane);
            Assert.AreEqual(ModelIds.Plane, plane.Recognition.ModelId);
            var dog = Ref(g, ModelIds.Dog);
            Assert.IsFalse(dog.Recognition.IsPiece, "B3 not owned");
            Assert.AreEqual(1, g.Snapshot.Boss.Lamps);
        }

        // ------------------------------------------------------------------------------------------------ AC-10 / F-012 AC-06

        [Test]
        public void F016_AC10_Bad2Restore_BackToTheEveBeforeTheOil()
        {
            var g = Eve(150, OnlyB1);
            Ok(g, g.Interact(InteractTargets.Counter));
            Ok(g, g.BuyLampOil());
            Assert.AreEqual(50, g.Snapshot.Money);
            Ok(g, g.CloseCounter());
            StartBoss(g);
            Assert.AreEqual(11, g.Snapshot.Boss.SheetsLeft);
            Times(10, () => Waste(g));
            Assert.IsFalse(g.Snapshot.IsEnded, "after 10 wastes");
            Assert.AreEqual(1, g.Snapshot.Boss.SheetsLeft);
            Waste(g);
            Assert.AreEqual(RunEndReason.BossLost, g.Snapshot.EndReason);
            Assert.AreEqual(EndingIds.FoldedNight, g.Snapshot.EndingId);
            Assert.AreEqual(5, g.Snapshot.RetryChapter);
            Assert.IsTrue(g.Snapshot.CanRestore);

            var r = Ok(g, g.RestoreChapter());
            CollectionAssert.IsEmpty(r.Beats);
            var s = g.Snapshot;
            Assert.AreEqual(13, s.Day);
            Assert.AreEqual(WorkshopMode.Walking, s.Mode);
            Assert.AreEqual(150, s.Money);
            Assert.IsFalse(s.LampOil);
            Assert.AreEqual(0, s.TotalOilCost);
            Assert.IsNull(s.Boss, "boss not started");
            Assert.AreEqual(1, s.RetryCount);
            AssertSameState(Eve(150, OnlyB1).Snapshot, s, "restore = the boss-eve start state", "RetryCount");
            // and the boss night can be played again: S9 fires again (R-024)
            CollectionAssert.AreEqual(new[] { "S9" }, StartBoss(g).Beats);
            Assert.AreEqual(9, g.Snapshot.Boss.SheetsLeft, "no oil this time");
        }

        [Test]
        public void F012_AC06_NoRetryAfterTheWonBossNight()
        {
            var g = Ac01();
            FourHits(g);
            Ref(g, ModelIds.Dragon);
            Assert.AreEqual(RunEndReason.BossWon, g.Snapshot.EndReason);
            Assert.IsFalse(g.Snapshot.CanRestore);
            Rejected(g, x => x.RestoreChapter(), RejectReason.NoRetry);
            Ok(g, g.NewRun());
            Assert.IsNull(g.Snapshot.Boss);
            Assert.AreEqual(WorkshopMode.Walking, g.Snapshot.Mode);
        }

        [Test]
        public void R019_EveryBossCommandIsRejectedAfterTheEnd()
        {
            var g = Ac01();
            Times(9, () => Waste(g));
            Assert.IsTrue(g.Snapshot.IsEnded);
            Assert.IsNotNull(g.Snapshot.Boss, "the boss record stays after the end");
            Rejected(g, x => x.TakeSheet(), RejectReason.RunEnded);
            Rejected(g, x => x.Finish(), RejectReason.RunEnded);
            Rejected(g, x => x.Discard(), RejectReason.RunEnded);
            Rejected(g, x => x.OpenBook(BookIds.Boss), RejectReason.RunEnded);
            Rejected(g, x => x.StartBoss(), RejectReason.RunEnded);
            Rejected(g, x => x.BuyLampOil(), RejectReason.RunEnded);
        }

        [Test]
        public void R001_BossNightIsDeterministic()
        {
            OrigamiGame Play()
            {
                var g = Ac01();
                Ref(g, ModelIds.House);     // miss (demand plane)
                Ref(g, ModelIds.Plane);     // 9
                Var(g, 0.06);               // house ★2 → 7
                Waste(g);
                Ref(g, ModelIds.Envelope);  // 4
                Ref(g, ModelIds.Hat);       // 1
                Ref(g, ModelIds.Plane);     // 0 → phase 2
                Assert.AreEqual(BossPhase.Dragon, g.Snapshot.Boss.Phase);
                return g;
            }
            AssertSameState(Play().Snapshot, Play().Snapshot, "same commands → same state");
        }
    }
}
