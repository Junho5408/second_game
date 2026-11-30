using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Run;
using Origami.Core.Screens;
using Origami.Core.Texts;
using Origami.Runtime.Book;
using Origami.Runtime.Folding;
using Origami.Runtime.Gameplay;
using Origami.Runtime.Systems;
using Origami.Runtime.UI;
using Origami.Runtime.World;
using Origami.Tests.PlayMode.Workshop;
using UnityEngine;

namespace Origami.Tests.PlayMode.WorldTests
{
    /// <summary>
    /// World UI in the integrated app (C-394, C-395 v3, CONTENT §6.7): F-013 AC-03 (walking HUD = money only; 13-cell calendar with
    /// the quota circles, amounts and paid X; 6-sheet stack; viewport positions), F-007 AC-08 (desk book in view, click = B, paper grab
    /// first, cover = current book colour), F-010 AC-07 (price tags = <c>DisplayedPiece.Price</c>, popular, saturation fade),
    /// F-011 AC-08 (chalkboard = popular book icon 1–12, empty on 13), the shelf spines (C-395), the calendar shot row (C-198).
    /// Driven by ProcessFrame with dt 0.02; camera aspect 16:9. Calendar/board states of later days come from
    /// <c>new OrigamiGame(new RunSetup(…))</c> snapshots (C-360, PlayMode tests only) shown on a stand-alone <see cref="WorldProps"/>.
    /// </summary>
    public class WorldPropsTests
    {
        private static readonly string[] Forbidden = { "일차", "남은 종이", "인기", "할당량" };
        private static readonly Color32 RedInk = new Color32(0x66, 0x17, 0x10, 255);
        private static readonly Color32 PaperColour = new Color32(0xE9, 0xE2, 0xD0, 255);

        private WorkshopRig _rig;
        private readonly List<GameObject> _spawned = new List<GameObject>();

        [SetUp]
        public void SetUp() => _rig = new WorkshopRig();

        [TearDown]
        public void TearDown()
        {
            _rig.Destroy();
            _rig = null;
            foreach (var go in _spawned)
                if (go != null) Object.Destroy(go);
            _spawned.Clear();
        }

        private WorldProps W => _rig.World();

        /// <summary>A stand-alone prop set (no flow, no table) for snapshots of any day.</summary>
        private WorldProps Loose()
        {
            var go = new GameObject("LooseWorldProps");
            _spawned.Add(go);
            return go.AddComponent<WorldProps>();
        }

        private static GameSnapshot Day(int day, int money = 50, params string[] books)
        {
            var owned = new List<string> { BookIds.B1 };
            owned.AddRange(books);
            return new OrigamiGame(new RunSetup(day, money, owned)).Snapshot;
        }

        /// <summary>The visible lines without the hints (walk hint, look hint, "E: …", one-time hints) and the toast.</summary>
        private List<string> HudOnly()
        {
            var hints = new HashSet<string>
            {
                GameTexts.WalkHint, WorkshopTexts.LookHint, GameTexts.TakeSheetHint, GameTexts.PostTutorialHint, _rig.Gui.Toast,
                GameTexts.InteractPrompt(_rig.App.InteractCandidate, _rig.Snap.Day),
            };
            return _rig.Gui.VisibleLines.Where(l => !hints.Contains(l) && !l.StartsWith("E: ")).ToList();
        }

        private void AssertNoInfoLines(string when)
        {
            foreach (var line in _rig.Gui.VisibleLines)
                foreach (var word in Forbidden)
                    StringAssert.DoesNotContain(word, line, when + ": HUD line '" + line + "'");
        }

        private static int RedPixels(Texture2D tex, Rect r, Color32 colour, int tolerance = 12)
        {
            int n = 0;
            for (int y = Mathf.CeilToInt(r.yMin); y < Mathf.FloorToInt(r.yMax); y++)
                for (int x = Mathf.CeilToInt(r.xMin); x < Mathf.FloorToInt(r.xMax); x++)
                    if (WorldRigSteps.Near(tex.GetPixel(x, y), colour, tolerance)) n++;
            return n;
        }

