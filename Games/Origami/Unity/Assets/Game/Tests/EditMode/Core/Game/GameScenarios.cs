using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;

namespace Origami.Tests.Game
{
    /// <summary>
    /// FEATURE_SPECS "공통 표기" shorthands over <see cref="OrigamiGame"/> (v3). Every helper asserts acceptance and the C-350 / R-020
    /// invariants after each command (F-001 AC-15). Start states <c>Day</c> / <c>Eve</c> use <see cref="RunSetup"/> (C-360).
    /// </summary>
    internal static class GameScenarios
    {
        public static Vec2 V(double x, double y) => new Vec2(x, y);

        /// <summary>
        /// C-350 invariants: money ≥ 0, money = 20 + sales − paper − books − oil − paid quotas (R-020), 1 ≤ day ≤ 13,
        /// 0 ≤ sheets ≤ 6 (day 13: 0), boss sheets 0..11, every book's page even, ended ⇔ ending ⇔ mode Ended, derived values
        /// consistent.
        /// </summary>
        public static void CheckInvariants(OrigamiGame game)
        {
            var s = game.Snapshot;
            Assert.GreaterOrEqual(s.Money, 0, "money ≥ 0");
            Assert.AreEqual(RuleConstants.StartMoney + s.TotalSales - s.TotalPaperCost - s.TotalBookCost - s.TotalOilCost - s.QuotasPaidTotal,
                s.Money, "R-020");
            Assert.That(s.Day, Is.InRange(1, RuleConstants.BossDay), "day");
            Assert.That(s.SheetsLeft, Is.InRange(0, RuleConstants.DailySheets), "sheets");
            if (s.Day == RuleConstants.BossDay) Assert.AreEqual(0, s.SheetsLeft, "day 13: no sheets");
            foreach (var b in BookCatalog.Books) Assert.AreEqual(0, s.PageOf(b.Id) % 2, "even page " + b.Id);
            Assert.AreEqual(s.PageOf(s.CurrentBookId), s.BookPage, "BookPage = page of the current book");
            Assert.AreEqual(s.EndReason != RunEndReason.None, s.IsEnded);
            Assert.AreEqual(s.IsEnded, s.EndingId != null);
            Assert.AreEqual(s.IsEnded, s.Mode == WorkshopMode.Ended);
            Assert.IsTrue(s.OwnedBookIds.Contains(BookIds.B1), "B1 always owned");
            CollectionAssert.AreEqual(BookCatalog.ModelIdsOf(s.OwnedBookIds), s.OwnedModelIds);
            Assert.That(s.QuotasPaidCount, Is.InRange(0, 4));
            Assert.That(s.RetryChapter, Is.InRange(1, 5));
            Assert.AreEqual(s.IsEnded && s.EndReason != RunEndReason.BossWon, s.CanRestore);
            // [T6] boss: boss sheets 0..11, the boss exists in boss mode and on day 13 only, boss endings ⇔ the boss is over
            if (s.Mode == WorkshopMode.Boss) Assert.IsNotNull(s.Boss, "boss mode has a boss state");
            if (s.Boss != null)
            {
                Assert.AreEqual(RuleConstants.BossDay, s.Day, "boss only on day 13");
                Assert.That(s.Boss.SheetsLeft, Is.InRange(0, RuleConstants.BossSheets + RuleConstants.LampOilBossSheets), "boss sheets");
                Assert.That(s.Boss.Lamps, Is.InRange(0, RuleConstants.BossLamps));
                Assert.That(s.Boss.Hp, Is.InRange(0, RuleConstants.BossHp));
                Assert.AreEqual(s.Boss.Won, s.EndReason == RunEndReason.BossWon, "won ⇔ BossWon");
                Assert.AreEqual(s.Boss.Lost, s.EndReason == RunEndReason.BossLost, "lost ⇔ BossLost");
                Assert.AreEqual(s.Boss.IsOver, s.IsEnded, "boss over ⇔ ended");
            }
            Assert.AreEqual(s.Boss != null && s.Boss.Phase == Origami.Core.Boss.BossPhase.Dragon && !s.Boss.IsOver, s.BossPageAvailable);
            if (s.Sheet != null && s.Mode == WorkshopMode.Boss) Assert.IsFalse(s.Sheet.IsTutorial, "A3-6");
        }

