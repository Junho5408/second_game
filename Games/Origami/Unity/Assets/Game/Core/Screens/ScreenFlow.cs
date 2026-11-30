using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Recognition;
using Origami.Core.Story;
using Origami.Core.Texts;

namespace Origami.Core.Screens
{
    /// <summary>
    /// Screen flow of the workshop (C-171, C-371 v3): owns the only <see cref="OrigamiGame"/>, the overlays (pause, new-run confirm,
    /// settlement, result, story, letters), the story overlay queue (A3-5, A3-16), the key → command table (one key per frame, F-003),
    /// the latest toast message, the latest sheet change and the one-time hints of F-013. Keys and on-screen buttons call the same
    /// methods. Deterministic, no clock (R-001).
    /// </summary>
    /// <remarks>
    /// Decisions where C-171 is open (ORIGAMI-011):
    /// <list type="bullet">
    /// <item>A game command while an overlay is open returns <c>WrongMode</c> without calling Core (A2-11); that rejection has no text,
    /// so the message does not change.</item>
    /// <item><see cref="ConfirmNewRun"/> also acts when the run has ended without an overlay (the "Mode Ended" row of the key table).</item>
    /// <item><see cref="ToggleBook"/> = <see cref="CloseBook"/> while the book is visible (seated + open, or bookshelf), else <c>OpenBook(null)</c>.</item>
    /// <item>Story overlays: the Overlay-kind beats of every accepted command are queued; the queue is shown when no other overlay is
    /// open (after <see cref="AcknowledgeSettlement"/> for a settlement). <see cref="RestoreChapter"/> clears it (ORIGAMI-046).</item>
    /// <item><see cref="TurnPageBy"/> = <c>TurnPage(BookPage + delta)</c>, the sum clamped to the int range (no overflow).</item>
    /// <item>A new run keeps the last message (its serial does not change) and clears the post-tutorial hint.</item>
    /// <item>[T6] Boss night: walking E on the day-13 table = <see cref="StartBoss"/>; the boss mode keys are the seated folding keys
    /// without SkipGuide / StandUp, Esc = pause (A3-18). A dragon ★1 Finish shows the Info message
    /// <see cref="GameTexts.DragonTooWeak"/> instead of the recognition line. When an accepted command ends the run and no
    /// overlay is left to show (BossLost without a story beat), the Result overlay opens at once (the settlement and story overlays
    /// still come first, A3-16).</item>
    /// </list>
    /// </remarks>
    public sealed class ScreenFlow
    {
        private static readonly IReadOnlyList<string> NoIds = new ReadOnlyCollection<string>(new string[0]);

        private readonly OrigamiGame _game = new OrigamiGame();
        private readonly List<string> _storyQueue = new List<string>();
        private int _messageSerial;
        private int _changeSerial;
        private bool _postTutorialHint;
        private bool _bossEveTableUsed;

        /// <summary>New run (= <c>NewRun</c> state) with the S1 story overlay open (A3-16).</summary>
        public ScreenFlow()
        {
            QueueBeats(_game.NewRun());
            ShowNextStory();
        }

        /// <summary>The game's immutable snapshot (new object only when a command is accepted).</summary>
        public GameSnapshot Snapshot => _game.Snapshot;

        public Overlay Overlay { get; private set; }

        /// <summary>The settlement on screen while <see cref="Overlay"/> is Settlement; otherwise null.</summary>
        public SettlementResult PendingSettlement { get; private set; }

        /// <summary>[T5] The story beat on screen while <see cref="Overlay"/> is Story; otherwise null.</summary>
        public string CurrentBeatId { get; private set; }

        /// <summary>[T5] Overlay-kind beats waiting after <see cref="CurrentBeatId"/> (or after the settlement), in firing order.</summary>
        public IReadOnlyList<string> PendingBeatIds => new ReadOnlyCollection<string>(_storyQueue.ToArray());

        /// <summary>[T5] Re-readable beats of the story log (S1·S3·S5·S7·S8), in firing order — the door's letter list (F-015).</summary>
        public IReadOnlyList<string> LetterIds
        {
            get
            {
                var ids = new List<string>();
                foreach (var id in Snapshot.StoryLog)
                {
                    var beat = StoryCatalog.Find(id);
                    if (beat != null && beat.Rereadable) ids.Add(id);
                }
                return new ReadOnlyCollection<string>(ids);
            }
        }