        /// <summary>
        /// The inner part of a quota amount box (below the past-day X strokes): where the paid X shows. It is kept clear of
        /// the cell's today frame (<see cref="CalendarView.TodayFrame"/> px from the cell edge + 1 px offset + 2 px anti-aliasing
        /// margin), so on a quota night the red frame of "today" is not counted as a paid X (BUG-051-2, F-013 AC-03).
        /// </summary>
        private static Rect PaidArea(int cell)
        {
            var a = CalendarView.AmountRect(cell);
            var r = CalendarView.CellRect(cell);
            float clear = CalendarView.TodayFrame + 3f;
            float x0 = Mathf.Max(a.xMin, r.xMin + clear), x1 = Mathf.Min(a.xMax, r.xMax - clear);
            float y0 = Mathf.Max(a.yMin + 4f, r.yMin + clear), y1 = a.yMin + 60f;
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        private static bool TodayFramed(Texture2D tex, int cell)
        {
            var r = CalendarView.CellRect(cell);
            return WorldRigSteps.Near(tex.GetPixel(Mathf.RoundToInt(r.xMin + 5f), Mathf.RoundToInt(r.center.y)), RedInk);
        }

        // ------------------------------------------------------------------ F-013 AC-03

        [Test]
        public void F013_AC03_WalkingHud_IsOnlyTheMoneyLine_NewRunAndAfterF011AC01()
        {
            _rig.Idle(0.1f);
            Assert.AreEqual("20", _rig.Gui.HudMoneyText);
            CollectionAssert.AreEqual(new[] { "20" }, HudOnly(), "new run: the money line + walk hints only");
            Assert.IsTrue(_rig.Shows(GameTexts.WalkHint));
            AssertNoInfoLines("new run walking");
            Assert.AreEqual(0, W.Calendar.CrossCount, "no X on a new run");
            Assert.AreEqual(1, W.Calendar.TodayCell);
            Assert.AreEqual(6, W.PaperStack.SheetCount);
            Assert.AreEqual("6", W.PaperStack.TagText);

            // F-011 AC-01: day 1 Sit, Ref(plane) × 6 → money 10 → Night → 42, day 2.
            _rig.Sit();
            for (int i = 0; i < 6; i++) _rig.Ref(ModelIds.Plane);
            Assert.AreEqual(10, _rig.Snap.Money);
            Assert.AreEqual("10", _rig.Gui.HudMoneyText, "seated HUD shows the money too");
            AssertNoInfoLines("seated");
            _rig.Night();
            _rig.Idle(0.04f);
            Assert.AreEqual(2, _rig.Snap.Day);
            Assert.AreEqual(42, _rig.Snap.Money);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual("42", _rig.Gui.HudMoneyText);
            CollectionAssert.AreEqual(new[] { "42" }, HudOnly(), "after F-011 AC-01: one HUD line");
            AssertNoInfoLines("day 2 walking");
            Assert.AreEqual(2, W.Calendar.ShownDay);
        }

        [Test]
        public void F013_AC03_SeatedHud_HasNoDaySheetsPopularQuotaLines_AndNoHudUnderAnOverlay()
        {
            _rig.SitAndSettle();
            AssertNoInfoLines("seated, no sheet");
            CollectionAssert.Contains(_rig.Gui.VisibleLines.ToList(), "20");
            _rig.Key(GameKeys.TakeSheet);
            _rig.Idle(0.02f);
            AssertNoInfoLines("seated, sheet");
            var hud = HudOnly();
            Assert.AreEqual("20", hud[0], "first HUD line is the money");
            Assert.IsTrue(hud.Contains("접은 횟수 0 · 자국 0"), "the seated fold/crease line stays");

            _rig.Stand();
            _rig.Flow.OpenPause();
            _rig.Idle(0.02f);
            Assert.AreEqual(Overlay.PauseMenu, _rig.Flow.Overlay);
            Assert.AreEqual("", _rig.Gui.HudMoneyText, "no HUD under an overlay");
            AssertNoInfoLines("pause");
        }

        [Test]
        public void F013_AC03_Calendar_NewRun_13Cells_FourQuotaCircles_AmountsAndCoins_NoX()
        {
            Assert.Less(Mathf.Abs(W.Calendar.Center.x - 3.95f), 0.05f + 1e-4f, "east wall (3.95 ± 0.05)");
            Assert.AreEqual(1.50f, W.Calendar.Center.y, 1e-4f);
            Assert.AreEqual(0.0f, W.Calendar.Center.z, 1e-4f);
            var cal = W.Calendar;
            Assert.AreEqual(13, CalendarView.CellCount, "13 cells (12 days + the boss night)");
            Assert.AreEqual(1, cal.ShownDay);
            Assert.AreEqual(0, cal.CrossCount);
            Assert.AreEqual(1, cal.TodayCell, "cell 1 framed red");
            Assert.AreEqual(0, cal.PaidQuotaCount, "no amount crossed out");
            CollectionAssert.AreEqual(new[] { 3, 6, 9, 12 }, cal.QuotaCells.ToArray(), "quota nights circled (RunCalendar)");
            CollectionAssert.AreEqual(new[] { "30", "100", "260", "610" }, cal.QuotaAmountTexts.ToArray(), "amounts (S2)");
            Assert.IsTrue(cal.HasMoon, "cell 13 is the moon");

            var tex = cal.Texture;
            Assert.IsTrue(TodayFramed(tex, 1), "today: thick red frame");
            for (int cell = 2; cell <= 13; cell++) Assert.IsFalse(TodayFramed(tex, cell), "cell " + cell + " not framed");
            for (int cell = 1; cell <= 12; cell++)
            {
                var c = CalendarView.CellRect(cell).center;
                Assert.IsTrue(WorldRigSteps.Near(tex.GetPixel(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y)), PaperColour),
                    "cell " + cell + ": no X on a new run");
            }
            foreach (int q in cal.QuotaCells)
            {
                var d = CalendarView.DateCentre(q);
                Color32 ring = tex.GetPixel(Mathf.RoundToInt(d.x + CalendarView.QuotaRingRadius), Mathf.RoundToInt(d.y));
                Assert.IsTrue(WorldRigSteps.Near(ring, RedInk, 30), $"cell {q}: red circle round the date ({ring})");
                var a = CalendarView.AmountRect(q);
                Assert.Greater(RedPixels(tex, a, WorldGlyphs.CoinGold, 20), 10, $"cell {q}: coin icon");
                Assert.Greater(RedPixels(tex, a, new Color32(0x2E, 0x17, 0x0A, 255), 20), 20, $"cell {q}: amount digits");
                Assert.AreEqual(0, RedPixels(tex, PaidArea(q), RedInk), $"cell {q}: not paid yet");
            }
            foreach (int plain in new[] { 1, 2, 4, 5 })
            {
                var d = CalendarView.DateCentre(plain);
                Color32 px = tex.GetPixel(Mathf.RoundToInt(d.x + CalendarView.QuotaRingRadius), Mathf.RoundToInt(d.y));
                Assert.IsFalse(WorldRigSteps.Near(px, RedInk, 30), "cell " + plain + ": no circle");
            }
            var moon = CalendarView.CellRect(13).center;
            Assert.IsTrue(WorldRigSteps.Near(tex.GetPixel(Mathf.RoundToInt(moon.x - 18f), Mathf.RoundToInt(moon.y + 20f)),
                new Color32(0x2E, 0x17, 0x0A, 255), 20), "cell 13: moon icon");
        }

