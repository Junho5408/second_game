using System;
using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Texts;
using Origami.Core.Tutorial;
using Origami.Runtime.UI;
using UnityEngine;

namespace Origami.Tests.PlayMode.WorldTests
{
    /// <summary>
    /// ORIGAMI-034 (review ORIGAMI-029 W-7): the IMGUI scale/layout rule <see cref="GuiLayout"/> — scale by the screen height
    /// (width-limited below 4:3), every box anchored to its screen edge at 1024×720, 1280×720, 1920×1080, 16:10, 4:3, 5:4 and
    /// 21:9, and long texts (tutorial guide, post-tutorial hint, fold errors) wrapped so no line is wider than its box.
    /// Pure layout functions; widths by the deterministic <see cref="GuiLayout.EstimateWidth"/> (no OnGUI, batchmode-safe).
    /// </summary>
    public class GuiLayoutTests
    {
        private const float Eps = 0.01f;
        private const int FontSize = 20;

        private static readonly Vector2[] Screens =
        {
            new Vector2(1024, 720), new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(1280, 800),
            new Vector2(1920, 1200), new Vector2(1024, 768), new Vector2(1280, 1024), new Vector2(2560, 1080),
        };

        private static float Measure(string s) => GuiLayout.EstimateWidth(s, FontSize);

        private static string Name(Vector2 screen) => screen.x + "×" + screen.y;

        [Test]
        public void Scale_FollowsTheScreenHeight_WidthLimitedBelowFourByThree()
        {
            Assert.AreEqual(1f, GuiLayout.Scale(1024, 720), 1e-6f, "1024×720: 1 (the old rule gave 0.8)");
            Assert.AreEqual(1f, GuiLayout.Scale(1280, 720), 1e-6f);
            Assert.AreEqual(1.5f, GuiLayout.Scale(1920, 1080), 1e-6f);
            Assert.AreEqual(800f / 720f, GuiLayout.Scale(1280, 800), 1e-6f, "16:10 by height");
            Assert.AreEqual(1280f / 960f, GuiLayout.Scale(1280, 1024), 1e-6f, "5:4 limited by the width");
            Assert.AreEqual(1f, GuiLayout.Scale(0, 720), "invalid → 1");
            Assert.AreEqual(1f, GuiLayout.Scale(float.NaN, 720), "NaN → 1");
            foreach (var screen in Screens)
            {
                float s = GuiLayout.Scale(screen.x, screen.y);
                var space = GuiLayout.Space(screen.x, screen.y);
                Assert.AreEqual(screen.x, space.x * s, 0.05f, Name(screen) + ": space covers the width");
                Assert.AreEqual(screen.y, space.y * s, 0.05f, Name(screen) + ": space covers the height");
                Assert.GreaterOrEqual(space.y, GuiLayout.RefHeight - Eps, Name(screen) + ": ≥ 720 units high");
                Assert.GreaterOrEqual(space.x, GuiLayout.MinWidth - Eps, Name(screen) + ": ≥ 960 units wide");
            }
        }

