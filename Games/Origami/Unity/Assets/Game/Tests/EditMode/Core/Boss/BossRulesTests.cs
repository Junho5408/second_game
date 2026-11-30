using System;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Geometry;
using Origami.Core.Recognition;

namespace Origami.Tests.Boss
{
    // C-355 / D-350 [T6]: BossRules as pure functions — R-025 (demand list, phases, damage, lamps, loss check), R-026 (oil sheets),
    // F-016 AC-01 (demand list examples with the models present at T6; the cat example is T9's CatalogCompleteTests).
    public class BossRulesTests
    {
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        private static readonly string[] Phase1 = BookCatalog.ModelIdsOf(new[] { BookIds.B1 }).ToArray();
        private static readonly string[] Phase2 = BookCatalog.ModelIdsOf(new[] { BookIds.B1, BookIds.Boss }).ToArray();

        private static RecognitionResult Recognize(PaperState s, string[] candidates) =>
            Recognizer.Recognize(s, candidates, ModelCatalog.Recognition);

        /// <summary>Ref(m): the exact reference state → m ★3 when m is a candidate.</summary>
        private static RecognitionResult Ref(string m, string[] candidates = null) =>
            Recognize(ModelCatalog.ReferenceState(m), candidates ?? Phase1);

        /// <summary>Var(dy): the house roof by hand (CONTENT §4 J-04~J-06): 0.06 → house ★2, 0.15 → house ★1.</summary>
        private static RecognitionResult Var(double dy)
        {
            var s = PaperState.Initial;
            s = FoldPlanner.Apply(s, FoldStep.Fold(V(-1, 1), V(-1, -1), false, 0));
            s = FoldPlanner.Apply(s, FoldStep.Fold(V(-1, 0), V(-0.6, -0.8 + dy), false, 0));
            s = FoldPlanner.Apply(s, FoldStep.Fold(V(1, 0), V(0.6, -0.8 + dy), false, 0));
            return Recognize(s, Phase1);
        }

        /// <summary>CONTENT §4.3 T-01: folded in half once → crumpled paper.</summary>
        private static RecognitionResult Crumpled() =>
            Recognize(FoldPlanner.Apply(PaperState.Initial, FoldStep.Fold(V(-1, 1), V(-1, -1), false, 0)), Phase2);

        /// <summary>Dragon steps 1~7 and the tail to (v, v): 0.1 = ★3, 0 = ★2 (0.945), −0.1 = ★1 (CONTENT §4.3 T-02, 0.888).</summary>
        private static RecognitionResult DragonTail(double v)
        {
            var d = ModelCatalog.Find(ModelIds.Dragon);
            var s = PaperState.Initial;
            for (int i = 0; i < 7; i++) s = FoldPlanner.Apply(s, d.Steps[i]);
            s = FoldPlanner.Apply(s, FoldStep.Fold(V(1, 1), V(v, v), false, 0));
            return Recognize(s, Phase2);
        }

        private static SalesCounts Sales(params (string Model, int Count)[] sales)
        {
            var c = SalesCounts.Empty;
            foreach (var (m, n) in sales) c = c.With(m, n);
            return c;
        }

        private static BossState Take(BossState s) => BossRules.TakeSheet(s);

        // ------------------------------------------------------------------------------------------------ test inputs

        [Test]
        public void TestInputs_HaveTheExpectedGrades()
        {
            Assert.AreEqual(Grade.Star3, Ref("plane").Grade);
            Assert.AreEqual(("house", Grade.Star2), (Var(0.06).ModelId, Var(0.06).Grade));
            Assert.AreEqual(("house", Grade.Star1), (Var(0.15).ModelId, Var(0.15).Grade));
            Assert.IsFalse(Crumpled().IsPiece);
            Assert.AreEqual(("dragon", Grade.Star3), (DragonTail(0.1).ModelId, DragonTail(0.1).Grade));
            Assert.AreEqual(("dragon", Grade.Star2), (DragonTail(0).ModelId, DragonTail(0).Grade));
            Assert.AreEqual(("dragon", Grade.Star1), (DragonTail(-0.1).ModelId, DragonTail(-0.1).Grade));
            Assert.AreEqual(0.888, DragonTail(-0.1).Score, 0.01, "CONTENT §4.3 T-02");
            Assert.IsFalse(Ref("dragon").IsPiece, "R-025: dragon in phase 1 → not a candidate → crumpled");
        }