        public static CommandResult Ok(OrigamiGame game, CommandResult r, string what = "")
        {
            Assert.IsTrue(r.Accepted, "expected accepted " + what + " but " + r.Reason + "/" + r.FoldError);
            Assert.AreEqual(RejectReason.None, r.Reason);
            Assert.IsNotNull(r.Beats);
            CheckInvariants(game);
            return r;
        }

        /// <summary>Runs the command and asserts rejection with the reason, no beats and an unchanged snapshot reference.</summary>
        public static CommandResult Rejected(OrigamiGame game, Func<OrigamiGame, CommandResult> cmd, RejectReason reason, string what = "")
        {
            var before = game.Snapshot;
            var r = cmd(game);
            Assert.IsFalse(r.Accepted, "expected rejected " + what);
            Assert.AreEqual(reason, r.Reason, what);
            Assert.AreSame(before, game.Snapshot, "snapshot unchanged " + what);
            Assert.IsNull(r.Plan);
            Assert.IsNull(r.Recognition);
            Assert.IsNull(r.GuideScore);
            Assert.IsNull(r.Settlement);
            Assert.IsNotNull(r.Beats);
            Assert.AreEqual(0, r.Beats.Count, "no beats on a rejection " + what);
            CheckInvariants(game);
            return r;
        }

        /// <summary>FEATURE "공통 표기" Day(d, M, 책): morning of day d, walking (C-360).</summary>
        public static OrigamiGame Day(int day, int money, params string[] books)
        {
            var g = new OrigamiGame(new RunSetup(day, money, books.Length == 0 ? new[] { BookIds.B1 } : books));
            CheckInvariants(g);
            return g;
        }

        /// <summary>FEATURE "공통 표기" Eve(M, 책, 판매 수) = Day(13, M, 책) with sales counts (C-360).</summary>
        public static OrigamiGame Eve(int money, string[] books, params (string Model, int Count)[] sales)
        {
            var g = new OrigamiGame(new RunSetup(RuleConstants.BossDay, money, books,
                sales.Select(x => new KeyValuePair<string, int>(x.Model, x.Count))));
            CheckInvariants(g);
            return g;
        }

        public static void Sit(OrigamiGame g) => Ok(g, g.Interact(InteractTargets.Table), "Sit");
        public static void Stand(OrigamiGame g) => Ok(g, g.StandUp(), "Stand");
        public static CommandResult Shelf(OrigamiGame g) => Ok(g, g.Interact(InteractTargets.Bookshelf), "Shelf");
        public static void Take(OrigamiGame g) => Ok(g, g.TakeSheet(), "TakeSheet");

        public static CommandResult Fold(OrigamiGame g, Vec2 grab, Vec2 drop, bool mountain = false, int layers = 0) =>
            Ok(g, g.Fold(grab, drop, mountain, layers), "Fold");

        public static CommandResult Crease(OrigamiGame g, Vec2 grab, Vec2 drop, int layers = 0) => Ok(g, g.Crease(grab, drop, layers), "Crease");

        /// <summary>Applies one reference step as a game command.</summary>
        public static CommandResult Apply(OrigamiGame g, FoldStep s)
        {
            switch (s.Kind)
            {
                case FoldStepKind.Fold: return Fold(g, s.Grab, s.Drop, s.Mountain, s.Layers);
                case FoldStepKind.Crease: return Crease(g, s.Grab, s.Drop, s.Layers);
                default: return Ok(g, g.Flip(), "Flip");
            }
        }

        /// <summary>Folds the CONTENT §2 sequence of the model (1-based steps first..last) on the current sheet.</summary>
        public static List<CommandResult> FoldSteps(OrigamiGame g, string modelId, int first = 1, int last = -1)
        {
            var steps = ModelCatalog.Find(modelId).Steps;
            if (last < 0) last = steps.Count;
            var results = new List<CommandResult>();
            for (int i = first - 1; i < last; i++) results.Add(Apply(g, steps[i]));
            return results;
        }

        public static CommandResult Finish(OrigamiGame g) => Ok(g, g.Finish(), "Finish");

        /// <summary>Ref(m) = TakeSheet → §2 sequence → Finish (seated).</summary>
        public static CommandResult Ref(OrigamiGame g, string modelId)
        {
            Take(g);
            FoldSteps(g, modelId);
            return Finish(g);
        }

        /// <summary>Var(dy): house roof by hand without creases (CONTENT §4 J-04~J-06).</summary>
        public static CommandResult Var(OrigamiGame g, double dy)
        {
            Take(g);
            Fold(g, V(-1, 1), V(-1, -1));
            Fold(g, V(-1, 0), V(-0.6, -0.8 + dy));
            Fold(g, V(1, 0), V(0.6, -0.8 + dy));
            return Finish(g);
        }

