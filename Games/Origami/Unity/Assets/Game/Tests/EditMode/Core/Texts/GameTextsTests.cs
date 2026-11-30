using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Endings;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Texts;
using Origami.Core.Tutorial;
using static Origami.Tests.Texts.TextScenarios;

namespace Origami.Tests.Texts
{
    // C-370 GameTexts v3 — F-013 AC-01 (pre-boss part)/AC-02, F-010 result texts (R-012), F-006 guide titles, the C-370 line
    // formats of the settlement (F-011 AC-09 data), counter, result and result buttons (F-012 AC-09 data). Expected strings:
    // FEATURE_SPECS F-013 / GAME_RULES R-012 / CONTENT §6·§8 / C-370 table literally. Boss texts (mode Boss, HUD boss line, boss result line) are BossTextsTests (T6).
    public class GameTextsTests
    {
        // ------------------------------------------------------------------------------------------------ F-013 AC-01

        [TestCase(RejectReason.SheetOnTable, "테이블 위 종이를 먼저 완성하거나 버리세요")]
        [TestCase(RejectReason.NoSheetsLeft, "오늘은 종이를 다 썼어요. 침대에서 쉬세요")]
        [TestCase(RejectReason.NotEnoughMoney, "돈이 모자라요")]
        [TestCase(RejectReason.NoFolds, "아직 접지 않았어요")]
        [TestCase(RejectReason.NothingToUndo, "되돌릴 것이 없어요")]
        [TestCase(RejectReason.AlreadyOwned, "이미 가지고 있어요")]
        [TestCase(RejectReason.NotAvailable, "아직 볼 수 없어요")]
        [TestCase(RejectReason.NoGuide, "")]
        [TestCase(RejectReason.WrongMode, "")]
        [TestCase(RejectReason.UnknownTarget, "")]
        [TestCase(RejectReason.UnknownBook, "")]
        [TestCase(RejectReason.NoRetry, "")]
        [TestCase(RejectReason.RunEnded, "")]
        [TestCase(RejectReason.None, "")]
        [TestCase(RejectReason.NoSheet, "")]
        public void F013_AC01_RejectMessageTable(RejectReason reason, string expected)
        {
            Assert.AreEqual(expected, GameTexts.RejectMessage(reason, FoldError.None));
            // the fold error only matters for InvalidFold
            Assert.AreEqual(expected, GameTexts.RejectMessage(reason, FoldError.NothingGrabbed));
        }

        [TestCase(FoldError.DragTooShort, "조금 더 끌어 주세요")]
        [TestCase(FoldError.NothingGrabbed, "잡은 곳에 종이가 없어요")]
        [TestCase(FoldError.NothingToFold, "접히는 부분이 없어요")]
        [TestCase(FoldError.LineOutsidePaper, "접는 선이 종이 밖이에요")]
        [TestCase(FoldError.InvalidLayers, "")]
        [TestCase(FoldError.None, "")]
        public void F013_AC01_InvalidFoldUsesFoldErrorText(FoldError error, string expected)
        {
            Assert.AreEqual(expected, GameTexts.RejectMessage(RejectReason.InvalidFold, error));
        }

        [Test]
        public void F013_AC01_EveryReasonHasADefinedText()
        {
            foreach (RejectReason r in Enum.GetValues(typeof(RejectReason)))
                foreach (FoldError e in Enum.GetValues(typeof(FoldError)))
                    Assert.IsNotNull(GameTexts.RejectMessage(r, e), r + "/" + e);
            Assert.AreEqual("", GameTexts.RejectMessage((RejectReason)999, FoldError.None));
        }

