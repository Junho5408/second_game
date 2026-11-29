using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Screens;
using Origami.Core.Texts;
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
    /// ORIGAMI-029 world UI in the integrated app (C-194, C-195, CONTENT §6.7): F-013 AC-03 (walking HUD = money only, calendar,
    /// paper stack, viewport positions), F-007 AC-06 (desk book in view, click = B, paper grab first), F-010 AC-06 (price tags),
    /// F-011 AC-07 (chalkboard days 1–7), the calendar shot row (C-198). Driven by ProcessFrame with dt 0.02; camera aspect 16:9.
    /// </summary>
    public class WorldPropsTests
    {
        private static readonly string[] Forbidden = { "일차", "남은 종이", "인기" };

        /// <summary>CONTENT §5 popular models of days 1–7.</summary>
        private static readonly string[] PopularByDay =
        {
            ModelIds.Plane, ModelIds.House, ModelIds.Tulip, ModelIds.House, ModelIds.Dog, ModelIds.Tulip, ModelIds.Cicada,
        };

        private WorkshopRig _rig;

        [SetUp]
        public void SetUp() => _rig = new WorkshopRig();

        [TearDown]
        public void TearDown()
        {
            _rig.Destroy();
            _rig = null;
        }

        private WorldProps W => _rig.World();

        /// <summary>The visible lines without the hints (walk hint, look hint, "E: …", one-time hints) and the toast.</summary>
        private List<string> HudOnly()
        {
            var hints = new HashSet<string>
            {
                GameTexts.WalkHint, WorkshopTexts.LookHint, GameTexts.TakeSheetHint, GameTexts.PostTutorialHint, _rig.Gui.Toast,
                GameTexts.InteractPrompt(_rig.App.InteractCandidate),
            };
            return _rig.Gui.VisibleLines.Where(l => !hints.Contains(l) && !l.StartsWith("E: ")).ToList();
        }

        private void AssertNoInfoLines(string when)
        {
            foreach (var line in _rig.Gui.VisibleLines)
                foreach (var word in Forbidden)
                    StringAssert.DoesNotContain(word, line, when + ": HUD line '" + line + "'");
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
            Assert.AreEqual(1, W.Calendar.CircledCell);
            Assert.AreEqual(5, W.PaperStack.SheetCount);
            Assert.AreEqual("5", W.PaperStack.TagText);

            // F-011 AC-01: day 1 Sit, Ref(plane) × 5 → money 12 → Night → 77, day 2.
            _rig.Sit();
            for (int i = 0; i < 5; i++) _rig.Ref(ModelIds.Plane);
            Assert.AreEqual(12, _rig.Snap.Money);
            Assert.AreEqual("12", _rig.Gui.HudMoneyText, "seated HUD shows the money too");
            AssertNoInfoLines("seated");
            _rig.Night();
            _rig.Idle(0.04f);
            Assert.AreEqual(2, _rig.Snap.Day);
            Assert.AreEqual(77, _rig.Snap.Money);
            Assert.AreEqual(WorkshopMode.Walking, _rig.Mode);
            Assert.AreEqual("77", _rig.Gui.HudMoneyText);
            CollectionAssert.AreEqual(new[] { "77" }, HudOnly(), "after F-011 AC-01: one HUD line");
            AssertNoInfoLines("day 2 walking");
            Assert.AreEqual(2, W.Calendar.ShownDay);
        }

        [Test]
        public void F013_AC03_SeatedHud_HasNoDaySheetsPopularLines_AndNoHudUnderAnOverlay()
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
        public void F013_AC03_Calendar_EachDay1To7_XOnPastDays_CircleOnToday_StarOnDay7()
        {
            Assert.Less(Mathf.Abs(W.Calendar.Center.x - 3.95f), 0.05f + 1e-4f, "east wall (3.95 ± 0.05)");
            Assert.AreEqual(1.50f, W.Calendar.Center.y, 1e-4f);
            Assert.AreEqual(0.0f, W.Calendar.Center.z, 1e-4f);
            for (int day = 1; day <= RuleConstants.TotalDays; day++)
            {
                if (day > 1)
                {
                    int draws = W.Calendar.DrawCount;
                    _rig.Night();
                    Assert.AreEqual(day, _rig.Snap.Day);
                    Assert.AreEqual(day, W.Calendar.ShownDay, "changed in the frame the new day starts");
                    Assert.AreEqual(draws + 1, W.Calendar.DrawCount, "drawn once per day");
                }
                var cal = W.Calendar;
                Assert.AreEqual(day, cal.ShownDay);
                Assert.AreEqual(day - 1, cal.CrossCount, "day " + day);
                Assert.AreEqual(day, cal.CircledCell, "day " + day);
                Assert.IsTrue(cal.HasStar);
                var tex = cal.Texture;
                for (int cell = 1; cell <= 7; cell++)
                {
                    var c = CalendarView.CellRect(cell).center;
                    Color32 px = tex.GetPixel(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y));
                    if (cell < day) Assert.IsTrue(WorldRigSteps.Near(px, new Color32(0x66, 0x17, 0x10, 255)), $"day {day}: X in cell {cell} ({px})");
                    else Assert.IsTrue(WorldRigSteps.Near(px, new Color32(0xE9, 0xE2, 0xD0, 255)), $"day {day}: cell {cell} centre is paper ({px})");
                }
                // The circle of today: a red pixel on the ring to the right of the centre.
                var today = CalendarView.CellRect(day);
                float r = Mathf.Min(today.width, today.height) * 0.37f;
                Color32 ring = tex.GetPixel(Mathf.RoundToInt(today.center.x + r), Mathf.RoundToInt(today.center.y));
                Assert.IsTrue(WorldRigSteps.Near(ring, new Color32(0x66, 0x17, 0x10, 255), 30), $"day {day}: circle on today ({ring})");
            }
        }

        [Test]
        public void F013_AC03_PaperStack_FiveToZero_TagIsTheExactNumber_NextFrameAfterTakeSheet()
        {
            Assert.AreEqual(5, W.PaperStack.SheetCount);
            Assert.AreEqual("5", W.PaperStack.TagText);
            _rig.Sit();
            int last = 5;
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
        public void F013_AC03_F007_AC06_ViewportPositions_16x9()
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

        // ------------------------------------------------------------------ F-007 AC-06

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
        public void F007_AC06_ClickOnTheDeskBook_OpensAndClosesTheBook_LikeB()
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
        public void F007_AC06_PaperGrabBeatsTheBookClick_DragFromThePaperReleasedOnTheBook()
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
        public void F007_AC06_WhileWalking_TheDeskBookIsDecoration()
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

        // ------------------------------------------------------------------ F-010 AC-06

        [Test]
        public void F010_AC06_PriceTags_F011AC03_Example_Then0AfterTheSettlement()
        {
            _rig.Sit();
            Assert.AreEqual(0, W.PriceTags.TagCount, "empty counter: no tag");
            _rig.Var(0.06);
            Assert.AreEqual(1, W.PriceTags.TagCount, "a new tag the frame after Finish");
            Assert.Less(W.PriceTags.TagScale(0), 1f, "pops in");
            _rig.Var(0.15);
            _rig.Ref(ModelIds.House);
            Assert.AreEqual(16, _rig.Snap.Money);
            CollectionAssert.AreEqual(new[] { "8", "4", "12" }, W.PriceTags.Texts.ToArray(), "★2 8, ★1 4, ★3 12");
            CollectionAssert.AreEqual(new[] { 2, 1, 3 }, W.PriceTags.Stars.ToArray());
            CollectionAssert.AreEqual(new[] { false, false, false }, W.PriceTags.PopularPrice.ToArray(), "house is not popular on day 1");
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(W.PriceTags.TagVisible(i));
                var c = W.PriceTags.TagCentre(i);
                Assert.AreEqual(PriceTagsView.FirstSlotX + 0.4f * i, c.x, 1e-3f, "slot " + (i + 1));
                Assert.AreEqual(PriceTagsView.TagZ, c.z, 0.02f);
                Assert.AreEqual(WorkshopView.SlotX[i], c.x, 1e-3f, "in front of the displayed piece");
            }
            Assert.IsFalse(W.PriceTags.TagVisible(3));
            Assert.IsFalse(W.PriceTags.TagVisible(4));
            _rig.Idle(0.3f);
            Assert.AreEqual(1f, W.PriceTags.TagScale(2), 1e-4f, "settled after the pop");
            // The counter screen shows the same values.
            int total = 0;
            foreach (var piece in _rig.Snap.Display) total += Pricing.SalePrice(piece.ModelId, piece.Grade, _rig.Snap.Day);
            Assert.AreEqual(24, total);

            _rig.Night();
            Assert.AreEqual(2, _rig.Snap.Day);
            Assert.AreEqual(0, W.PriceTags.TagCount, "the new day has no tags");
            Assert.AreEqual(40, _rig.Snap.Money);
        }

        [Test]
        public void F010_AC06_PopularPiece_TagNumberIsRed_WithThePopularPrice()
        {
            _rig.Sit();
            _rig.Ref(ModelIds.Plane);   // day 1 popular: plane ★3 = 13
            CollectionAssert.AreEqual(new[] { "13" }, W.PriceTags.Texts.ToArray());
            CollectionAssert.AreEqual(new[] { true }, W.PriceTags.PopularPrice.ToArray());
            var tex = W.PriceTags.TagTexture(0);
            Assert.IsNotNull(tex);
            var red = new Color32(0xC0, 0x30, 0x1C, 255);   // ORIGAMI-034 (W-8): brighter than the ink-like #661710
            Assert.IsTrue(WorldPalette.PopularRed.Equals(red), "PopularRed #C0301C");
            Assert.IsTrue(new Color32(0x66, 0x17, 0x10, 255).Equals(WorldPalette.RedInk), "calendar/book red stays #661710");
            Assert.IsTrue(tex.GetPixels32().Any(p => WorldRigSteps.Near(p, red, 6)), "red number");
            Assert.AreEqual(2, PriceTagsView.UnderlineWidth, "2 px underline");
            var plain = PriceTagsView.Render(12, 3, false);
            try
            {
                Assert.IsFalse(plain.GetPixels32().Any(p => WorldRigSteps.Near(p, red, 6)), "a normal price is ink, not red");
                Assert.AreEqual(0, UnderlineRedRuns(plain), "no underline on a normal price");
                Assert.GreaterOrEqual(UnderlineRedRuns(tex), 1, "the popular price is underlined");
            }
            finally
            {
                Object.Destroy(plain);
            }
        }

        /// <summary>
        /// Rows of the tag texture below the digits (rows 29..37 from the bottom: between the stars and the number) that hold a
        /// horizontal run of ≥ 12 PopularRed pixels — the underline.
        /// </summary>
        private static int UnderlineRedRuns(Texture2D tex)
        {
            var red = new Color32(0xC0, 0x30, 0x1C, 255);
            var px = tex.GetPixels32();
            int w = tex.width, rows = 0;
            for (int y = 29; y <= 37 && y < tex.height; y++)
            {
                int run = 0, best = 0;
                for (int x = 0; x < w; x++)
                {
                    run = WorldRigSteps.Near(px[y * w + x], red, 10) ? run + 1 : 0;
                    best = System.Math.Max(best, run);
                }
                if (best >= 12) rows++;
            }
            return rows;
        }

        // ------------------------------------------------------------------ F-011 AC-07

        [Test]
        public void F011_AC07_Chalkboard_Days1To7_TodaysPopularSilhouette_AndX15()
        {
            Assert.AreEqual(WorkshopView.ChalkboardFaceZ, BoardView.BoardFaceZ, 1e-6f, "drawn on the board face");
            Assert.AreEqual(WorkshopView.ChalkboardCentre.x, W.Board.Center.x, 1e-4f);
            Assert.AreEqual(WorkshopView.ChalkboardCentre.y, W.Board.Center.y, 1e-4f);
            Assert.Greater(W.Board.Center.z, WorkshopView.ChalkboardFaceZ, "in front of the slate");
            Assert.AreEqual("×1.5", W.Board.MultiplierText);
            for (int day = 1; day <= RuleConstants.TotalDays; day++)
            {
                if (day > 1) _rig.Night();
                Assert.AreEqual(day, _rig.Snap.Day);
                Assert.AreEqual(PopularByDay[day - 1], W.Board.ShownModelId, "day " + day + " (CONTENT §5, owned or not)");
                var px = W.Board.Texture.GetPixels32();
                int w = W.Board.Texture.width;
                bool shape = false, text = false;
                for (int i = 0; i < px.Length; i++)
                {
                    if (px[i].a < 100) continue;
                    if (i % w < 230) shape = true;
                    else text = true;
                }
                Assert.IsTrue(shape, "day " + day + ": chalk silhouette");
                Assert.IsTrue(text, "day " + day + ": ×1.5");
            }
        }

        [Test]
        public void F011_AC07_Board_RedrawsOnlyWhenThePopularModelChanges()
        {
            int draws = W.Board.DrawCount;
            _rig.Sit();
            _rig.Ref(ModelIds.Plane);
            Assert.AreEqual(draws, W.Board.DrawCount, "folds and finishes do not redraw");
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
            _rig.App.DebugApplyState(false, false, 1, 1);
            Assert.AreEqual(1, _rig.Snap.Display.Count, "fewer → new run first");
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
    }
}