        [Test]
        public void Anchors_StayAtTheirScreenEdges_AtEveryResolution()
        {
            foreach (var screen in Screens)
            {
                string n = Name(screen);
                float s = GuiLayout.Scale(screen.x, screen.y);
                var space = GuiLayout.Space(screen.x, screen.y);
                float m = GuiLayout.Margin * s;

                foreach (bool bookLeft in new[] { false, true })
                {
                    var money = GuiLayout.MoneyRect(space, bookLeft);
                    Assert.AreEqual(screen.y - m, money.yMax * s, 0.05f, n + ": money bottom edge at the screen bottom");
                    float left = bookLeft ? 0.45f * screen.x + m : m;
                    Assert.AreEqual(left, money.x * s, 0.05f, n + ": money at the left (right of an open book)");
                    Assert.GreaterOrEqual(money.yMax * s, screen.y * 0.9f, n + ": not floating at 76 % (W-7)");
                }

                // Walking hint: bottom centre, clear of the money block (any content width).
                for (int lines = 1; lines <= 4; lines++)
                foreach (float widest in new[] { 0f, 700f, 5000f })
                {
                    var hint = GuiLayout.HintRect(space, false, false, 0f, widest, lines);
                    Assert.AreEqual(screen.x * 0.5f, hint.center.x * s, 0.05f, n + ": hint centred");
                    Assert.AreEqual(screen.y - m, hint.yMax * s, 0.05f, n + ": hint at the bottom");
                    Assert.GreaterOrEqual(hint.x, GuiLayout.MoneyRect(space, false).xMax + GuiLayout.Margin - Eps, n + ": hint clear of the money");
                    Assert.LessOrEqual(hint.width, GuiLayout.WalkHintMaxWidth(space) + Eps);
                    Assert.GreaterOrEqual(hint.width, Mathf.Min(GuiLayout.HintWidth, GuiLayout.WalkHintMaxWidth(space)) - Eps);

                    var toast = GuiLayout.ToastRect(space, 2, hint.y);
                    Assert.LessOrEqual(toast.yMax, hint.y, n + ": toast above the hint");
                    Assert.GreaterOrEqual(toast.y, 0f, n + ": toast on screen");
                    Assert.AreEqual(space.x * 0.5f, toast.center.x, Eps, n + ": toast centred");
                }

                // Seated: info box and button column at the top right; hint between the book and the column.
                foreach (float cornerW in new[] { GuiLayout.CornerMinWidth, GuiLayout.CornerMaxWidth })
                {
                    var corner = GuiLayout.CornerRect(space, cornerW, 1);
                    Assert.AreEqual(screen.x - m, corner.xMax * s, 0.05f, n + ": info box at the right edge");
                    Assert.AreEqual(m, corner.y * s, 0.05f, n + ": info box at the top");
                    foreach (bool bookLeft in new[] { false, true })
                    {
                        var hint = GuiLayout.HintRect(space, true, bookLeft, cornerW, 5000f, 3);
                        Assert.LessOrEqual(hint.xMax, corner.x - GuiLayout.Margin + Eps, n + ": seated hint left of the info box");
                        Assert.GreaterOrEqual(hint.x, bookLeft ? GuiLayout.BookWidth(space) : 0f, n + ": seated hint right of the book");
                        Assert.GreaterOrEqual(hint.width, GuiLayout.SeatedHintMinWidth - Eps);
                    }
                }
                for (int i = 0; i < 8; i++)
                {
                    var b = GuiLayout.SideButton(space, true, 1, i);
                    Assert.AreEqual(screen.x - m, b.xMax * s, 0.05f, n + ": buttons at the right edge");
                    Assert.LessOrEqual(b.yMax, space.y, n + ": button " + i + " on screen");
                    Assert.Greater(b.y, GuiLayout.CornerRect(space, GuiLayout.CornerMaxWidth, 1).yMax, n + ": buttons under the info box");
                }
                var close = GuiLayout.SideButton(space, false, 0, 0);
                Assert.AreEqual(m, close.y * s, 0.05f, n + ": bookshelf close button at the top");

                // Book: seated = left 45 % full height; bookshelf = the screen inside the margins, under the close button.
                var seatedBook = GuiLayout.BookArea(space, false);
                Assert.AreEqual(0.45f * screen.x, seatedBook.width * s, 0.05f, n + ": seated book 45 %");
                Assert.AreEqual(screen.y, seatedBook.height * s, 0.05f, n + ": seated book full height");
                var fullBook = GuiLayout.BookArea(space, true);
                Assert.AreEqual(screen.x - m, fullBook.xMax * s, 0.05f, n + ": bookshelf book right edge");
                Assert.AreEqual(screen.y - m, fullBook.yMax * s, 0.05f, n + ": bookshelf book bottom edge");
                Assert.GreaterOrEqual(fullBook.y, close.yMax, n + ": bookshelf book under the close button");

                // Overlay panel: centred, on screen.
                foreach (int lines in new[] { 1, 8, 40 })
                {
                    var p = GuiLayout.PanelRect(space, true, lines);
                    Assert.AreEqual(space.x * 0.5f, p.center.x, Eps, n + ": panel centred");
                    Assert.AreEqual(space.y * 0.5f, p.center.y, Eps, n + ": panel centred vertically");
                    Assert.GreaterOrEqual(p.y, 0f);
                    Assert.LessOrEqual(p.yMax, space.y);
                }
            }
        }