        /// <summary>[T5] The letter picked in the Letters overlay; null when none (or the overlay is closed).</summary>
        public string SelectedLetterId { get; private set; }

        /// <summary>Latest message; a larger Serial means a new message.</summary>
        public FlowMessage Message { get; private set; }

        /// <summary>Latest change of the sheet on the table; a larger Serial means a new change.</summary>
        public SheetChange LastSheetChange { get; private set; }

        /// <summary>F-013 walk hint: walking and no accepted <c>Interact(table)</c> in this run yet.</summary>
        public bool WalkHintVisible => Snapshot.Mode == WorkshopMode.Walking && !Snapshot.HasSat;

        /// <summary>F-013 "Space: 종이 꺼내기": seated, no sheet, the run's first sheet not taken yet.</summary>
        public bool TakeSheetHintVisible => Snapshot.Mode == WorkshopMode.Seated && Snapshot.Sheet == null && Snapshot.FreeSheetAvailable;

        /// <summary>
        /// F-013 one-time hint: from the accepted Finish/Discard of the tutorial sheet until the next accepted TakeSheet, OpenBook
        /// (also through ToggleBook) or Interact(bookshelf), or a new run.
        /// </summary>
        public bool PostTutorialHintVisible => _postTutorialHint;

        /// <summary>
        /// [T6] F-013 "테이블에서 E: 마지막 밤" (<see cref="GameTexts.BossEveHint"/>): walking on day 13 before the boss, until the first
        /// table E (<see cref="StartBoss"/> through the flow) of this morning. A restored boss eve or a new run shows it again.
        /// </summary>
        public bool BossEveHintVisible =>
            Snapshot.Day == RuleConstants.BossDay && Snapshot.Mode == WorkshopMode.Walking && Snapshot.Boss == null && !_bossEveTableUsed;

        // =====================================================================================================
        // keys (C-171 table)
        // =====================================================================================================

        private static readonly GameKeys[] Priority =
        {
            GameKeys.Escape, GameKeys.Enter, GameKeys.Interact, GameKeys.TakeSheet, GameKeys.Discard, GameKeys.Undo, GameKeys.Unfold,
            GameKeys.Flip, GameKeys.Book, GameKeys.SkipGuide, GameKeys.StandUp, GameKeys.PageLeft, GameKeys.PageRight,
        };