        [Test]
        public void F013_AC01_RealRejectionsMapToText()
        {
            var g = new OrigamiGame();
            Sit(g);
            Assert.AreEqual("", Text(g.Finish()), "no sheet → NoSheet is silent");
            Take(g);
            Assert.AreEqual("아직 접지 않았어요", Text(g.Finish()));
            Assert.AreEqual("되돌릴 것이 없어요", Text(g.Undo()));
            Assert.AreEqual("테이블 위 종이를 먼저 완성하거나 버리세요", Text(g.TakeSheet()));
            Assert.AreEqual("조금 더 끌어 주세요", Text(g.Fold(V(0, 0), V(0, 0), false, 0)));
            Assert.AreEqual("", Text(g.Interact(InteractTargets.Bookshelf)), "WrongMode is silent");
            Ok(g.OpenBook(null), "OpenBook");
            Assert.AreEqual("돈이 모자라요", Text(g.BuyBook(BookIds.B6)));
            Assert.AreEqual("이미 가지고 있어요", Text(g.BuyBook(BookIds.B1)));
            Assert.AreEqual("", Text(g.BuyBook(BookIds.Boss)), "UnknownBook is silent");
            Assert.AreEqual("아직 볼 수 없어요", Text(g.OpenBook(BookIds.Boss)));
            Assert.AreEqual("", Text(g.RestoreChapter()), "WrongMode is silent");
        }

        private static string Text(CommandResult r) => GameTexts.RejectMessage(r.Reason, r.FoldError);

        // ------------------------------------------------------------------------------------------------ F-013 AC-02, HUD

        [Test]
        public void F013_AC02_HudAfterF011AC01()
        {
            var g = new OrigamiGame();
            Sit(g);
            for (int i = 0; i < 6; i++) Ref(g, ModelIds.Plane);
            Night(g);
            var hud = GameTexts.Hud(g.Snapshot);
            Assert.AreEqual((2, 42, 6), (hud.Day, hud.Money, hud.SheetsLeft));
            Assert.AreEqual(BookIds.B2, hud.PopularBookId);
            Assert.AreEqual("「문방구」", hud.PopularName);
            Assert.AreEqual((3, 30), (hud.NextQuota.Night, hud.NextQuota.Amount));
            CollectionAssert.AreEqual(new[] { "2일차 / 12", "돈 42원", "오늘 남은 종이 6 / 6", "오늘의 인기: 「문방구」", "다음 빚: 3일 밤 30원" },
                hud.Lines);
        }

        [Test]
        public void F013_AC02_HudAfterF001AC08_AndOnDay13()
        {
            var g = new OrigamiGame();
            Sit(g);
            for (int i = 0; i < 6; i++) Ref(g, ModelIds.Plane);
            for (int i = 0; i < 3; i++) Night(g);
            var hud = GameTexts.Hud(g.Snapshot);
            Assert.AreEqual((4, 12, 6), (hud.Day, hud.Money, hud.SheetsLeft));
            Assert.AreEqual(BookIds.B3, hud.PopularBookId);
            Assert.AreEqual((6, 100), (hud.NextQuota.Night, hud.NextQuota.Amount));
            CollectionAssert.AreEqual(new[] { "4일차 / 12", "돈 12원", "오늘 남은 종이 6 / 6", "오늘의 인기: 「동물 얼굴」", "다음 빚: 6일 밤 100원" },
                hud.Lines);

            var h = new OrigamiGame(new RunSetup(12, 610, new[] { BookIds.B1 }));
            Night(h);
            var last = GameTexts.Hud(h.Snapshot);
            Assert.AreEqual((13, 0, 0), (last.Day, last.Money, last.SheetsLeft));
            Assert.IsNull(last.PopularBookId);
            Assert.AreEqual("", last.PopularName);
            Assert.IsNull(last.NextQuota);
            CollectionAssert.AreEqual(new[] { "마지막 밤", "돈 0원" }, last.Lines);
        }

