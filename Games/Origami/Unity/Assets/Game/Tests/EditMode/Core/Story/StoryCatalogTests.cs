using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Story;

namespace Origami.Tests.Story
{
    // C-340 / D-340 StoryCatalog — R-024 table, F-015 AC-01, Fire lookup.
    public class StoryCatalogTests
    {
        private static readonly string[] Nothing = new string[0];

        // R-024 table: (id, trigger, number, book, kind, rereadable, text).
        private static readonly (string Id, StoryTriggerKind Trigger, int Number, string Book, StoryBeatKind Kind, bool Reread, string Text)[]
            Table =
            {
                ("S1", StoryTriggerKind.DayMorning, 1, null, StoryBeatKind.Overlay, true,
                    "이 공방의 빚은 천 냥. 사흘째 밤마다 정한 만큼 판매대에 두어라. 접은 것은 밤에 사 가마. 못 갚으면 등불이 꺼지고, 너도 접힌다. —밤손님"),
                ("S2", StoryTriggerKind.DayMorning, 1, null, StoryBeatKind.Prop, false, ""),
                ("S3", StoryTriggerKind.QuotaPaid, 1, null, StoryBeatKind.Overlay, true, "잘 접는구나. 그 사람 손을 닮았어."),
                ("S4", StoryTriggerKind.BookFirstOpen, 0, "B3", StoryBeatKind.Margin, false,
                    "손님은 같은 것을 두 번 보면 값을 덜 친다. 마지막 밤엔 등불을 지켜라. —스승"),
                ("S5", StoryTriggerKind.QuotaPaid, 2, null, StoryBeatKind.Overlay, true, "귀와 꼬리는 모였다. 다음엔 지느러미와 날개를."),
                ("S6", StoryTriggerKind.DayMorning, 8, null, StoryBeatKind.Prop, false, ""),
                ("S7", StoryTriggerKind.QuotaPaid, 3, null, StoryBeatKind.Overlay, true, "거의 다 모였다. 이제 머리만 남았다."),
                ("S8", StoryTriggerKind.QuotaPaid, 4, null, StoryBeatKind.Overlay, true,
                    "빚은 다 갚았다. 오늘 밤 창을 열어 두어라. 마지막 한 장을 받으러 가마."),
                ("S9", StoryTriggerKind.BossIntro, 0, null, StoryBeatKind.Overlay, false,
                    "이 몸은 네가 판 종이로 이었다. 용을 접다 종이가 된 것은… 네 스승이다. 마지막 주름이 모자라다. 네가 접든지, 네가 되든지."),
                ("S10", StoryTriggerKind.BossPhase2, 0, null, StoryBeatKind.Overlay, false, "끝내 접지 못했다. 네 손으로 마쳐 다오."),
                ("S11", StoryTriggerKind.BossWin, 0, null, StoryBeatKind.Overlay, false, "…손이, 기억났다."),
            };

        [Test]
        public void F015_AC01_TableMatchesR024()
        {
            var beats = StoryCatalog.Beats;
            Assert.AreEqual(11, beats.Count);
            for (int i = 0; i < Table.Length; i++)
            {
                var row = Table[i];
                var b = beats[i];
                Assert.AreEqual(row.Id, b.Id, "row " + i);
                Assert.AreEqual(i + 1, b.Order, row.Id);
                Assert.AreEqual(row.Trigger, b.Trigger, row.Id);
                Assert.AreEqual(row.Number, b.TriggerNumber, row.Id);
                Assert.AreEqual(row.Book, b.TriggerBookId, row.Id);
                Assert.AreEqual(row.Kind, b.Kind, row.Id);
                Assert.AreEqual(row.Reread, b.Rereadable, row.Id);
                Assert.AreEqual(row.Text, b.Text, row.Id);
            }
        }

        [Test]
        public void F015_AC01_TextLength339()
        {
            var withText = StoryCatalog.Beats.Where(b => b.Text.Length > 0).Select(b => b.Id).ToArray();
            CollectionAssert.AreEqual(new[] { "S1", "S3", "S4", "S5", "S7", "S8", "S9", "S10", "S11" }, withText);
            // D-340: S1 80 · S3 20 · S4 45 · S5 26 · S7 21 · S8 42 · S9 72 · S10 23 · S11 10.
            CollectionAssert.AreEqual(new[] { 80, 0, 20, 45, 26, 0, 21, 42, 72, 23, 10 },
                StoryCatalog.Beats.Select(b => b.Text.Length).ToArray());
            Assert.AreEqual(339, StoryCatalog.Beats.Sum(b => b.Text.Length));
        }

