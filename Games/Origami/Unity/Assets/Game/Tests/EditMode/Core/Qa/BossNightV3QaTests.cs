using System;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Recognition;
using static Origami.Tests.Qa.WsDriver;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-047: independent black-box checks of the boss night (R-025, R-026, F-016) for cases the developer's tests do not
    /// replay by command: the dragon folded from a QA transcription of CONTENT §2 (not ModelCatalog), the demand list taken from sales
    /// actually sold on night 12, demand cycling + HP clamped at 0 at game level, the defeat check after a non-winning phase-2 Finish
    /// (dragon ★1 on the last sheet, three phase-2 misses) and a win on the last sheet. Expected values recomputed by QA from
    /// GAME_RULES R-025 (HP 12, 3 lamps, 9 sheets, damage = ★, cycle of 4) and CONTENT §2 / §4.3 T-02.
    /// </summary>
    public class BossNightV3QaTests
    {
        private static readonly double T = Math.Sqrt(2) - 1;   // CONTENT §0 t = √2 − 1

        /// <summary>CONTENT §2 `dragon` table typed by QA: (crease?, grab, drop, mountain?). All layers = 전체 (0).</summary>
        private static (bool Crease, Vec2 Grab, Vec2 Drop, bool Mountain)[] DragonRows(Vec2 tailDrop) => new[]
        {
            (true,  V(1, -1),          V(-1, 1),                 false), // 1 접었다 펴기
            (false, V(-1, 1),          V(T, T),                  false), // 2
            (false, V(1, -1),          V(T, T),                  false), // 3
            (false, V(1, 2 * T - 1),   V(1 - 2 * T, 1 - 2 * T),  false), // 4
            (false, V(2 * T - 1, 1),   V(1 - 2 * T, 1 - 2 * T),  false), // 5
            (false, V(T, -T),          V(-T, T),                 true),  // 6 산접기
            (false, V(-1, -1),         V(-0.1, -0.1),            true),  // 7 산접기 (머리)
            (false, V(1, 1),           tailDrop,                 false), // 8 꼬리
        };

        private static RecognitionResult QaDragon(OrigamiGame g, Vec2 tailDrop)
        {
            Ok(g, x => x.TakeSheet(), "dragon take");
            int i = 0;
            foreach (var r in DragonRows(tailDrop))
            {
                var row = r;
                i++;
                if (row.Crease) Ok(g, x => x.Crease(row.Grab, row.Drop, 0), "dragon step " + i);
                else Ok(g, x => x.Fold(row.Grab, row.Drop, row.Mountain, 0), "dragon step " + i);
            }
            return Ok(g, x => x.Finish(), "dragon finish").Recognition;
        }

        /// <summary>Ref for models outside the QA v2 transcription (envelope, hat): catalogue steps, must be ★3.</summary>
        private static RecognitionResult RefCat(OrigamiGame g, string id)
        {
            Ok(g, x => x.TakeSheet(), "take " + id);
            foreach (var s in ModelCatalog.Find(id).Steps)
            {
                var st = s;
                switch (st.Kind)
                {
                    case FoldStepKind.Fold: Ok(g, x => x.Fold(st.Grab, st.Drop, st.Mountain, st.Layers), id); break;
                    case FoldStepKind.Crease: Ok(g, x => x.Crease(st.Grab, st.Drop, st.Layers), id); break;
                    default: Ok(g, x => x.Flip(), id); break;
                }
            }
            return Ok(g, x => x.Finish(), "finish " + id).Recognition;
        }

        /// <summary>Four ★3 hits on the default demand list [plane, house, envelope, hat] → HP 0, phase 2.</summary>
        private static void FourHits(OrigamiGame g)
        {
            Ref3(g, "plane");
            Ref3(g, "house");
            Assert.That(RefCat(g, "envelope").Grade, Is.EqualTo(Grade.Star3));
            Assert.That(RefCat(g, "hat").Grade, Is.EqualTo(Grade.Star3));
            Assert.That(g.Snapshot.Boss.Phase, Is.EqualTo(BossPhase.Dragon));
        }

        // ------------------------------------------------------------------ dragon from the QA transcription (CONTENT §2, §4.3)

        [Test]
        public void Qa_Dragon_FromContentTable_IsStar3_AndWinsTheNight()
        {
            var g = BossNight();
            FourHits(g);
            var rec = QaDragon(g, V(0.1, 0.1));
            Assert.That((rec.ModelId, rec.Grade, rec.Percent), Is.EqualTo(("dragon", Grade.Star3, 100)));
            var s = g.Snapshot;
            Assert.That(s.EndReason, Is.EqualTo(RunEndReason.BossWon));
            Assert.That(s.EndingId, Is.EqualTo(EndingIds.Dawn), "GOOD: one book");
            Assert.That((s.Boss.SheetsUsed, s.Boss.LampsLost, s.Boss.Hits, s.Boss.DragonGrade), Is.EqualTo((5, 0, 4, Grade.Star3)));
        }

        [Test]
        public void Qa_Dragon_T02_TailAtMinus01_IsStar1_0888()
        {
            var g = BossNight();
            FourHits(g);
            var rec = QaDragon(g, V(-0.1, -0.1));
            Assert.That((rec.ModelId, rec.Grade), Is.EqualTo(("dragon", Grade.Star1)));
            Assert.That(rec.Score, Is.EqualTo(0.888).Within(0.01), "CONTENT §4.3 T-02");
            Assert.That(g.Snapshot.Boss.Lamps, Is.EqualTo(3), "★1: '아직 모자라', lamps kept");
            Assert.That(g.Snapshot.Boss.SheetsLeft, Is.EqualTo(9 - 5));
            Assert.That(g.Snapshot.IsEnded, Is.False);
        }

        [Test]
        public void Qa_Dragon_InPhaseOne_IsCrumpled_LampOut()
        {
            var g = BossNight();
            var rec = QaDragon(g, V(0.1, 0.1));
            Assert.That(rec.IsPiece, Is.False, "R-013: dragon is a candidate only in phase 2");
            Assert.That((g.Snapshot.Boss.Lamps, g.Snapshot.Boss.Hp, g.Snapshot.Boss.CurrentDemandId), Is.EqualTo((2, 12, "plane")));
        }

        // ------------------------------------------------------------------ demand list from sales sold by command

        [Test]
        public void Qa_DemandList_FromNight12Sales_TieBrokenByCatalogueOrder()
        {
            // Day 12 with B1+B3: sell dog ×1 and house ×1 on night 12 (quota 610 paid). Sales {house 1, dog 1}: tie → catalogue
            // order (house B1 before dog B3), then B1 fill plane, envelope (house already listed) → [house, dog, plane, envelope].
            var g = Day(12, 800, "B1", "B3");
            Sit(g);
            Ref3(g, "dog");
            Ref3(g, "house");
            Night(g);
            var eve = g.Snapshot;
            Assert.That(eve.Day, Is.EqualTo(13));
            Assert.That(eve.IsEnded, Is.False);
            Ok(g, x => x.StartBoss(), "StartBoss");
            var b = g.Snapshot.Boss;
            Assert.That(b.Demands, Is.EqualTo(new[] { "house", "dog", "plane", "envelope" }));
            Assert.That(b.CurrentDemandId, Is.EqualTo("house"));
            Assert.That((b.Hp, b.Lamps, b.SheetsLeft), Is.EqualTo((12, 3, 9)));

            // first demand house: a dog is a miss (lamp −1), a house is a hit (−3), next demand dog (B3 owned → candidate)
            Ref3(g, "dog");
            Assert.That((g.Snapshot.Boss.Lamps, g.Snapshot.Boss.Hp, g.Snapshot.Boss.CurrentDemandId), Is.EqualTo((2, 12, "house")));
            Ref3(g, "house");
            Ref3(g, "dog");
            Assert.That((g.Snapshot.Boss.Hp, g.Snapshot.Boss.CurrentDemandId), Is.EqualTo((6, "plane")));
            Assert.That(g.Snapshot.Sales.Equals(eve.Sales), Is.True, "boss Finish never sells");
            Assert.That(g.Snapshot.Completions.Equals(eve.Completions), Is.True, "boss Finish is not a completion");
        }

        // ------------------------------------------------------------------ cycle of 4 and HP clamp (R-025, 다른 점 8)

        [Test]
        public void Qa_DemandsCycle_AndHpStopsAtZero()
        {
            var g = BossNight();
            Ref3(g, "plane");                                            // 12 − 3 = 9
            var h2 = Var(g, 0.06);                                       // house ★2 → 7
            Assert.That((h2.ModelId, h2.Grade), Is.EqualTo(("house", Grade.Star2)));
            Assert.That(RefCat(g, "envelope").Grade, Is.EqualTo(Grade.Star3)); // 4
            Assert.That(RefCat(g, "hat").Grade, Is.EqualTo(Grade.Star3));      // 1
            var b = g.Snapshot.Boss;
            Assert.That((b.Hp, b.Hits, b.CurrentDemandId, b.Phase), Is.EqualTo((1, 4, "plane", BossPhase.Demands)),
                "after the 4th demand the list starts again at the 1st");
            var r = Ok(g, x => x.TakeSheet(), "take");
            foreach (var row in V2SpecBook.Book("plane")) Apply(g, row, "plane");
            r = Ok(g, x => x.Finish(), "finish plane");
            Assert.That(r.Beats, Is.EqualTo(new[] { "S10" }));
            b = g.Snapshot.Boss;
            Assert.That((b.Hp, b.Hits, b.Phase, b.Lamps, b.SheetsLeft), Is.EqualTo((0, 5, BossPhase.Dragon, 3, 4)), "1 − 3 → 0, not −2");
            Assert.That(g.Snapshot.BossPageAvailable, Is.True);
        }

        // ------------------------------------------------------------------ defeat check after non-winning Finish in phase 2

        [Test]
        public void Qa_Phase2_DragonStar1OnTheLastSheet_LosesOnSheets_LampsKept()
        {
            var g = BossNight();
            Times(4, () => Waste(g));
            FourHits(g);
            Assert.That(g.Snapshot.Boss.SheetsLeft, Is.EqualTo(1));
            QaDragon(g, V(-0.1, -0.1));
            var s = g.Snapshot;
            Assert.That(s.Boss.Lamps, Is.EqualTo(3), "★1 keeps the lamps");
            Assert.That(s.Boss.SheetsLeft, Is.EqualTo(0));
            Assert.That(s.EndReason, Is.EqualTo(RunEndReason.BossLost), "no sheets left, nothing on the table");
            Assert.That(s.EndingId, Is.EqualTo(EndingIds.FoldedNight), "BAD-2");
            Assert.That(s.Boss.DragonGrade, Is.EqualTo(Grade.None), "only a win records the dragon grade");
            Assert.That(s.Boss.SheetsUsed, Is.EqualTo(9));
            Assert.That(s.CanRestore, Is.True);
        }

        [Test]
        public void Qa_Phase2_DragonStar3OnTheLastSheet_Wins()
        {
            var g = BossNight();
            Times(4, () => Waste(g));
            FourHits(g);
            QaDragon(g, V(0.1, 0.1));
            var s = g.Snapshot;
            Assert.That(s.EndReason, Is.EqualTo(RunEndReason.BossWon), "a win is checked before the defeat check");
            Assert.That(s.Boss.SheetsLeft, Is.EqualTo(0));
            Assert.That(s.CanRestore, Is.False);
            Rej(g, x => x.RestoreChapter(), RejectReason.NoRetry);
        }

        [Test]
        public void Qa_Phase2_ThreeMisses_LoseOnLamps()
        {
            var g = BossNight();
            FourHits(g);
            Ref3(g, "plane");                        // owned model, not dragon → lamp −1
            Assert.That(g.Snapshot.Boss.Lamps, Is.EqualTo(2));
            Ref3(g, "house");                        // → 1
            Assert.That(g.Snapshot.Boss.Lamps, Is.EqualTo(1));
            Assert.That(g.Snapshot.IsEnded, Is.False);
            Ok(g, x => x.TakeSheet(), "take");
            Ok(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0), "half rectangle (CONTENT §4.3 T-01 shape)");
            var rec = Ok(g, x => x.Finish(), "finish").Recognition;
            Assert.That(rec.IsPiece, Is.False, "crumpled paper");
            var s = g.Snapshot;
            Assert.That(s.Boss.Lamps, Is.EqualTo(0));
            Assert.That(s.EndReason, Is.EqualTo(RunEndReason.BossLost));
            Assert.That(s.EndingId, Is.EqualTo(EndingIds.FoldedNight));
            Assert.That((s.Boss.LampsLost, s.Boss.Hits, s.Boss.Hp, s.Boss.SheetsLeft), Is.EqualTo((3, 4, 0, 2)));
            Assert.That(s.RetryChapter, Is.EqualTo(5), "BAD-2 → the boss eve");
        }
    }
}