        [Test]
        public void F013_HudNewRunAndSeatedSheetLine()
        {
            var g = new OrigamiGame();
            var start = new[] { "1일차 / 12", "돈 20원", "오늘 남은 종이 6 / 6", "오늘의 인기: 「첫걸음」", "다음 빚: 3일 밤 30원" };
            CollectionAssert.AreEqual(start, GameTexts.Hud(g.Snapshot).Lines);
            Assert.AreEqual("「첫걸음」", GameTexts.Hud(g.Snapshot).PopularName);

            Sit(g);
            CollectionAssert.AreEqual(start, GameTexts.Hud(g.Snapshot).Lines, "seated without a sheet: no count line");
            Take(g);
            CollectionAssert.AreEqual(new[]
            {
                "1일차 / 12", "돈 20원", "오늘 남은 종이 5 / 6", "오늘의 인기: 「첫걸음」", "다음 빚: 3일 밤 30원", "접은 횟수 0 · 자국 0",
            }, GameTexts.Hud(g.Snapshot).Lines);
            var plane = ModelCatalog.Find(ModelIds.Plane).Steps;
            Apply(g, plane[0]);
            Apply(g, plane[1]);
            Apply(g, plane[2]);
            Assert.AreEqual("접은 횟수 2 · 자국 1", GameTexts.Hud(g.Snapshot).Lines[5]);
            Stand(g);
            Assert.AreEqual(5, GameTexts.Hud(g.Snapshot).Lines.Count, "walking: the sheet line is a seated line");
        }

        [Test]
        public void Hud_NullThrowsAndLinesAreReadOnly()
        {
            Assert.Throws<ArgumentNullException>(() => GameTexts.Hud(null));
            var lines = GameTexts.Hud(new OrigamiGame().Snapshot).Lines;
            Assert.Throws<NotSupportedException>(() => ((IList<string>)lines).Add("x"));
        }

        // ------------------------------------------------------------------------------------------------ F-013 prompts / hints

        [TestCase("table", "E: 앉기")]
        [TestCase("bookshelf", "E: 책 읽기")]
        [TestCase("counter", "E: 판매대 보기")]
        [TestCase("bed", "E: 잠자기")]
        [TestCase("door", "E: 편지 보기")]
        [TestCase(null, "")]
        [TestCase("", "")]
        [TestCase("Table", "")]
        [TestCase("trash", "")]
        public void F013_InteractPrompt(string target, string expected)
        {
            Assert.AreEqual(expected, GameTexts.InteractPrompt(target));
            for (int day = 1; day <= 12; day++) Assert.AreEqual(expected, GameTexts.InteractPrompt(target, day), "day " + day);
        }

        [TestCase("table", "E: 마지막 밤")]
        [TestCase("bed", "")]
        [TestCase("bookshelf", "E: 책 읽기")]
        [TestCase("counter", "E: 판매대 보기")]
        [TestCase("door", "E: 편지 보기")]
        [TestCase(null, "")]
        public void F013_InteractPrompt_Day13(string target, string expected)
        {
            Assert.AreEqual(expected, GameTexts.InteractPrompt(target, 13));
        }