        [Test]
        public void F013_AC03_Calendar_AfterF001AC08_Day4_ThreeX_Cell4Framed_Amount30CrossedOnly()
        {
            int draws = W.Calendar.DrawCount;
            _rig.Sit();
            for (int i = 0; i < 6; i++) _rig.Ref(ModelIds.Plane);
            _rig.Night();
            Assert.AreEqual(draws + 1, W.Calendar.DrawCount, "drawn once for the new day");
            _rig.Night();
            _rig.Night();   // 3rd night: quota (3, 30) paid → 4th morning (S3 receipt closed by the step)
            Assert.AreEqual(4, _rig.Snap.Day);
            Assert.AreEqual(12, _rig.Snap.Money, "F-001 AC-08");
            Assert.AreEqual(1, _rig.Snap.QuotasPaidCount);
            var cal = W.Calendar;
            Assert.AreEqual(4, cal.ShownDay, "changed in the frame the new day starts");
            Assert.AreEqual(3, cal.CrossCount);
            Assert.AreEqual(4, cal.TodayCell);
            Assert.AreEqual(1, cal.PaidQuotaCount);
            var tex = cal.Texture;
            for (int cell = 1; cell <= 3; cell++)
            {
                var c = CalendarView.CellRect(cell).center;
                Assert.IsTrue(WorldRigSteps.Near(tex.GetPixel(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y)), RedInk), "X in cell " + cell);
            }
            Assert.IsTrue(TodayFramed(tex, 4));
            Assert.IsFalse(TodayFramed(tex, 1));
            Assert.Greater(RedPixels(tex, PaidArea(3), RedInk), 20, "amount 30 crossed out");
            foreach (int q in new[] { 6, 9, 12 }) Assert.AreEqual(0, RedPixels(tex, PaidArea(q), RedInk), $"amount of {q} not crossed");
        }