        /// <summary>
        /// Handles the highest-priority pressed key only (C-171 order). Returns true when the key meant something in the current
        /// situation (a rejected command also counts); false when no key is pressed or that key has no meaning here.
        /// </summary>
        /// <param name="keys">Keys pressed this frame.</param>
        /// <param name="interactCandidate">Nearest interaction target while walking (R-004), null when none.</param>
        public bool ProcessKeys(GameKeys keys, string interactCandidate)
        {
            var key = GameKeys.None;
            foreach (var k in Priority)
            {
                if ((keys & k) != 0)
                {
                    key = k;
                    break;
                }
            }
            if (key == GameKeys.None) return false;

            switch (Overlay)
            {
                case Overlay.Story:
                    if (key != GameKeys.Escape && key != GameKeys.Interact) return false;
                    AcknowledgeStory();
                    return true;
                case Overlay.Letters:
                    if (key != GameKeys.Escape && key != GameKeys.Interact) return false;
                    CloseLetters();
                    return true;
                case Overlay.Settlement:
                    if (key != GameKeys.Enter) return false;
                    AcknowledgeSettlement();
                    return true;
                case Overlay.Result:
                    if (key != GameKeys.Enter) return false;
                    ResultEnter();
                    return true;
                case Overlay.PauseMenu:
                    if (key == GameKeys.Escape) ClosePause();
                    else if (key == GameKeys.Enter) RequestNewRun();
                    else return false;
                    return true;
                case Overlay.ConfirmNewRun:
                    if (key == GameKeys.Escape) ClosePause();
                    else if (key == GameKeys.Enter) ConfirmNewRun();
                    else return false;
                    return true;
            }

            var s = Snapshot;
            switch (s.Mode)
            {
                case WorkshopMode.Ended:
                    if (key != GameKeys.Enter) return false;
                    ResultEnter();
                    return true;
                case WorkshopMode.Walking:
                    if (key == GameKeys.Escape)
                    {
                        OpenPause();
                        return true;
                    }
                    if (key == GameKeys.Interact && interactCandidate != null)
                    {
                        // The door is a ScreenFlow target (letters, F-015); the day-13 table starts the boss night (R-025).
                        if (string.Equals(interactCandidate, InteractTargets.Door, StringComparison.Ordinal)) OpenLetters();
                        else if (string.Equals(interactCandidate, InteractTargets.Table, StringComparison.Ordinal) &&
                                 s.Day == RuleConstants.BossDay) StartBoss();
                        else Interact(interactCandidate);
                        return true;
                    }
                    return false;
                case WorkshopMode.Seated:
                    switch (key)
                    {
                        case GameKeys.Enter: Finish(); return true;
                        case GameKeys.TakeSheet: TakeSheet(); return true;
                        case GameKeys.Discard: Discard(); return true;
                        case GameKeys.Undo: Undo(); return true;
                        case GameKeys.Unfold: Unfold(); return true;
                        case GameKeys.Flip: Flip(); return true;
                        case GameKeys.Book: ToggleBook(); return true;
                        case GameKeys.SkipGuide: SkipGuide(); return true;
                        case GameKeys.StandUp: StandUp(); return true;
                        case GameKeys.PageLeft:
                        case GameKeys.PageRight:
                            if (!s.BookOpen) return false;
                            TurnPageBy(key == GameKeys.PageLeft ? -2 : 2);
                            return true;
                        default: return false;
                    }
                case WorkshopMode.Boss:
                    switch (key)
                    {
                        case GameKeys.Escape: OpenPause(); return true;
                        case GameKeys.Enter: Finish(); return true;
                        case GameKeys.TakeSheet: TakeSheet(); return true;
                        case GameKeys.Discard: Discard(); return true;
                        case GameKeys.Undo: Undo(); return true;
                        case GameKeys.Unfold: Unfold(); return true;
                        case GameKeys.Flip: Flip(); return true;
                        case GameKeys.Book: ToggleBook(); return true;
                        case GameKeys.PageLeft:
                        case GameKeys.PageRight:
                            if (!s.BookOpen) return false;
                            TurnPageBy(key == GameKeys.PageLeft ? -2 : 2);
                            return true;
                        default: return false;   // Interact, SkipGuide, StandUp: no meaning in the boss night
                    }
                case WorkshopMode.Bookshelf:
                    switch (key)
                    {
                        case GameKeys.Escape:
                        case GameKeys.Interact:
                        case GameKeys.Book:
                            CloseBook();
                            return true;
                        case GameKeys.PageLeft: TurnPageBy(-2); return true;
                        case GameKeys.PageRight: TurnPageBy(2); return true;
                        default: return false;
                    }
                case WorkshopMode.Counter:
                    if (key != GameKeys.Escape && key != GameKeys.Interact) return false;
                    CloseCounter();
                    return true;
                case WorkshopMode.SleepConfirm:
                    if (key == GameKeys.Escape) Sleep(false);
                    else if (key == GameKeys.Enter) Sleep(true);
                    else return false;
                    return true;
                default:
                    return false;
            }
        }

        // =====================================================================================================
        // game commands (Core results unchanged; WrongMode without Core while an overlay is open)
        // =====================================================================================================

        public CommandResult Interact(string target)
        {
            if (Overlay != Overlay.None) return Blocked();
            var r = Track(_game.Interact(target));
            if (r.Accepted && Snapshot.Mode == WorkshopMode.Bookshelf) _postTutorialHint = false;
            return r;
        }

        public CommandResult StandUp() => Overlay != Overlay.None ? Blocked() : Track(_game.StandUp());

        /// <summary>CloseBook while the book is visible, otherwise OpenBook.</summary>
        public CommandResult ToggleBook()
        {
            if (Overlay != Overlay.None) return Blocked();
            return Snapshot.BookVisible ? CloseBook() : OpenBook(null);
        }

