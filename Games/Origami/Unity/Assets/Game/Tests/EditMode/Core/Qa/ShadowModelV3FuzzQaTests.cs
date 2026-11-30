using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Recognition;
using Origami.Core.Run;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-055 (ARCHITECTURE §15.9 handover to T14): v3 shadow-model fuzz. An independent minimal model of GAME_RULES v3
    /// (R-002..R-026: money, day, sheets, books, pages, quotas, modes, rejection reasons and their order, saturation prices,
    /// story beats, chapter snapshots / RestoreChapter, boss night, lamp oil, endings) is driven by deterministic pseudo-random
    /// command sequences (fixed seeds) and compared with <see cref="OrigamiGame"/> after every command.
    /// All rule data (book prices, page counts, base prices, popular-book table, quotas, beat order, ending table) is typed by QA
    /// from GAME_RULES / CONTENT_SPECS, not read from the Core catalogue. Only fold-engine geometry (InvalidFold for layers ≥ 0)
    /// and the recognition of free-hand (random) folds are taken from the game; recognition of the QA-transcribed CONTENT §2
    /// sequences (Ref / Var / dragon T-02) is predicted by the model (R-012 / R-013: owned ⇒ ★3 100%, not a candidate ⇒ crumpled).
    /// Every rejection must keep the snapshot reference and carry no beats/settlement/recognition/plan (R-019);
    /// the same seed must give the same trace (R-001).
    /// </summary>
    public class ShadowModelV3FuzzQaTests
    {
        // =============================================================================================================
        // QA transcription of the rules data
        // =============================================================================================================

        private static readonly string[] Shelf = { "B1", "B2", "B3", "B4", "B5", "B6" };
        private const string BossBook = "BOSS";
        private static readonly string[] AllBooks = { "B1", "B2", "B3", "B4", "B5", "B6", "BOSS" };
        private static readonly int[] PageCount = { 27, 26, 28, 26, 29, 41, 12 };      // CONTENT §3.1
        private static readonly int[] BookPrice = { 0, 30, 60, 100, 200, 200 };         // GAME_RULES BOOK_PRICE

        // R-015 popular book table, index = day (1..12).
        private static readonly string[] Popular = { null, "B1", "B2", "B1", "B3", "B2", "B4", "B3", "B5", "B4", "B6", "B5", "B6" };

        // CONTENT §1: catalogue order, book, base price.
        private static readonly (string Id, string Book, int Base)[] Models =
        {
            ("plane", "B1", 6), ("house", "B1", 8), ("envelope", "B1", 5), ("hat", "B1", 5),
            ("pencil", "B2", 10), ("rocket", "B2", 9), ("crown", "B2", 11), ("cup", "B2", 12),
            ("rabbit", "B3", 15), ("fox", "B3", 16), ("cat", "B3", 17), ("dog", "B3", 18),
            ("sailboat", "B4", 20), ("fish", "B4", 22), ("whale", "B4", 24), ("boat", "B4", 28),
            ("icecream", "B5", 26), ("tie", "B5", 28), ("penguin", "B5", 30), ("bird", "B5", 34),
            ("blintz", "B6", 30), ("tulip", "B6", 36), ("star", "B6", 44), ("cicada", "B6", 52),
        };

        private static readonly string[] AllModelIds = Models.Select(m => m.Id).Concat(new[] { "dragon" }).ToArray();

        private static (string Id, string Book, int Base) ModelRow(string id) => Models.First(m => m.Id == id);

        private static int QuotaOn(int night) => night == 3 ? 30 : night == 6 ? 100 : night == 9 ? 260 : night == 12 ? 610 : 0;

        private static int QuotaNumber(int night) => night / 3;

        private static readonly string[] QuotaBeat = { null, "S3", "S5", "S7", "S8" };

        private static readonly string[] BeatOrder = { "S1", "S2", "S3", "S4", "S5", "S6", "S7", "S8", "S9", "S10", "S11" };

        private static int BookIndex(string id) => Array.IndexOf(AllBooks, id);

        private static int Chapter(int day) => day == 13 ? 5 : (day + 2) / 3;

        private static string NextQuotaText(int day)
        {
            foreach (var n in new[] { 3, 6, 9, 12 })
                if (n >= day) return n + ":" + QuotaOn(n);
            return "none";
        }

        private static int GradePct(Grade g) => g == Grade.Star3 ? 150 : g == Grade.Star2 ? 100 : 60;

        private static Grade GradeOf(int percent) =>
            percent >= 97 ? Grade.Star3 : percent >= 93 ? Grade.Star2 : percent >= 85 ? Grade.Star1 : Grade.None;

        /// <summary>R-015: floor(floor(base × grade × demand / 10000) × SAT / 100).</summary>
        private static int Price(string id, Grade g, int day, int copy)
        {
            var row = ModelRow(id);
            int demand = day <= 12 && Popular[day] == row.Book ? 150 : 100;
            int sat = copy == 1 ? 100 : copy == 2 ? 60 : 30;
            return (row.Base * GradePct(g) * demand / 10000) * sat / 100;
        }

        // =============================================================================================================
        // QA transcription of CONTENT §2 sequences used as macros
        // =============================================================================================================

        private static readonly double T = Math.Sqrt(2) - 1;

        private sealed class Step
        {
            public FoldStepKind Kind;
            public Vec2 G, D;
            public bool Mountain;
            public int Layers;
        }

        private static Vec2 V(double x, double y) => new Vec2(x, y);
        private static Step F(Vec2 g, Vec2 d, bool mountain = false, int layers = 0) => new Step { Kind = FoldStepKind.Fold, G = g, D = d, Mountain = mountain, Layers = layers };
        private static Step C(Vec2 g, Vec2 d) => new Step { Kind = FoldStepKind.Crease, G = g, D = d };

        private sealed class Macro
        {
            public string Name, Model;
            public Grade Grade;
            public int Percent;
            public double Score;    // CONTENT §4.3 value (R-011: ±0.01)
            public Step[] Steps;
        }

        private static Step[] FromV2(string id) => V2SpecBook.Book(id)
            .Select(r => new Step { Kind = r.Kind, G = r.Grab, D = r.Drop, Mountain = r.Mountain, Layers = r.Layers }).ToArray();

        private static Step[] DragonSteps(Vec2 tail) => new[]
        {
            C(V(1, -1), V(-1, 1)), F(V(-1, 1), V(T, T)), F(V(1, -1), V(T, T)),
            F(V(1, 2 * T - 1), V(1 - 2 * T, 1 - 2 * T)), F(V(2 * T - 1, 1), V(1 - 2 * T, 1 - 2 * T)),
            F(V(T, -T), V(-T, T), true), F(V(-1, -1), V(-0.1, -0.1), true), F(V(1, 1), tail),
        };

        private static Step[] VarSteps(double dy) => new[]
        {
            F(V(-1, 1), V(-1, -1)), F(V(-1, 0), V(-0.6, -0.8 + dy)), F(V(1, 0), V(0.6, -0.8 + dy)),
        };

        private static Macro Ref(string id, Step[] steps) => new Macro { Name = id, Model = id, Grade = Grade.Star3, Percent = 100, Score = 1.0, Steps = steps };

        private static readonly Macro[] Macros =
        {
            Ref("plane", FromV2("plane")),
            Ref("house", FromV2("house")),
            Ref("envelope", new[] { C(V(-1, 1), V(1, 1)), F(V(-1, 1), V(0, 0)), F(V(1, 1), V(0, 0)) }),
            Ref("hat", new[] { F(V(1, 1), V(-1, -1)), C(V(-1, 1), V(1, -1)), F(V(-1, -1), V(0.2, 0.2)) }),
            Ref("pencil", new[] { F(V(-1, 1), V(-1, -1)), F(V(1, 0), V(0.5, -0.5)), F(V(1, -1), V(0.5, -0.5)), F(V(-1, 0), V(-0.4, 0)) }),
            Ref("dog", FromV2("dog")),
            Ref("sailboat", new[] { F(V(1, 1), V(-1, -1)), C(V(-1, 1), V(1, -1)), F(V(-1, -1), V(0.36, 0.36), false, 1) }),
            Ref("penguin", new[] { C(V(1, -1), V(-1, 1)), F(V(-1, 1), V(T, T)), F(V(1, -1), V(T, T)), F(V(-1, -1), V(0.2, 0.2)) }),
            Ref("tulip", FromV2("tulip")),
            Ref("cicada", FromV2("cicada")),
            Ref("dragon", DragonSteps(V(0.1, 0.1))),
            new Macro { Name = "dragonT02", Model = "dragon", Grade = Grade.Star1, Percent = 88, Score = 0.888, Steps = DragonSteps(V(-0.1, -0.1)) },
            new Macro { Name = "var001", Model = "house", Grade = Grade.Star3, Percent = 99, Score = 0.992, Steps = VarSteps(0.01) },
            new Macro { Name = "var006", Model = "house", Grade = Grade.Star2, Percent = 95, Score = 0.951, Steps = VarSteps(0.06) },
            new Macro { Name = "var015", Model = "house", Grade = Grade.Star1, Percent = 89, Score = 0.892, Steps = VarSteps(0.15) },
        };

        private static Macro FindMacro(string name) => Macros.First(m => m.Name == name);

        // =============================================================================================================
        // Commands
        // =============================================================================================================

        private enum Op
        {
            NewRun, Restore, Interact, StandUp, OpenBook, CloseBook, TurnPage, BuyBook, CloseCounter, Sleep, BuyLampOil, StartBoss,
            TakeSheet, Fold, Crease, Flip, Undo, Unfold, Finish, Discard, SkipGuide,
        }

        private sealed class Cmd
        {
            public Op Op;
            public string S;
            public int N;
            public bool B;
            public Vec2 G, D;
            public Macro Ref;   // Finish closing a macro: the predicted recognition

            public override string ToString() =>
                Op + "(" + (S ?? "null") + "," + N + "," + B + "," + G.X.ToString("0.###", CultureInfo.InvariantCulture) + "," +
                G.Y.ToString("0.###", CultureInfo.InvariantCulture) + "->" + D.X.ToString("0.###", CultureInfo.InvariantCulture) + "," +
                D.Y.ToString("0.###", CultureInfo.InvariantCulture) + (Ref != null ? ",ref=" + Ref.Name : "") + ")";
        }

        private static CommandResult Exec(OrigamiGame g, Cmd c)
        {
            switch (c.Op)
            {
                case Op.NewRun: return g.NewRun();
                case Op.Restore: return g.RestoreChapter();
                case Op.Interact: return g.Interact(c.S);
                case Op.StandUp: return g.StandUp();
                case Op.OpenBook: return g.OpenBook(c.S);
                case Op.CloseBook: return g.CloseBook();
                case Op.TurnPage: return g.TurnPage(c.N);
                case Op.BuyBook: return g.BuyBook(c.S);
                case Op.CloseCounter: return g.CloseCounter();
                case Op.Sleep: return g.Sleep(c.B);
                case Op.BuyLampOil: return g.BuyLampOil();
                case Op.StartBoss: return g.StartBoss();
                case Op.TakeSheet: return g.TakeSheet();
                case Op.Fold: return g.Fold(c.G, c.D, c.B, c.N);
                case Op.Crease: return g.Crease(c.G, c.D, c.N);
                case Op.Flip: return g.Flip();
                case Op.Undo: return g.Undo();
                case Op.Unfold: return g.Unfold();
                case Op.Finish: return g.Finish();
                case Op.Discard: return g.Discard();
                case Op.SkipGuide: return g.SkipGuide();
            }
            throw new InvalidOperationException(c.Op.ToString());
        }

        // =============================================================================================================
        // Shadow model
        // =============================================================================================================

        /// <summary>The R-023 snapshot part of the rules state.</summary>
        private sealed class RunPart
        {
            public int Day = 1, Money = 20, Sheets = 6, Failures, Sales, Paper, BookCost, Oil, QCount, QTotal;
            public string Book = "B1";
            public int[] Pages = new int[7];
            public bool[] Owned = { true, false, false, false, false, false };
            public bool Free = true, TutDone, HasSat, LampOil;
            public Dictionary<string, int> Done = new Dictionary<string, int>();
            public Dictionary<string, int> Sold = new Dictionary<string, int>();
            public List<string> Story = new List<string>();

            public RunPart Clone()
            {
                var r = (RunPart)MemberwiseClone();
                r.Pages = (int[])Pages.Clone();
                r.Owned = (bool[])Owned.Clone();
                r.Done = new Dictionary<string, int>(Done);
                r.Sold = new Dictionary<string, int>(Sold);
                r.Story = new List<string>(Story);
                return r;
            }

            public bool Owns(string book) => Array.IndexOf(Shelf, book) is int i && i >= 0 && Owned[i];

            public int OwnedCount => Owned.Count(x => x);
        }

        private sealed class BossM
        {
            public int Phase = 1, Hp = 12, Lamps = 3, Sheets, Total, Index, Hits, Used, LampsLost;
            public List<string> Demands;
            public Grade DragonGrade = Grade.None;
            public bool Won, Lost;
            public bool Over => Won || Lost;
            public string Current => Phase == 1 ? Demands[Index] : null;
        }

        private struct Disp
        {
            public string Id, Book;
            public Grade Grade;
            public int Copy, Price;
            public bool Popular;
        }

        private sealed class Model
        {
            public RunPart R = new RunPart();
            public RunPart Snap;
            public int SnapChapter = 1, Retry;
            public WorkshopMode Mode = WorkshopMode.Walking;
            public bool BookOpen;
            public List<Disp> Display = new List<Disp>();
            public BossM Boss;
            public RunEndReason End = RunEndReason.None;
            public string Ending;
            public bool Epilogue;
            public bool HasSheet, SheetTut, Skipped;
            public List<FoldStepKind> Hist = new List<FoldStepKind>();
            public int Scores;

            public bool Ended => End != RunEndReason.None;
            public bool AtTable => Mode == WorkshopMode.Seated || Mode == WorkshopMode.Boss;
            public bool BookVisible => Mode == WorkshopMode.Bookshelf || (AtTable && BookOpen);
            public int Actions => Hist.Count(k => k != FoldStepKind.Flip);
            public int Folds => Hist.Count(k => k == FoldStepKind.Fold);
            public bool GuideVisible => HasSheet && SheetTut && !Skipped && Actions < 6;
            public bool BossPagesReadable => Mode == WorkshopMode.Boss && Boss != null && Boss.Phase == 2 && !Boss.Over;
            public bool Readable(string b) => R.Owns(b) || (b == BossBook && BossPagesReadable);

            public void ResetScene()
            {
                Mode = WorkshopMode.Walking;
                BookOpen = false;
                Display = new List<Disp>();
                Boss = null;
                End = RunEndReason.None;
                Ending = null;
                Epilogue = false;
                HasSheet = SheetTut = Skipped = false;
                Hist = new List<FoldStepKind>();
                Scores = 0;
            }

            public void TakeSnapshot()
            {
                Snap = R.Clone();
                SnapChapter = Chapter(R.Day);
            }

            public void Fire(string id, List<string> beats)
            {
                if (R.Story.Contains(id)) return;
                R.Story.Add(id);
                beats.Add(id);
            }

            public static Model Fresh(List<string> beats)
            {
                var m = new Model();
                m.Fire("S1", beats);
                m.Fire("S2", beats);
                m.TakeSnapshot();
                return m;
            }

            /// <summary>C-360 RunSetup(day, money, books, sales) start state (FEATURE "공통 표기" Day / Eve).</summary>
            public static Model FromSetup(int day, int money, string[] books, Dictionary<string, int> sales)
            {
                var m = new Model();
                m.R.Day = day;
                m.R.Money = money;
                m.R.Sheets = day == 13 ? 0 : 6;
                m.R.Owned = Shelf.Select(b => books.Contains(b)).ToArray();
                m.R.BookCost = books.Sum(b => BookPrice[Array.IndexOf(Shelf, b)]);
                m.R.Sold = new Dictionary<string, int>(sales);
                var fired = new HashSet<string> { "S1", "S2" };
                foreach (var n in new[] { 3, 6, 9, 12 })
                {
                    if (n >= day) continue;
                    m.R.QCount++;
                    m.R.QTotal += QuotaOn(n);
                    fired.Add(QuotaBeat[QuotaNumber(n)]);
                }
                if (day >= 8) fired.Add("S6");
                m.R.Story = BeatOrder.Where(fired.Contains).ToList();
                int x = money - 20 + m.R.BookCost + m.R.QTotal;
                if (x >= 0) m.R.Sales = x;
                else m.R.Paper = -x;
                m.TakeSnapshot();
                return m;
            }

            public void EndRun(RunEndReason reason)
            {
                End = reason;
                Mode = WorkshopMode.Ended;
                BookOpen = false;
                // R-018 ending table (QA transcription).
                if (reason == RunEndReason.QuotaFailed || reason == RunEndReason.Bankrupt) Ending = "BAD-1";
                else if (reason == RunEndReason.BossLost) Ending = "BAD-2";
                else if (Boss.DragonGrade == Grade.Star3 && R.OwnedCount == 6) Ending = "TRUE";
                else Ending = "GOOD";
                Epilogue = (Ending == "GOOD" || Ending == "TRUE") && R.Money >= 300;
            }

            public void RemoveSheet()
            {
                if (SheetTut) R.TutDone = true;
                HasSheet = SheetTut = Skipped = false;
                Hist = new List<FoldStepKind>();
                Scores = 0;
            }

            public IEnumerable<string> Candidates()
            {
                foreach (var row in Models)
                    if (R.Owns(row.Book)) yield return row.Id;
                if (Mode == WorkshopMode.Boss && Boss != null && Boss.Phase == 2) yield return "dragon";
            }
        }

        // =============================================================================================================
        // Prediction (rejection reason; null = fold-engine decides)
        // =============================================================================================================

        private static readonly string[] Targets = { "table", "bookshelf", "counter", "bed" };

        private static RejectReason? Predict(Model m, Cmd c)
        {
            if (c.Op == Op.NewRun) return RejectReason.None;
            if (c.Op == Op.Restore)
            {
                if (!m.Ended) return RejectReason.WrongMode;
                return m.End == RunEndReason.BossWon ? RejectReason.NoRetry : RejectReason.None;
            }
            if (m.Ended) return RejectReason.RunEnded;
            bool sheetCmd = c.Op == Op.Fold || c.Op == Op.Crease || c.Op == Op.Flip || c.Op == Op.Undo || c.Op == Op.Unfold ||
                            c.Op == Op.Finish || c.Op == Op.Discard;
            if (sheetCmd)
            {
                if (!m.AtTable) return RejectReason.WrongMode;
                if (!m.HasSheet) return RejectReason.NoSheet;
            }
            switch (c.Op)
            {
                case Op.Interact:
                    if (m.Mode != WorkshopMode.Walking) return RejectReason.WrongMode;
                    if (m.R.Day == 13 && (c.S == "table" || c.S == "bed")) return RejectReason.WrongMode;
                    if (!Targets.Contains(c.S)) return RejectReason.UnknownTarget;
                    if (c.S == "bed" && m.HasSheet) return RejectReason.SheetOnTable;
                    return RejectReason.None;
                case Op.StandUp:
                    return m.Mode == WorkshopMode.Seated ? RejectReason.None : RejectReason.WrongMode;
                case Op.OpenBook:
                    if (m.Mode != WorkshopMode.Bookshelf && !m.AtTable) return RejectReason.WrongMode;
                    if (c.S != null && !AllBooks.Contains(c.S)) return RejectReason.UnknownBook;
                    if (c.S == BossBook && !m.BossPagesReadable) return RejectReason.NotAvailable;
                    return RejectReason.None;
                case Op.CloseBook:
                    return m.AtTable || m.Mode == WorkshopMode.Bookshelf ? RejectReason.None : RejectReason.WrongMode;
                case Op.TurnPage:
                    return m.BookVisible ? RejectReason.None : RejectReason.WrongMode;
                case Op.BuyBook:
                    if (!m.BookVisible || m.Mode == WorkshopMode.Boss) return RejectReason.WrongMode;
                    if (!Shelf.Contains(c.S)) return RejectReason.UnknownBook;
                    if (m.R.Owns(c.S)) return RejectReason.AlreadyOwned;
                    if (m.R.Money < BookPrice[Array.IndexOf(Shelf, c.S)]) return RejectReason.NotEnoughMoney;
                    return RejectReason.None;
                case Op.CloseCounter:
                    return m.Mode == WorkshopMode.Counter ? RejectReason.None : RejectReason.WrongMode;
                case Op.Sleep:
                    return m.Mode == WorkshopMode.SleepConfirm ? RejectReason.None : RejectReason.WrongMode;
                case Op.BuyLampOil:
                    if (m.Mode != WorkshopMode.Counter || m.R.Day != 13) return RejectReason.WrongMode;
                    if (m.R.LampOil) return RejectReason.AlreadyOwned;
                    return m.R.Money < 100 ? RejectReason.NotEnoughMoney : RejectReason.None;
                case Op.StartBoss:
                    return m.Mode == WorkshopMode.Walking && m.R.Day == 13 && m.Boss == null ? RejectReason.None : RejectReason.WrongMode;
                case Op.TakeSheet:
                    if (!m.AtTable) return RejectReason.WrongMode;
                    if (m.HasSheet) return RejectReason.SheetOnTable;
                    if (m.Mode == WorkshopMode.Boss) return m.Boss.Sheets <= 0 ? RejectReason.NoSheetsLeft : RejectReason.None;
                    if (m.R.Sheets <= 0) return RejectReason.NoSheetsLeft;
                    if (!m.R.Free && m.R.Money < 2) return RejectReason.NotEnoughMoney;
                    return RejectReason.None;
                case Op.Fold:
                case Op.Crease:
                    if (c.N < 0) return RejectReason.InvalidFold;
                    return null;
                case Op.Flip:
                case Op.Discard:
                    return RejectReason.None;
                case Op.Undo:
                case Op.Unfold:
                    return m.Hist.Count == 0 ? RejectReason.NothingToUndo : RejectReason.None;
                case Op.Finish:
                    return m.Folds == 0 ? RejectReason.NoFolds : RejectReason.None;
                case Op.SkipGuide:
                    if (m.Mode != WorkshopMode.Seated) return RejectReason.WrongMode;
                    return m.GuideVisible ? RejectReason.None : RejectReason.NoGuide;
            }
            throw new InvalidOperationException(c.Op.ToString());
        }

        // =============================================================================================================
        // Apply an accepted command (with result checks); returns the predicted beats
        // =============================================================================================================

        private static List<string> Apply(ref Model m, Cmd c, CommandResult r, Stats st, string ctx)
        {
            var beats = new List<string>();
            switch (c.Op)
            {
                case Op.NewRun:
                    m = Model.Fresh(beats);
                    st.NewRuns++;
                    break;
                case Op.Restore:
                    m.R = m.Snap.Clone();
                    m.ResetScene();
                    m.Retry++;
                    st.Restores++;
                    st.MaxRetry = Math.Max(st.MaxRetry, m.Retry);
                    break;
                case Op.Interact:
                    switch (c.S)
                    {
                        case "table": m.Mode = WorkshopMode.Seated; m.BookOpen = false; m.R.HasSat = true; break;
                        case "bookshelf":
                            m.Mode = WorkshopMode.Bookshelf;
                            if (m.R.Book == "B3") m.Fire("S4", beats);
                            break;
                        case "counter": m.Mode = WorkshopMode.Counter; break;
                        default: m.Mode = WorkshopMode.SleepConfirm; break;
                    }
                    break;
                case Op.StandUp:
                    m.Mode = WorkshopMode.Walking;
                    m.BookOpen = false;
                    break;
                case Op.OpenBook:
                    if (c.S != null) m.R.Book = c.S;
                    if (m.AtTable) m.BookOpen = true;
                    if (m.R.Book == "B3") m.Fire("S4", beats);
                    if (c.S == BossBook) st.BossBookOpened++;
                    break;
                case Op.CloseBook:
                    if (m.AtTable) m.BookOpen = false;
                    else m.Mode = WorkshopMode.Walking;
                    break;
                case Op.TurnPage:
                {
                    int i = BookIndex(m.R.Book);
                    if (m.Readable(m.R.Book))
                    {
                        int q = Math.Max(0, Math.Min(PageCount[i] - 1, c.N));
                        m.R.Pages[i] = q - q % 2;
                    }
                    else m.R.Pages[i] = 0;
                    break;
                }
                case Op.BuyBook:
                {
                    int i = Array.IndexOf(Shelf, c.S);
                    m.R.Money -= BookPrice[i];
                    m.R.BookCost += BookPrice[i];
                    m.R.Owned[i] = true;
                    st.BooksBought++;
                    break;
                }
                case Op.CloseCounter:
                    m.Mode = WorkshopMode.Walking;
                    break;
                case Op.Sleep:
                    if (!c.B) { m.Mode = WorkshopMode.Walking; break; }
                    SleepYes(m, r, beats, st, ctx);
                    break;
                case Op.BuyLampOil:
                    m.R.Money -= 100;
                    m.R.Oil += 100;
                    m.R.LampOil = true;
                    st.OilBought++;
                    break;
                case Op.StartBoss:
                    m.Mode = WorkshopMode.Boss;
                    m.BookOpen = false;
                    m.Boss = new BossM { Demands = DemandList(m.R.Sold) };
                    m.Boss.Sheets = m.Boss.Total = 9 + (m.R.LampOil ? 2 : 0);
                    m.Fire("S9", beats);
                    st.BossStarts++;
                    break;
                case Op.TakeSheet:
                    if (m.Mode == WorkshopMode.Boss)
                    {
                        m.Boss.Sheets--;
                        m.Boss.Used++;
                        m.SheetTut = false;
                    }
                    else
                    {
                        if (m.R.Free) m.SheetTut = true;
                        else
                        {
                            m.SheetTut = false;
                            m.R.Money -= 2;
                            m.R.Paper += 2;
                        }
                        m.R.Free = false;
                        m.R.Sheets--;
                    }
                    m.HasSheet = true;
                    m.Skipped = false;
                    m.Hist = new List<FoldStepKind>();
                    m.Scores = 0;
                    break;
                case Op.Fold:
                case Op.Crease:
                {
                    bool guide = m.GuideVisible;
                    Assert.That(r.Plan, Is.Not.Null, ctx + " accepted fold has a plan");
                    Assert.That(r.GuideScore != null, Is.EqualTo(guide), ctx + " guide score iff the guide was visible (R-008)");
                    if (guide) m.Scores++;
                    m.Hist.Add(c.Op == Op.Fold ? FoldStepKind.Fold : FoldStepKind.Crease);
                    break;
                }
                case Op.Flip:
                    m.Hist.Add(FoldStepKind.Flip);
                    break;
                case Op.Undo:
                    m.Hist.RemoveAt(m.Hist.Count - 1);
                    m.Scores = Math.Min(m.Scores, m.Actions);
                    break;
                case Op.Unfold:
                    m.Hist.Clear();
                    m.Scores = 0;
                    break;
                case Op.Finish:
                    FinishSheet(m, c, r, beats, st, ctx);
                    break;
                case Op.Discard:
                    if (m.Mode == WorkshopMode.Boss)
                    {
                        m.RemoveSheet();
                        if (m.Boss.Lamps == 0 || m.Boss.Sheets == 0) { m.Boss.Lost = true; m.EndRun(RunEndReason.BossLost); st.BossLost++; }
                    }
                    else
                    {
                        m.R.Failures++;
                        m.RemoveSheet();
                    }
                    break;
                case Op.SkipGuide:
                    m.Skipped = true;
                    break;
            }
            return beats;
        }

        /// <summary>R-025 demand list (QA): sold models by count desc, catalogue order, filled with plane/house/envelope/hat.</summary>
        private static List<string> DemandList(Dictionary<string, int> sold)
        {
            var list = Models.Select((row, i) => (row.Id, Count: sold.TryGetValue(row.Id, out var n) ? n : 0, i))
                .Where(x => x.Count > 0).OrderByDescending(x => x.Count).ThenBy(x => x.i).Select(x => x.Id).Take(4).ToList();
            foreach (var id in new[] { "plane", "house", "envelope", "hat" })
                if (list.Count < 4 && !list.Contains(id)) list.Add(id);
            return list;
        }

        private static void SleepYes(Model m, CommandResult r, List<string> beats, Stats st, string ctx)
        {
            int day = m.R.Day;
            var s = r.Settlement;
            Assert.That(s, Is.Not.Null, ctx + " settlement");
            Assert.That(s.SettledDay, Is.EqualTo(day), ctx + " settled day");
            var expected = new List<string>();
            int total = 0;
            for (int i = 0; i < m.Display.Count; i++)
            {
                var d = m.Display[i];
                int k = m.Display.Take(i + 1).Count(x => x.Id == d.Id);
                int p = Price(d.Id, d.Grade, day, k);
                Assert.That(p, Is.EqualTo(d.Price), ctx + " price tag = settlement price (F-010 AC-06)");
                expected.Add($"{d.Id}/{d.Book}/{d.Grade}/{d.Popular}/{k}/{p}");
                total += p;
                m.R.Sold[d.Id] = (m.R.Sold.TryGetValue(d.Id, out var n) ? n : 0) + 1;
            }
            CollectionAssert.AreEqual(expected, s.Lines.Select(l => $"{l.ModelId}/{l.BookId}/{l.Grade}/{l.Popular}/{l.CopyIndex}/{l.Price}").ToList(),
                ctx + " settlement lines");
            Assert.That(s.Total, Is.EqualTo(total), ctx + " total");
            m.R.Money += total;
            m.R.Sales += total;
            m.Display.Clear();
            st.Settlements++;
            if (total > 0) st.PaidSales++;

            int q = QuotaOn(day);
            QuotaStatus qs = QuotaStatus.None;
            if (q > 0)
            {
                if (m.R.Money >= q)
                {
                    qs = QuotaStatus.Paid;
                    m.R.Money -= q;
                    m.R.QTotal += q;
                    m.R.QCount++;
                    m.Fire(QuotaBeat[QuotaNumber(day)], beats);
                    st.QuotasPaid++;
                    if (day == 12) st.Night12Paid++;
                }
                else
                {
                    qs = QuotaStatus.Failed;
                    m.EndRun(RunEndReason.QuotaFailed);
                    st.QuotaFailed++;
                }
            }
            Assert.That(s.Quota.Status, Is.EqualTo(qs), ctx + " quota status");
            if (q > 0) Assert.That((s.Quota.Quota.Night, s.Quota.Quota.Amount), Is.EqualTo((day, q)), ctx + " quota info");

            if (!m.Ended)
            {
                if (day == 12)
                {
                    m.R.Day = 13;
                    m.R.Sheets = 0;
                    m.Mode = WorkshopMode.Walking;
                    m.TakeSnapshot();
                }
                else
                {
                    m.R.Day = day + 1;
                    m.R.Sheets = 6;
                    m.Mode = WorkshopMode.Walking;
                    if (m.R.Money < 2)
                    {
                        m.EndRun(RunEndReason.Bankrupt);
                        st.Bankrupt++;
                    }
                    else
                    {
                        if (m.R.Day == 8) m.Fire("S6", beats);
                        if (m.R.Day == 4 || m.R.Day == 7 || m.R.Day == 10) m.TakeSnapshot();
                    }
                }
            }
            Assert.That(s.MoneyAfter, Is.EqualTo(m.R.Money), ctx + " money after");
            Assert.That(s.EndReason, Is.EqualTo(m.End), ctx + " settlement end reason");
            Assert.That(s.NextDay, Is.EqualTo(m.R.Day), ctx + " next day");
            Assert.That(s.NextPopularBookId, Is.EqualTo(!m.Ended && m.R.Day <= 12 ? Popular[m.R.Day] : null), ctx + " next popular");
        }

        private static void FinishSheet(Model m, Cmd c, CommandResult r, List<string> beats, Stats st, string ctx)
        {
            var rec = r.Recognition;
            Assert.That(rec, Is.Not.Null, ctx + " recognition");
            var candidates = m.Candidates().ToList();
            if (c.Ref != null)
            {
                // R-012 / R-013 / content gate (references < 0.80 apart): a transcribed sequence is its model when it is a candidate.
                if (candidates.Contains(c.Ref.Model))
                {
                    Assert.That((rec.ModelId, rec.Grade), Is.EqualTo((c.Ref.Model, c.Ref.Grade)), ctx + " predicted recognition");
                    // R-011: within ±0.01 of CONTENT §4 (exact references: s = 1 within MATCH_ERROR_MAX 0.005 → 100%).
                    if (c.Ref.Score == 1.0) Assert.That(rec.Percent, Is.EqualTo(100), ctx + " reference is 100%");
                    else Assert.That(rec.Score, Is.EqualTo(c.Ref.Score).Within(0.01), ctx + " score vs CONTENT §4.3");
                    if (rec.Percent != c.Ref.Percent) st.PercentNotes.Add($"{c.Ref.Name}: FEATURE {c.Ref.Percent}% / CONTENT {c.Ref.Score:0.000}, game {rec.Score:0.0000} = {rec.Percent}%");
                }
                else
                    Assert.That(rec.IsPiece, Is.False, ctx + " not a candidate → crumpled (R-013) but got " + rec.ModelId);
                st.MacroFinishes++;
            }
            else
            {
                if (rec.IsPiece)
                {
                    Assert.That(candidates, Does.Contain(rec.ModelId), ctx + " only candidates are recognised (R-013)");
                    Assert.That(rec.Grade, Is.EqualTo(GradeOf(rec.Percent)), ctx + " grade from percent (R-012)");
                    Assert.That(rec.Grade, Is.Not.EqualTo(Grade.None), ctx);
                }
                else Assert.That(rec.Percent, Is.LessThan(85), ctx + " crumpled below 85%");
            }

            if (m.Mode == WorkshopMode.Boss)
            {
                var b = m.Boss;
                bool won = false;
                if (b.Phase == 1)
                {
                    if (rec.IsPiece && rec.ModelId == b.Current)
                    {
                        b.Hp = Math.Max(0, b.Hp - (int)rec.Grade);
                        b.Hits++;
                        b.Index = (b.Index + 1) % 4;
                        st.BossHits++;
                        if (b.Hp == 0)
                        {
                            b.Phase = 2;
                            m.Fire("S10", beats);
                            st.BossPhase2++;
                        }
                    }
                    else { b.Lamps--; b.LampsLost++; }
                }
                else if (rec.ModelId == "dragon" && rec.Grade >= Grade.Star2)
                {
                    won = true;
                    b.Won = true;
                    b.DragonGrade = rec.Grade;
                }
                else if (rec.ModelId == "dragon" && rec.Grade == Grade.Star1)
                {
                    st.DragonStar1++;
                }
                else { b.Lamps--; b.LampsLost++; }
                m.RemoveSheet();
                if (won)
                {
                    m.Fire("S11", beats);
                    m.EndRun(RunEndReason.BossWon);
                    st.BossWon++;
                    if (m.Ending == "TRUE") st.TrueEndings++;
                }
                else if (b.Lamps == 0 || b.Sheets == 0)
                {
                    b.Lost = true;
                    m.EndRun(RunEndReason.BossLost);
                    st.BossLost++;
                }
                return;
            }

            if (rec.IsPiece)
            {
                int k = m.Display.Count(x => x.Id == rec.ModelId) + 1;
                var row = ModelRow(rec.ModelId);
                m.Display.Add(new Disp
                {
                    Id = rec.ModelId, Book = row.Book, Grade = rec.Grade, Copy = k,
                    Popular = Popular[m.R.Day] == row.Book, Price = Price(rec.ModelId, rec.Grade, m.R.Day, k),
                });
                string key = rec.ModelId + ":" + rec.Grade;
                m.R.Done[key] = (m.R.Done.TryGetValue(key, out var n) ? n : 0) + 1;
                st.Pieces++;
            }
            else m.R.Failures++;
            m.RemoveSheet();
        }

        // =============================================================================================================
        // Comparable view (one formatter for the model and the snapshot)
        // =============================================================================================================

        private static string Join<T>(IEnumerable<T> xs) => string.Join(",", xs);

        private static string ViewOf(GameSnapshot s)
        {
            var sb = new StringBuilder();
            sb.Append("day=").Append(s.Day).Append("|money=").Append(s.Money).Append("|sheets=").Append(s.SheetsLeft)
              .Append("|mode=").Append(s.Mode).Append("|open=").Append(s.BookOpen).Append("|visible=").Append(s.BookVisible)
              .Append("|book=").Append(s.CurrentBookId).Append("|page=").Append(s.BookPage)
              .Append("|pages=").Append(Join(AllBooks.Select(s.PageOf)))
              .Append("|owned=").Append(Join(s.OwnedBookIds)).Append("|ownedModels=").Append(Join(s.OwnedModelIds))
              .Append("|free=").Append(s.FreeSheetAvailable).Append("|tutDone=").Append(s.TutorialFinished).Append("|sat=").Append(s.HasSat);
            sb.Append("|sheet=");
            if (s.Sheet == null) sb.Append("none");
            else
            {
                double area = s.Sheet.State.TotalArea();
                sb.Append($"tut:{s.Sheet.IsTutorial},folds:{s.Sheet.FoldCount},actions:{s.Sheet.ActionCount},undo:{s.Sheet.CanUndo}," +
                          $"guide:{s.Sheet.GuideVisible},scores:{s.Sheet.GuideScores.Count},area:{(Math.Abs(area - 4.0) < 1e-6 ? "4" : area.ToString("R", CultureInfo.InvariantCulture))}");
            }
            sb.Append("|display=").Append(Join(s.Display.Select(p => $"{p.ModelId}/{p.BookId}/{p.Grade}/{p.CopyIndex}/{p.Popular}/{p.Price}")));
            sb.Append("|done=").Append(Join(AllModelIds.SelectMany(id => new[] { Grade.Star1, Grade.Star2, Grade.Star3 }
                .Where(g => s.Completions.Get(id, g) > 0).Select(g => $"{id}:{g}={s.Completions.Get(id, g)}"))));
            sb.Append("|sold=").Append(Join(AllModelIds.Where(id => s.Sales.Get(id) > 0).Select(id => $"{id}={s.Sales.Get(id)}")));
            sb.Append("|fail=").Append(s.FailureCount).Append("|sales=").Append(s.TotalSales).Append("|paper=").Append(s.TotalPaperCost)
              .Append("|bookCost=").Append(s.TotalBookCost).Append("|oil=").Append(s.TotalOilCost)
              .Append("|quotas=").Append(s.QuotasPaidCount).Append("/").Append(s.QuotasPaidTotal)
              .Append("|retry=").Append(s.RetryCount).Append("|retryChapter=").Append(s.RetryChapter).Append("|chapter=").Append(s.Chapter)
              .Append("|popular=").Append(s.PopularBookId ?? "none")
              .Append("|next=").Append(s.NextQuota == null ? "none" : s.NextQuota.Night + ":" + s.NextQuota.Amount)
              .Append("|story=").Append(Join(s.StoryLog)).Append("|lampOil=").Append(s.LampOil);
            sb.Append("|boss=");
            var b = s.Boss;
            if (b == null) sb.Append("none");
            else
                sb.Append($"{(b.Phase == BossPhase.Demands ? 1 : 2)},hp:{b.Hp},lamps:{b.Lamps},sheets:{b.SheetsLeft}/{b.SheetsTotal}," +
                          $"demands:{string.Join("+", b.Demands)},current:{b.CurrentDemandId ?? "none"},hits:{b.Hits},used:{b.SheetsUsed}," +
                          $"lost:{b.LampsLost},dragon:{b.DragonGrade},won:{b.Won},lostRun:{b.Lost},over:{b.IsOver}");
            sb.Append("|bossPage=").Append(s.BossPageAvailable)
              .Append("|end=").Append(s.EndReason).Append("|ending=").Append(s.EndingId ?? "none").Append("|epilogue=").Append(s.Epilogue)
              .Append("|ended=").Append(s.IsEnded).Append("|canRestore=").Append(s.CanRestore);
            return sb.ToString();
        }

        private static string ViewOf(Model m)
        {
            var R = m.R;
            var owned = Shelf.Where(R.Owns).ToList();
            var sb = new StringBuilder();
            sb.Append("day=").Append(R.Day).Append("|money=").Append(R.Money).Append("|sheets=").Append(R.Sheets)
              .Append("|mode=").Append(m.Mode).Append("|open=").Append(m.BookOpen).Append("|visible=").Append(m.BookVisible)
              .Append("|book=").Append(R.Book).Append("|page=").Append(R.Pages[BookIndex(R.Book)])
              .Append("|pages=").Append(Join(R.Pages))
              .Append("|owned=").Append(Join(owned)).Append("|ownedModels=").Append(Join(Models.Where(x => owned.Contains(x.Book)).Select(x => x.Id)))
              .Append("|free=").Append(R.Free).Append("|tutDone=").Append(R.TutDone).Append("|sat=").Append(R.HasSat);
            sb.Append("|sheet=");
            if (!m.HasSheet) sb.Append("none");
            else
                sb.Append($"tut:{m.SheetTut},folds:{m.Folds},actions:{m.Actions},undo:{m.Hist.Count > 0},guide:{m.GuideVisible},scores:{m.Scores},area:4");
            sb.Append("|display=").Append(Join(m.Display.Select(p => $"{p.Id}/{p.Book}/{p.Grade}/{p.Copy}/{p.Popular}/{p.Price}")));
            sb.Append("|done=").Append(Join(AllModelIds.SelectMany(id => new[] { Grade.Star1, Grade.Star2, Grade.Star3 }
                .Where(g => R.Done.TryGetValue(id + ":" + g, out var n) && n > 0).Select(g => $"{id}:{g}={R.Done[id + ":" + g]}"))));
            sb.Append("|sold=").Append(Join(AllModelIds.Where(id => R.Sold.TryGetValue(id, out var n) && n > 0).Select(id => $"{id}={R.Sold[id]}")));
            sb.Append("|fail=").Append(R.Failures).Append("|sales=").Append(R.Sales).Append("|paper=").Append(R.Paper)
              .Append("|bookCost=").Append(R.BookCost).Append("|oil=").Append(R.Oil)
              .Append("|quotas=").Append(R.QCount).Append("/").Append(R.QTotal)
              .Append("|retry=").Append(m.Retry).Append("|retryChapter=").Append(m.SnapChapter).Append("|chapter=").Append(Chapter(R.Day))
              .Append("|popular=").Append(R.Day <= 12 ? Popular[R.Day] : "none")
              .Append("|next=").Append(NextQuotaText(R.Day))
              .Append("|story=").Append(Join(R.Story)).Append("|lampOil=").Append(R.LampOil);
            sb.Append("|boss=");
            var b = m.Boss;
            if (b == null) sb.Append("none");
            else
                sb.Append($"{b.Phase},hp:{b.Hp},lamps:{b.Lamps},sheets:{b.Sheets}/{b.Total}," +
                          $"demands:{string.Join("+", b.Demands)},current:{b.Current ?? "none"},hits:{b.Hits},used:{b.Used}," +
                          $"lost:{b.LampsLost},dragon:{b.DragonGrade},won:{b.Won},lostRun:{b.Lost},over:{b.Over}");
            sb.Append("|bossPage=").Append(b != null && b.Phase == 2 && !b.Over)
              .Append("|end=").Append(m.End).Append("|ending=").Append(m.Ending ?? "none").Append("|epilogue=").Append(m.Epilogue)
              .Append("|ended=").Append(m.Ended).Append("|canRestore=").Append(m.Ended && m.End != RunEndReason.BossWon);
            return sb.ToString();
        }

        private static string FirstDiff(string expected, string actual)
        {
            var e = expected.Split('|');
            var a = actual.Split('|');
            var sb = new StringBuilder();
            for (int i = 0; i < Math.Max(e.Length, a.Length); i++)
            {
                string x = i < e.Length ? e[i] : "<none>", y = i < a.Length ? a[i] : "<none>";
                if (x != y) sb.Append("\n  model:  ").Append(x).Append("\n  game:   ").Append(y);
            }
            return sb.ToString();
        }

        // =============================================================================================================
        // Generator
        // =============================================================================================================

        private static readonly string[] InteractArgs = { "table", "bookshelf", "counter", "bed", "door", null, "", "Table", "window" };
        private static readonly string[] OpenArgs = { null, null, "B1", "B2", "B3", "B4", "B5", "B6", "BOSS", "", "B7", "b1" };
        private static readonly string[] BuyArgs = { "B1", "B2", "B3", "B4", "B5", "B6", "B2", "B3", "BOSS", null, "", "B7" };
        private static readonly int[] LayerArgs = { 0, 0, 0, 0, 1, 2, 9, -1 };
        private static readonly Vec2[] Points =
        {
            V(-1, 1), V(1, 1), V(-1, -1), V(1, -1), V(0, 0), V(-1, 0), V(1, 0), V(0, 1), V(0, -1),
            V(-0.6, -0.8), V(0.6, -0.8), V(-0.5, -0.5), V(-3, 3), V(0.2, 0.2), V(-1, 0.98),
        };

        private static Cmd RandomCmd(Random rnd)
        {
            var op = (Op)rnd.Next(0, 21);
            return Fill(rnd, op);
        }

        private static Cmd Fill(Random rnd, Op op)
        {
            var c = new Cmd { Op = op };
            switch (op)
            {
                case Op.Interact: c.S = InteractArgs[rnd.Next(InteractArgs.Length)]; break;
                case Op.OpenBook: c.S = OpenArgs[rnd.Next(OpenArgs.Length)]; break;
                case Op.BuyBook: c.S = BuyArgs[rnd.Next(BuyArgs.Length)]; break;
                case Op.TurnPage: c.N = rnd.Next(-4, 46); break;
                case Op.Sleep: c.B = rnd.NextDouble() < 0.85; break;
                case Op.Fold:
                case Op.Crease:
                    c.N = LayerArgs[rnd.Next(LayerArgs.Length)];
                    c.B = rnd.NextDouble() < 0.3;
                    c.G = Points[rnd.Next(Points.Length)];
                    c.D = rnd.NextDouble() < 0.6 ? Points[rnd.Next(Points.Length)] : V(rnd.NextDouble() * 2.4 - 1.2, rnd.NextDouble() * 2.4 - 1.2);
                    break;
            }
            return c;
        }

        private static Op Pick(Random rnd, params Op[] ops) => ops[rnd.Next(ops.Length)];

        private static Cmd Gen(Random rnd, Model m)
        {
            if (rnd.NextDouble() < 0.12) return RandomCmd(rnd);
            switch (m.Mode)
            {
                case WorkshopMode.Walking:
                {
                    double x = rnd.NextDouble();
                    if (m.R.Day == 13 && m.Boss == null && x < 0.35) return Fill(rnd, Op.StartBoss);
                    if (x < 0.40) return new Cmd { Op = Op.Interact, S = "table" };
                    if (x < 0.62) return new Cmd { Op = Op.Interact, S = "bed" };
                    if (x < 0.75) return new Cmd { Op = Op.Interact, S = "bookshelf" };
                    if (x < 0.85) return new Cmd { Op = Op.Interact, S = "counter" };
                    if (x < 0.88) return Fill(rnd, Op.NewRun);
                    return Fill(rnd, Pick(rnd, Op.Interact, Op.StartBoss, Op.OpenBook, Op.TakeSheet, Op.Sleep, Op.Restore));
                }
                case WorkshopMode.Seated:
                    if (!m.HasSheet && rnd.NextDouble() < 0.25) return Fill(rnd, Op.StandUp);
                    return Fill(rnd, Pick(rnd, Op.TakeSheet, Op.TakeSheet, Op.Fold, Op.Fold, Op.Crease, Op.Flip, Op.Undo, Op.Unfold,
                        Op.Finish, Op.Finish, Op.Discard, Op.SkipGuide, Op.OpenBook, Op.CloseBook, Op.TurnPage, Op.BuyBook, Op.StandUp));
                case WorkshopMode.Bookshelf:
                    return Fill(rnd, Pick(rnd, Op.OpenBook, Op.TurnPage, Op.BuyBook, Op.BuyBook, Op.CloseBook, Op.CloseBook));
                case WorkshopMode.Counter:
                    return Fill(rnd, Pick(rnd, Op.CloseCounter, Op.CloseCounter, Op.BuyLampOil));
                case WorkshopMode.SleepConfirm:
                    return Fill(rnd, Op.Sleep);
                case WorkshopMode.Boss:
                    if (m.Boss.Phase == 2 && rnd.NextDouble() < 0.3)
                        return rnd.NextDouble() < 0.5 ? new Cmd { Op = Op.OpenBook, S = BossBook } : Fill(rnd, Op.TurnPage);
                    return Fill(rnd, Pick(rnd, Op.TakeSheet, Op.Fold, Op.Crease, Op.Flip, Op.Undo, Op.Finish, Op.Discard, Op.OpenBook,
                        Op.TurnPage, Op.CloseBook, Op.BuyBook, Op.StandUp, Op.SkipGuide));
                default:
                {
                    double x = rnd.NextDouble();
                    if (x < 0.55) return Fill(rnd, Op.Restore);
                    if (x < 0.70) return Fill(rnd, Op.NewRun);
                    return RandomCmd(rnd);
                }
            }
        }

        private static Macro ChooseMacro(Random rnd, Model m)
        {
            if (m.Mode == WorkshopMode.Boss)
            {
                if (m.Boss.Phase == 1)
                {
                    var demand = Macros.FirstOrDefault(x => x.Name == m.Boss.Current);
                    if (demand != null && rnd.NextDouble() < 0.85) return demand;
                }
                else
                {
                    double x = rnd.NextDouble();
                    if (x < 0.5) return FindMacro("dragon");
                    if (x < 0.65) return FindMacro("dragonT02");
                }
                return Macros[rnd.Next(Macros.Length)];
            }
            // Seated: mostly models of owned books (pieces to sell), sometimes anything (crumpled when not owned).
            var owned = Macros.Where(x => x.Model != "dragon" && m.R.Owns(ModelRow(x.Model).Book)).ToList();
            return rnd.NextDouble() < 0.75 ? owned[rnd.Next(owned.Count)] : Macros[rnd.Next(Macros.Length)];
        }

        // =============================================================================================================
        // Fuzz runner
        // =============================================================================================================

        private sealed class Stats
        {
            public int Commands, Accepted, Settlements, PaidSales, QuotasPaid, Night12Paid, QuotaFailed, Bankrupt, BossStarts, BossHits,
                BossPhase2, BossWon, BossLost, TrueEndings, DragonStar1, Restores, MaxRetry, NewRuns, Pieces, MacroFinishes, BooksBought,
                OilBought, BossBookOpened, MaxDay, S4;
            public Dictionary<RejectReason, int> Rejections = new Dictionary<RejectReason, int>();
            public HashSet<string> PercentNotes = new HashSet<string>();

            public void Add(Stats o)
            {
                foreach (var f in typeof(Stats).GetFields().Where(f => f.FieldType == typeof(int)))
                {
                    int a = (int)f.GetValue(this), b = (int)f.GetValue(o);
                    f.SetValue(this, f.Name.StartsWith("Max", StringComparison.Ordinal) ? Math.Max(a, b) : a + b);
                }
                PercentNotes.UnionWith(o.PercentNotes);
                foreach (var kv in o.Rejections) Rejections[kv.Key] = (Rejections.TryGetValue(kv.Key, out var n) ? n : 0) + kv.Value;
            }

            public override string ToString() =>
                string.Join(", ", typeof(Stats).GetFields().Where(f => f.FieldType == typeof(int)).Select(f => f.Name + " " + f.GetValue(this))) +
                "; rejections " + string.Join(", ", Rejections.OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value)) +
                "; percent notes: " + (PercentNotes.Count == 0 ? "none" : string.Join(" | ", PercentNotes.OrderBy(x => x, StringComparer.Ordinal)));
        }

        private static readonly int[] DayMoney = { 0, 1, 2, 3, 10, 20, 29, 30, 60, 100, 150, 259, 260, 300, 609, 610, 700, 1000 };
        private static readonly int[] EveMoney = { 0, 99, 100, 150, 250, 300, 400, 1000 };

        private static (OrigamiGame Game, Model Model, string Setup) Start(Random rnd)
        {
            double x = rnd.NextDouble();
            if (x < 0.25)
            {
                var beats = new List<string>();
                return (new OrigamiGame(), Model.Fresh(beats), "NewRun");
            }
            bool eve = x >= 0.75;
            int day = eve ? 13 : rnd.Next(1, 13);
            int money = eve ? EveMoney[rnd.Next(EveMoney.Length)] : DayMoney[rnd.Next(DayMoney.Length)];
            bool all = rnd.NextDouble() < 0.15;
            var books = Shelf.Where(b => b == "B1" || all || rnd.NextDouble() < (eve ? 0.5 : 0.35)).ToArray();
            var sales = new Dictionary<string, int>();
            if (eve || day > 1)
                foreach (var row in Models.Where(r => books.Contains(r.Book)))
                {
                    // Eve: mostly models the fuzz can fold from the QA transcription, so boss demands can be met.
                    bool foldable = Macros.Any(mac => mac.Name == row.Id);
                    if (rnd.NextDouble() < (eve && !foldable ? 0.08 : 0.3)) sales[row.Id] = rnd.Next(1, 7);
                }
            var setup = new RunSetup(day, money, books, sales.Select(kv => new KeyValuePair<string, int>(kv.Key, kv.Value)).ToList());
            return (new OrigamiGame(setup), Model.FromSetup(day, money, books, sales),
                $"RunSetup({day}, {money}, {{{string.Join(",", books)}}}, {{{string.Join(",", sales.Select(kv => kv.Key + " " + kv.Value))}}})");
        }

        private const int Steps = 260;

        /// <summary>Runs one seeded fuzz; returns the trace (one line per command: command, reason, view after) and the stats.</summary>
        private static (List<string> Trace, Stats Stats) RunFuzz(int seed)
        {
            var rnd = new Random(seed);
            var (g, m, setup) = Start(rnd);
            var st = new Stats();
            var trace = new List<string> { setup + " => " + ViewOf(g.Snapshot) };
            string first = ViewOf(m), firstGame = ViewOf(g.Snapshot);
            if (first != firstGame) Assert.Fail($"seed {seed} {setup}: start state differs{FirstDiff(first, firstGame)}");
            var pending = new Queue<Cmd>();
            for (int i = 0; i < Steps; i++)
            {
                if (pending.Count == 0 && (m.Mode == WorkshopMode.Seated || m.Mode == WorkshopMode.Boss) && !m.Ended &&
                    rnd.NextDouble() < 0.45 && Predict(m, new Cmd { Op = Op.TakeSheet }) == RejectReason.None)
                {
                    var mac = ChooseMacro(rnd, m);
                    pending.Enqueue(new Cmd { Op = Op.TakeSheet });
                    foreach (var ms in mac.Steps)
                        pending.Enqueue(new Cmd { Op = ms.Kind == FoldStepKind.Crease ? Op.Crease : Op.Fold, G = ms.G, D = ms.D, B = ms.Mountain, N = ms.Layers, S = mac.Name });
                    pending.Enqueue(new Cmd { Op = Op.Finish, Ref = mac });
                }
                bool fromMacro = pending.Count > 0;
                var c = fromMacro ? pending.Dequeue() : Gen(rnd, m);
                string ctx = $"seed {seed} [{setup}] step {i} {c}";
                var before = g.Snapshot;
                CommandResult r = null;
                try { r = Exec(g, c); }
                catch (Exception e) { Assert.Fail(ctx + " threw " + e); }
                st.Commands++;

                var expected = Predict(m, c);
                if (expected == null)
                {
                    if (!r.Accepted)
                    {
                        Assert.That(r.Reason, Is.EqualTo(RejectReason.InvalidFold), ctx);
                        Assert.That(r.FoldError, Is.Not.EqualTo(FoldError.None), ctx + " InvalidFold carries the engine error");
                        Assert.That(fromMacro, Is.False, ctx + " a CONTENT §2 step must not be rejected");
                    }
                    expected = r.Accepted ? RejectReason.None : RejectReason.InvalidFold;
                }
                if (r.Reason != expected.Value || r.Accepted != (expected.Value == RejectReason.None))
                    Assert.Fail($"{ctx}: model expects {expected.Value}, game returned accepted={r.Accepted} reason={r.Reason} / {r.FoldError}\n  state: {ViewOf(m)}");

                if (!r.Accepted)
                {
                    st.Rejections[r.Reason] = (st.Rejections.TryGetValue(r.Reason, out var n) ? n : 0) + 1;
                    Assert.That(g.Snapshot, Is.SameAs(before), ctx + " rejection keeps the snapshot (R-019)");
                    Assert.That(r.Beats, Is.Empty, ctx + " no beats on rejection");
                    Assert.That(r.Settlement, Is.Null, ctx);
                    Assert.That(r.Recognition, Is.Null, ctx);
                    Assert.That(r.Plan, Is.Null, ctx);
                    Assert.That(r.GuideScore, Is.Null, ctx);
                    if (r.Reason != RejectReason.InvalidFold) Assert.That(r.FoldError, Is.EqualTo(FoldError.None), ctx);
                    else if (c.N < 0) Assert.That(r.FoldError, Is.EqualTo(FoldError.InvalidLayers), ctx);
                }
                else
                {
                    st.Accepted++;
                    Assert.That(g.Snapshot, Is.Not.SameAs(before), ctx + " accepted command publishes a new snapshot");
                    Assert.That(r.Settlement != null, Is.EqualTo(c.Op == Op.Sleep && c.B), ctx + " settlement only for Sleep(yes)");
                    Assert.That(r.Recognition != null, Is.EqualTo(c.Op == Op.Finish), ctx + " recognition only for Finish");
                    bool hadS4 = m.R.Story.Contains("S4");
                    var beats = Apply(ref m, c, r, st, ctx);
                    if (!hadS4 && m.R.Story.Contains("S4")) st.S4++;
                    CollectionAssert.AreEqual(beats, r.Beats, ctx + " beats (R-024)");
                }

                string mv = ViewOf(m), gv = ViewOf(g.Snapshot);
                if (mv != gv) Assert.Fail($"{ctx}: snapshot differs from the shadow model{FirstDiff(mv, gv)}");
                // R-020 identity and money ≥ 0, from the snapshot alone.
                var s = g.Snapshot;
                Assert.That(s.Money, Is.EqualTo(20 + s.TotalSales - s.TotalPaperCost - s.TotalBookCost - s.TotalOilCost - s.QuotasPaidTotal), ctx + " R-020");
                Assert.That(s.Money, Is.GreaterThanOrEqualTo(0), ctx + " money >= 0");
                st.MaxDay = Math.Max(st.MaxDay, s.Day);
                trace.Add(c + " -> " + (r.Accepted ? "ok" : r.Reason.ToString()) + " " + string.Join("+", r.Beats) + " => " + gv);
            }
            return (trace, st);
        }

        public const int Seeds = 240;

        private static int SeedOf(int i) => 55_000 + i * 7919;

        // =============================================================================================================
        // Tests
        // =============================================================================================================

        [Test]
        public void V3Fuzz_240Seeds_GameMatchesShadowModel_AfterEveryCommand()
        {
            var total = new Stats();
            for (int i = 0; i < Seeds; i++) total.Add(RunFuzz(SeedOf(i)).Stats);
            TestContext.WriteLine($"{Seeds} seeds × {Steps} commands: {total}");

            // Coverage guard: the fuzz must reach the interesting v3 states, or it proves little.
            Assert.That(total.Commands, Is.EqualTo(Seeds * Steps));
            Assert.That(total.Accepted, Is.GreaterThan(total.Commands / 3), "accepted commands");
            Assert.That(total.Settlements, Is.GreaterThan(300), "settlements");
            Assert.That(total.PaidSales, Is.GreaterThan(50), "nights with sales");
            Assert.That(total.QuotasPaid, Is.GreaterThan(20), "quotas paid");
            Assert.That(total.Night12Paid, Is.GreaterThan(0), "night-12 quota paid → day 13 morning");
            Assert.That(total.QuotaFailed, Is.GreaterThan(20), "QuotaFailed");
            Assert.That(total.Bankrupt, Is.GreaterThan(5), "Bankrupt");
            Assert.That(total.BossStarts, Is.GreaterThan(30), "boss starts");
            Assert.That(total.BossHits, Is.GreaterThan(30), "boss phase-1 hits");
            Assert.That(total.BossPhase2, Is.GreaterThan(10), "boss phase 2");
            Assert.That(total.BossWon, Is.GreaterThan(3), "boss won");
            Assert.That(total.BossBookOpened, Is.GreaterThan(0), "BOSS pages opened in phase 2");
            Assert.That(total.BossLost, Is.GreaterThan(5), "boss lost");
            Assert.That(total.Restores, Is.GreaterThan(30), "RestoreChapter");
            Assert.That(total.MaxRetry, Is.GreaterThanOrEqualTo(2), "repeated retries");
            Assert.That(total.Pieces, Is.GreaterThan(200), "pieces on the counter");
            Assert.That(total.BooksBought, Is.GreaterThan(10), "books bought");
            Assert.That(total.OilBought, Is.GreaterThan(3), "lamp oil bought");
            Assert.That(total.S4, Is.GreaterThan(5), "S4 fired");
            foreach (var reason in new[]
                     {
                         RejectReason.RunEnded, RejectReason.WrongMode, RejectReason.UnknownTarget, RejectReason.SheetOnTable,
                         RejectReason.NoSheetsLeft, RejectReason.NotEnoughMoney, RejectReason.NoSheet, RejectReason.InvalidFold,
                         RejectReason.NothingToUndo, RejectReason.NoFolds, RejectReason.NoGuide, RejectReason.UnknownBook,
                         RejectReason.AlreadyOwned, RejectReason.NotAvailable, RejectReason.NoRetry,
                     })
                Assert.That(total.Rejections.ContainsKey(reason), Is.True, "rejection reason never produced: " + reason);
        }

        [Test]
        public void V3Fuzz_SameSeed_GivesTheSameTrace_AndDifferentSeedsDiffer()
        {
            for (int i = 0; i < 24; i++)
            {
                int seed = SeedOf(i * 10);
                var a = RunFuzz(seed).Trace;
                var b = RunFuzz(seed).Trace;
                Assert.That(b.Count, Is.EqualTo(a.Count), "seed " + seed);
                for (int k = 0; k < a.Count; k++)
                    if (a[k] != b[k]) Assert.Fail($"seed {seed} line {k} differs between two runs (R-001):\n  {a[k]}\n  {b[k]}");
            }
            CollectionAssert.AreNotEqual(RunFuzz(SeedOf(1)).Trace, RunFuzz(SeedOf(2)).Trace, "different seeds explore different sequences");
        }

        [Test]
        public void V3Fuzz_EveryNoRetryPath_IsReached()
        {
            // NoRetry needs Restore after BossWon; the random generator reaches it only rarely, so drive it once here with the same model.
            var g = new OrigamiGame(new RunSetup(13, 150, new[] { "B1" }, new[] { new KeyValuePair<string, int>("plane", 10), new KeyValuePair<string, int>("house", 3) }));
            var m = Model.FromSetup(13, 150, new[] { "B1" }, new Dictionary<string, int> { { "plane", 10 }, { "house", 3 } });
            var st = new Stats();
            var cmds = new List<Cmd> { new Cmd { Op = Op.StartBoss } };
            foreach (var name in new[] { "plane", "house", "envelope", "hat", "dragon" })
            {
                var mac = FindMacro(name);
                cmds.Add(new Cmd { Op = Op.TakeSheet });
                cmds.AddRange(mac.Steps.Select(s => new Cmd { Op = s.Kind == FoldStepKind.Crease ? Op.Crease : Op.Fold, G = s.G, D = s.D, B = s.Mountain, N = s.Layers }));
                cmds.Add(new Cmd { Op = Op.Finish, Ref = mac });
            }
            cmds.Add(new Cmd { Op = Op.Restore });
            cmds.Add(new Cmd { Op = Op.NewRun });
            int i = 0;
            foreach (var c in cmds)
            {
                string ctx = "scripted step " + i++ + " " + c;
                var before = g.Snapshot;
                var r = Exec(g, c);
                var expected = Predict(m, c) ?? (r.Accepted ? RejectReason.None : RejectReason.InvalidFold);
                Assert.That(r.Reason, Is.EqualTo(expected), ctx);
                if (r.Accepted) CollectionAssert.AreEqual(Apply(ref m, c, r, st, ctx), r.Beats, ctx);
                else Assert.That(g.Snapshot, Is.SameAs(before), ctx);
                string mv = ViewOf(m), gv = ViewOf(g.Snapshot);
                if (mv != gv) Assert.Fail(ctx + FirstDiff(mv, gv));
            }
            Assert.That(st.BossWon, Is.EqualTo(1));
            Assert.That(g.Snapshot.Day, Is.EqualTo(1), "NewRun after GOOD");
        }
    }
}