        [Test]
        public void C370_BookTitles_AndChapterNames()
        {
            Assert.AreEqual("「첫걸음」", GameTexts.BookTitle(BookIds.B1));
            Assert.AreEqual("「문방구」", GameTexts.BookTitle(BookIds.B2));
            Assert.AreEqual("「동물 얼굴」", GameTexts.BookTitle(BookIds.B3));
            Assert.AreEqual("「바다」", GameTexts.BookTitle(BookIds.B4));
            Assert.AreEqual("「연 접기」", GameTexts.BookTitle(BookIds.B5));
            Assert.AreEqual("「여름밤」", GameTexts.BookTitle(BookIds.B6));
            Assert.AreEqual("「마지막 쪽」", GameTexts.BookTitle(BookIds.Boss));
            Assert.AreEqual("", GameTexts.BookTitle(null));
            Assert.AreEqual("", GameTexts.BookTitle("B7"));
            Assert.AreEqual("", GameTexts.BookTitle("b1"));
            CollectionAssert.AreEqual(new[] { "「빚」", "「귀와 꼬리」", "「지느러미와 날개」", "「머리」", "「마지막 주름」" },
                new[] { 1, 2, 3, 4, 5 }.Select(GameTexts.ChapterName).ToArray());
            Assert.Throws<ArgumentOutOfRangeException>(() => GameTexts.ChapterName(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameTexts.ChapterName(6));
        }

        [Test]
        public void F013_HintTexts()
        {
            Assert.AreEqual("WASD/방향키로 걸어 작업 테이블로 가세요", GameTexts.WalkHint);
            Assert.AreEqual("Space: 종이 꺼내기", GameTexts.TakeSheetHint);
            Assert.AreEqual("이제부터 접는 법은 책에서만 볼 수 있어요. 앉아서 B 또는 책장에서 E", GameTexts.PostTutorialHint);
        }

        [Test]
        public void ModelName_CatalogueNames()
        {
            Assert.AreEqual("종이비행기", GameTexts.ModelName("plane"));
            Assert.AreEqual("집", GameTexts.ModelName("house"));
            Assert.AreEqual("튤립", GameTexts.ModelName("tulip"));
            Assert.AreEqual("강아지 얼굴", GameTexts.ModelName("dog"));
            Assert.AreEqual("매미", GameTexts.ModelName("cicada"));
            Assert.AreEqual("", GameTexts.ModelName(null));
            Assert.AreEqual("", GameTexts.ModelName(""));
            Assert.AreEqual("", GameTexts.ModelName("Plane"));
            Assert.AreEqual("", GameTexts.ModelName("unicorn"));
        }

        // ------------------------------------------------------------------------------------------------ F-010 / R-012

        [Test]
        public void F010_AC01_PieceLine()
        {
            var g = new OrigamiGame();
            Sit(g);
            var r = Ref(g, ModelIds.House);
            Assert.AreEqual("집 ★3 (일치도 100%)", GameTexts.RecognitionLine(r.Recognition));
            Assert.AreEqual("종이비행기 ★3 (일치도 100%)", GameTexts.RecognitionLine(Ref(g, ModelIds.Plane).Recognition));
        }

        [Test]
        public void F010_AC03_CrumpledLineNamesTheMostSimilarModel()
        {
            var g = new OrigamiGame();
            Sit(g);
            Take(g);
            Ok(g.Fold(V(-1, 1), V(-1, -1), false, 0), "Fold");
            var r = Ok(g.Finish(), "Finish").Recognition;
            Assert.IsFalse(r.IsPiece);
            Assert.AreEqual("house", r.BestModelId);
            // the percent value itself is not asserted (J values, review W-6); only the format around it
            Assert.AreEqual("구겨진 종이 (가장 비슷한 작품: 집 " + r.Percent.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%)",
                GameTexts.RecognitionLine(r));
        }

        [Test]
        public void RecognitionLine_NullThrows()
        {
            Assert.Throws<ArgumentNullException>(() => GameTexts.RecognitionLine(null));
        }

        // ------------------------------------------------------------------------------------------------ F-006 guide titles

        [Test]
        public void F006_GuideTitles()
        {
            var steps = PlaneGuide.Steps;
            Assert.AreEqual("종이비행기 1 / 6 — Ctrl을 누른 채 놓으세요", GameTexts.GuideTitle(steps[0]));
            for (int n = 2; n <= 6; n++) Assert.AreEqual("종이비행기 " + n + " / 6", GameTexts.GuideTitle(steps[n - 1]));
            Assert.Throws<ArgumentNullException>(() => GameTexts.GuideTitle(null));

            var g = new OrigamiGame();
            Sit(g);
            Take(g);
            Assert.AreEqual("종이비행기 1 / 6 — Ctrl을 누른 채 놓으세요", GameTexts.GuideTitle(g.Snapshot.Sheet.Guide));
            Apply(g, ModelCatalog.Find(ModelIds.Plane).Steps[0]);
            Assert.AreEqual("종이비행기 2 / 6", GameTexts.GuideTitle(g.Snapshot.Sheet.Guide));
        }

        // ------------------------------------------------------------------------------------------------ settlement (F-011, C-370)