        // ------------------------------------------------------------------------------------------------ DemandList (F-016 AC-01)

        [Test]
        public void F016_AC01_DemandList_Examples()
        {
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" },
                BossRules.DemandList(Sales(("plane", 10), ("house", 3))).ToArray());
            CollectionAssert.AreEqual(new[] { "tulip", "plane", "house", "envelope" }, BossRules.DemandList(Sales(("tulip", 2))).ToArray());
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, BossRules.DemandList(SalesCounts.Empty).ToArray());
            // The AC's literal example (cat B2 and dog B3 are in the catalogue since ORIGAMI-048): ties in catalogue order, 5th dropped.
            CollectionAssert.AreEqual(new[] { "cat", "dog", "plane", "house" },
                BossRules.DemandList(Sales(("house", 3), ("plane", 3), ("cat", 5), ("dog", 5), ("tulip", 1))).ToArray());
            // Same property with other models: most sold first, ties in catalogue order (dog B3 before tulip B6; plane before
            // house), the 5th (cicada 1) dropped.
            CollectionAssert.AreEqual(new[] { "dog", "tulip", "plane", "house" },
                BossRules.DemandList(Sales(("house", 3), ("plane", 3), ("tulip", 5), ("dog", 5), ("cicada", 1))).ToArray());
        }

        [Test]
        public void R025_DemandList_FillsWithB1InOrderSkippingListed_AndIgnoresZeroCounts()
        {
            CollectionAssert.AreEqual(new[] { "hat", "envelope", "plane", "house" },
                BossRules.DemandList(Sales(("hat", 4), ("envelope", 1), ("plane", 0))).ToArray());
            CollectionAssert.AreEqual(new[] { "cicada", "dog", "tulip", "plane" },
                BossRules.DemandList(Sales(("cicada", 9), ("dog", 2), ("tulip", 1))).ToArray());
            var list = BossRules.DemandList(Sales(("house", 1)));
            Assert.AreEqual(RuleConstants.BossDemandCount, list.Count);
            Assert.AreEqual(list.Count, list.Distinct().Count(), "4 different models");
            Assert.Throws<ArgumentNullException>(() => BossRules.DemandList(null));
            Assert.Throws<NotSupportedException>(() => ((System.Collections.Generic.IList<string>)list).Add("x"), "read-only copy");
        }

        // ------------------------------------------------------------------------------------------------ Start (R-025, R-026, D-350)

        [Test]
        public void R025_Start_Values()
        {
            var s = BossRules.Start(Sales(("plane", 10), ("house", 3)), false);
            Assert.AreEqual(BossPhase.Demands, s.Phase);
            Assert.AreEqual(12, s.Hp);
            Assert.AreEqual(3, s.Lamps);
            Assert.AreEqual(9, s.SheetsLeft);
            Assert.AreEqual(9, s.SheetsTotal);
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, s.Demands.ToArray());
            Assert.AreEqual(0, s.DemandIndex);
            Assert.AreEqual("plane", s.CurrentDemandId);
            Assert.AreEqual(0, s.Hits);
            Assert.AreEqual(0, s.SheetsUsed);
            Assert.AreEqual(0, s.LampsLost);
            Assert.AreEqual(Grade.None, s.DragonGrade);
            Assert.IsFalse(s.Won || s.Lost || s.IsOver);
            Assert.Throws<ArgumentNullException>(() => BossRules.Start(null, false));
        }

        [Test]
        public void R026_Start_WithLampOil_Has11Sheets()
        {
            var s = BossRules.Start(SalesCounts.Empty, true);
            Assert.AreEqual(11, s.SheetsLeft);
            Assert.AreEqual(11, s.SheetsTotal);
            Assert.AreEqual(RuleConstants.BossSheets + RuleConstants.LampOilBossSheets, s.SheetsTotal);
        }

        // ------------------------------------------------------------------------------------------------ TakeSheet

        [Test]
        public void TakeSheet_CountsDown_AndRejectsAtZeroOrOver()
        {
            var s = BossRules.Start(SalesCounts.Empty, false);
            var t = Take(s);
            Assert.AreEqual(8, t.SheetsLeft);
            Assert.AreEqual(9, t.SheetsTotal);
            Assert.AreEqual(1, t.SheetsUsed);
            Assert.AreEqual(9, s.SheetsLeft, "immutable");
            Assert.Throws<ArgumentNullException>(() => BossRules.TakeSheet(null));
            for (int i = 0; i < 8; i++) t = Take(t);
            Assert.AreEqual(0, t.SheetsLeft);
            Assert.Throws<InvalidOperationException>(() => BossRules.TakeSheet(t));
            var lost = BossRules.Discard(t).State;
            Assert.IsTrue(lost.Lost);
            Assert.Throws<InvalidOperationException>(() => BossRules.TakeSheet(lost));
        }

        // ------------------------------------------------------------------------------------------------ phase 1 (F-016 AC-02, AC-04)

        [Test]
        public void F016_AC02_FourStar3Hits_EnterDragonPhase_ThenDragonWins()
        {
            var s = BossRules.Start(Sales(("plane", 10), ("house", 3)), false);
            var expectedHp = new[] { 9, 6, 3, 0 };
            var demands = new[] { "plane", "house", "envelope", "hat" };
            for (int i = 0; i < 4; i++)
            {
                s = Take(s);
                Assert.AreEqual(demands[i], s.CurrentDemandId);
                var turn = BossRules.Finish(s, Ref(demands[i]));
                Assert.AreEqual(BossTurnKind.Hit, turn.Kind);
                Assert.AreEqual(i == 3, turn.EnteredDragonPhase, "step " + i);
                s = turn.State;
                Assert.AreEqual(expectedHp[i], s.Hp);
                Assert.AreEqual(i + 1, s.Hits);
                Assert.AreEqual(3, s.Lamps);
            }
            Assert.AreEqual(BossPhase.Dragon, s.Phase);
            Assert.IsNull(s.CurrentDemandId, "phase 2: the shadow is gone");
            Assert.AreEqual(0, s.DemandIndex, "4 hits wrap around");
            Assert.IsFalse(s.IsOver);
            s = Take(s);
            var win = BossRules.Finish(s, DragonTail(0.1));
            Assert.AreEqual(BossTurnKind.Won, win.Kind);
            Assert.IsFalse(win.EnteredDragonPhase);
            Assert.IsTrue(win.State.Won && win.State.IsOver);
            Assert.IsFalse(win.State.Lost);
            Assert.AreEqual(Grade.Star3, win.State.DragonGrade);
            Assert.AreEqual(5, win.State.SheetsUsed);
            Assert.AreEqual(0, win.State.LampsLost);
            Assert.AreEqual(4, win.State.Hits);
            Assert.Throws<InvalidOperationException>(() => BossRules.Finish(win.State, Ref("plane")));
            Assert.Throws<InvalidOperationException>(() => BossRules.Discard(win.State));
        }

        [Test]
        public void F016_AC04_WrongAndGradedDamage()
        {
            var s = BossRules.Start(Sales(("plane", 10), ("house", 3)), false);
            var t = BossRules.Finish(Take(s), Ref("house"));   // demand plane
            Assert.AreEqual(BossTurnKind.Miss, t.Kind);
            Assert.AreEqual((2, 12, "plane", 8, 1), (t.State.Lamps, t.State.Hp, t.State.CurrentDemandId, t.State.SheetsLeft, t.State.LampsLost));
            t = BossRules.Finish(Take(t.State), Ref("plane"));
            Assert.AreEqual((9, "house"), (t.State.Hp, t.State.CurrentDemandId));
            t = BossRules.Finish(Take(t.State), Var(0.06));   // house ★2
            Assert.AreEqual(BossTurnKind.Hit, t.Kind);
            Assert.AreEqual((7, "envelope"), (t.State.Hp, t.State.CurrentDemandId));
            t = BossRules.Finish(Take(t.State), Var(0.15));   // house ★1 for envelope
            Assert.AreEqual(BossTurnKind.Miss, t.Kind);
            Assert.AreEqual((1, 7, "envelope"), (t.State.Lamps, t.State.Hp, t.State.CurrentDemandId));
            t = BossRules.Finish(Take(t.State), Ref("dragon"));   // phase 1: dragon is not a candidate → crumpled
            Assert.AreEqual(BossTurnKind.Miss, t.Kind);
            Assert.AreEqual(0, t.State.Lamps);
            Assert.IsTrue(t.State.Lost && t.State.IsOver);
            Assert.IsFalse(t.State.Won);
            Assert.AreEqual(3, t.State.LampsLost);
            Assert.AreEqual(2, t.State.Hits);
            Assert.AreEqual(Grade.None, t.State.DragonGrade);
        }

        [Test]
        public void R025_HpStopsAtZero_Star1HitCounts()
        {
            // HP never goes below 0: 3 ★3 hits (12 → 3), then a ★… hit that would overshoot stops at 0.
            var s = BossRules.Start(Sales(("house", 9), ("plane", 1)), false);   // demands house, plane, envelope, hat
            s = BossRules.Finish(Take(s), Var(0.15)).State;                       // house ★1 → 11
            Assert.AreEqual((11, 1, "plane"), (s.Hp, s.Hits, s.CurrentDemandId));
            s = BossRules.Finish(Take(s), Ref("plane")).State;      // 8
            s = BossRules.Finish(Take(s), Ref("envelope")).State;   // 5
            s = BossRules.Finish(Take(s), Ref("hat")).State;        // 2
            Assert.AreEqual((2, "house"), (s.Hp, s.CurrentDemandId), "the 4th demand wraps to the 1st");
            var t = BossRules.Finish(Take(s), Ref("house", Phase1));   // ★3 = 3 > 2
            Assert.AreEqual(0, t.State.Hp);
            Assert.IsTrue(t.EnteredDragonPhase);
            Assert.AreEqual(BossPhase.Dragon, t.State.Phase);
        }

        [Test]
        public void F016_AC07_LastSheetHitToZero_EntersDragonPhaseAndLoses()
        {
            var s = BossRules.Start(Sales(("plane", 10), ("house", 3)), false);
            for (int i = 0; i < 5; i++) s = BossRules.Discard(Take(s)).State;
            foreach (var m in new[] { "plane", "house", "envelope" }) s = BossRules.Finish(Take(s), Ref(m)).State;
            var t = BossRules.Finish(Take(s), Ref("hat"));
            Assert.AreEqual(BossTurnKind.Hit, t.Kind);
            Assert.IsTrue(t.EnteredDragonPhase);
            Assert.AreEqual(0, t.State.Hp);
            Assert.AreEqual(0, t.State.SheetsLeft);
            Assert.AreEqual(BossPhase.Dragon, t.State.Phase);
            Assert.IsTrue(t.State.Lost);
        }

        // ------------------------------------------------------------------------------------------------ phase 2 (F-016 AC-05)

        private static BossState DragonPhase()
        {
            var s = BossRules.Start(Sales(("plane", 10), ("house", 3)), false);
            foreach (var m in new[] { "plane", "house", "envelope", "hat" }) s = BossRules.Finish(Take(s), Ref(m)).State;
            Assert.AreEqual(BossPhase.Dragon, s.Phase);
            return s;
        }

        [Test]
        public void F016_AC05_PhaseTwoRules()
        {
            var s = DragonPhase();
            var t = BossRules.Finish(Take(s), Ref("plane", Phase2));   // another model
            Assert.AreEqual(BossTurnKind.Miss, t.Kind);
            Assert.AreEqual((2, 0), (t.State.Lamps, t.State.Hp), "HP stays 0");
            Assert.AreEqual(4, t.State.Hits, "phase-2 misses are not hits");
            var weak = BossRules.Finish(Take(t.State), DragonTail(-0.1));
            Assert.AreEqual(BossTurnKind.TooWeak, weak.Kind);
            Assert.AreEqual(2, weak.State.Lamps, "★1: only the sheet is lost");
            Assert.AreEqual(t.State.SheetsLeft - 1, weak.State.SheetsLeft);
            Assert.IsFalse(weak.State.IsOver);
            var d = BossRules.Discard(Take(weak.State));
            Assert.AreEqual(BossTurnKind.Discarded, d.Kind);
            Assert.AreEqual(2, d.State.Lamps);
            var c = BossRules.Finish(Take(d.State), Crumpled());
            Assert.AreEqual(BossTurnKind.Miss, c.Kind);
            Assert.AreEqual(1, c.State.Lamps);
            var win = BossRules.Finish(Take(c.State), DragonTail(0));   // dragon ★2
            Assert.AreEqual(BossTurnKind.Won, win.Kind);
            Assert.AreEqual(Grade.Star2, win.State.DragonGrade);
            Assert.AreEqual(2, win.State.LampsLost);
        }

        [Test]
        public void R025_PhaseTwo_WinOnTheLastSheet_IsAWin()
        {
            var s = BossRules.Start(SalesCounts.Empty, false);
            for (int i = 0; i < 4; i++) s = BossRules.Discard(Take(s)).State;
            foreach (var m in new[] { "plane", "house", "envelope", "hat" }) s = BossRules.Finish(Take(s), Ref(m)).State;
            Assert.AreEqual(1, s.SheetsLeft);
            var win = BossRules.Finish(Take(s), DragonTail(0.1));
            Assert.IsTrue(win.State.Won, "a win is checked before the loss check");
            Assert.IsFalse(win.State.Lost);
            Assert.AreEqual(0, win.State.SheetsLeft);
        }

        // ------------------------------------------------------------------------------------------------ Discard / loss (F-016 AC-06)

        [Test]
        public void F016_AC06_NineDiscards_LoseOnSheets_EightDoNot()
        {
            var s = BossRules.Start(SalesCounts.Empty, false);
            for (int i = 0; i < 8; i++)
            {
                var d = BossRules.Discard(Take(s));
                Assert.AreEqual(BossTurnKind.Discarded, d.Kind);
                Assert.IsFalse(d.EnteredDragonPhase);
                s = d.State;
                Assert.AreEqual((3, 12), (s.Lamps, s.Hp), "discard: lamps and HP unchanged");
                Assert.IsFalse(s.IsOver, "after " + (i + 1));
            }
            Assert.AreEqual(1, s.SheetsLeft);
            var last = BossRules.Discard(Take(s));
            Assert.IsTrue(last.State.Lost);
            Assert.AreEqual(0, last.State.LampsLost);
            Assert.AreEqual(9, last.State.SheetsUsed);
        }

        [Test]
        public void Finish_Discard_ArgumentChecks()
        {
            var s = Take(BossRules.Start(SalesCounts.Empty, false));
            Assert.Throws<ArgumentNullException>(() => BossRules.Finish(null, Ref("plane")));
            Assert.Throws<ArgumentNullException>(() => BossRules.Finish(s, null));
            Assert.Throws<ArgumentNullException>(() => BossRules.Discard(null));
        }

        [Test]
        public void BossState_ListsAreReadOnlyCopies()
        {
            var s = BossRules.Start(SalesCounts.Empty, false);
            Assert.Throws<NotSupportedException>(() => ((System.Collections.Generic.IList<string>)s.Demands)[0] = "x");
        }
    }
}