        [Test]
        public void R024_LastPageTitle()
        {
            // Exact C-340 literal. Note: C-340 / R-024 say "8자", but the literal (spaces and the dash included, the same counting as
            // F-015 AC-01) is 9 characters, so the R-024 budget is 339 + 188 + 9 = 536 (still within 600). Reported to the Orchestrator.
            Assert.AreEqual("마지막 쪽 — 용", StoryCatalog.LastPageTitle);
            Assert.AreEqual(9, StoryCatalog.LastPageTitle.Length);
            Assert.LessOrEqual(StoryCatalog.Beats.Sum(b => b.Text.Length) + StoryCatalog.LastPageTitle.Length, 600 - 188);
        }

        [Test]
        public void R024_TextsHaveNoCornerBrackets()
        {
            foreach (var b in StoryCatalog.Beats)
            {
                Assert.IsNotNull(b.Text, b.Id);
                StringAssert.DoesNotContain("「", b.Text, b.Id);
                StringAssert.DoesNotContain("」", b.Text, b.Id);
            }
        }

        [Test]
        public void C340_IdConstants()
        {
            CollectionAssert.AreEqual(
                new[] { "S1", "S2", "S3", "S4", "S5", "S6", "S7", "S8", "S9", "S10", "S11" },
                new[]
                {
                    StoryBeatIds.S1, StoryBeatIds.S2, StoryBeatIds.S3, StoryBeatIds.S4, StoryBeatIds.S5, StoryBeatIds.S6,
                    StoryBeatIds.S7, StoryBeatIds.S8, StoryBeatIds.S9, StoryBeatIds.S10, StoryBeatIds.S11,
                });
        }

        [Test]
        public void C340_EnumValues()
        {
            Assert.AreEqual(1, (int)StoryTriggerKind.DayMorning);
            Assert.AreEqual(2, (int)StoryTriggerKind.QuotaPaid);
            Assert.AreEqual(3, (int)StoryTriggerKind.BookFirstOpen);
            Assert.AreEqual(4, (int)StoryTriggerKind.BossIntro);
            Assert.AreEqual(5, (int)StoryTriggerKind.BossPhase2);
            Assert.AreEqual(6, (int)StoryTriggerKind.BossWin);
            Assert.AreEqual(1, (int)StoryBeatKind.Overlay);
            Assert.AreEqual(2, (int)StoryBeatKind.Prop);
            Assert.AreEqual(3, (int)StoryBeatKind.Margin);
        }

        [Test]
        public void C340_Find()
        {
            foreach (var b in StoryCatalog.Beats)
                Assert.AreSame(b, StoryCatalog.Find(b.Id));
            Assert.IsNull(StoryCatalog.Find(null));
            Assert.IsNull(StoryCatalog.Find(""));
            Assert.IsNull(StoryCatalog.Find("s1"), "Ordinal");
            Assert.IsNull(StoryCatalog.Find("S12"));
        }

        [Test]
        public void C340_BeatsIsReadOnly()
        {
            var list = (IList<StoryBeat>)StoryCatalog.Beats;
            Assert.IsTrue(list.IsReadOnly);
            Assert.Throws<NotSupportedException>(() => list[0] = list[1]);
        }

        // ---- Fire ----

        [Test]
        public void R024_Fire_NewRunMorning()
        {
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, StoryCatalog.Fire(StoryTriggerKind.DayMorning, 1, null, Nothing).ToArray());
        }

        [Test]
        public void R024_Fire_Day8Morning()
        {
            CollectionAssert.AreEqual(new[] { "S6" },
                StoryCatalog.Fire(StoryTriggerKind.DayMorning, 8, null, new[] { "S1", "S2", "S3", "S5" }).ToArray());
            foreach (int day in new[] { 2, 3, 4, 7, 9, 12, 13 })
                Assert.AreEqual(0, StoryCatalog.Fire(StoryTriggerKind.DayMorning, day, null, Nothing).Count, "day " + day);
        }