        [Test]
        public void F011_AC01_SettlementLines()
        {
            var g = new OrigamiGame();
            Sit(g);
            for (int i = 0; i < 6; i++) Ref(g, ModelIds.Plane);
            var lines = GameTexts.SettlementLines(Night(g).Settlement);
            CollectionAssert.AreEqual(new[]
            {
                "1일차 정산", "종이비행기 ★3 1번째 13원 (인기)", "종이비행기 ★3 2번째 7원 (인기)", "종이비행기 ★3 3번째 3원 (인기)",
                "종이비행기 ★3 4번째 3원 (인기)", "종이비행기 ★3 5번째 3원 (인기)", "종이비행기 ★3 6번째 3원 (인기)",
                "합계 32원", "정산 후 돈 42원", "내일의 인기: 「문방구」",
            }, lines);
        }

        [Test]
        public void F011_AC03_SettlementLines()
        {
            var g = new OrigamiGame();
            Sit(g);
            Var(g, 0.06);
            Ref(g, ModelIds.House);
            Var(g, 0.15);
            var lines = GameTexts.SettlementLines(Night(g).Settlement);
            CollectionAssert.AreEqual(new[]
            {
                "1일차 정산", "집 ★2 1번째 12원 (인기)", "집 ★3 2번째 10원 (인기)", "집 ★1 3번째 2원 (인기)", "합계 24원", "정산 후 돈 40원",
                "내일의 인기: 「문방구」",
            }, lines);
        }

        [Test]
        public void F011_AC04_SettlementLines_NotPopular()
        {
            var g = new OrigamiGame();
            Night(g);
            Sit(g);
            Ref(g, ModelIds.House);
            CollectionAssert.AreEqual(new[] { "2일차 정산", "집 ★3 1번째 12원", "합계 12원", "정산 후 돈 32원", "내일의 인기: 「첫걸음」" },
                GameTexts.SettlementLines(Night(g).Settlement));
        }

        [Test]
        public void F011_AC09_QuotaLines_PaidFailedAndNight12()
        {
            var g = new OrigamiGame();
            Sit(g);
            for (int i = 0; i < 6; i++) Ref(g, ModelIds.Plane);
            Night(g);
            Night(g);
            CollectionAssert.AreEqual(new[]
            {
                "3일차 정산", "팔린 작품이 없어요", "합계 0원", "빚 30원 냄 → 남은 돈 12원", "정산 후 돈 12원", "내일의 인기: 「동물 얼굴」",
            }, GameTexts.SettlementLines(Night(g).Settlement));

            var f = new OrigamiGame();
            Night(f);
            Night(f);
            CollectionAssert.AreEqual(new[]
            {
                "3일차 정산", "팔린 작품이 없어요", "합계 0원", "빚 30원 — 모자람 10원", "정산 후 돈 20원", "빚을 갚지 못했어요",
            }, GameTexts.SettlementLines(Night(f).Settlement));

            var e = new OrigamiGame(new RunSetup(12, 610, new[] { BookIds.B1 }));
            CollectionAssert.AreEqual(new[]
            {
                "12일차 정산", "팔린 작품이 없어요", "합계 0원", "빚 610원 냄 → 남은 돈 0원", "정산 후 돈 0원", "마지막 밤이 밝아요",
            }, GameTexts.SettlementLines(Night(e).Settlement));
        }

        [Test]
        public void F011_AC06_EmptySettlement()
        {
            var g = new OrigamiGame();
            CollectionAssert.AreEqual(new[] { "1일차 정산", "팔린 작품이 없어요", "합계 0원", "정산 후 돈 20원", "내일의 인기: 「문방구」" },
                GameTexts.SettlementLines(Night(g).Settlement));
            Assert.Throws<ArgumentNullException>(() => GameTexts.SettlementLines(null));
        }

        [Test]
        public void F001_AC05_BankruptSettlementLine()
        {
            var g = BankruptRun(out var last);
            Assert.IsTrue(g.Snapshot.IsEnded);
            CollectionAssert.AreEqual(new[] { "2일차 정산", "팔린 작품이 없어요", "합계 0원", "정산 후 돈 0원", "돈이 모자라 공방 문을 닫았어요" },
                GameTexts.SettlementLines(last.Settlement));
        }