        [Test]
        public void F013_AC03_Calendar_EveryDay1To13_FromRunSetup_XFrameAndPaidCount()
        {
            var w = Loose();
            for (int day = 1; day <= 13; day++)
            {
                var s = Day(day, day == 13 ? 0 : 50);
                w.Show(s);
                var cal = w.Calendar;
                Assert.AreEqual(day, cal.ShownDay, "day " + day);
                Assert.AreEqual(day - 1, cal.CrossCount, "day " + day);
                Assert.AreEqual(day, cal.TodayCell);
                Assert.AreEqual(RunCalendar.PaidBefore(day).Count, cal.PaidQuotaCount, "day " + day + ": quotas paid before");
                var tex = cal.Texture;
                Assert.IsTrue(TodayFramed(tex, day), "day " + day + ": today framed");
                for (int cell = 1; cell <= 12; cell++)
                {
                    var c = CalendarView.CellRect(cell).center;
                    Color32 px = tex.GetPixel(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y));
                    if (cell < day) Assert.IsTrue(WorldRigSteps.Near(px, RedInk), $"day {day}: X in cell {cell} ({px})");
                    else Assert.IsTrue(WorldRigSteps.Near(px, PaperColour), $"day {day}: cell {cell} centre is paper ({px})");
                }
                for (int qi = 0; qi < 4; qi++)
                {
                    int cell = cal.QuotaCells[qi];
                    int red = RedPixels(tex, PaidArea(cell), RedInk);
                    if (qi < cal.PaidQuotaCount) Assert.Greater(red, 20, $"day {day}: amount of night {cell} crossed out");
                    else Assert.AreEqual(0, red, $"day {day}: amount of night {cell} open");
                }
            }
        }

        [Test]
        public void F013_AC03_PaperStack_SixToZero_TagIsTheExactNumber_NextFrameAfterTakeSheet()
        {
            Assert.AreEqual(RuleConstants.DailySheets, W.PaperStack.SheetCount);
            Assert.AreEqual("6", W.PaperStack.TagText);
            Assert.GreaterOrEqual(PaperStackView.SheetYaw.Length, PaperStackView.MaxSheets, "one yaw per sheet (ORIGAMI-046 regression)");
            Assert.GreaterOrEqual(PaperStackView.MaxSheets, RuleConstants.DailySheets);
            _rig.Sit();
            int last = RuleConstants.DailySheets;
            for (int i = 0; i < RuleConstants.DailySheets; i++)
            {
                _rig.Key(GameKeys.TakeSheet);   // TakeSheet accepted in this frame → the stack within the same frame
                Assert.AreEqual(last - 1, _rig.Snap.SheetsLeft);
                Assert.AreEqual(last - 1, W.PaperStack.SheetCount, "monotonic, one sheet per TakeSheet");
                Assert.AreEqual((last - 1).ToString(), W.PaperStack.TagText, "the tag is the exact number");
                last--;
                Assert.IsTrue(_rig.Flow.Discard().Accepted);
                _rig.Idle(0.02f);
                Assert.AreEqual(last, W.PaperStack.SheetCount, "discarding does not give a sheet back");
            }
            Assert.AreEqual(0, W.PaperStack.SheetCount);
            Assert.AreEqual("0", W.PaperStack.TagText, "empty stack: tag \"0\"");
            _rig.Key(GameKeys.TakeSheet);   // NoSheetsLeft
            Assert.AreEqual(0, W.PaperStack.SheetCount);
            Assert.AreEqual("0", W.PaperStack.TagText);
            Assert.IsNotNull(W.PaperStack.TagTexture);
        }

        [Test]
        public void PaperStack_ShowsUpToTheBossSheets_AndClamps()
        {
            var stack = W.PaperStack;
            stack.Show(PaperStackView.MaxSheets);
            Assert.AreEqual(11, stack.SheetCount, "boss night 9 + 2 oil sheets (C-395, drawn by T12)");
            Assert.AreEqual("11", stack.TagText);
            stack.Show(99);
            Assert.AreEqual(11, stack.SheetCount);
            stack.Show(-3);
            Assert.AreEqual(0, stack.SheetCount);
        }

        [Test]
        public void F013_AC03_F007_AC08_ViewportPositions_16x9()
        {
            Assert.AreEqual(16f / 9f, _rig.Camera.aspect, 1e-4f);
            // Start view (yaw 90°, pitch 0°): the calendar centre.
            _rig.Idle(0.04f);
            Assert.AreEqual(90f, _rig.App.CharacterYaw, 0.01f);
            WorldRigSteps.AssertInView(_rig.Viewport(W.Calendar.Center), "calendar from the start view");

            // Default fold view, no sheet and a new sheet: the stack tag and the desk book centres.
            _rig.SitAndSettle();
            Assert.IsTrue(_rig.App.CameraRig.InSeatedView);
            WorldRigSteps.AssertInView(_rig.Viewport(W.PaperStack.TagCenter), "stack tag (no sheet)");
            WorldRigSteps.AssertInView(_rig.Viewport(W.DeskBook.Center), "desk book (no sheet)");
            _rig.Key(GameKeys.TakeSheet);
            _rig.Idle(0.1f);
            Assert.AreEqual(PropPlacement.Home, W.DeskBook.Placement, "a new sheet does not push the book");
            Assert.AreEqual(PropPlacement.Home, W.PaperStack.Placement, "a new sheet does not push the stack");
            WorldRigSteps.AssertInView(_rig.Viewport(W.PaperStack.TagCenter), "stack tag (new sheet)");
            WorldRigSteps.AssertInView(_rig.Viewport(W.DeskBook.Center), "desk book (new sheet)");
            Assert.AreEqual(2.28f, W.DeskBook.Center.x, 1e-4f, "book x fixed (sheet centre − 0.22)");
            Assert.AreEqual(2.72f, W.PaperStack.Bounds.center.x, 1e-4f, "stack x fixed (sheet centre + 0.22)");
            Assert.AreEqual(1.47f, W.PaperStack.TagCenter.z, 0.01f, "tag in front, z = 1.47");
        }

        // ------------------------------------------------------------------ F-007 AC-08

        private void Click(Vec2 paper, bool overGui = false)
        {
            var p = WorkshopRig.At(paper);
            p.LeftDown = true;
            p.LeftHeld = true;
            p.OverGui = overGui;
            _rig.Frame(new InputFrame { Pointer = p });
            var up = WorkshopRig.At(paper);
            up.LeftUp = true;
            up.OverGui = overGui;
            _rig.Frame(new InputFrame { Pointer = up });
        }

        /// <summary>The desk book's home centre in paper units (world (2.28, ·, 1.6) → paper (−2.2, 0)).</summary>
        private static readonly Vec2 BookPoint = new Vec2(-2.2, 0.0);

        [Test]
        public void F007_AC08_ClickOnTheDeskBook_OpensAndClosesTheBook_LikeB()
        {
            _rig.SitAndSettle();
            Assert.IsFalse(_rig.Snap.BookOpen);
            Click(BookPoint);
            Assert.IsTrue(_rig.Snap.BookOpen, "press and release on the book → OpenBook");
            Assert.AreEqual(OrigamiGui.BookPlacement.Left, _rig.Gui.Book, "the book on the left (45 %)");
            Assert.AreEqual(1, W.BookClicks);
            Click(BookPoint);
            Assert.IsFalse(_rig.Snap.BookOpen, "click again → CloseBook");
            _rig.Key(GameKeys.Book);
            Assert.IsTrue(_rig.Snap.BookOpen, "B does the same");
            _rig.Key(GameKeys.Book);

            // Over the GUI, or pressed off the book and released on it: nothing.
            Click(BookPoint, overGui: true);
            Assert.IsFalse(_rig.Snap.BookOpen, "over the GUI");
            var down = WorkshopRig.At(new Vec2(0.0, -3.0));
            down.LeftDown = true;
            down.LeftHeld = true;
            _rig.Frame(new InputFrame { Pointer = down });
            var up = WorkshopRig.At(BookPoint);
            up.LeftUp = true;
            _rig.Frame(new InputFrame { Pointer = up });
            Assert.IsFalse(_rig.Snap.BookOpen, "the press must start on the book");
        }

        [Test]
        public void F007_AC08_PaperGrabBeatsTheBookClick_DragFromThePaperReleasedOnTheBook()
        {
            _rig.SitAndSettle();
            _rig.Key(GameKeys.TakeSheet);
            _rig.Idle(0.1f);
            var down = WorkshopRig.At(new Vec2(-1, 1));
            down.LeftDown = true;
            down.LeftHeld = true;
            _rig.Frame(new InputFrame { Pointer = down });
            Assert.IsTrue(_rig.App.Table.IsDragging, "the press on the paper is a fold grab");
            Assert.IsFalse(W.BookPressed, "the grab is not a book press");
            var mid = WorkshopRig.At(new Vec2(-1.6, 0.4));
            mid.LeftHeld = true;
            _rig.Frame(new InputFrame { Pointer = mid });
            var up = WorkshopRig.At(BookPoint);
            up.LeftUp = true;
            _rig.Frame(new InputFrame { Pointer = up });
            Assert.IsFalse(_rig.App.Table.IsDragging);
            Assert.IsFalse(_rig.Snap.BookOpen, "released on the book: only the fold, the book stays closed");
            Assert.AreEqual(0, W.BookClicks);
        }

        [Test]
        public void F007_AC08_WhileWalking_TheDeskBookIsDecoration()
        {
            _rig.Idle(0.04f);
            Click(BookPoint);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.IsFalse(_rig.Snap.BookOpen);
            Assert.AreEqual(0, W.BookClicks);
            // Standing at the chair point the only candidate is the table (no desk-book target).
            var p = Origami.Core.Room.RoomLayout.InteractPoint(InteractTargets.Table);
            _rig.Place(p.X, p.Y, 0f);
            _rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Table, _rig.App.InteractCandidate);
            Assert.IsTrue(W.DeskBook.GetComponentsInChildren<MeshRenderer>().All(r => r.enabled), "always on the desk");
        }

        [Test]
        public void C395_DeskBook_IsTheCurrentBooksColour()
        {
            _rig.Idle(0.02f);
            Assert.AreEqual(BookIds.B1, W.DeskBook.ShownBookId, "B1 after a new run");
            AssertColour(BookColors.Of(BookIds.B1), W.DeskBook.CoverColor, "B1 cover");
            Assert.IsTrue(_rig.Flow.Interact(InteractTargets.Bookshelf).Accepted);
            Assert.IsTrue(_rig.Flow.OpenBook(BookIds.B2).Accepted, "a locked book can be opened (page 0)");
            _rig.Idle(0.02f);
            Assert.AreEqual(BookIds.B2, W.DeskBook.ShownBookId, "the desk book = the last opened book (CONTENT §3.3)");
            AssertColour(BookColors.Of(BookIds.B2), W.DeskBook.CoverColor, "B2 cover");
            Assert.AreNotEqual(BookColors.Of(BookIds.B1), BookColors.Of(BookIds.B2));
        }

        // ------------------------------------------------------------------ C-395 shelf spines

        [Test]
        public void C395_ShelfSpines_SixLeftToRight_OwnedBright_PurchaseBrightens()
        {
            _rig.Idle(0.02f);
            var shelf = W.Shelf;
            CollectionAssert.AreEqual(BookIds.Shelf.ToArray(), shelf.SpineBookIds.ToArray(), "B1..B6");
            CollectionAssert.AreEqual(new[] { true, false, false, false, false, false }, shelf.SpineOwned.ToArray(), "new run: B1 only");
            for (int i = 1; i < 6; i++)
            {
                Assert.Greater(shelf.SpineCentre(i).x, shelf.SpineCentre(i - 1).x, "left to right");
                Assert.Less(BookColors.Luma(shelf.SpineColor(i)), BookColors.Luma(BookColors.Of(BookIds.Shelf[i])) * 0.5f, "locked spine is dark");
            }
            AssertColour(BookColors.Of(BookIds.B1), shelf.SpineColor(0), "owned B1 bright");
            foreach (int i in new[] { 0, 5 })
            {
                var c = shelf.SpineCentre(i);
                Assert.That(c.x, Is.InRange(-0.8f, 0.8f), "on the bookshelf (x)");
                Assert.That(c.z, Is.InRange(2.55f, 2.95f), "inside the bookshelf box (z)");
                Assert.AreEqual(ShelfView.ShelfTop + ShelfView.SpineSize.y * 0.5f, c.y, 1e-4f);
            }

            // F-011 AC-01 run → 42 → BuyBook(B2): the B2 spine is bright, the others unchanged.
            _rig.Sit();
            for (int i = 0; i < 6; i++) _rig.Ref(ModelIds.Plane);
            _rig.Night();
            int applied = shelf.ApplyCount;
            _rig.Idle(0.04f);
            Assert.AreEqual(applied, shelf.ApplyCount, "no redraw without a purchase");
            Assert.IsTrue(_rig.Flow.Interact(InteractTargets.Bookshelf).Accepted);
            Assert.IsTrue(_rig.Flow.BuyBook(BookIds.B2).Accepted);
            _rig.Idle(0.02f);
            CollectionAssert.AreEqual(new[] { true, true, false, false, false, false }, shelf.SpineOwned.ToArray());
            AssertColour(BookColors.Of(BookIds.B2), shelf.SpineColor(1), "B2 bright after the purchase");
        }

        // ------------------------------------------------------------------ F-010 AC-07

        [Test]
        public void F010_AC07_PriceTags_AC06Example_PopularUnderlinedAndFaded_Then0AfterTheSettlement_Day2Ink()
        {
            _rig.Sit();
            Assert.AreEqual(0, W.PriceTags.TagCount, "empty counter: no tag");
            _rig.Var(0.06);
            Assert.AreEqual(1, W.PriceTags.TagCount, "a new tag the frame after Finish");
            Assert.Less(W.PriceTags.TagScale(0), 1f, "pops in");
            _rig.Ref(ModelIds.House);
            _rig.Var(0.15);
            Assert.AreEqual(16, _rig.Snap.Money);
            CollectionAssert.AreEqual(new[] { "12", "10", "2" }, W.PriceTags.Texts.ToArray(), "F-010 AC-06 [12, 10, 2]");
            CollectionAssert.AreEqual(new[] { 2, 3, 1 }, W.PriceTags.Stars.ToArray());
            CollectionAssert.AreEqual(new[] { true, true, true }, W.PriceTags.PopularPrice.ToArray(), "day 1: B1 is popular");
            CollectionAssert.AreEqual(new[] { false, true, true }, W.PriceTags.Faded.ToArray(), "k = 1, 2, 3: 2nd and 3rd faded");
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(_rig.Snap.Display[i].Price.ToString(), W.PriceTags.Texts[i], "the Core value (A3-7)");
                Assert.IsTrue(W.PriceTags.TagVisible(i));
                var c = W.PriceTags.TagCentre(i);
                Assert.AreEqual(PriceTagsView.FirstSlotX + PriceTagsView.SlotSpacing * i, c.x, 1e-3f, "slot " + (i + 1));
                Assert.AreEqual(PriceTagsView.TagZ, c.z, 0.02f);
                Assert.AreEqual(WorkshopView.SlotX[i], c.x, 1e-3f, "in front of the displayed piece");
            }
            for (int i = 3; i < PriceTagsView.SlotCount; i++) Assert.IsFalse(W.PriceTags.TagVisible(i), "empty slot " + (i + 1));

            var red = new Color32(0xC0, 0x30, 0x1C, 255);
            var halfRed = new Color32((byte)((0xC0 + 0xE9) / 2), (byte)((0x30 + 0xE2) / 2), (byte)((0x1C + 0xD0) / 2), 255);
            var full = W.PriceTags.TagTexture(0);
            var faded = W.PriceTags.TagTexture(1);
            Assert.IsTrue(full.GetPixels32().Any(p => WorldRigSteps.Near(p, red, 6)), "k = 1: full vermilion");
            Assert.GreaterOrEqual(UnderlineRuns(full, red), 1, "popular → underline");
            Assert.IsFalse(faded.GetPixels32().Any(p => WorldRigSteps.Near(p, red, 6)), "k = 2: no full-strength vermilion");
            Assert.IsTrue(faded.GetPixels32().Any(p => WorldRigSteps.Near(p, halfRed, 8)), "k = 2: number at opacity 0.5");
            Assert.GreaterOrEqual(UnderlineRuns(faded, halfRed), 1, "the underline is faded too");
            Assert.IsTrue(faded.GetPixels32().Any(p => WorldRigSteps.Near(p, WorldPalette.Brass, 8)), "stars are not faded");

            _rig.Idle(0.3f);
            Assert.AreEqual(1f, W.PriceTags.TagScale(2), 1e-4f, "settled after the pop");
            Assert.AreEqual(24, _rig.Snap.Display.Sum(p => p.Price), "the counter screen total (F-011 AC-03)");

            _rig.Night();
            Assert.AreEqual(2, _rig.Snap.Day);
            Assert.AreEqual(0, W.PriceTags.TagCount, "the new day has no tags");
            Assert.AreEqual(40, _rig.Snap.Money);

            // Day 2 (popular B2): Ref(house) → "12", ink, no underline, not faded, 3 stars.
            _rig.Sit();
            _rig.Ref(ModelIds.House);
            CollectionAssert.AreEqual(new[] { "12" }, W.PriceTags.Texts.ToArray());
            CollectionAssert.AreEqual(new[] { false }, W.PriceTags.PopularPrice.ToArray());
            CollectionAssert.AreEqual(new[] { false }, W.PriceTags.Faded.ToArray());
            CollectionAssert.AreEqual(new[] { 3 }, W.PriceTags.Stars.ToArray());
            var ink = W.PriceTags.TagTexture(0);
            Assert.IsFalse(ink.GetPixels32().Any(p => WorldRigSteps.Near(p, red, 6)), "a normal price is ink, not vermilion");
            Assert.AreEqual(0, UnderlineRuns(ink, red), "no underline on a normal price");
        }

        [Test]
        public void F010_AC07_SixSlots_OnTheCounter_AtTheCONTENTPositions()
        {
            Assert.AreEqual(6, PriceTagsView.SlotCount);
            Assert.AreEqual(6, WorkshopView.SlotX.Length);
            var expected = new[] { 1.75f, 2.05f, 2.35f, 2.65f, 2.95f, 3.25f };
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(expected[i], WorkshopView.SlotX[i], 1e-4f, "slot " + (i + 1));
                Assert.AreEqual(expected[i], W.PriceTags.TagCentre(i).x, 1e-3f, "tag " + (i + 1));
            }
            // F-010 AC-05: Ref(house) × 6 fills all six slots.
            _rig.Sit();
            for (int i = 0; i < 6; i++) _rig.Ref(ModelIds.House);
            Assert.AreEqual(6, _rig.Snap.Display.Count);
            Assert.AreEqual(6, _rig.App.Workshop.DisplayedPieceCount);
            Assert.AreEqual(6, W.PriceTags.TagCount);
            for (int i = 0; i < 6; i++) Assert.IsTrue(_rig.App.Workshop.Slot(i).activeSelf, "slot " + (i + 1));
        }

        /// <summary>
        /// Rows of the tag texture below the digits (rows 29..37 from the bottom: between the stars and the number) that hold a
        /// horizontal run of ≥ 12 pixels of <paramref name="colour"/> — the underline.
        /// </summary>
        private static int UnderlineRuns(Texture2D tex, Color32 colour)
        {
            var px = tex.GetPixels32();
            int w = tex.width, rows = 0;
            for (int y = 29; y <= 37 && y < tex.height; y++)
            {
                int run = 0, best = 0;
                for (int x = 0; x < w; x++)
                {
                    run = WorldRigSteps.Near(px[y * w + x], colour, 10) ? run + 1 : 0;
                    best = System.Math.Max(best, run);
                }
                if (best >= 12) rows++;
            }
            return rows;
        }

        [Test]
        public void F010_AC07_PopularRed_IsC0301C_CalendarRedStays661710()
        {
            var red = new Color32(0xC0, 0x30, 0x1C, 255);   // ORIGAMI-034 (W-8): brighter than the ink-like #661710
            Assert.IsTrue(WorldPalette.PopularRed.Equals(red), "PopularRed #C0301C");
            Assert.IsTrue(RedInk.Equals(WorldPalette.RedInk), "calendar/book red stays #661710");
            Assert.AreEqual(2, PriceTagsView.UnderlineWidth, "2 px underline");
            Assert.AreEqual(128, PriceTagsView.FadedAlpha, "opacity 0.5");
        }

        // ------------------------------------------------------------------ F-011 AC-08

        [Test]
        public void F011_AC08_Chalkboard_Days1To12_PopularBookIcon_AndX15_Day13Empty()
        {
            Assert.AreEqual(WorkshopView.ChalkboardFaceZ, BoardView.BoardFaceZ, 1e-6f, "drawn on the board face");
            Assert.AreEqual(WorkshopView.ChalkboardCentre.x, W.Board.Center.x, 1e-4f);
            Assert.AreEqual(WorkshopView.ChalkboardCentre.y, W.Board.Center.y, 1e-4f);
            Assert.Greater(W.Board.Center.z, WorkshopView.ChalkboardFaceZ, "in front of the slate");
            Assert.AreEqual("×1.5", W.Board.MultiplierText);

            var w = Loose();
            var expected = new[] { "B1", "B2", "B1", "B3", "B2", "B4", "B3", "B5", "B4", "B6", "B5", "B6" };   // R-015
            for (int day = 1; day <= 12; day++)
            {
                w.Show(Day(day));
                var board = w.Board;
                Assert.AreEqual(expected[day - 1], board.ShownBookId, "day " + day + " (R-015, owned or not)");
                Assert.AreEqual(BookCatalog.Find(expected[day - 1]).Order.ToString(), board.BookNumberText, "book number 1–6");
                Assert.IsFalse(board.IsEmpty);
                var px = board.Texture.GetPixels32();
                int tw = board.Texture.width;
                bool icon = false, text = false;
                for (int i = 0; i < px.Length; i++)
                {
                    if (px[i].a < 100) continue;
                    if (i % tw < BoardView.TextLeft) icon = true;
                    else text = true;
                }
                Assert.IsTrue(icon, "day " + day + ": chalk spine icon");
                Assert.IsTrue(text, "day " + day + ": ×1.5");
            }
            w.Show(Day(13, 0));
            Assert.IsNull(w.Board.ShownBookId, "day 13: no popular book");
            Assert.IsTrue(w.Board.IsEmpty);
            Assert.IsFalse(w.Board.Texture.GetPixels32().Any(p => p.a > 0), "day 13: the board is empty");
        }

        [Test]
        public void F011_AC08_Board_ChangesInTheFrameTheNewDayStarts_OnlyThen()
        {
            _rig.Idle(0.02f);
            Assert.AreEqual(BookIds.B1, W.Board.ShownBookId, "day 1: B1");
            int draws = W.Board.DrawCount;
            _rig.Sit();
            _rig.Ref(ModelIds.Plane);
            Assert.AreEqual(draws, W.Board.DrawCount, "folds and finishes do not redraw");
            _rig.Night();
            Assert.AreEqual(BookIds.B2, W.Board.ShownBookId, "day 2: B2 in the frame the new day started");
            Assert.AreEqual(draws + 1, W.Board.DrawCount);
            Assert.AreEqual("×1.5", BoardView.Multiplier(150));
            Assert.AreEqual("×2", BoardView.Multiplier(200));
        }

        // ------------------------------------------------------------------ C-198

        [Test]
        public void DebugApplyState_DisplayPieces_PutsTagsOnTheCounter_ForTheCounterShot()
        {
            var trace = _rig.App.DebugApplyState(false, false, 1, 3);
            TestContext.WriteLine(trace);
            Assert.AreEqual(3, _rig.Snap.Display.Count, trace);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.AreEqual(3, W.PriceTags.TagCount, "tags shown at once");
            Assert.AreEqual(3, _rig.App.Workshop.DisplayedPieceCount);
            _rig.App.DebugApplyState(false, false, 1, 3);
            Assert.AreEqual(3, _rig.Snap.Display.Count, "idempotent");
            var again = _rig.App.DebugApplyState(false, false, 1, 1);
            Assert.AreEqual(1, _rig.Snap.Display.Count, "fewer → new run first: " + again);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "the new run's S1 letter is closed by the hook");
            _rig.App.DebugApplyState(false, false, 2);
            Assert.AreEqual(0, W.PriceTags.TagCount, "the night sold them");
            Assert.AreEqual(3, ShotPoses.All.First(p => p.Name == "counter").Display, "the counter shot asks for 3 pieces");
        }

        [Test]
        public void ShotPoses_HaveTheCalendarWallRow_AndKeepTheEarlierRows()
        {
            var names = ShotPoses.All.Select(p => p.Name).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "door", "desk", "seated", "counter", "bed", "desk_nopost", "desk_deferred", "seated_deferred",
                "walk_start", "fireplace", "door_inside", "calendar" }, names);
            Assert.AreEqual("door", names[0]);
            var cal = ShotPoses.All.First(p => p.Name == "calendar");
            Assert.AreEqual(new Vector3(-1.6f, ShotPoses.EyeHeight, 0f), cal.Position);
            Assert.Less(Vector3.Distance(W.Calendar.Center, cal.LookAt), 0.05f, "looks at the calendar");
            Assert.IsFalse(cal.Seated);
        }

        private static void AssertColour(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-3f, what + " r");
            Assert.AreEqual(expected.g, actual.g, 1e-3f, what + " g");
            Assert.AreEqual(expected.b, actual.b, 1e-3f, what + " b");
        }
    }
}