        [Test]
        public void R024_Fire_QuotaReceipts()
        {
            string[] expected = { "S3", "S5", "S7", "S8" };
            for (int n = 1; n <= 4; n++)
                CollectionAssert.AreEqual(new[] { expected[n - 1] }, StoryCatalog.Fire(StoryTriggerKind.QuotaPaid, n, null, Nothing).ToArray(),
                    "quota " + n);
            CollectionAssert.AreEqual(new[] { "S7" }, StoryCatalog.Fire(StoryTriggerKind.QuotaPaid, 3, null, new[] { "S1", "S2" }).ToArray());
            Assert.AreEqual(0, StoryCatalog.Fire(StoryTriggerKind.QuotaPaid, 0, null, Nothing).Count);
            Assert.AreEqual(0, StoryCatalog.Fire(StoryTriggerKind.QuotaPaid, 5, null, Nothing).Count);
        }

        [Test]
        public void R024_Fire_BookFirstOpen()
        {
            CollectionAssert.AreEqual(new[] { "S4" },
                StoryCatalog.Fire(StoryTriggerKind.BookFirstOpen, 0, "B3", new[] { "S1", "S2" }).ToArray());
            foreach (var book in new[] { "B1", "B2", "B4", "B5", "B6", "BOSS", "b3", null })
                Assert.AreEqual(0, StoryCatalog.Fire(StoryTriggerKind.BookFirstOpen, 0, book, Nothing).Count, book ?? "null");
        }

        [Test]
        public void R024_Fire_BossBeatsIgnoreArguments()
        {
            CollectionAssert.AreEqual(new[] { "S9" }, StoryCatalog.Fire(StoryTriggerKind.BossIntro, 0, null, Nothing).ToArray());
            CollectionAssert.AreEqual(new[] { "S9" }, StoryCatalog.Fire(StoryTriggerKind.BossIntro, 13, "B3", Nothing).ToArray());
            CollectionAssert.AreEqual(new[] { "S10" }, StoryCatalog.Fire(StoryTriggerKind.BossPhase2, 0, null, Nothing).ToArray());
            CollectionAssert.AreEqual(new[] { "S11" }, StoryCatalog.Fire(StoryTriggerKind.BossWin, 7, "B1", Nothing).ToArray());
        }

        [Test]
        public void R024_Fire_OnlyOnce()
        {
            Assert.AreEqual(0, StoryCatalog.Fire(StoryTriggerKind.DayMorning, 1, null, new[] { "S1", "S2" }).Count);
            CollectionAssert.AreEqual(new[] { "S2" }, StoryCatalog.Fire(StoryTriggerKind.DayMorning, 1, null, new[] { "S1" }).ToArray());
            Assert.AreEqual(0, StoryCatalog.Fire(StoryTriggerKind.QuotaPaid, 1, null, new[] { "S1", "S2", "S3" }).Count);
            Assert.AreEqual(0, StoryCatalog.Fire(StoryTriggerKind.BookFirstOpen, 0, "B3", new List<string> { "S4" }).Count);
            Assert.AreEqual(0, StoryCatalog.Fire(StoryTriggerKind.BossWin, 0, null, new[] { "S11" }).Count);
            // Unknown or null entries in the log are ignored; comparison is Ordinal.
            CollectionAssert.AreEqual(new[] { "S3" },
                StoryCatalog.Fire(StoryTriggerKind.QuotaPaid, 1, null, new[] { null, "s3", "X" }).ToArray());
        }

        [Test]
        public void R024_Fire_UnknownTriggerFiresNothing()
        {
            Assert.AreEqual(0, StoryCatalog.Fire((StoryTriggerKind)0, 1, null, Nothing).Count);
            Assert.AreEqual(0, StoryCatalog.Fire((StoryTriggerKind)99, 1, "B3", Nothing).Count);
        }

        [Test]
        public void C340_Fire_NullLog()
        {
            Assert.Throws<ArgumentNullException>(() => StoryCatalog.Fire(StoryTriggerKind.DayMorning, 1, null, null));
        }

        [Test]
        public void C340_Fire_ResultIsReadOnlyAndDoesNotKeepState()
        {
            var a = StoryCatalog.Fire(StoryTriggerKind.DayMorning, 1, null, Nothing);
            Assert.IsTrue(((IList<string>)a).IsReadOnly);
            var b = StoryCatalog.Fire(StoryTriggerKind.DayMorning, 1, null, Nothing);
            CollectionAssert.AreEqual(a.ToArray(), b.ToArray(), "pure: the catalog keeps no log");
        }
    }
}