        // ------------------------------------------------------------------------------------------------ counter (C-370)

        [Test]
        public void F011_CounterLines()
        {
            var g = new OrigamiGame();
            CollectionAssert.AreEqual(new[] { "1일차 판매대", "오늘의 인기: 「첫걸음」", "진열된 작품이 없어요", "합계 예상 0원" },
                GameTexts.CounterLines(g.Snapshot));
            Sit(g);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.House);
            CollectionAssert.AreEqual(new[]
            {
                "1일차 판매대", "오늘의 인기: 「첫걸음」", "집 ★3 일치도 100% · 1번째 · 오늘 팔면 18원",
                "종이비행기 ★3 일치도 100% · 1번째 · 오늘 팔면 13원", "집 ★3 일치도 100% · 2번째 · 오늘 팔면 10원", "합계 예상 41원",
            }, GameTexts.CounterLines(g.Snapshot));
            var settled = Night(g).Settlement;
            Assert.AreEqual(41, settled.Total, "the counter forecast = the night's settlement (A3-7)");
            Assert.Throws<ArgumentNullException>(() => GameTexts.CounterLines(null));
        }

        [Test]
        public void F011_CounterLines_Day13()
        {
            // [T6] the day-13 counter ends with the lamp oil line (C-370): "등불 기름 100원", after buying "등불 기름 있음".
            var g = new OrigamiGame(new RunSetup(13, 0, new[] { BookIds.B1 }));
            CollectionAssert.AreEqual(new[] { "마지막 밤 판매대", "오늘 밤은 팔지 않아요", "등불 기름 100원" }, GameTexts.CounterLines(g.Snapshot));
            var rich = new OrigamiGame(new RunSetup(13, 150, new[] { BookIds.B1 }));
            Ok(rich.Interact(InteractTargets.Counter), "counter");
            Ok(rich.BuyLampOil(), "BuyLampOil");
            CollectionAssert.AreEqual(new[] { "마지막 밤 판매대", "오늘 밤은 팔지 않아요", "등불 기름 있음" }, GameTexts.CounterLines(rich.Snapshot));
            CollectionAssert.DoesNotContain(GameTexts.CounterLines(new OrigamiGame().Snapshot), "등불 기름 100원", "days 1~12: no oil line");
        }

        // ------------------------------------------------------------------------------------------------ result (F-012 AC-09 data)

        private static string Debt => EndingCatalog.Find(EndingIds.Debt).Text;

        [Test]
        public void F012_ResultLinesAndButtons_OfF001AC03Run()
        {
            var g = new OrigamiGame();
            for (int d = 0; d < 3; d++) Night(g);
            CollectionAssert.AreEqual(new[]
            {
                "빚", Debt, "1장 「빚」에서 멈췄어요", "최종 돈 20원", "완성한 작품이 없어요", "실패 0", "총 판매액 0원", "총 종이값 0원",
                "총 책값 0원", "총 기름값 0원", "낸 빚 0번 · 0원", "다시 하기 0번",
            }, GameTexts.ResultLines(g.Snapshot));
            CollectionAssert.AreEqual(new[] { "이 장 다시 하기 (1장)", "처음부터" }, GameTexts.ResultButtons(g.Snapshot));
        }