        /// <summary>[T5] <c>OrigamiGame.OpenBook(bookId)</c> (null = the current book); accepted → the post-tutorial hint ends.</summary>
        public CommandResult OpenBook(string bookId)
        {
            if (Overlay != Overlay.None) return Blocked();
            var r = Track(_game.OpenBook(bookId));
            if (r.Accepted) _postTutorialHint = false;
            return r;
        }

        /// <summary>[shim T5→T11] = <see cref="OpenBook(string)"/>(null).</summary>
        [Obsolete("v3 shim — T11에서 삭제: OpenBook(string)")]
        public CommandResult OpenBook() => OpenBook(null);

        public CommandResult CloseBook() => Overlay != Overlay.None ? Blocked() : Track(_game.CloseBook());

        public CommandResult TurnPage(int page) => Overlay != Overlay.None ? Blocked() : Track(_game.TurnPage(page));

        /// <summary>TurnPage(current page + delta); ←/→ use ∓2.</summary>
        public CommandResult TurnPageBy(int delta)
        {
            if (Overlay != Overlay.None) return Blocked();
            long target = (long)Snapshot.BookPage + delta;
            int page = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, target));
            return Track(_game.TurnPage(page));
        }

        /// <summary>[T5] <c>OrigamiGame.BuyBook(bookId)</c>.</summary>
        public CommandResult BuyBook(string bookId) => Overlay != Overlay.None ? Blocked() : Track(_game.BuyBook(bookId));

        /// <summary>[shim T5→T11] = <see cref="BuyBook"/>(BookCatalog.BookOf(modelId)) (unknown model → UnknownBook).</summary>
        [Obsolete("v3 shim — T11에서 삭제: BuyBook(string)")]
        public CommandResult BuyPage(string modelId) => BuyBook(BookCatalog.BookOf(modelId));

        public CommandResult CloseCounter() => Overlay != Overlay.None ? Blocked() : Track(_game.CloseCounter());

        /// <summary>Sleep(yes) accepted → Settlement overlay with <see cref="PendingSettlement"/>.</summary>
        public CommandResult Sleep(bool yes)
        {
            if (Overlay != Overlay.None) return Blocked();
            var r = _game.Sleep(yes);
            if (r.Accepted && r.Settlement != null)
            {
                PendingSettlement = r.Settlement;
                Overlay = Overlay.Settlement;
            }
            return Track(r);   // receipts wait in the queue until AcknowledgeSettlement (A3-16)
        }

        public CommandResult TakeSheet()
        {
            if (Overlay != Overlay.None) return Blocked();
            var r = SheetCommand(_game.TakeSheet, SheetChangeKind.Taken);
            if (r.Accepted) _postTutorialHint = false;
            return r;
        }

        public CommandResult Fold(Vec2 grab, Vec2 drop, bool mountain, int layers) =>
            Overlay != Overlay.None ? Blocked() : SheetCommand(() => _game.Fold(grab, drop, mountain, layers), SheetChangeKind.Folded);

        public CommandResult Crease(Vec2 grab, Vec2 drop, int layers) =>
            Overlay != Overlay.None ? Blocked() : SheetCommand(() => _game.Crease(grab, drop, layers), SheetChangeKind.Creased);

        public CommandResult Flip() => Overlay != Overlay.None ? Blocked() : SheetCommand(_game.Flip, SheetChangeKind.Flipped);

        public CommandResult Undo() => Overlay != Overlay.None ? Blocked() : SheetCommand(_game.Undo, SheetChangeKind.Undone);

        public CommandResult Unfold() => Overlay != Overlay.None ? Blocked() : SheetCommand(_game.Unfold, SheetChangeKind.Unfolded);

        /// <summary>Accepted → Recognition message (<see cref="GameTexts.RecognitionLine"/>), sheet Removed.</summary>
        public CommandResult Finish() => Overlay != Overlay.None ? Blocked() : RemoveSheet(_game.Finish);

        public CommandResult Discard() => Overlay != Overlay.None ? Blocked() : RemoveSheet(_game.Discard);

        public CommandResult SkipGuide() => Overlay != Overlay.None ? Blocked() : Track(_game.SkipGuide());

        /// <summary>
        /// [T6] <c>OrigamiGame.StartBoss</c> (walking E on the day-13 table); the S9 story overlay follows. Ends the boss-eve hint.
        /// </summary>
        public CommandResult StartBoss()
        {
            if (Overlay != Overlay.None) return Blocked();
            var r = _game.StartBoss();
            // only an accepted StartBoss is "table E done" (a Core rejection, e.g. WrongMode at the counter, keeps the hint)
            if (r.Accepted) _bossEveTableUsed = true;
            return Track(r);
        }

        /// <summary>[T6] <c>OrigamiGame.BuyLampOil</c> (the day-13 counter's oil button).</summary>
        public CommandResult BuyLampOil() => Overlay != Overlay.None ? Blocked() : Track(_game.BuyLampOil());

        /// <summary>
        /// [T5] R-023: only from the Result overlay (or an ended run without overlay) Core's RestoreChapter is called, otherwise
        /// WrongMode without Core. Accepted → no overlay, story queue cleared, sheet change Reset.
        /// </summary>
        public CommandResult RestoreChapter()
        {
            bool allowed = Overlay == Overlay.Result || (Overlay == Overlay.None && Snapshot.IsEnded);
            if (!allowed) return Blocked();
            var previous = Snapshot.Sheet?.State;
            var r = Track(_game.RestoreChapter());
            if (!r.Accepted) return r;
            Overlay = Overlay.None;
            PendingSettlement = null;
            CurrentBeatId = null;
            _storyQueue.Clear();
            _postTutorialHint = false;
            _bossEveTableUsed = false;
            LastSheetChange = new SheetChange(++_changeSerial, SheetChangeKind.Reset, null, previous);
            return r;
        }

        // =====================================================================================================
        // overlays
        // =====================================================================================================

        /// <summary>(Walking ∨ Boss) ∧ no overlay → PauseMenu (A3-18); otherwise nothing.</summary>
        public void OpenPause()
        {
            if (Overlay == Overlay.None && (Snapshot.Mode == WorkshopMode.Walking || Snapshot.Mode == WorkshopMode.Boss))
                Overlay = Overlay.PauseMenu;
        }

        /// <summary>PauseMenu / ConfirmNewRun → None; otherwise nothing.</summary>
        public void ClosePause()
        {
            if (Overlay == Overlay.PauseMenu || Overlay == Overlay.ConfirmNewRun) Overlay = Overlay.None;
        }

        /// <summary>PauseMenu → ConfirmNewRun; otherwise nothing.</summary>
        public void RequestNewRun()
        {
            if (Overlay == Overlay.PauseMenu) Overlay = Overlay.ConfirmNewRun;
        }

        /// <summary>
        /// ConfirmNewRun or Result (or an ended run without overlay) → NewRun, sheet change Reset, then the S1 story overlay;
        /// otherwise nothing.
        /// </summary>
        public void ConfirmNewRun()
        {
            bool allowed = Overlay == Overlay.ConfirmNewRun || Overlay == Overlay.Result || (Overlay == Overlay.None && Snapshot.IsEnded);
            if (!allowed) return;
            var previous = Snapshot.Sheet?.State;
            var r = _game.NewRun();
            Overlay = Overlay.None;
            PendingSettlement = null;
            CurrentBeatId = null;
            _storyQueue.Clear();
            _postTutorialHint = false;
            _bossEveTableUsed = false;
            LastSheetChange = new SheetChange(++_changeSerial, SheetChangeKind.Reset, null, previous);
            QueueBeats(r);
            ShowNextStory();
        }

        /// <summary>Settlement → the queued story overlays (receipts), then Result when the run ended, else None; otherwise nothing.</summary>
        public void AcknowledgeSettlement()
        {
            if (Overlay != Overlay.Settlement) return;
            PendingSettlement = null;
            Overlay = Overlay.None;
            if (!ShowNextStory()) Overlay = Snapshot.IsEnded ? Overlay.Result : Overlay.None;
        }

        /// <summary>[T5] Story → the next queued beat, or (run ended) Result, or None; otherwise nothing.</summary>
        public void AcknowledgeStory()
        {
            if (Overlay != Overlay.Story) return;
            CurrentBeatId = null;
            Overlay = Overlay.None;
            if (!ShowNextStory()) Overlay = Snapshot.IsEnded ? Overlay.Result : Overlay.None;
        }

        /// <summary>[T5] Walking ∧ no overlay → Letters (no letter selected); otherwise nothing. No Core command (R-004 door).</summary>
        public void OpenLetters()
        {
            if (Overlay != Overlay.None || Snapshot.Mode != WorkshopMode.Walking) return;
            SelectedLetterId = null;
            Overlay = Overlay.Letters;
        }

        /// <summary>[T5] In Letters, selects a beat of <see cref="LetterIds"/> (Ordinal); anything else is ignored.</summary>
        public void SelectLetter(string beatId)
        {
            if (Overlay != Overlay.Letters || beatId == null) return;
            foreach (var id in LetterIds)
                if (string.Equals(id, beatId, StringComparison.Ordinal)) SelectedLetterId = id;
        }

        /// <summary>[T5] Letters → None (selection cleared); otherwise nothing.</summary>
        public void CloseLetters()
        {
            if (Overlay != Overlay.Letters) return;
            SelectedLetterId = null;
            Overlay = Overlay.None;
        }

        // =====================================================================================================
        // internals
        // =====================================================================================================

        private static CommandResult Blocked() => CommandResult.Reject(RejectReason.WrongMode);

        /// <summary>
        /// Rejections with a text become a Reject message (wording of the current mode, C-370 [T6]); the Overlay-kind beats of an
        /// accepted command are queued and shown when no overlay is open; an accepted command that ended the run with nothing left to
        /// show opens the Result overlay.
        /// </summary>
        private CommandResult Track(CommandResult r)
        {
            if (!r.Accepted)
            {
                string text = GameTexts.RejectMessage(r.Reason, r.FoldError, Snapshot.Mode);
                if (text.Length > 0) Message = new FlowMessage(++_messageSerial, MessageKind.Reject, text);
                return r;
            }
            QueueBeats(r);
            if (Overlay == Overlay.None && !ShowNextStory() && Snapshot.IsEnded) Overlay = Overlay.Result;
            return r;
        }

        /// <summary>Result Enter (A3-17): RestoreChapter when the run can be restored, otherwise a new run.</summary>
        private void ResultEnter()
        {
            if (Snapshot.CanRestore) RestoreChapter();
            else ConfirmNewRun();
        }

        private void QueueBeats(CommandResult r)
        {
            foreach (var id in r.Beats)
            {
                var beat = StoryCatalog.Find(id);
                if (beat != null && beat.Kind == StoryBeatKind.Overlay) _storyQueue.Add(id);
            }
        }

        /// <summary>No overlay and a queued beat → Story overlay with that beat; returns whether a story is now shown.</summary>
        private bool ShowNextStory()
        {
            if (Overlay != Overlay.None || _storyQueue.Count == 0) return false;
            CurrentBeatId = _storyQueue[0];
            _storyQueue.RemoveAt(0);
            Overlay = Overlay.Story;
            return true;
        }

        private CommandResult SheetCommand(Func<CommandResult> command, SheetChangeKind kind)
        {
            var previous = Snapshot.Sheet?.State;
            var r = Track(command());
            if (r.Accepted) LastSheetChange = new SheetChange(++_changeSerial, kind, r.Plan, previous);
            return r;
        }

        private CommandResult RemoveSheet(Func<CommandResult> command)
        {
            bool tutorial = Snapshot.Sheet != null && Snapshot.Sheet.IsTutorial;
            bool boss = Snapshot.Mode == WorkshopMode.Boss;
            var r = SheetCommand(command, SheetChangeKind.Removed);
            if (!r.Accepted) return r;
            var rec = r.Recognition;
            // The dragon is a candidate only in boss phase 2, so a dragon ★1 in boss mode is the "아직 모자라" turn (R-025).
            if (rec != null && boss && rec.Grade == Grade.Star1 && string.Equals(rec.ModelId, ModelIds.Dragon, StringComparison.Ordinal))
                Message = new FlowMessage(++_messageSerial, MessageKind.Info, GameTexts.DragonTooWeak);
            else if (rec != null)
                Message = new FlowMessage(++_messageSerial, MessageKind.Recognition, GameTexts.RecognitionLine(rec));
            if (tutorial) _postTutorialHint = true;
            return r;
        }
    }
}
