using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Endings;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Texts;
using static Origami.Tests.Texts.TextScenarios;

namespace Origami.Tests.Texts
{
    // C-370 boss texts [T6, ORIGAMI-047]: F-013 AC-01 boss wording (NoSheetsLeft in mode Boss), the boss HUD data and line,
    // BossEveHint / DragonTooWeak, the day-13 counter oil line (GameTextsTests.F011_CounterLines_Day13), the boss result line and
    // the BAD-2 / GOOD / TRUE result screens (F-012 AC-09 data).
    public class BossTextsTests
    {
        private static OrigamiGame Eve(int money, string[] books, params (string Model, int Count)[] sales) =>
            new OrigamiGame(new RunSetup(13, money, books, sales.Select(x => new KeyValuePair<string, int>(x.Model, x.Count))));

        private static OrigamiGame Ac01()
        {
            var g = Eve(150, new[] { BookIds.B1 }, (ModelIds.Plane, 10), (ModelIds.House, 3));
            Ok(g.StartBoss(), "StartBoss");
            return g;
        }

        private static void FourHits(OrigamiGame g)
        {
            foreach (var m in new[] { ModelIds.Plane, ModelIds.House, ModelIds.Envelope, ModelIds.Hat }) Ref(g, m);
        }

        // ------------------------------------------------------------------------------------------------ F-013 AC-01 (boss)

        [Test]
        public void F013_AC01_NoSheetsLeft_HasTheBossWordingInBossMode()
        {
            Assert.AreEqual("종이가 더 없어요", GameTexts.RejectMessage(RejectReason.NoSheetsLeft, FoldError.None, WorkshopMode.Boss));
            Assert.AreEqual("오늘은 종이를 다 썼어요. 침대에서 쉬세요",
                GameTexts.RejectMessage(RejectReason.NoSheetsLeft, FoldError.None, WorkshopMode.Seated));
            foreach (WorkshopMode mode in Enum.GetValues(typeof(WorkshopMode)))
                foreach (RejectReason r in Enum.GetValues(typeof(RejectReason)))
                    foreach (FoldError e in Enum.GetValues(typeof(FoldError)))
                    {
                        if (mode == WorkshopMode.Boss && r == RejectReason.NoSheetsLeft) continue;
                        Assert.AreEqual(GameTexts.RejectMessage(r, e), GameTexts.RejectMessage(r, e, mode), mode + "/" + r + "/" + e);
                    }
            Assert.AreEqual("", GameTexts.RejectMessage(RejectReason.NoRetry, FoldError.None, WorkshopMode.Ended), "NoRetry is silent");
        }

        [Test]
        public void F013_BossHintTexts()
        {
            Assert.AreEqual("테이블에서 E: 마지막 밤", GameTexts.BossEveHint);
            Assert.AreEqual("아직 모자라", GameTexts.DragonTooWeak);
        }

        // ------------------------------------------------------------------------------------------------ HUD (C-370 [T6])

        [Test]
        public void Hud_BossLine_AndBossValues()
        {
            var eve = Eve(150, new[] { BookIds.B1 });
            var before = GameTexts.Hud(eve.Snapshot);
            Assert.IsFalse(before.IsBoss);
            Assert.AreEqual((0, 0, 0), (before.BossSheetsLeft, before.BossLamps, before.BossHp));

            var g = Ac01();
            var hud = GameTexts.Hud(g.Snapshot);
            Assert.IsTrue(hud.IsBoss);
            Assert.AreEqual((9, 3, 12), (hud.BossSheetsLeft, hud.BossLamps, hud.BossHp));
            CollectionAssert.AreEqual(new[] { "마지막 밤", "돈 150원", "보스 종이 9 · 등불 3 · 손님 12" }, hud.Lines);

            Take(g);
            Ok(g.Fold(V(-1, 1), V(-1, -1), false, 0), "Fold");
            hud = GameTexts.Hud(g.Snapshot);
            CollectionAssert.AreEqual(new[] { "마지막 밤", "돈 150원", "접은 횟수 1 · 자국 0", "보스 종이 8 · 등불 3 · 손님 12" }, hud.Lines);
            Ok(g.Discard(), "Discard");
            Ref(g, ModelIds.House);   // miss (demand plane)
            Ref(g, ModelIds.Plane);   // hit ★3
            hud = GameTexts.Hud(g.Snapshot);
            Assert.AreEqual((6, 2, 9), (hud.BossSheetsLeft, hud.BossLamps, hud.BossHp));
            Assert.AreEqual("보스 종이 6 · 등불 2 · 손님 9", hud.Lines.Last());
        }