        [Test]
        public void F012_ResultLinesWithCompletionsSalesQuotaAndRetry()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ref(g, ModelIds.House);      // free tutorial sheet, house ★3
            Ref(g, ModelIds.Plane);      // 2원, plane ★3
            for (int d = 0; d < 6; d++) Night(g);   // night 1: 18 + 13 → 49, night 3 pays 30 → 19, night 6 fails
            Assert.IsTrue(g.Snapshot.IsEnded);
            var expected = new List<string>
            {
                "빚", Debt, "2장 「귀와 꼬리」에서 멈췄어요", "최종 돈 19원",
                "종이비행기: ★3 1 · ★2 0 · ★1 0 · 판매 1", "집: ★3 1 · ★2 0 · ★1 0 · 판매 1",
                "실패 0", "총 판매액 31원", "총 종이값 2원", "총 책값 0원", "총 기름값 0원", "낸 빚 1번 · 30원", "다시 하기 0번",
            };
            CollectionAssert.AreEqual(expected, GameTexts.ResultLines(g.Snapshot));
            CollectionAssert.AreEqual(new[] { "이 장 다시 하기 (2장)", "처음부터" }, GameTexts.ResultButtons(g.Snapshot));
            Ok(g.RestoreChapter(), "RestoreChapter");
            for (int d = 0; d < 3; d++) Night(g);
            expected[expected.Count - 1] = "다시 하기 1번";
            CollectionAssert.AreEqual(expected, GameTexts.ResultLines(g.Snapshot));
        }

        [Test]
        public void F012_ResultLines_SoldWithoutCompletion_ListsTheModel()
        {
            var g = new OrigamiGame(new RunSetup(5, 1, new[] { BookIds.B1, BookIds.B3 },
                new[] { new KeyValuePair<string, int>(ModelIds.Dog, 2) }));
            Night(g);                    // day 6 morning, money 1 → Bankrupt
            var lines = GameTexts.ResultLines(g.Snapshot);
            CollectionAssert.Contains(lines, "강아지 얼굴: ★3 0 · ★2 0 · ★1 0 · 판매 2");
            CollectionAssert.DoesNotContain(lines, "완성한 작품이 없어요");
            Assert.AreEqual("2장 「귀와 꼬리」에서 멈췄어요", lines[2]);
            Assert.AreEqual("총 책값 60원", lines.Single(x => x.StartsWith("총 책값")));
        }

        [Test]
        public void F012_ResultLinesOfBankruptRun()
        {
            var g = BankruptRun(out _);
            var lines = GameTexts.ResultLines(g.Snapshot);
            Assert.AreEqual("빚", lines[0]);
            Assert.AreEqual("1장 「빚」에서 멈췄어요", lines[2]);
            Assert.AreEqual("최종 돈 0원", lines[3]);
            Assert.AreEqual("완성한 작품이 없어요", lines[4]);
            Assert.AreEqual("실패 11", lines[5]);
            Assert.AreEqual("총 종이값 20원", lines[7]);
        }

        [Test]
        public void ResultLines_BeforeTheEnd_NoEndingLinesAndNoButtons()
        {
            var lines = GameTexts.ResultLines(new OrigamiGame().Snapshot);
            CollectionAssert.AreEqual(new[]
            {
                "최종 돈 20원", "완성한 작품이 없어요", "실패 0", "총 판매액 0원", "총 종이값 0원", "총 책값 0원", "총 기름값 0원",
                "낸 빚 0번 · 0원", "다시 하기 0번",
            }, lines);
            CollectionAssert.IsEmpty(GameTexts.ResultButtons(new OrigamiGame().Snapshot));
            Assert.Throws<ArgumentNullException>(() => GameTexts.ResultLines(null));
            Assert.Throws<ArgumentNullException>(() => GameTexts.ResultButtons(null));
            Assert.Throws<NotSupportedException>(() => ((IList<string>)GameTexts.ResultButtons(new OrigamiGame().Snapshot)).Add("x"));
        }

        /// <summary>F-001 AC-05 (bankruptcy on the day-3 morning): returns the game and the last Sleep result.</summary>
        private static OrigamiGame BankruptRun(out CommandResult last)
        {
            var g = new OrigamiGame();
            Sit(g);
            for (int i = 0; i < 6; i++) Waste(g);
            Night(g);
            Sit(g);
            for (int i = 0; i < 5; i++) Waste(g);
            last = Night(g);
            Assert.AreEqual(0, g.Snapshot.Money);
            Assert.AreEqual(11, g.Snapshot.FailureCount);
            return g;
        }
    }
}
