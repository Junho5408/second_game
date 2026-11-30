using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Recognition;
using Origami.Core.Story;
using static Origami.Tests.Qa.WsDriver;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-055 (ARCHITECTURE §15.9 handover to T14): literal transcription of the FEATURE_SPECS v3 [Core] acceptance criteria
    /// that no earlier QA test (Tests/EditMode/Core/Qa) covered: F-001 AC-03/AC-13/AC-14, F-003 AC-02/AC-03, F-004 AC-03..AC-07,
    /// F-005 AC-01/AC-02/AC-03/AC-05/AC-08, F-007 AC-04/AC-06/AC-07, F-008 AC-01/AC-05, F-009 AC-07, F-015 AC-01/AC-02/AC-05,
    /// F-016 AC-01..AC-10. Each test follows the AC text step by step (command abbreviations of FEATURE "공통 표기") and asserts
    /// every value the AC names. Folding uses QA transcriptions of CONTENT §2 (V2SpecBook for plane/house; envelope, hat and dragon
    /// typed here), not ModelCatalog.
    /// </summary>
    public class V3SpecTranscriptionQaTests
    {
        private static readonly double T = Math.Sqrt(2) - 1;

        // CONTENT §2 typed by QA: (crease?, grab, drop, mountain?), all layers 전체.
        private static (bool Crease, Vec2 G, Vec2 D, bool Mountain)[] Rows(string id, Vec2? dragonTail = null)
        {
            switch (id)
            {
                case "envelope":
                    return new[] { (true, V(-1, 1), V(1, 1), false), (false, V(-1, 1), V(0, 0), false), (false, V(1, 1), V(0, 0), false) };
                case "hat":
                    return new[] { (false, V(1, 1), V(-1, -1), false), (true, V(-1, 1), V(1, -1), false), (false, V(-1, -1), V(0.2, 0.2), false) };
                case "dragon":
                    return new[]
                    {
                        (true, V(1, -1), V(-1, 1), false), (false, V(-1, 1), V(T, T), false), (false, V(1, -1), V(T, T), false),
                        (false, V(1, 2 * T - 1), V(1 - 2 * T, 1 - 2 * T), false), (false, V(2 * T - 1, 1), V(1 - 2 * T, 1 - 2 * T), false),
                        (false, V(T, -T), V(-T, T), true), (false, V(-1, -1), V(-0.1, -0.1), true), (false, V(1, 1), dragonTail ?? V(0.1, 0.1), false),
                    };
                default:
                    return V2SpecBook.Book(id).Select(r => (r.Kind == FoldStepKind.Crease, r.Grab, r.Drop, r.Mountain)).ToArray();
            }
        }

        /// <summary>Ref(m) of FEATURE "공통 표기" (TakeSheet → CONTENT §2 → Finish). Returns the Finish result.</summary>
        private static CommandResult RefQ(OrigamiGame g, string id, Vec2? dragonTail = null)
        {
            Ok(g, x => x.TakeSheet(), "Ref take " + id);
            int i = 0;
            foreach (var row in Rows(id, dragonTail))
            {
                var r = row;
                i++;
                if (r.Crease) Ok(g, x => x.Crease(r.G, r.D, 0), $"Ref {id} step {i}");
                else Ok(g, x => x.Fold(r.G, r.D, r.Mountain, 0), $"Ref {id} step {i}");
            }
            return Ok(g, x => x.Finish(), "Ref finish " + id);
        }

        private static PaperState Play(string id, Vec2? dragonTail = null)
        {
            var steps = Rows(id, dragonTail).Select(r => r.Crease ? FoldStep.Crease(r.G, r.D, 0) : FoldStep.Fold(r.G, r.D, r.Mountain, 0));
            return V2SpecBook.Play(steps).State;
        }

        private static void Shelf(OrigamiGame g) => Ok(g, x => x.Interact(Bookshelf), "Shelf");

        private static readonly string[] Sold24 =
        {
            "plane", "house", "envelope", "hat", "pencil", "rocket", "crown", "cup", "rabbit", "fox", "cat", "dog",
            "sailboat", "fish", "whale", "boat", "icecream", "tie", "penguin", "bird", "blintz", "tulip", "star", "cicada",
        };

        // ================================================================================================= F-001

        [Test]
        public void F001_AC03_ThreeIdleNights_QuotaFailed_ThenRunEnded()
        {
            var g = new OrigamiGame();
            Night(g);
            Night(g);
            var s3 = Night(g);
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.Day, s.Money, s.QuotasPaidCount, s.QuotasPaidTotal, s.EndingId),
                Is.EqualTo((RunEndReason.QuotaFailed, 3, 20, 0, 0, "BAD-1")));
            Assert.That(s3.Quota.Status, Is.EqualTo(Origami.Core.Run.QuotaStatus.Failed));
            Rej(g, x => x.Interact(Table), RejectReason.RunEnded);
            Rej(g, x => x.TakeSheet(), RejectReason.RunEnded);
            Rej(g, x => x.Interact(Bed), RejectReason.RunEnded);
            Rej(g, x => x.BuyBook("B2"), RejectReason.RunEnded);
        }

        private static void AssertSameAsNewRun(GameSnapshot s, string ctx)
        {
            var f = new OrigamiGame().Snapshot;
            Assert.That((s.Day, s.Money, s.SheetsLeft, s.Mode, s.BookOpen, s.CurrentBookId, s.BookPage), Is.EqualTo((1, 20, 6, WorkshopMode.Walking, false, "B1", 0)), ctx);
            Assert.That((f.Day, f.Money, f.SheetsLeft, f.Mode, f.BookOpen, f.CurrentBookId, f.BookPage), Is.EqualTo((1, 20, 6, WorkshopMode.Walking, false, "B1", 0)), ctx + " fresh");
            CollectionAssert.AreEqual(new[] { "B1" }, s.OwnedBookIds, ctx);
            Assert.That((s.FreeSheetAvailable, s.TutorialFinished, s.Sheet, s.Display.Count), Is.EqualTo((true, false, (SheetSnapshot)null, 0)), ctx);
            Assert.That(s.Completions, Is.EqualTo(f.Completions), ctx);
            Assert.That(s.Sales, Is.EqualTo(f.Sales), ctx);
            Assert.That((s.FailureCount, s.TotalSales, s.TotalPaperCost, s.TotalBookCost, s.TotalOilCost, s.QuotasPaidCount, s.QuotasPaidTotal, s.RetryCount),
                Is.EqualTo((0, 0, 0, 0, 0, 0, 0, 0)), ctx);
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, s.StoryLog, ctx);
            Assert.That((s.IsEnded, s.EndingId, s.LampOil, s.Boss, s.RetryChapter), Is.EqualTo((false, (string)null, false, (BossState)null, 1)), ctx);
            foreach (var b in new[] { "B1", "B2", "B3", "B4", "B5", "B6", "BOSS" }) Assert.That(s.PageOf(b), Is.EqualTo(0), ctx + " page " + b);
        }

        [Test]
        public void F001_AC13_NewRunMidSheetOnDay2_IsTheAC01State()
        {
            var g = new OrigamiGame();
            Night(g);
            Sit(g);
            Ok(g, x => x.TakeSheet());
            Assert.That(g.Snapshot.Sheet.IsTutorial, Is.True, "free first sheet");
            Ok(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0));
            var r = Ok(g, x => x.NewRun());
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, r.Beats);
            AssertSameAsNewRun(g.Snapshot, "AC-13");
            // "스냅숏 1장 것만": a run ended now restores to this day-1 morning.
            Night(g); Night(g); Night(g);
            Ok(g, x => x.RestoreChapter());
            Assert.That((g.Snapshot.Day, g.Snapshot.Money, g.Snapshot.RetryCount), Is.EqualTo((1, 20, 1)));
        }

        private static void Ac08ThenMixedDay(OrigamiGame g)
        {
            Sit(g);
            Times(6, () => Ref3(g, "plane"));
            Night(g); Night(g); Night(g);
            Sit(g);
            foreach (var id in new[] { "plane", "house", "plane", "house", "house", "plane" }) Ref3(g, id);
            Night(g);
        }

        [Test]
        public void F001_AC14_SameCommandsOnTwoRuns_SameState()
        {
            var a = new OrigamiGame();
            var b = new OrigamiGame();
            Ac08ThenMixedDay(a);
            Ac08ThenMixedDay(b);
            var x = a.Snapshot;
            var y = b.Snapshot;
            Assert.That((y.Day, y.Money, y.SheetsLeft), Is.EqualTo((x.Day, x.Money, x.SheetsLeft)));
            CollectionAssert.AreEqual(x.OwnedBookIds, y.OwnedBookIds);
            Assert.That(y.Completions, Is.EqualTo(x.Completions));
            Assert.That(y.Sales, Is.EqualTo(x.Sales));
            Assert.That(y.FailureCount, Is.EqualTo(x.FailureCount));
            CollectionAssert.AreEqual(x.Display.Select(p => (p.ModelId, p.Grade, p.Price)), y.Display.Select(p => (p.ModelId, p.Grade, p.Price)));
            CollectionAssert.AreEqual(x.StoryLog, y.StoryLog);
            Assert.That((y.QuotasPaidCount, y.QuotasPaidTotal, y.IsEnded, y.EndingId), Is.EqualTo((x.QuotasPaidCount, x.QuotasPaidTotal, x.IsEnded, x.EndingId)));
            // QA recomputation: day 4 (popular B3, B1 normal): plane 9, house 12, plane 5, house 7, house 3, plane 2 = 38;
            // 12 − 12 (paper) + 38 = 38 on day 5.
            Assert.That((x.Day, x.Money, x.Sales.Get("plane"), x.Sales.Get("house")), Is.EqualTo((5, 38, 9, 3)));
        }

        // ================================================================================================= F-003

        [Test]
        public void F003_AC02_WrongModeCombinations()
        {
            var g = new OrigamiGame();
            Sit(g);
            Rej(g, x => x.Interact(Bookshelf), RejectReason.WrongMode);
            Stand(g);
            Rej(g, x => x.TakeSheet(), RejectReason.WrongMode);
            Rej(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0), RejectReason.WrongMode);
            Rej(g, x => x.StandUp(), RejectReason.WrongMode);
            Rej(g, x => x.OpenBook(null), RejectReason.WrongMode);
            Shelf(g);
            Rej(g, x => x.Interact(Bed), RejectReason.WrongMode);
        }

        [Test]
        public void F003_AC03_UnknownTargets_WrongModeFirst()
        {
            var g = new OrigamiGame();
            foreach (var t in new[] { null, "door", "", "window", "Table", "BED" })
                Rej(g, x => x.Interact(t), RejectReason.UnknownTarget, "target " + (t ?? "null"));
            Sit(g);
            Rej(g, x => x.Interact(null), RejectReason.WrongMode);
        }

        // ================================================================================================= F-004

        [Test]
        public void F004_AC03_SecondTakeSheet_SheetOnTable()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            Rej(g, x => x.TakeSheet(), RejectReason.SheetOnTable);
        }

        [Test]
        public void F004_AC04_SixWastes_NoSheetsLeft_Money10()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Waste(g));
            Rej(g, x => x.TakeSheet(), RejectReason.NoSheetsLeft);
            Assert.That((g.Snapshot.Money, g.Snapshot.SheetsLeft), Is.EqualTo((10, 0)));
        }

        [Test]
        public void F004_AC05_FirstSheetOnDay2_IsFreeTutorial()
        {
            var g = new OrigamiGame();
            Night(g);
            Sit(g);
            Ok(g, x => x.TakeSheet());
            Assert.That((g.Snapshot.Money, g.Snapshot.SheetsLeft, g.Snapshot.Sheet.IsTutorial), Is.EqualTo((20, 5, true)));
        }

        [Test]
        public void F004_AC06_NotEnoughMoneyAtZero_AllowedAtTwo()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Waste(g));
            Night(g);
            Sit(g);
            Times(5, () => Waste(g));
            Rej(g, x => x.TakeSheet(), RejectReason.NotEnoughMoney);
            Assert.That((g.Snapshot.Money, g.Snapshot.SheetsLeft), Is.EqualTo((0, 1)));

            var h = new OrigamiGame();
            Sit(h);
            Times(6, () => Waste(h));
            Night(h);
            Sit(h);
            Times(4, () => Waste(h));
            Assert.That(h.Snapshot.Money, Is.EqualTo(2));
            Ok(h, x => x.TakeSheet());
            Assert.That(h.Snapshot.Money, Is.EqualTo(0));
        }

        [Test]
        public void F004_AC07_BossSheetIsFree_ThenRunEndedAfterTheLast()
        {
            var g = Eve(0, new[] { "B1" });
            Ok(g, x => x.StartBoss());
            int paper = g.Snapshot.TotalPaperCost;
            Ok(g, x => x.TakeSheet());
            Assert.That((g.Snapshot.Money, g.Snapshot.Boss.SheetsLeft, g.Snapshot.TotalPaperCost), Is.EqualTo((0, 8, paper)));
            Ok(g, x => x.Discard());
            Times(8, () => Waste(g));
            Assert.That(g.Snapshot.EndReason, Is.EqualTo(RunEndReason.BossLost));
            Rej(g, x => x.TakeSheet(), RejectReason.RunEnded);
        }

        // ================================================================================================= F-005

        private static (double MinX, double MaxX, double MinY, double MaxY) Bounds(PaperState s)
        {
            var pts = s.Facets.SelectMany(f => f.World).ToList();
            return (pts.Min(p => p.X), pts.Max(p => p.X), pts.Min(p => p.Y), pts.Max(p => p.Y));
        }

        [Test]
        public void F005_AC01_AC02_HalfFold_RectangleOutline_ThenUndo()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            Ok(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0));
            var st = g.Snapshot.Sheet.State;
            Assert.That(g.Snapshot.Sheet.FoldCount, Is.EqualTo(1));
            var b = Bounds(st);
            Assert.That(b.MinX, Is.EqualTo(-1).Within(1e-9));
            Assert.That(b.MaxX, Is.EqualTo(1).Within(1e-9));
            Assert.That(b.MinY, Is.EqualTo(-1).Within(1e-9));
            Assert.That(b.MaxY, Is.EqualTo(0).Within(1e-9));
            Assert.That(Outline.FromState(st).Area, Is.EqualTo(2.0).Within(0.005), "outline area");
            Assert.That(st.TotalArea(), Is.EqualTo(4.0).Within(1e-9), "facet area sum");
            // AC-02
            Ok(g, x => x.Undo());
            Assert.That(g.Snapshot.Sheet.FoldCount, Is.EqualTo(0));
            Assert.That(Outline.FromState(g.Snapshot.Sheet.State).Area, Is.EqualTo(4.0).Within(0.005));
            Rej(g, x => x.Undo(), RejectReason.NothingToUndo);
        }

        [Test]
        public void F005_AC03_InvalidFolds_FoldCountZero()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            Rej(g, x => x.Fold(V(-1, 1), V(-1, 0.98), false, 0), RejectReason.InvalidFold, "drag 0.02");
            Rej(g, x => x.Fold(V(-1, 1), V(-3, 3), false, 0), RejectReason.InvalidFold, "line outside");
            var r = Rej(g, x => x.Fold(V(-1, 1), V(0, 0), false, -1), RejectReason.InvalidFold, "layers −1");
            Assert.That(r.FoldError, Is.EqualTo(FoldError.InvalidLayers));
            Assert.That(g.Snapshot.Sheet.FoldCount, Is.EqualTo(0));
        }

        [Test]
        public void F005_AC05_UnfoldAfterPlane1To4_AndFlipOnlyUnfold()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            foreach (var row in V2SpecBook.Book("plane").Take(4)) Apply(g, row, "plane");
            Assert.That((g.Snapshot.Sheet.FoldCount, g.Snapshot.Sheet.CreaseCount), Is.EqualTo((3, 1)));
            Ok(g, x => x.Unfold());
            var s = g.Snapshot.Sheet;
            Assert.That((s.FoldCount, s.State.Facets.Count, s.State.Creases.Count), Is.EqualTo((0, 1, 0)));
            Assert.That(s.State.TotalArea(), Is.EqualTo(4.0).Within(1e-9));
            Rej(g, x => x.Undo(), RejectReason.NothingToUndo);
            Rej(g, x => x.Unfold(), RejectReason.NothingToUndo);

            Ok(g, x => x.Discard());
            Ok(g, x => x.TakeSheet());
            Ok(g, x => x.Flip());
            // DATA_STRUCTURE: FrontUp = false is the white side (the start state); after Flip the coloured side is up.
            Assert.That(g.Snapshot.Sheet.State.Facets[0].FrontUp, Is.True, "coloured side up after Flip");
            Ok(g, x => x.Unfold());
            Assert.That((g.Snapshot.Sheet.State.Facets.Count, g.Snapshot.Sheet.State.Facets[0].FrontUp, g.Snapshot.Sheet.CanUndo), Is.EqualTo((1, false, false)),
                "white side up again, history empty");
            Rej(g, x => x.Unfold(), RejectReason.NothingToUndo);
        }

        [Test]
        public void F005_AC08_SheetCommandsWithoutSheet_NoSheet()
        {
            var g = new OrigamiGame();
            Sit(g);
            Rej(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0), RejectReason.NoSheet);
            Rej(g, x => x.Crease(V(-1, 1), V(1, 1), 0), RejectReason.NoSheet);
            Rej(g, x => x.Flip(), RejectReason.NoSheet);
            Rej(g, x => x.Undo(), RejectReason.NoSheet);
            Rej(g, x => x.Unfold(), RejectReason.NoSheet);
        }

        // ================================================================================================= F-007

        [Test]
        public void F007_AC04_PageTurning_AndMemoryPerBook()
        {
            var g = new OrigamiGame();
            Shelf(g);
            Assert.That((g.Snapshot.CurrentBookId, g.Snapshot.BookPage), Is.EqualTo(("B1", 0)));
            Ok(g, x => x.TurnPage(-1)); Assert.That(g.Snapshot.BookPage, Is.EqualTo(0));
            Ok(g, x => x.TurnPage(17)); Assert.That(g.Snapshot.BookPage, Is.EqualTo(16));
            Ok(g, x => x.TurnPage(99)); Assert.That(g.Snapshot.BookPage, Is.EqualTo(26), "largest even ≤ P_B1 − 1 = 26");
            Ok(g, x => x.TurnPage(16)); Assert.That(g.Snapshot.BookPage, Is.EqualTo(16));
            Ok(g, x => x.OpenBook("B2")); Assert.That((g.Snapshot.CurrentBookId, g.Snapshot.BookPage), Is.EqualTo(("B2", 0)));
            Ok(g, x => x.OpenBook("B1")); Assert.That((g.Snapshot.CurrentBookId, g.Snapshot.BookPage), Is.EqualTo(("B1", 16)));
            Ok(g, x => x.CloseBook());
            Shelf(g);
            Assert.That((g.Snapshot.CurrentBookId, g.Snapshot.BookPage), Is.EqualTo(("B1", 16)));
            Ok(g, x => x.NewRun());
            Shelf(g);
            Assert.That((g.Snapshot.CurrentBookId, g.Snapshot.BookPage), Is.EqualTo(("B1", 0)));
        }

        [Test]
        public void F007_AC06_OpenBookRejectionOrder()
        {
            var g = new OrigamiGame();
            Rej(g, x => x.OpenBook("B1"), RejectReason.WrongMode);
            Rej(g, x => x.OpenBook("B7"), RejectReason.WrongMode);
            Shelf(g);
            Rej(g, x => x.OpenBook("B7"), RejectReason.UnknownBook);
            Rej(g, x => x.OpenBook(""), RejectReason.UnknownBook);
            Rej(g, x => x.OpenBook("BOSS"), RejectReason.NotAvailable);
        }

        [Test]
        public void F007_AC07_S4FiresOnceOnFirstB3()
        {
            var g = new OrigamiGame();
            Shelf(g);
            var r = Ok(g, x => x.OpenBook("B3"));
            CollectionAssert.AreEqual(new[] { "S4" }, r.Beats);
            Assert.That(g.Snapshot.OwnedBookIds, Does.Not.Contain("B3"));
            Assert.That(Ok(g, x => x.OpenBook("B1")).Beats, Is.Empty);
            Assert.That(Ok(g, x => x.OpenBook("B3")).Beats, Is.Empty);
            Assert.That(g.Snapshot.StoryLog.Count(id => id == "S4"), Is.EqualTo(1));
        }

        // ================================================================================================= F-008

        [Test]
        public void F008_AC01_NewRunCannotAffordB2()
        {
            var g = new OrigamiGame();
            Shelf(g);
            Rej(g, x => x.BuyBook("B2"), RejectReason.NotEnoughMoney);
            Assert.That(g.Snapshot.Money, Is.EqualTo(20));
        }

        [Test]
        public void F008_AC05_BuyB6OnEve_ThenNoBuyingInBoss()
        {
            var books5 = new[] { "B1", "B2", "B3", "B4", "B5" };
            var g = Eve(250, books5);
            Shelf(g);
            Ok(g, x => x.BuyBook("B6"));
            Assert.That((g.Snapshot.Money, g.Snapshot.OwnedBookIds.Count), Is.EqualTo((50, 6)));
            Ok(g, x => x.CloseBook());
            Assert.That(g.Snapshot.Mode, Is.EqualTo(WorkshopMode.Walking));
            Ok(g, x => x.StartBoss());
            Assert.That((g.Snapshot.Mode, g.Snapshot.BookOpen), Is.EqualTo((WorkshopMode.Boss, false)));
            Ok(g, x => x.OpenBook(null));
            Assert.That(g.Snapshot.BookOpen, Is.True);
            Rej(g, x => x.BuyBook("B2"), RejectReason.WrongMode);
            Assert.That((g.Snapshot.Money, g.Snapshot.OwnedBookIds.Count), Is.EqualTo((50, 6)));

            var h = Eve(250, books5);
            Shelf(h);
            Ok(h, x => x.BuyBook("B6"));
            Rej(h, x => x.StartBoss(), RejectReason.WrongMode);
            Assert.That(h.Snapshot.Mode, Is.EqualTo(WorkshopMode.Bookshelf));
            Rej(h, x => x.BuyBook("B2"), RejectReason.AlreadyOwned);
        }

        // ================================================================================================= F-009

        [Test]
        public void F009_AC07_DragonIsACandidateOnlyWhenListed()
        {
            var dragon = Play("dragon");
            var without = Recognizer.Recognize(dragon, Sold24, ModelCatalog.Recognition);
            Assert.That(without.IsPiece, Is.False, "24 sold models only → crumpled");
            var with = Recognizer.Recognize(dragon, Sold24.Concat(new[] { "dragon" }), ModelCatalog.Recognition);
            Assert.That((with.ModelId, with.Grade, with.Percent), Is.EqualTo(("dragon", Grade.Star3, 100)));
        }

        // ================================================================================================= F-015

        [Test]
        public void F015_AC01_BeatTable_AndTextLength339()
        {
            // GAME_RULES R-024 table typed by QA: (ID, trigger, number, book, kind, text).
            var table = new (string Id, StoryTriggerKind Trigger, int Number, string Book, StoryBeatKind Kind, string Text)[]
            {
                ("S1", StoryTriggerKind.DayMorning, 1, null, StoryBeatKind.Overlay, "이 공방의 빚은 천 냥. 사흘째 밤마다 정한 만큼 판매대에 두어라. 접은 것은 밤에 사 가마. 못 갚으면 등불이 꺼지고, 너도 접힌다. —밤손님"),
                ("S2", StoryTriggerKind.DayMorning, 1, null, StoryBeatKind.Prop, ""),
                ("S3", StoryTriggerKind.QuotaPaid, 1, null, StoryBeatKind.Overlay, "잘 접는구나. 그 사람 손을 닮았어."),
                ("S4", StoryTriggerKind.BookFirstOpen, 0, "B3", StoryBeatKind.Margin, "손님은 같은 것을 두 번 보면 값을 덜 친다. 마지막 밤엔 등불을 지켜라. —스승"),
                ("S5", StoryTriggerKind.QuotaPaid, 2, null, StoryBeatKind.Overlay, "귀와 꼬리는 모였다. 다음엔 지느러미와 날개를."),
                ("S6", StoryTriggerKind.DayMorning, 8, null, StoryBeatKind.Prop, ""),
                ("S7", StoryTriggerKind.QuotaPaid, 3, null, StoryBeatKind.Overlay, "거의 다 모였다. 이제 머리만 남았다."),
                ("S8", StoryTriggerKind.QuotaPaid, 4, null, StoryBeatKind.Overlay, "빚은 다 갚았다. 오늘 밤 창을 열어 두어라. 마지막 한 장을 받으러 가마."),
                ("S9", StoryTriggerKind.BossIntro, 0, null, StoryBeatKind.Overlay, "이 몸은 네가 판 종이로 이었다. 용을 접다 종이가 된 것은… 네 스승이다. 마지막 주름이 모자라다. 네가 접든지, 네가 되든지."),
                ("S10", StoryTriggerKind.BossPhase2, 0, null, StoryBeatKind.Overlay, "끝내 접지 못했다. 네 손으로 마쳐 다오."),
                ("S11", StoryTriggerKind.BossWin, 0, null, StoryBeatKind.Overlay, "…손이, 기억났다."),
            };
            var beats = StoryCatalog.Beats;
            Assert.That(beats.Count, Is.EqualTo(11));
            for (int i = 0; i < table.Length; i++)
            {
                var e = table[i];
                var b = beats[i];
                Assert.That((b.Id, b.Trigger, b.TriggerNumber, b.TriggerBookId, b.Kind, b.Text), Is.EqualTo((e.Id, e.Trigger, e.Number, e.Book, e.Kind, e.Text)), e.Id);
            }
            int chars = table.Where(e => e.Text.Length > 0).Sum(e => e.Text.Length);
            Assert.That(table.Count(e => e.Text.Length > 0), Is.EqualTo(9));
            Assert.That(chars, Is.EqualTo(339), "R-024 / F-015 AC-01: 339 characters");
            Assert.That(beats.Where(b => b.Text.Length > 0).Sum(b => b.Text.Length), Is.EqualTo(339));
            // F-015 door: rereadable = overlay beats without the boss ones.
            CollectionAssert.AreEqual(new[] { "S1", "S3", "S5", "S7", "S8" }, beats.Where(b => b.Rereadable).Select(b => b.Id));
        }

        [Test]
        public void F015_AC02_NewRunBeats_S3Once()
        {
            var g = new OrigamiGame();
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, Ok(g, x => x.NewRun()).Beats, "F-001 AC-01");
            Sit(g);
            Times(6, () => Ref3(g, "plane"));
            Night(g);
            Night(g);
            Ok(g, x => x.Interact(Bed));
            CollectionAssert.AreEqual(new[] { "S3" }, Ok(g, x => x.Sleep(true)).Beats, "3rd night");
            for (int i = 0; i < 3; i++)
            {
                Ok(g, x => x.Interact(Bed));
                var r = Ok(g, x => x.Sleep(true));
                Assert.That(r.Beats, Does.Not.Contain("S3"), "night " + (4 + i));
            }
            Assert.That(g.Snapshot.StoryLog.Count(id => id == "S3"), Is.EqualTo(1));
            Assert.That(g.Snapshot.EndReason, Is.EqualTo(RunEndReason.QuotaFailed), "6th night 12 < 100");
        }

        // ================================================================================================= F-016 (+ F-015 AC-05)

        private static OrigamiGame Ac01()
        {
            var g = Eve(150, new[] { "B1" }, ("plane", 10), ("house", 3));
            var r = Ok(g, x => x.StartBoss());
            CollectionAssert.AreEqual(new[] { "S9" }, r.Beats);
            return g;
        }

        [Test]
        public void F016_AC01_StartAndDemandList()
        {
            var g = Ac01();
            var b = g.Snapshot.Boss;
            Assert.That((g.Snapshot.Mode, b.Phase, b.Hp, b.Lamps, b.SheetsLeft, b.CurrentDemandId),
                Is.EqualTo((WorkshopMode.Boss, BossPhase.Demands, 12, 3, 9, "plane")));
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, b.Demands);

            SalesCounts S(params (string, int)[] xs) => xs.Aggregate(SalesCounts.Empty, (acc, x) => acc.With(x.Item1, x.Item2));
            CollectionAssert.AreEqual(new[] { "cat", "dog", "plane", "house" },
                BossRules.DemandList(S(("house", 3), ("plane", 3), ("cat", 5), ("dog", 5), ("tulip", 1))));
            CollectionAssert.AreEqual(new[] { "tulip", "plane", "house", "envelope" }, BossRules.DemandList(S(("tulip", 2))));
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, BossRules.DemandList(SalesCounts.Empty));
        }

        private static void FourHits(OrigamiGame g)
        {
            Assert.That(RefQ(g, "plane").Recognition.Grade, Is.EqualTo(Grade.Star3));
            Assert.That((g.Snapshot.Boss.Hp, g.Snapshot.Boss.SheetsLeft, g.Snapshot.Boss.CurrentDemandId), Is.EqualTo((9, 8, "house")));
            RefQ(g, "house");
            Assert.That(g.Snapshot.Boss.Hp, Is.EqualTo(6));
            RefQ(g, "envelope");
            Assert.That(g.Snapshot.Boss.Hp, Is.EqualTo(3));
            Rej(g, x => x.OpenBook("BOSS"), RejectReason.NotAvailable, "phase 1");
            var r = RefQ(g, "hat");
            CollectionAssert.AreEqual(new[] { "S10" }, r.Beats, "F-015 AC-05");
            Assert.That((g.Snapshot.Boss.Hp, g.Snapshot.Boss.Phase, g.Snapshot.BossPageAvailable), Is.EqualTo((0, BossPhase.Dragon, true)));
        }

        [Test]
        public void F016_AC02_F015_AC05_GoodEnding()
        {
            var g = Ac01();
            var start = g.Snapshot;
            FourHits(g);
            var r = RefQ(g, "dragon");
            CollectionAssert.AreEqual(new[] { "S11" }, r.Beats);
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.Boss.DragonGrade, s.EndingId, s.Epilogue), Is.EqualTo((RunEndReason.BossWon, Grade.Star3, "GOOD", false)));
            Assert.That((s.Boss.SheetsUsed, s.Boss.LampsLost, s.Boss.Hits), Is.EqualTo((5, 0, 4)));
            Assert.That(s.Money, Is.EqualTo(150));
            Assert.That(s.Sales, Is.EqualTo(start.Sales));
            Assert.That(s.Completions, Is.EqualTo(start.Completions));
            Assert.That(s.FailureCount, Is.EqualTo(start.FailureCount));
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7", "S8", "S9", "S10", "S11" }, s.StoryLog);
        }

        [Test]
        public void F016_AC03_TrueEndingWithEpilogue()
        {
            var g = Eve(400, new[] { "B1", "B2", "B3", "B4", "B5", "B6" }, ("plane", 10), ("house", 3));
            Ok(g, x => x.StartBoss());
            FourHits(g);
            RefQ(g, "dragon");
            Assert.That((g.Snapshot.EndingId, g.Snapshot.Epilogue, g.Snapshot.Money), Is.EqualTo(("TRUE", true, 400)));
        }

        [Test]
        public void F016_AC04_WrongAndGradedDamage_LoseOnLamps()
        {
            var g = Ac01();
            RefQ(g, "house");
            var b = g.Snapshot.Boss;
            Assert.That((b.Lamps, b.Hp, b.CurrentDemandId, b.SheetsLeft), Is.EqualTo((2, 12, "plane", 8)));
            RefQ(g, "plane");
            Assert.That((g.Snapshot.Boss.Hp, g.Snapshot.Boss.CurrentDemandId), Is.EqualTo((9, "house")));
            Assert.That(Var(g, 0.06).Grade, Is.EqualTo(Grade.Star2));
            Assert.That(g.Snapshot.Boss.Hp, Is.EqualTo(7));
            Assert.That(g.Snapshot.Boss.CurrentDemandId, Is.EqualTo("envelope"));
            Assert.That(Var(g, 0.15).Grade, Is.EqualTo(Grade.Star1));
            Assert.That((g.Snapshot.Boss.Lamps, g.Snapshot.Boss.Hp), Is.EqualTo((1, 7)));
            var r = RefQ(g, "dragon");
            Assert.That(r.Recognition.IsPiece, Is.False, "dragon is not a phase-1 candidate");
            var s = g.Snapshot;
            Assert.That((s.Boss.Lamps, s.EndReason, s.EndingId, s.Boss.LampsLost), Is.EqualTo((0, RunEndReason.BossLost, "BAD-2", 3)));
        }

        [Test]
        public void F016_AC05_PhaseTwoRules()
        {
            var g = Ac01();
            FourHits(g);
            Ok(g, x => x.OpenBook("BOSS"));
            Assert.That(g.Snapshot.CurrentBookId, Is.EqualTo("BOSS"));
            RefQ(g, "plane");
            Assert.That(g.Snapshot.Boss.Lamps, Is.EqualTo(2));
            int sheets = g.Snapshot.Boss.SheetsLeft;
            var rec = RefQ(g, "dragon", V(-0.1, -0.1)).Recognition;
            Assert.That((rec.ModelId, rec.Grade), Is.EqualTo(("dragon", Grade.Star1)));
            Assert.That(rec.Score, Is.EqualTo(0.888).Within(0.01), "CONTENT §4.3 T-02");
            Assert.That((g.Snapshot.Boss.Lamps, g.Snapshot.Boss.SheetsLeft, g.Snapshot.IsEnded), Is.EqualTo((2, sheets - 1, false)));
            Waste(g);
            Assert.That(g.Snapshot.Boss.Lamps, Is.EqualTo(2));
        }

        [Test]
        public void F016_AC06_OutOfSheets()
        {
            var g = Ac01();
            Times(8, () => Waste(g));
            Assert.That((g.Snapshot.IsEnded, g.Snapshot.Boss.SheetsLeft), Is.EqualTo((false, 1)));
            Waste(g);
            Assert.That((g.Snapshot.Boss.SheetsLeft, g.Snapshot.Sheet, g.Snapshot.EndReason), Is.EqualTo((0, (SheetSnapshot)null, RunEndReason.BossLost)));
        }

        [Test]
        public void F016_AC07_HpZeroOnTheLastSheet_Loses()
        {
            var g = Ac01();
            Times(5, () => Waste(g));
            RefQ(g, "plane");
            RefQ(g, "house");
            RefQ(g, "envelope");
            var r = RefQ(g, "hat");
            CollectionAssert.AreEqual(new[] { "S10" }, r.Beats);
            Assert.That((g.Snapshot.Boss.Hp, g.Snapshot.Boss.SheetsLeft, g.Snapshot.EndReason), Is.EqualTo((0, 0, RunEndReason.BossLost)));
        }

        [Test]
        public void F016_AC08_LampOil()
        {
            var g = Eve(150, new[] { "B1" });
            Ok(g, x => x.Interact(Counter));
            Ok(g, x => x.BuyLampOil());
            Assert.That((g.Snapshot.Money, g.Snapshot.TotalOilCost, g.Snapshot.LampOil), Is.EqualTo((50, 100, true)));
            Rej(g, x => x.BuyLampOil(), RejectReason.AlreadyOwned);
            Ok(g, x => x.CloseCounter());
            Ok(g, x => x.StartBoss());
            Assert.That(g.Snapshot.Boss.SheetsLeft, Is.EqualTo(11));

            var poor = Eve(99, new[] { "B1" });
            Ok(poor, x => x.Interact(Counter));
            Rej(poor, x => x.BuyLampOil(), RejectReason.NotEnoughMoney);
            Assert.That(poor.Snapshot.Money, Is.EqualTo(99));

            var exact = Eve(100, new[] { "B1" });
            Ok(exact, x => x.Interact(Counter));
            Ok(exact, x => x.BuyLampOil());
            Assert.That((exact.Snapshot.Money, exact.Snapshot.TotalOilCost), Is.EqualTo((0, 100)));

            var day5 = Day(5, 500, "B1");
            Ok(day5, x => x.Interact(Counter));
            Rej(day5, x => x.BuyLampOil(), RejectReason.WrongMode);
            Assert.That(day5.Snapshot.Money, Is.EqualTo(500));

            var walking = Eve(150, new[] { "B1" });
            Rej(walking, x => x.BuyLampOil(), RejectReason.WrongMode);
            Assert.That(walking.Snapshot.Money, Is.EqualTo(150));
        }

        [Test]
        public void F016_AC09_Rejections()
        {
            var d12 = Day(12, 50, "B1");
            Rej(d12, x => x.StartBoss(), RejectReason.WrongMode);
            var eve = Eve(150, new[] { "B1" });
            Rej(eve, x => x.Interact(Table), RejectReason.WrongMode);
            Rej(eve, x => x.Interact(Bed), RejectReason.WrongMode);
            var g = Ac01();
            Rej(g, x => x.StandUp(), RejectReason.WrongMode);
            Rej(g, x => x.Interact(Table), RejectReason.WrongMode);
            Rej(g, x => x.BuyBook("B2"), RejectReason.WrongMode);
            Rej(g, x => x.StartBoss(), RejectReason.WrongMode);
        }

        [Test]
        public void F016_AC10_Bad2Retry_RestoresTheEveBeforeOil()
        {
            var g = Eve(150, new[] { "B1" });
            Ok(g, x => x.Interact(Counter));
            Ok(g, x => x.BuyLampOil());
            Assert.That(g.Snapshot.Money, Is.EqualTo(50));
            Ok(g, x => x.CloseCounter());
            Ok(g, x => x.StartBoss());
            Assert.That(g.Snapshot.Boss.SheetsLeft, Is.EqualTo(11));
            Times(10, () => Waste(g));
            Assert.That((g.Snapshot.IsEnded, g.Snapshot.Boss.SheetsLeft), Is.EqualTo((false, 1)));
            Waste(g);
            Assert.That((g.Snapshot.Boss.SheetsLeft, g.Snapshot.Sheet, g.Snapshot.EndReason, g.Snapshot.EndingId),
                Is.EqualTo((0, (SheetSnapshot)null, RunEndReason.BossLost, "BAD-2")));
            var r = Ok(g, x => x.RestoreChapter());
            Assert.That(r.Beats, Is.Empty);
            var s = g.Snapshot;
            Assert.That((s.Day, s.Mode, s.Money, s.LampOil, s.Boss, s.RetryCount, s.TotalOilCost),
                Is.EqualTo((13, WorkshopMode.Walking, 150, false, (BossState)null, 1, 0)));
        }
    }
}
