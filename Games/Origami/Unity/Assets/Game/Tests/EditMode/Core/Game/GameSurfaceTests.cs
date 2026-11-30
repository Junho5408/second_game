using System;
using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Game;
using Origami.Tests.Folding;

namespace Origami.Tests.Game
{
    // C-350 / C-351 / C-360 (v3, ORIGAMI-046; boss members ORIGAMI-047; §15.6 shims deleted ORIGAMI-052): pins the public surface.
    public class GameSurfaceTests
    {
        [Test]
        public void Namespace_ContainsOnlyContractTypes()
        {
            SurfaceAssert.NamespaceHasOnly(typeof(OrigamiGame).Assembly, "Origami.Core.Game",
                "CommandResult", "DisplayedPiece", "GameSnapshot", "OrigamiGame", "RejectReason", "RunSetup", "SaleLine",
                "SettlementResult", "SheetSnapshot", "WorkshopMode");
        }

        [Test]
        public void OrigamiGame_Surface()
        {
            var t = typeof(OrigamiGame);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            SurfaceAssert.Is(t,
                ".ctor()",
                ".ctor(RunSetup)",
                "GameSnapshot Snapshot {get;}",
                "CommandResult NewRun()",
                "CommandResult Interact(String)",
                "CommandResult StandUp()",
                "CommandResult OpenBook(String)",
                "CommandResult CloseBook()",
                "CommandResult TurnPage(Int32)",
                "CommandResult BuyBook(String)",
                "CommandResult CloseCounter()",
                "CommandResult Sleep(Boolean)",
                "CommandResult TakeSheet()",
                "CommandResult Fold(Vec2,Vec2,Boolean,Int32)",
                "CommandResult Crease(Vec2,Vec2,Int32)",
                "CommandResult Flip()",
                "CommandResult Undo()",
                "CommandResult Unfold()",
                "CommandResult Finish()",
                "CommandResult Discard()",
                "CommandResult SkipGuide()",
                "CommandResult RestoreChapter()",
                "CommandResult BuyLampOil()",
                "CommandResult StartBoss()");
        }

        [Test]
        public void RunSetup_Surface()
        {
            var t = typeof(RunSetup);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            SurfaceAssert.Is(t,
                ".ctor(Int32,Int32,IEnumerable`1,IEnumerable`1)",
                "Int32 Day {get;}", "Int32 Money {get;}", "IReadOnlyList`1 OwnedBookIds {get;}", "SalesCounts Sales {get;}");
            var p = t.GetConstructors()[0].GetParameters();
            Assert.IsTrue(p[3].IsOptional, "salesCounts = null");
            Assert.AreEqual(typeof(IEnumerable<KeyValuePair<string, int>>), p[3].ParameterType);
        }

        [Test]
        public void WorkshopMode_Values() => SurfaceAssert.EnumIs(typeof(WorkshopMode),
            "Walking=1", "Seated=2", "Bookshelf=3", "Counter=4", "SleepConfirm=5", "Ended=6", "Boss=7");

        [Test]
        public void RejectReason_Values() => SurfaceAssert.EnumIs(typeof(RejectReason),
            "None=0", "RunEnded=1", "WrongMode=2", "UnknownTarget=3", "SheetOnTable=4", "NoSheetsLeft=5", "NotEnoughMoney=6",
            "NoSheet=7", "InvalidFold=8", "NothingToUndo=9", "NoFolds=10", "NoGuide=11", "UnknownBook=12", "AlreadyOwned=13",
            "NotAvailable=14", "NoRetry=15");

        [Test]
        public void CommandResult_Surface()
        {
            var t = typeof(CommandResult);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "Boolean Accepted {get;}", "RejectReason Reason {get;}", "FoldError FoldError {get;}", "FoldPlan Plan {get;}",
                "RecognitionResult Recognition {get;}", "StepScore GuideScore {get;}", "SettlementResult Settlement {get;}",
                "IReadOnlyList`1 Beats {get;}");
        }