        /// <summary>The long one-line texts of the hint box (tutorial guide titles and texts, post-tutorial hint, walk hints, prompts).</summary>
        private static List<string> HintTexts()
        {
            var texts = new List<string>
            {
                GameTexts.PostTutorialHint, GameTexts.WalkHint, WorkshopTexts.LookHint, GameTexts.TakeSheetHint,
            };
            foreach (var target in InteractTargets.All) texts.Add(GameTexts.InteractPrompt(target));
            foreach (var step in PlaneGuide.Steps)
            {
                texts.Add(GameTexts.GuideTitle(step));
                if (!string.IsNullOrEmpty(step.Text)) texts.Add(step.Text);
            }
            return texts;
        }

        private static void AssertWrapped(string text, float inner, string what)
        {
            var lines = GuiLayout.Wrap(text, inner, Measure);
            Assert.Greater(lines.Count, 0, what + ": at least one line");
            foreach (var line in lines)
                Assert.LessOrEqual(Measure(line), inner + Eps, what + ": line \"" + line + "\" fits " + inner);
            Assert.AreEqual(text.Replace(" ", ""), string.Concat(lines).Replace(" ", ""), what + ": no character lost");
        }

        [Test]
        public void LongTexts_WrapInsideTheirBoxes_AtEveryResolution()
        {
            var hints = HintTexts();
            var errors = new List<string>();
            foreach (FoldError e in Enum.GetValues(typeof(FoldError)))
            {
                string t = FoldTexts.ErrorMessage(e);
                if (!string.IsNullOrEmpty(t)) errors.Add(t);
            }
            errors.Add(GameTexts.PostTutorialHint + " " + GameTexts.PostTutorialHint);   // a toast longer than any real one
            foreach (var screen in Screens)
            {
                string n = Name(screen);
                var space = GuiLayout.Space(screen.x, screen.y);
                foreach (var text in hints)
                {
                    float walk = GuiLayout.HintBoxWidth(space, false, false, 0f, Measure(text));
                    AssertWrapped(text, GuiLayout.BoxInnerWidth(walk), n + " walking hint");
                    foreach (bool bookLeft in new[] { false, true })
                        AssertWrapped(text, GuiLayout.BoxInnerWidth(GuiLayout.HintBoxWidth(space, true, bookLeft, GuiLayout.CornerMaxWidth, Measure(text))),
                            n + " seated hint (book " + bookLeft + ")");
                }
                foreach (var text in errors)
                    AssertWrapped(text, GuiLayout.ToastBoxWidth(space) - GuiLayout.ToastPadX * 2f, n + " toast");
            }
        }