        [Test]
        public void Hud_AfterTheBossNight_IsNotBoss()
        {
            var g = Ac01();
            for (int i = 0; i < 9; i++) Waste(g);
            Assert.IsTrue(g.Snapshot.IsEnded);
            var hud = GameTexts.Hud(g.Snapshot);
            Assert.IsFalse(hud.IsBoss);
            Assert.AreEqual((0, 0, 0), (hud.BossSheetsLeft, hud.BossLamps, hud.BossHp));
            CollectionAssert.AreEqual(new[] { "마지막 밤", "돈 150원" }, hud.Lines);
        }

        // ------------------------------------------------------------------------------------------------ result (F-012 AC-09 data)

        [Test]
        public void ResultLines_GoodWin_EndWithTheBossLine()
        {
            var g = Ac01();
            FourHits(g);
            Ref(g, ModelIds.Dragon);
            var s = g.Snapshot;
            Assert.AreEqual(EndingIds.Dawn, s.EndingId);
            var lines = GameTexts.ResultLines(s);
            var good = EndingCatalog.Find(EndingIds.Dawn);
            Assert.AreEqual(good.DisplayName, lines[0]);
            Assert.AreEqual(good.Text, lines[1]);
            Assert.AreEqual("최종 돈 150원", lines[2], "GOOD: no chapter line, no epilogue below 300");
            Assert.AreEqual("종이비행기: ★3 0 · ★2 0 · ★1 0 · 판매 10", lines[3], "boss pieces are not completions");
            Assert.AreEqual("집: ★3 0 · ★2 0 · ★1 0 · 판매 3", lines[4]);
            Assert.AreEqual("총 기름값 0원", lines[lines.Count - 4]);
            Assert.AreEqual("다시 하기 0번", lines[lines.Count - 2]);
            Assert.AreEqual("보스 종이 5장 · 꺼진 등불 0개 · 명중 4번 · 용 ★3", lines[lines.Count - 1]);
            CollectionAssert.AreEqual(new[] { "처음부터" }, GameTexts.ResultButtons(s));
        }

        [Test]
        public void ResultLines_TrueWin_WithEpilogue_AndOil()
        {
            var g = Eve(500, BookIds.Shelf.ToArray(), (ModelIds.Plane, 10), (ModelIds.House, 3));
            Ok(g.Interact(InteractTargets.Counter), "counter");
            Ok(g.BuyLampOil(), "oil");
            Ok(g.CloseCounter(), "close");
            Ok(g.StartBoss(), "StartBoss");
            Ref(g, ModelIds.Hat);      // miss
            FourHits(g);
            Ref(g, ModelIds.Dragon);
            var s = g.Snapshot;
            Assert.AreEqual(EndingIds.RisingDragon, s.EndingId);
            var lines = GameTexts.ResultLines(s);
            Assert.AreEqual(EndingCatalog.EpilogueText, lines[2], "TRUE + epilogue (money 400)");
            Assert.AreEqual("최종 돈 400원", lines[3]);
            CollectionAssert.Contains(lines, "총 기름값 100원");
            Assert.AreEqual("보스 종이 6장 · 꺼진 등불 1개 · 명중 4번 · 용 ★3", lines.Last());
            CollectionAssert.AreEqual(new[] { "처음부터" }, GameTexts.ResultButtons(s));
        }

        [Test]
        public void ResultLines_Bad2_DragonNone_AndLastNightButton()
        {
            var g = Ac01();
            for (int i = 0; i < 9; i++) Waste(g);
            var s = g.Snapshot;
            Assert.AreEqual(EndingIds.FoldedNight, s.EndingId);
            var lines = GameTexts.ResultLines(s);
            var bad2 = EndingCatalog.Find(EndingIds.FoldedNight);
            Assert.AreEqual(bad2.DisplayName, lines[0]);
            Assert.AreEqual(bad2.Text, lines[1]);
            Assert.AreEqual("최종 돈 150원", lines[2], "BAD-2 has no chapter line");
            Assert.AreEqual("실패 0", lines.Single(x => x.StartsWith("실패")), "boss discards are not failures");
            Assert.AreEqual("보스 종이 9장 · 꺼진 등불 0개 · 명중 0번 · 용 없음", lines.Last());
            CollectionAssert.AreEqual(new[] { "마지막 밤 다시 하기", "처음부터" }, GameTexts.ResultButtons(s));
        }

        [Test]
        public void ResultLines_WithoutABoss_HaveNoBossLine()
        {
            var g = new OrigamiGame();
            for (int d = 0; d < 3; d++) Night(g);
            Assert.IsFalse(GameTexts.ResultLines(g.Snapshot).Any(x => x.StartsWith("보스 종이")));
            Assert.IsFalse(GameTexts.ResultLines(Eve(150, new[] { BookIds.B1 }).Snapshot).Any(x => x.StartsWith("보스 종이")));
        }
    }
}
