using System;
using System.Collections.Generic;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Folding;
using Origami.Core.Geometry;
using Origami.Core.Recognition;
using Origami.Core.Run;
using Origami.Core.Story;
using Origami.Core.Tutorial;

namespace Origami.Core.Game
{
    /// <summary>
    /// Workshop rules state v3 (C-350, D-320): modes (R-003), every command of GAME_RULES "명령" with the rejection order of R-019,
    /// books (R-010, R-014), sheets, tutorial guide, display and price tags (R-015, A3-7), the night settlement with quotas
    /// (R-016, R-022), bankruptcy, the boss night (R-025, T6) and lamp oil (R-026, T6), endings (R-018), chapter snapshots and
    /// RestoreChapter (R-023, A3-4) and the story log (R-024).
    /// Commands never throw for rule violations: they return a rejected <see cref="CommandResult"/> and leave the state (and the
    /// <see cref="Snapshot"/> reference) unchanged. All checks run before any state change.
    /// Deterministic: no clock, randomness or static mutable state (R-001).
    /// </summary>
    /// <remarks>
    /// State has three parts (ARCHITECTURE §15.3): <see cref="RunData"/> (copied into chapter snapshots), scene state (mode, open
    /// book, sheet, display, boss, ending) and the retry bookkeeping (last snapshot, its chapter, retry count).
    /// Boss mode (T6) accepts the seated folding and book commands; its Finish/Discard go to <see cref="BossRules"/> and never touch
    /// the display, completions, sales or failures (R-025). A boss sheet is free and never the tutorial sheet (A3-6).
    /// Assumptions where C-350 is silent: a Bankrupt end keeps the new day's 6 sheets (the new day had begun, as in v2); a
    /// QuotaFailed end keeps the settled day's sheets.
    /// </remarks>
    public sealed class OrigamiGame
    {
        // ---- run data (snapshot part, D-320) ----
        private RunData _run;

        // ---- scene state (outside the snapshot) ----
        private WorkshopMode _mode;
        private bool _bookOpen;
        private List<DisplayedPiece> _display;
        private BossState _boss;                     // null before StartBoss (D-320 scene state)
        private RunEndReason _endReason;
        private string _endingId;
        private bool _epilogue;

        // ---- sheet on the table (D-121) ----
        private FoldSession _session;                // null = no sheet
        private bool _sheetIsTutorial;
        private bool _guideSkipped;
        private List<StepScore> _guideScores;

        // ---- retry bookkeeping (outside the snapshot, not restored) ----
        private RunData _lastSnapshot;
        private int _lastSnapshotChapter;
        private int _retryCount;

        /// <summary>Same state as right after <see cref="NewRun"/> (S1·S2 in the story log, chapter-1 snapshot).</summary>
        public OrigamiGame()
        {
            StartNewRun();
            Snapshot = BuildSnapshot();
        }

        /// <summary>
        /// [T5] Test start state (C-360, D-360): morning of <c>setup.Day</c>, walking, records filled so that the money invariant holds;
        /// this state is the last snapshot (chapter = ChapterOf(day)), retry count 0. Not a command (no beats).
        /// </summary>
        /// <exception cref="ArgumentNullException">setup is null.</exception>
        public OrigamiGame(RunSetup setup)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            ResetScene();
            var run = RunData.Start();
            run.Day = setup.Day;
            run.Money = setup.Money;
            run.SheetsLeft = setup.Day == RuleConstants.BossDay ? 0 : RuleConstants.DailySheets;
            for (int i = 0; i < run.Owned.Length; i++) run.Owned[i] = false;
            int bookCost = 0;
            foreach (var b in setup.OwnedBookIds)
            {
                run.Owned[RunData.BookIndex(b)] = true;
                bookCost += BookCatalog.Find(b).Price;
            }
            run.TotalBookCost = bookCost;
            run.Sales = setup.Sales;
            var paid = RunCalendar.PaidBefore(setup.Day);
            var fired = new HashSet<string>(StringComparer.Ordinal) { StoryBeatIds.S1, StoryBeatIds.S2 };
            foreach (var q in paid)
            {
                run.QuotasPaidCount++;
                run.QuotasPaidTotal += q.Amount;
                foreach (var id in StoryCatalog.Fire(StoryTriggerKind.QuotaPaid, q.Number, null, new string[0])) fired.Add(id);
            }
            for (int d = 2; d <= setup.Day && d <= RuleConstants.WorkDays; d++)
                foreach (var id in StoryCatalog.Fire(StoryTriggerKind.DayMorning, d, null, new string[0])) fired.Add(id);
            foreach (var beat in StoryCatalog.Beats)
                if (fired.Contains(beat.Id)) run.StoryLog.Add(beat.Id);
            int x = setup.Money - RuleConstants.StartMoney + bookCost + run.QuotasPaidTotal;
            if (x >= 0) run.TotalSales = x;
            else run.TotalPaperCost = -x;
            _run = run;
            TakeChapterSnapshot();
            _retryCount = 0;
            Snapshot = BuildSnapshot();
        }