        [Test]
        public void PostTutorialHint_OneLineAt1024x720_WrapsOnTheNarrowest()
        {
            string text = GameTexts.PostTutorialHint;
            Assert.Greater(Measure(text), GuiLayout.BoxInnerWidth(GuiLayout.HintWidth), "wider than the old fixed 640 box (the W-7 clip)");

            // 1024×720: the box grows to the content (still clear of the money) → one line.
            var space = GuiLayout.Space(1024, 720);
            float w = GuiLayout.HintBoxWidth(space, false, false, 0f, Measure(text));
            Assert.AreEqual(1, GuiLayout.Wrap(text, GuiLayout.BoxInnerWidth(w), Measure).Count, "1024×720: one line");

            // 4:3 (960 units): the box cannot grow → two lines, the box grows in height.
            space = GuiLayout.Space(1024, 768);
            w = GuiLayout.HintBoxWidth(space, false, false, 0f, Measure(text));
            var lines = GuiLayout.Wrap(text, GuiLayout.BoxInnerWidth(w), Measure);
            Assert.AreEqual(2, lines.Count, "1024×768: two lines");
            Assert.IsTrue(lines[1].EndsWith("책장에서 E", StringComparison.Ordinal), "the end '… 책장에서 E' is shown: " + lines[1]);
            Assert.AreEqual(GuiLayout.BoxHeight(2), GuiLayout.HintRect(space, false, false, 0f, Measure(text), 2).height, Eps);

            // Seated with the book open at 1024×720 (the guide area is narrow): several lines, none too wide.
            space = GuiLayout.Space(1024, 720);
            float inner = GuiLayout.BoxInnerWidth(GuiLayout.HintBoxWidth(space, true, true, GuiLayout.CornerMaxWidth, 0f));
            lines = GuiLayout.Wrap(text, inner, Measure);
            Assert.Greater(lines.Count, 1);
            foreach (var line in lines) Assert.LessOrEqual(Measure(line), inner + Eps, line);
        }

        [Test]
        public void Wrap_BreaksAtSpaces_NewLines_AndInsideTooLongWords()
        {
            Func<string, float> one = s => s.Length;   // 1 unit per character
            CollectionAssert.AreEqual(new[] { "ab cd", "ef" }, GuiLayout.Wrap("ab cd ef", 5f, one));
            CollectionAssert.AreEqual(new[] { "ab", "cd" }, GuiLayout.Wrap("ab\ncd", 10f, one));
            CollectionAssert.AreEqual(new[] { "abc", "def", "g" }, GuiLayout.Wrap("abcdefg", 3f, one));
            CollectionAssert.AreEqual(new[] { "x", "abc", "de" }, GuiLayout.Wrap("x abcde", 3f, one));
            CollectionAssert.AreEqual(new[] { "a" }, GuiLayout.Wrap("a", 0f, one), "a single character always goes out");
            Assert.AreEqual(0, GuiLayout.Wrap("", 5f, one).Count);
            Assert.AreEqual(0, GuiLayout.Wrap(null, 5f, one).Count);
            Assert.Throws<ArgumentNullException>(() => GuiLayout.Wrap("a", 5f, null));
        }

        [Test]
        public void Wrap_Balancing_NeverSplitsAWordThatFits_Review034W1()
        {
            Func<string, float> one = s => s.Length;
            // The review case: balancing used to give ["AAAAA", "AAA B"].
            CollectionAssert.AreEqual(new[] { "AAAAAAAA", "B" }, GuiLayout.Wrap("AAAAAAAA B", 8f, one));
            // Korean with spaces: the long word stays whole, the rest balances around it.
            CollectionAssert.AreEqual(new[] { "가나다라마바사아", "자" }, GuiLayout.Wrap("가나다라마바사아 자", 8f, one));
            // Only a word wider than the max width is broken inside.
            CollectionAssert.AreEqual(new[] { "가나다", "라마바", "사" }, GuiLayout.Wrap("가나다라마바사", 3f, one));
            Assert.AreEqual(8f, GuiLayout.WidestFittingWord("AAAAAAAA B", 8f, one));
            Assert.AreEqual(1f, GuiLayout.WidestFittingWord("AAAAAAAAA B", 8f, one), "a too-wide word does not count");
        }