        /// <summary>Waste = TakeSheet → Discard.</summary>
        public static void Waste(OrigamiGame g)
        {
            Take(g);
            Ok(g, g.Discard(), "Discard");
        }

        /// <summary>Night = (Stand if seated) → Interact(bed) → Sleep(yes). Returns the Sleep result.</summary>
        public static CommandResult Night(OrigamiGame g)
        {
            if (g.Snapshot.Mode == WorkshopMode.Seated) Stand(g);
            Ok(g, g.Interact(InteractTargets.Bed), "bed");
            return Ok(g, g.Sleep(true), "Sleep(yes)");
        }

        public static void Times(int n, Action a)
        {
            for (int i = 0; i < n; i++) a();
        }

        // ------------------------------------------------------------------------------------------------ snapshot value comparison

        /// <summary>
        /// A3-4 / C-350 "결정성": every public property of <see cref="GameSnapshot"/> (and <see cref="GameSnapshot.PageOf"/> of every book)
        /// compared by value through reflection — only the properties in <paramref name="except"/> are skipped (e.g. RetryCount).
        /// Nested Core objects (sheet, display pieces, paper states) are compared property by property; lists element by element;
        /// <see cref="IEquatable{T}"/> values (counts, quotas) and value types with Equals.
        /// </summary>
        public static void AssertSameState(GameSnapshot expected, GameSnapshot actual, string what, params string[] except)
        {
            var diff = SnapshotDifferences(expected, actual, except);
            Assert.IsEmpty(diff, what + ": " + string.Join("; ", diff));
        }

        /// <summary>The differing property paths of <see cref="AssertSameState"/> (empty when equal). Does not assert.</summary>
        public static List<string> SnapshotDifferences(GameSnapshot expected, GameSnapshot actual, params string[] except)
        {
            var diff = new List<string>();
            if (expected == null || actual == null)
            {
                if (expected != actual) diff.Add("snapshot null");
                return diff;
            }
            foreach (var p in typeof(GameSnapshot).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (except.Contains(p.Name)) continue;
                CompareValues(p.GetValue(expected), p.GetValue(actual), "." + p.Name, 0, diff);
            }
            foreach (var b in BookCatalog.Books)
                if (expected.PageOf(b.Id) != actual.PageOf(b.Id))
                    diff.Add(".PageOf(" + b.Id + "): " + expected.PageOf(b.Id) + " vs " + actual.PageOf(b.Id));
            return diff;
        }

        /// <summary>Names of the public snapshot properties the comparison covers (for tests that the helper is complete).</summary>
        public static string[] SnapshotPropertyNames() =>
            typeof(GameSnapshot).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).ToArray();

        private static void CompareValues(object a, object b, string path, int depth, List<string> diff)
        {
            if (depth >= 8)
            {
                diff.Add(path + " too deep");
                return;
            }
            if (a == null || b == null)
            {
                if ((a == null) != (b == null)) diff.Add(path + " null vs value");
                return;
            }
            if (a.GetType() != b.GetType())
            {
                diff.Add(path + " type " + a.GetType().Name + " vs " + b.GetType().Name);
                return;
            }
            var t = a.GetType();
            if (t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t.IsValueType)
            {
                if (!a.Equals(b)) diff.Add(path + ": " + a + " vs " + b);
                return;
            }
            var equatable = typeof(IEquatable<>).MakeGenericType(t);
            if (equatable.IsAssignableFrom(t))
            {
                if (!a.Equals(b)) diff.Add(path + " (value equality)");
                return;
            }
            if (a is IEnumerable ea && b is IEnumerable eb)
            {
                var la = ea.Cast<object>().ToList();
                var lb = eb.Cast<object>().ToList();
                if (la.Count != lb.Count)
                {
                    diff.Add(path + " count " + la.Count + " vs " + lb.Count);
                    return;
                }
                for (int i = 0; i < la.Count; i++) CompareValues(la[i], lb[i], path + "[" + i + "]", depth + 1, diff);
                return;
            }
            if (t.Namespace == null || !t.Namespace.StartsWith("Origami.Core", StringComparison.Ordinal))
            {
                diff.Add(path + " unknown type " + t);
                return;
            }
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0) continue;
                CompareValues(p.GetValue(a), p.GetValue(b), path + "." + p.Name, depth + 1, diff);
            }
        }
    }
}