        /// <summary>Immutable state view; replaced only when a command is accepted.</summary>
        public GameSnapshot Snapshot { get; private set; }

        // =====================================================================================================
        // Run
        // =====================================================================================================

        /// <summary>
        /// R-002 start state. Always accepted (also after the end): discards the sheet, display, snapshot and retry count, no ending.
        /// Fires S1·S2 (DayMorning 1) and takes the chapter-1 snapshot.
        /// </summary>
        public CommandResult NewRun()
        {
            var beats = StartNewRun();
            return Accepted(beats: beats);
        }

        /// <summary>
        /// [T5] R-023: WrongMode(run not ended) → NoRetry(BossWon). No RunEnded check. RunData ← last snapshot copy, scene reset
        /// (walking, book closed, no sheet / display, not ended), retry count +1, no beats.
        /// </summary>
        public CommandResult RestoreChapter()
        {
            if (!IsEnded) return Rejected(RejectReason.WrongMode);
            if (_endReason == RunEndReason.BossWon) return Rejected(RejectReason.NoRetry);
            _run = _lastSnapshot.Clone();
            ResetScene();
            _retryCount++;
            return Accepted();
        }

        // =====================================================================================================
        // Modes
        // =====================================================================================================

        /// <summary>
        /// RunEnded → WrongMode(≠Walking, or day 13 ∧ t ∈ {table, bed}) → UnknownTarget(not in InteractTargets.All: null, "", door,
        /// unknown) → (bed) SheetOnTable. table → Seated (book closed, HasSat), bookshelf → Bookshelf (current book; B3 first time →
        /// S4), counter → Counter, bed → SleepConfirm.
        /// </summary>
        public CommandResult Interact(string target)
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (_mode != WorkshopMode.Walking) return Rejected(RejectReason.WrongMode);
            if (_run.Day == RuleConstants.BossDay &&
                (string.Equals(target, InteractTargets.Table, StringComparison.Ordinal) ||
                 string.Equals(target, InteractTargets.Bed, StringComparison.Ordinal)))
                return Rejected(RejectReason.WrongMode);
            if (!InteractTargets.IsValid(target)) return Rejected(RejectReason.UnknownTarget);
            if (string.Equals(target, InteractTargets.Bed, StringComparison.Ordinal) && _session != null)
                return Rejected(RejectReason.SheetOnTable);