        [Test]
        public void Wrap_EveryLineIsMadeOfWholeWords_ForTheRealTexts()
        {
            var texts = HintTexts();
            texts.Add("(−0.3,−0.3)(꼭짓점 C에서 가운데 선까지 접어요)");   // the review's real-world split case
            foreach (var screen in Screens)
            {
                var space = GuiLayout.Space(screen.x, screen.y);
                var widths = new[]
                {
                    GuiLayout.BoxInnerWidth(GuiLayout.HintBoxWidth(space, true, true, GuiLayout.CornerMaxWidth, 0f)),
                    GuiLayout.BoxInnerWidth(GuiLayout.HintBoxWidth(space, true, false, GuiLayout.CornerMaxWidth, 0f)),
                    GuiLayout.BoxInnerWidth(GuiLayout.HintWidth),
                };
                foreach (var text in texts)
                foreach (float inner in widths)
                {
                    var words = new HashSet<string>(text.Replace('\n', ' ').Split(' '));
                    foreach (var line in GuiLayout.Wrap(text, inner, Measure))
                    foreach (var piece in line.Split(' '))
                    {
                        if (words.Contains(piece)) continue;
                        // A piece of a broken word: allowed only when its word is wider than the box.
                        bool fromTooWide = false;
                        foreach (var w in words)
                            if (w.Contains(piece) && Measure(w) > inner) fromTooWide = true;
                        Assert.IsTrue(fromTooWide, Name(screen) + ": \"" + piece + "\" of \"" + text + "\" split inside a word that fits " + inner);
                    }
                }
            }
        }

        [Test]
        public void WrappedText_RecomputesOnlyWhenTextStyleOrWidthChange_Review034W2()
        {
            var cache = new WrappedText();
            var style = new object();
            var texts = new List<string> { GameTexts.PostTutorialHint, WorkshopTexts.LookHint };
            Func<string, float> measure = Measure;
            cache.SetTexts(texts, style, measure);
            var a = cache.Wrap(300f);
            Assert.AreEqual(1, cache.MeasureCount);
            Assert.AreEqual(1, cache.WrapCount);
            Assert.AreEqual(Measure(GameTexts.PostTutorialHint), cache.Widest, Eps);
            for (int i = 0; i < 5; i++)   // OnGUI events of an unchanged frame
            {
                cache.SetTexts(new List<string> { GameTexts.PostTutorialHint, WorkshopTexts.LookHint }, style, measure);
                Assert.AreSame(a, cache.Wrap(300f));
            }
            Assert.AreEqual(1, cache.MeasureCount, "same texts (equal strings) → not re-measured");
            Assert.AreEqual(1, cache.WrapCount, "same width → not re-wrapped");
            cache.Wrap(500f);
            Assert.AreEqual(2, cache.WrapCount, "new width (screen size) → re-wrapped");
            Assert.AreEqual(1, cache.MeasureCount);
            texts[1] = GameTexts.WalkHint;
            cache.SetTexts(texts, style, measure);
            cache.Wrap(500f);
            Assert.AreEqual(2, cache.MeasureCount, "new text → re-measured");
            Assert.AreEqual(3, cache.WrapCount, "new text → re-wrapped");
            cache.SetTexts(texts, new object(), measure);
            Assert.AreEqual(3, cache.MeasureCount, "new style → re-measured");
            cache.SetText("", style, measure);
            Assert.AreEqual(0, cache.Wrap(500f).Count, "empty text → no lines");
        }

        [Test]
        public void EstimateWidth_HangulIsOneEm_AsciiNarrower()
        {
            Assert.AreEqual(20f, GuiLayout.EstimateWidth("가", 20), Eps);
            Assert.AreEqual(12.4f, GuiLayout.EstimateWidth("E", 20), Eps);
            Assert.AreEqual(6f, GuiLayout.EstimateWidth(" ", 20), Eps);
            Assert.AreEqual(0f, GuiLayout.EstimateWidth(null, 20));
            Assert.AreEqual(0f, GuiLayout.EstimateWidth("가", 0));
        }

        [Test]
        public void CornerWidth_SizesToContent_Within200And260()
        {
            Assert.AreEqual(GuiLayout.CornerMinWidth, GuiLayout.CornerWidth(10f), Eps);
            Assert.AreEqual(250f, GuiLayout.CornerWidth(230f), Eps);
            Assert.AreEqual(GuiLayout.CornerMaxWidth, GuiLayout.CornerWidth(1000f), Eps);
        }
    }
}