        [Test]
        public void SaleLine_Surface()
        {
            var t = typeof(SaleLine);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t, "String ModelId {get;}", "String BookId {get;}", "Grade Grade {get;}", "Boolean Popular {get;}",
                "Int32 CopyIndex {get;}", "Int32 Price {get;}");
        }

        [Test]
        public void SettlementResult_Surface()
        {
            var t = typeof(SettlementResult);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "Int32 SettledDay {get;}", "IReadOnlyList`1 Lines {get;}", "Int32 Total {get;}", "QuotaOutcome Quota {get;}",
                "Int32 MoneyAfter {get;}", "RunEndReason EndReason {get;}", "Int32 NextDay {get;}", "String NextPopularBookId {get;}");
        }

        [Test]
        public void DisplayedPiece_Surface()
        {
            var t = typeof(DisplayedPiece);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "String ModelId {get;}", "Grade Grade {get;}", "Double Score {get;}", "Int32 Percent {get;}", "PaperState Shape {get;}",
                "String BookId {get;}", "Int32 CopyIndex {get;}", "Boolean Popular {get;}", "Int32 Price {get;}");
        }

        [Test]
        public void SheetSnapshot_Surface()
        {
            var t = typeof(SheetSnapshot);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "PaperState State {get;}", "Int32 FoldCount {get;}", "Int32 CreaseCount {get;}", "Int32 ActionCount {get;}",
                "Boolean CanUndo {get;}", "Boolean IsTutorial {get;}", "Boolean GuideVisible {get;}", "GuideStep Guide {get;}",
                "IReadOnlyList`1 GuideScores {get;}");
        }

        [Test]
        public void GameSnapshot_Surface()
        {
            var t = typeof(GameSnapshot);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "Int32 Day {get;}", "Int32 Money {get;}", "Int32 SheetsLeft {get;}",
                "WorkshopMode Mode {get;}", "Boolean BookOpen {get;}", "Boolean BookVisible {get;}",
                "String CurrentBookId {get;}", "Int32 BookPage {get;}", "Int32 PageOf(String)",
                "IReadOnlyList`1 OwnedBookIds {get;}", "IReadOnlyList`1 OwnedModelIds {get;}",
                "Boolean FreeSheetAvailable {get;}", "Boolean TutorialFinished {get;}",
                "Boolean HasSat {get;}", "SheetSnapshot Sheet {get;}", "IReadOnlyList`1 Display {get;}",
                "CompletionCounts Completions {get;}", "SalesCounts Sales {get;}", "Int32 FailureCount {get;}", "Int32 TotalSales {get;}",
                "Int32 TotalPaperCost {get;}", "Int32 TotalBookCost {get;}", "Int32 TotalOilCost {get;}",
                "Int32 QuotasPaidCount {get;}", "Int32 QuotasPaidTotal {get;}", "Int32 RetryCount {get;}",
                "Int32 Chapter {get;}", "String PopularBookId {get;}", "QuotaInfo NextQuota {get;}",
                "IReadOnlyList`1 StoryLog {get;}", "Boolean LampOil {get;}", "BossState Boss {get;}", "Boolean BossPageAvailable {get;}", "Int32 RetryChapter {get;}", "Boolean CanRestore {get;}",
                "RunEndReason EndReason {get;}", "String EndingId {get;}", "Boolean Epilogue {get;}", "Boolean IsEnded {get;}");
        }

        /// <summary>
        /// ARCHITECTURE §15.6 (T11 = ORIGAMI-052): every v3 Runtime shim is deleted — no public type or member of the Core assembly
        /// carries <see cref="ObsoleteAttribute"/> (the v2 names are gone, not just hidden).
        /// </summary>
        [Test]
        public void Core_HasNoObsoleteShimLeft()
        {
            var asm = typeof(OrigamiGame).Assembly;
            var found = new List<string>();
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance |
                                                       System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly;
            foreach (var type in asm.GetExportedTypes())
            {
                if (type.IsDefined(typeof(ObsoleteAttribute), false)) found.Add(type.FullName);
                foreach (var m in type.GetMembers(all))
                    if (m.IsDefined(typeof(ObsoleteAttribute), false)) found.Add(type.FullName + "." + m.Name);
            }
            CollectionAssert.IsEmpty(found, "v3 shims left: " + string.Join(", ", found));
            Assert.IsNull(asm.GetType("Origami.Core.Catalog.BookLayout"), "the v2 static BookLayout is deleted (BookDefinition page layout)");
        }

        [Test]
        public void ResultTypes_HaveNoPublicConstructors()
        {
            foreach (var t in new[] { typeof(CommandResult), typeof(SaleLine), typeof(SettlementResult), typeof(DisplayedPiece), typeof(SheetSnapshot), typeof(GameSnapshot) })
                Assert.AreEqual(0, t.GetConstructors().Length, t.Name);
        }
    }
}