            List<string> beats = null;
            switch (target)
            {
                case InteractTargets.Table:
                    _mode = WorkshopMode.Seated;
                    _bookOpen = false;
                    _run.HasSat = true;
                    break;
                case InteractTargets.Bookshelf:
                    _mode = WorkshopMode.Bookshelf;
                    beats = FireBookOpen();
                    break;
                case InteractTargets.Counter:
                    _mode = WorkshopMode.Counter;
                    break;
                default:
                    _mode = WorkshopMode.SleepConfirm;
                    break;
            }
            return Accepted(beats: beats);
        }

        /// <summary>RunEnded → WrongMode(≠Seated). Walking, book closed, the sheet stays on the table.</summary>
        public CommandResult StandUp()
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (_mode != WorkshopMode.Seated) return Rejected(RejectReason.WrongMode);
            _mode = WorkshopMode.Walking;
            _bookOpen = false;
            return Accepted();
        }

        /// <summary>
        /// [T5] RunEnded → WrongMode(not Bookshelf / Seated / Boss) → UnknownBook(bookId ≠ null ∧ not a book, "" included) →
        /// NotAvailable(BOSS while it cannot be read — only boss phase 2 can, T6). bookId null = the current book; otherwise the
        /// current book becomes bookId (its own page is kept). Seated / Boss: the book opens (idempotent). The current book B3 opened
        /// for the first time fires S4.
        /// </summary>
        public CommandResult OpenBook(string bookId)
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (_mode != WorkshopMode.Bookshelf && !AtTable) return Rejected(RejectReason.WrongMode);
            if (bookId != null && !BookIds.IsKnown(bookId)) return Rejected(RejectReason.UnknownBook);
            if (string.Equals(bookId, BookIds.Boss, StringComparison.Ordinal) && !BossPagesReadable)
                return Rejected(RejectReason.NotAvailable);

            if (bookId != null) _run.CurrentBookId = bookId;
            if (AtTable) _bookOpen = true;
            return Accepted(beats: FireBookOpen());
        }

        /// <summary>[shim T5→T11] = <see cref="OpenBook(string)"/>(null).</summary>
        [Obsolete("v3 shim — T11에서 삭제: OpenBook(string)")]
        public CommandResult OpenBook() => OpenBook(null);

        /// <summary>RunEnded → WrongMode(not Seated/Bookshelf/Boss). Seated / Boss: close (idempotent). Bookshelf: back to Walking.</summary>
        public CommandResult CloseBook()
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (AtTable) _bookOpen = false;
            else if (_mode == WorkshopMode.Bookshelf) _mode = WorkshopMode.Walking;
            else return Rejected(RejectReason.WrongMode);
            return Accepted();
        }

        /// <summary>
        /// RunEnded → WrongMode(book not visible). Page of the current book = <see cref="BookDefinition.ClampToSpread"/>(page) when
        /// the book can be read, else 0 (a locked book shows only its cover spread, R-010).
        /// </summary>
        public CommandResult TurnPage(int page)
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (!BookVisible) return Rejected(RejectReason.WrongMode);
            int i = RunData.BookIndex(_run.CurrentBookId);
            _run.Pages[i] = Readable(_run.CurrentBookId) ? BookCatalog.Books[i].ClampToSpread(page) : 0;
            return Accepted();
        }

        /// <summary>
        /// [T5] R-014: RunEnded → WrongMode(book not visible, or Boss) → UnknownBook(not B1..B6: null, "", BOSS, unknown) →
        /// AlreadyOwned (B1 included) → NotEnoughMoney (money = price allowed). Money −price, book cost +price, owned (current book
        /// and pages kept). Also on the day-13 eve at the bookshelf.
        /// </summary>
        public CommandResult BuyBook(string bookId)
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (!BookVisible || _mode == WorkshopMode.Boss) return Rejected(RejectReason.WrongMode);
            if (!BookIds.IsShelfBook(bookId)) return Rejected(RejectReason.UnknownBook);
            if (_run.Owns(bookId)) return Rejected(RejectReason.AlreadyOwned);
            int price = BookCatalog.Find(bookId).Price;
            if (_run.Money < price) return Rejected(RejectReason.NotEnoughMoney);

            _run.Money -= price;
            _run.TotalBookCost += price;
            _run.Owned[RunData.BookIndex(bookId)] = true;
            return Accepted();
        }

        /// <summary>[shim T5→T11] = <see cref="BuyBook"/>(BookCatalog.BookOf(modelId)) (unknown model → UnknownBook).</summary>
        [Obsolete("v3 shim — T11에서 삭제: BuyBook(string)")]
        public CommandResult BuyPage(string modelId) => BuyBook(BookCatalog.BookOf(modelId));

        /// <summary>RunEnded → WrongMode(≠Counter). Walking.</summary>
        public CommandResult CloseCounter()
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (_mode != WorkshopMode.Counter) return Rejected(RejectReason.WrongMode);
            _mode = WorkshopMode.Walking;
            return Accepted();
        }

        /// <summary>
        /// RunEnded → WrongMode(≠SleepConfirm). No: Walking. Yes: the night settlement (R-016 via <see cref="NightRules.Settle"/>):
        /// sales (money, total sales, sales counts, display cleared) → quota (paid: count, total, QuotaPaid beat) → end (QuotaFailed,
        /// Bankrupt) or the next morning (day 13 after night 12 with 0 sheets; otherwise 6 sheets, the DayMorning beat and the
        /// chapter snapshot on days 4, 7, 10, 13).
        /// </summary>
        public CommandResult Sleep(bool yes)
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (_mode != WorkshopMode.SleepConfirm) return Rejected(RejectReason.WrongMode);
            if (!yes)
            {
                _mode = WorkshopMode.Walking;
                return Accepted();
            }

            int settledDay = _run.Day;
            var items = new List<SaleItem>(_display.Count);
            foreach (var p in _display) items.Add(ToSaleItem(p.ModelId, p.Grade));
            var o = NightRules.Settle(settledDay, _run.Money, items, BookCatalog.PopularBookId(settledDay));

            var lines = new List<SaleLine>(o.Sales.Count);
            foreach (var s in o.Sales)
            {
                lines.Add(new SaleLine(s.ModelId, s.BookId, s.Grade, s.Popular, s.CopyIndex, s.Price));
                _run.Sales = _run.Sales.Increment(s.ModelId);
            }
            _run.Money = o.MoneyAfter;
            _run.TotalSales += o.Total;
            _display.Clear();

            var beats = new List<string>();
            if (o.Quota.Status == QuotaStatus.Paid)
            {
                _run.QuotasPaidCount++;
                _run.QuotasPaidTotal += o.Quota.Quota.Amount;
                Fire(beats, StoryTriggerKind.QuotaPaid, o.Quota.Quota.Number, null);
            }

            _run.Day = o.NextDay;
            if (o.EndReason != RunEndReason.None)
            {
                if (o.EndReason == RunEndReason.Bankrupt) _run.SheetsLeft = RuleConstants.DailySheets;
                End(o.EndReason);
            }
            else
            {
                _run.SheetsLeft = o.NextDay == RuleConstants.BossDay ? 0 : RuleConstants.DailySheets;
                _mode = WorkshopMode.Walking;
                if (o.NextDay != RuleConstants.BossDay) Fire(beats, StoryTriggerKind.DayMorning, o.NextDay, null);
                if (RunCalendar.IsSnapshotMorning(o.NextDay)) TakeChapterSnapshot();
            }

            string nextPopular = o.EndReason == RunEndReason.None && o.NextDay <= RuleConstants.WorkDays
                ? BookCatalog.PopularBookId(o.NextDay)
                : null;
            var settlement = new SettlementResult(settledDay, lines, o.Total, o.Quota, o.MoneyAfter, o.EndReason, o.NextDay, nextPopular);
            return Accepted(settlement: settlement, beats: beats);
        }

        // =====================================================================================================
        // Boss night (T6)
        // =====================================================================================================

        /// <summary>
        /// [T6] R-026: RunEnded → WrongMode(≠Counter, or day ≠ 13) → AlreadyOwned(oil owned, at most 1) → NotEnoughMoney(money &lt; 100;
        /// money = 100 allowed). Money −100, oil cost +100, lamp oil owned (+2 boss sheets at StartBoss). The boss-eve snapshot was
        /// taken before, so RestoreChapter undoes the purchase.
        /// </summary>
        public CommandResult BuyLampOil()
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (_mode != WorkshopMode.Counter || _run.Day != RuleConstants.BossDay) return Rejected(RejectReason.WrongMode);
            if (_run.LampOil) return Rejected(RejectReason.AlreadyOwned);
            if (_run.Money < RuleConstants.LampOilPrice) return Rejected(RejectReason.NotEnoughMoney);

            _run.Money -= RuleConstants.LampOilPrice;
            _run.TotalOilCost += RuleConstants.LampOilPrice;
            _run.LampOil = true;
            return Accepted();
        }

        /// <summary>
        /// [T6] R-025: RunEnded → WrongMode(≠Walking, or day ≠ 13, or the boss already started). Boss mode (book closed), boss =
        /// <see cref="BossRules.Start"/>(sales, lamp oil), fires S9 (BossIntro).
        /// </summary>
        public CommandResult StartBoss()
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (_mode != WorkshopMode.Walking || _run.Day != RuleConstants.BossDay || _boss != null)
                return Rejected(RejectReason.WrongMode);

            _mode = WorkshopMode.Boss;
            _bookOpen = false;
            _boss = BossRules.Start(_run.Sales, _run.LampOil);
            var beats = new List<string>();
            Fire(beats, StoryTriggerKind.BossIntro, 0, null);
            return Accepted(beats: beats);
        }

        // =====================================================================================================
        // Sheet
        // =====================================================================================================

        /// <summary>
        /// RunEnded → WrongMode(not Seated / Boss) → SheetOnTable → NoSheetsLeft (Seated: sheets left 0; Boss: boss sheets 0) →
        /// NotEnoughMoney (Seated, paid sheet and money &lt; 2).
        /// Seated: the run's first sheet is free and is the tutorial sheet; others cost 2; sheets left −1.
        /// Boss: free, <see cref="BossRules.TakeSheet"/>; never the tutorial sheet and the free sheet is not used (A3-6).
        /// </summary>
        public CommandResult TakeSheet()
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (!AtTable) return Rejected(RejectReason.WrongMode);
            if (_session != null) return Rejected(RejectReason.SheetOnTable);
            if (_mode == WorkshopMode.Boss)
            {
                if (_boss.SheetsLeft <= 0) return Rejected(RejectReason.NoSheetsLeft);
                _boss = BossRules.TakeSheet(_boss);
                _session = new FoldSession();
                _sheetIsTutorial = false;
                _guideSkipped = false;
                _guideScores = new List<StepScore>();
                return Accepted();
            }
            if (_run.SheetsLeft <= 0) return Rejected(RejectReason.NoSheetsLeft);
            bool free = _run.FreeSheetAvailable;
            if (!free && _run.Money < RuleConstants.PaperCost) return Rejected(RejectReason.NotEnoughMoney);

            if (!free)
            {
                _run.Money -= RuleConstants.PaperCost;
                _run.TotalPaperCost += RuleConstants.PaperCost;
            }
            _run.FreeSheetAvailable = false;
            _run.SheetsLeft--;
            _session = new FoldSession();
            _sheetIsTutorial = free;
            _guideSkipped = false;
            _guideScores = new List<StepScore>();
            return Accepted();
        }

        /// <summary>
        /// RunEnded → WrongMode(not Seated / Boss) → NoSheet → InvalidFold (layers &lt; 0, non-finite coordinates, or engine FoldError).
        /// Applies the fold as given (no magnet). Records a guide step score when the guide was visible.
        /// </summary>
        public CommandResult Fold(Vec2 grab, Vec2 drop, bool mountain, int layers)
        {
            return FoldOrCrease(FoldStepKind.Fold, grab, drop, mountain, layers);
        }

        /// <summary>Same checks as <see cref="Fold"/>; leaves crease marks only.</summary>
        public CommandResult Crease(Vec2 grab, Vec2 drop, int layers)
        {
            return FoldOrCrease(FoldStepKind.Crease, grab, drop, false, layers);
        }

        /// <summary>RunEnded → WrongMode → NoSheet. Turns the sheet over (no guide score).</summary>
        public CommandResult Flip()
        {
            var r = CheckSheetCommand();
            if (r != null) return r;
            _session.Flip();
            return Accepted();
        }

        /// <summary>RunEnded → WrongMode → NoSheet → NothingToUndo. Cancels the last Fold/Crease/Flip; guide scores follow the action count.</summary>
        public CommandResult Undo()
        {
            var r = CheckSheetCommand();
            if (r != null) return r;
            if (!_session.CanUndo) return Rejected(RejectReason.NothingToUndo);
            _session.Undo();
            int keep = _session.ActionCount;
            if (_guideScores.Count > keep) _guideScores.RemoveRange(keep, _guideScores.Count - keep);
            return Accepted();
        }

        /// <summary>RunEnded → WrongMode → NoSheet → NothingToUndo. Back to the flat sheet; guide scores cleared.</summary>
        public CommandResult Unfold()
        {
            var r = CheckSheetCommand();
            if (r != null) return r;
            if (!_session.CanUndo) return Rejected(RejectReason.NothingToUndo);
            _session.Unfold();
            _guideScores.Clear();
            return Accepted();
        }

        /// <summary>
        /// RunEnded → WrongMode → NoSheet → NoFolds(FoldCount 0). Recognises the sheet against the models of the owned books
        /// (R-011~R-013, A3-11): a piece goes to the end of the display with its price tag fixed now (NightRules.Price, A3-7) and its
        /// completion count +1; crumpled paper is a failure. The sheet leaves the table; finishing the tutorial sheet ends the tutorial.
        /// Boss mode: see <see cref="BossFinish"/>.
        /// </summary>
        public CommandResult Finish()
        {
            var r = CheckSheetCommand();
            if (r != null) return r;
            if (_session.FoldCount == 0) return Rejected(RejectReason.NoFolds);
            if (_mode == WorkshopMode.Boss) return BossFinish();

            var state = _session.State;
            var recognition = Recognizer.Recognize(state, BookCatalog.ModelIdsOf(_run.OwnedIds()), ModelCatalog.Recognition);
            if (recognition.IsPiece)
            {
                var items = new List<SaleItem>(_display.Count + 1);
                foreach (var p in _display) items.Add(ToSaleItem(p.ModelId, p.Grade));
                items.Add(ToSaleItem(recognition.ModelId, recognition.Grade));
                var priced = NightRules.Price(items, BookCatalog.PopularBookId(_run.Day));
                var tag = priced[priced.Count - 1];
                _display.Add(new DisplayedPiece(recognition.ModelId, tag.BookId, recognition.Grade, recognition.Score, recognition.Percent,
                    state, tag.CopyIndex, tag.Popular, tag.Price));
                _run.Completions = _run.Completions.Increment(recognition.ModelId, recognition.Grade);
            }
            else
            {
                _run.Failures++;
            }
            RemoveSheet();
            return Accepted(recognition: recognition);
        }

        /// <summary>
        /// RunEnded → WrongMode → NoSheet. Failure +1, the sheet leaves the table (ends the tutorial if it was the tutorial sheet).
        /// Boss mode: <see cref="BossRules.Discard"/> (only the sheet is lost, no failure), then BossLost when the boss lost.
        /// </summary>
        public CommandResult Discard()
        {
            var r = CheckSheetCommand();
            if (r != null) return r;
            if (_mode == WorkshopMode.Boss)
            {
                var turn = BossRules.Discard(_boss);
                _boss = turn.State;
                RemoveSheet();
                if (_boss.Lost) End(RunEndReason.BossLost);
                return Accepted();
            }
            _run.Failures++;
            RemoveSheet();
            return Accepted();
        }

        /// <summary>RunEnded → WrongMode(≠Seated) → NoGuide (guide not visible, no sheet included — A2-10). Hides this sheet's guide for good.</summary>
        public CommandResult SkipGuide()
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (_mode != WorkshopMode.Seated) return Rejected(RejectReason.WrongMode);
            if (CurrentGuide() == null) return Rejected(RejectReason.NoGuide);
            _guideSkipped = true;
            return Accepted();
        }

        // =====================================================================================================
        // internals
        // =====================================================================================================

        private bool IsEnded => _endReason != RunEndReason.None;

        /// <summary>At the work table: Seated, or the boss night (same folding view, R-025).</summary>
        private bool AtTable => _mode == WorkshopMode.Seated || _mode == WorkshopMode.Boss;

        private bool BookVisible => _mode == WorkshopMode.Bookshelf || (AtTable && _bookOpen);

        /// <summary>C-350 "보스 2단계 ∧ 보스 진행 중".</summary>
        private bool BossPagesReadable =>
            _mode == WorkshopMode.Boss && _boss != null && _boss.Phase == BossPhase.Dragon && !_boss.IsOver;

        /// <summary>C-350 "읽을 수 있는 책": an owned book, or BOSS while <see cref="BossPagesReadable"/>.</summary>
        private bool Readable(string bookId) =>
            _run.Owns(bookId) || (string.Equals(bookId, BookIds.Boss, StringComparison.Ordinal) && BossPagesReadable);

        private List<string> StartNewRun()
        {
            ResetScene();
            _run = RunData.Start();
            var beats = new List<string>();
            Fire(beats, StoryTriggerKind.DayMorning, 1, null);
            TakeChapterSnapshot();
            _retryCount = 0;
            return beats;
        }

        /// <summary>Scene state of a snapshot morning (D-320): walking, book closed, no sheet, empty display, not ended.</summary>
        private void ResetScene()
        {
            _mode = WorkshopMode.Walking;
            _bookOpen = false;
            _display = new List<DisplayedPiece>();
            _boss = null;
            _endReason = RunEndReason.None;
            _endingId = null;
            _epilogue = false;
            _session = null;
            _sheetIsTutorial = false;
            _guideSkipped = false;
            _guideScores = new List<StepScore>();
        }

        private void TakeChapterSnapshot()
        {
            _lastSnapshot = _run.Clone();
            _lastSnapshotChapter = RunCalendar.ChapterOf(_run.Day);
        }

        private void End(RunEndReason reason)
        {
            _endReason = reason;
            _mode = WorkshopMode.Ended;
            _bookOpen = false;
            var ending = EndingRules.Evaluate(reason, _run.Money, _run.OwnedCount, _boss?.DragonGrade ?? Grade.None, _boss?.LampsLost ?? 0);
            _endingId = ending.EndingId;
            _epilogue = ending.Epilogue;
        }

        /// <summary>Fires the beats of the trigger that are not in the story log yet: appends them to the log and to <paramref name="beats"/>.</summary>
        private void Fire(List<string> beats, StoryTriggerKind trigger, int number, string bookId)
        {
            foreach (var id in StoryCatalog.Fire(trigger, number, bookId, _run.StoryLog))
            {
                _run.StoryLog.Add(id);
                beats.Add(id);
            }
        }

        /// <summary>BookFirstOpen of the current book (S4 for B3, R-024).</summary>
        private List<string> FireBookOpen()
        {
            var beats = new List<string>();
            Fire(beats, StoryTriggerKind.BookFirstOpen, 0, _run.CurrentBookId);
            return beats;
        }

        private static SaleItem ToSaleItem(string modelId, Grade grade)
        {
            var m = ModelCatalog.Find(modelId);
            return new SaleItem(m.Id, m.BookId, m.BasePrice, grade);
        }

        /// <summary>
        /// C-350 "보스": candidates = models of the owned books (phase 1) or owned books + BOSS (phase 2, A3-11);
        /// turn = <see cref="BossRules.Finish"/>. Entering phase 2 fires S10, a win fires S11 and ends the run (BossWon), a loss ends it
        /// (BossLost). Display, completions, sales and failures do not change (R-025).
        /// </summary>
        private CommandResult BossFinish()
        {
            var books = _run.OwnedIds();
            if (_boss.Phase == BossPhase.Dragon) books.Add(BookIds.Boss);
            var recognition = Recognizer.Recognize(_session.State, BookCatalog.ModelIdsOf(books), ModelCatalog.Recognition);
            var turn = BossRules.Finish(_boss, recognition);
            _boss = turn.State;
            RemoveSheet();
            var beats = new List<string>();
            if (turn.EnteredDragonPhase) Fire(beats, StoryTriggerKind.BossPhase2, 0, null);
            if (turn.Kind == BossTurnKind.Won)
            {
                Fire(beats, StoryTriggerKind.BossWin, 0, null);
                End(RunEndReason.BossWon);
            }
            else if (_boss.Lost)
            {
                End(RunEndReason.BossLost);
            }
            return Accepted(recognition: recognition, beats: beats);
        }

        /// <summary>Common prefix RunEnded → WrongMode(not Seated / Boss) → NoSheet; null when all pass.</summary>
        private CommandResult CheckSheetCommand()
        {
            if (IsEnded) return Rejected(RejectReason.RunEnded);
            if (!AtTable) return Rejected(RejectReason.WrongMode);
            if (_session == null) return Rejected(RejectReason.NoSheet);
            return null;
        }

        private CommandResult FoldOrCrease(FoldStepKind kind, Vec2 grab, Vec2 drop, bool mountain, int layers)
        {
            var r = CheckSheetCommand();
            if (r != null) return r;
            if (layers < 0) return Rejected(RejectReason.InvalidFold, FoldError.InvalidLayers);
            // Assumption (not in the engine contract): NaN/∞ input cannot come from the pointer; reject it instead of
            // letting it reach the engine. Reported as NothingToFold.
            if (!IsFinite(grab) || !IsFinite(drop)) return Rejected(RejectReason.InvalidFold, FoldError.NothingToFold);

            var guide = CurrentGuide();   // the guide shown while the player made this action
            var plan = kind == FoldStepKind.Fold
                ? _session.Fold(grab, drop, mountain, layers)
                : _session.Crease(grab, drop, layers);
            if (!plan.Valid) return Rejected(RejectReason.InvalidFold, plan.Error);   // session unchanged

            StepScore score = null;
            if (guide != null)
            {
                score = StepScoring.Evaluate(guide, kind, grab, drop);
                _guideScores.Add(score);
            }
            return Accepted(plan: plan, guideScore: score);
        }

        private static bool IsFinite(Vec2 v) => !double.IsNaN(v.X) && !double.IsInfinity(v.X) && !double.IsNaN(v.Y) && !double.IsInfinity(v.Y);

        /// <summary>C-150 "가이드 보임": tutorial sheet ∧ not skipped ∧ ActionCount &lt; 6 → PlaneGuide.Steps[ActionCount]; else null.</summary>
        private GuideStep CurrentGuide()
        {
            if (_session == null || !_sheetIsTutorial || _guideSkipped) return null;
            int a = _session.ActionCount;
            return a < PlaneGuide.StepCount ? PlaneGuide.Steps[a] : null;
        }

        private void RemoveSheet()
        {
            if (_sheetIsTutorial) _run.TutorialFinished = true;
            _session = null;
            _sheetIsTutorial = false;
            _guideSkipped = false;
            _guideScores = new List<StepScore>();
        }

        private CommandResult Rejected(RejectReason reason, FoldError foldError = FoldError.None) =>
            CommandResult.Reject(reason, foldError);

        private CommandResult Accepted(FoldPlan plan = null, RecognitionResult recognition = null, StepScore guideScore = null,
            SettlementResult settlement = null, List<string> beats = null)
        {
            Snapshot = BuildSnapshot();
            return CommandResult.Accept(plan, recognition, guideScore, settlement, beats);
        }

        private GameSnapshot BuildSnapshot()
        {
            SheetSnapshot sheet = null;
            if (_session != null)
            {
                sheet = new SheetSnapshot(_session.State, _session.FoldCount, _session.CreaseCount, _session.CanUndo,
                    _sheetIsTutorial, CurrentGuide(), _guideScores);
            }
            return new GameSnapshot(_run, _mode, _bookOpen, sheet, _display, _retryCount, _lastSnapshotChapter, _endReason, _endingId,
                _epilogue, _boss);
        }
    }
}
