using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Recognition;
using Origami.Core.Run;
using Origami.Core.Tutorial;

namespace Origami.Core.Texts
{
    /// <summary>
    /// All Korean display texts of the workshop (C-370 v3; sources FEATURE_SPECS F-010~F-013, R-012, R-018, CONTENT §6·§8).
    /// Pure functions. Numbers use <see cref="CultureInfo.InvariantCulture"/> without separators. Grades are written "★n" (n = 1..3),
    /// book titles "「name」" (<see cref="BookTitle"/>). Line formats are the C-370 "줄 형식" table.
    /// </summary>
    public static class GameTexts
    {
        public const string WalkHint = "WASD/방향키로 걸어 작업 테이블로 가세요";
        public const string TakeSheetHint = "Space: 종이 꺼내기";
        public const string PostTutorialHint = "이제부터 접는 법은 책에서만 볼 수 있어요. 앉아서 B 또는 책장에서 E";

        /// <summary>[T6] F-013 one-time hint on the day-13 morning (ScreenFlow.BossEveHintVisible).</summary>
        public const string BossEveHint = "테이블에서 E: 마지막 밤";

        /// <summary>[T6] F-016 phase 2: the dragon finished ★1 (Info message of ScreenFlow).</summary>
        public const string DragonTooWeak = "아직 모자라";

        private const string CreaseGuideSuffix = " — Ctrl을 누른 채 놓으세요";

        private static readonly string[] ChapterNames = { "빚", "귀와 꼬리", "지느러미와 날개", "머리", "마지막 주름" };

        /// <summary>Catalogue display name; "" for null/unknown IDs.</summary>
        public static string ModelName(string modelId)
        {
            var m = ModelCatalog.Find(modelId);
            return m == null ? "" : m.DisplayName;
        }

        /// <summary>[T5] "「첫걸음」" … (BOSS "「마지막 쪽」"); "" for null/unknown IDs.</summary>
        public static string BookTitle(string bookId)
        {
            var b = BookCatalog.Find(bookId);
            return b == null ? "" : "「" + b.DisplayName + "」";
        }

        /// <summary>[T5] 1 「빚」, 2 「귀와 꼬리」, 3 「지느러미와 날개」, 4 「머리」, 5 「마지막 주름」 (R-005).</summary>
        /// <exception cref="ArgumentOutOfRangeException">chapter not in 1..5.</exception>
        public static string ChapterName(int chapter)
        {
            if (chapter < 1 || chapter > RunCalendar.FinalChapter) throw new ArgumentOutOfRangeException(nameof(chapter));
            return "「" + ChapterNames[chapter - 1] + "」";
        }

        /// <summary>
        /// F-013 rejection text (shown 2 s); "" for reasons that are silently ignored (NoSheet, NoGuide, WrongMode, UnknownTarget,
        /// UnknownBook, NoRetry, RunEnded, None). InvalidFold → <see cref="FoldTexts.ErrorMessage"/>. = mode Seated.
        /// </summary>
        public static string RejectMessage(RejectReason reason, FoldError foldError) =>
            RejectMessage(reason, foldError, WorkshopMode.Seated);

        /// <summary>
        /// [T6] As <see cref="RejectMessage(RejectReason, FoldError)"/>, except NoSheetsLeft in mode Boss: "종이가 더 없어요"
        /// (F-013 AC-01). Callers pass the snapshot mode at the time of the rejection.
        /// </summary>
        public static string RejectMessage(RejectReason reason, FoldError foldError, WorkshopMode mode)
        {
            if (reason == RejectReason.NoSheetsLeft && mode == WorkshopMode.Boss) return "종이가 더 없어요";
            switch (reason)
            {
                case RejectReason.SheetOnTable: return "테이블 위 종이를 먼저 완성하거나 버리세요";
                case RejectReason.NoSheetsLeft: return "오늘은 종이를 다 썼어요. 침대에서 쉬세요";
                case RejectReason.NotEnoughMoney: return "돈이 모자라요";
                case RejectReason.NoFolds: return "아직 접지 않았어요";
                case RejectReason.NothingToUndo: return "되돌릴 것이 없어요";
                case RejectReason.AlreadyOwned: return "이미 가지고 있어요";
                case RejectReason.NotAvailable: return "아직 볼 수 없어요";
                case RejectReason.InvalidFold: return FoldTexts.ErrorMessage(foldError);
                default: return "";
            }
        }

        /// <summary>
        /// HUD of the snapshot (F-013, C-370): "{d}일차 / 12" (day 13 "마지막 밤"), "돈 {M}원", [1~12] "오늘 남은 종이 {n} / 6",
        /// [popular book] "오늘의 인기: 「…」", [next quota] "다음 빚: {N}일 밤 {Q}원", [seated / boss with a sheet] "접은 횟수 {f} · 자국 {c}",
        /// [T6, mode Boss] "보스 종이 {n} · 등불 {l} · 손님 {hp}" (and the boss values; not boss → false / 0).
        /// </summary>
        /// <exception cref="ArgumentNullException">s is null.</exception>
        public static HudData Hud(GameSnapshot s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            bool lastNight = s.Day == RuleConstants.BossDay;
            string popular = BookTitle(s.PopularBookId);
            var quota = s.NextQuota;
            var lines = new List<string>
            {
                lastNight ? "마지막 밤" : Num(s.Day) + "일차 / " + Num(RuleConstants.WorkDays),
                "돈 " + Won(s.Money),
            };
            if (!lastNight) lines.Add("오늘 남은 종이 " + Num(s.SheetsLeft) + " / " + Num(RuleConstants.DailySheets));
            if (s.PopularBookId != null) lines.Add("오늘의 인기: " + popular);
            if (quota != null) lines.Add("다음 빚: " + Num(quota.Night) + "일 밤 " + Won(quota.Amount));
            bool boss = s.Mode == WorkshopMode.Boss && s.Boss != null;
            if ((s.Mode == WorkshopMode.Seated || boss) && s.Sheet != null)
                lines.Add("접은 횟수 " + Num(s.Sheet.FoldCount) + " · 자국 " + Num(s.Sheet.CreaseCount));
            if (boss)
                lines.Add("보스 종이 " + Num(s.Boss.SheetsLeft) + " · 등불 " + Num(s.Boss.Lamps) + " · 손님 " + Num(s.Boss.Hp));
            return new HudData(s.Day, s.Money, s.SheetsLeft, popular, s.PopularBookId, quota, boss,
                boss ? s.Boss.SheetsLeft : 0, boss ? s.Boss.Lamps : 0, boss ? s.Boss.Hp : 0, lines);
        }

        /// <summary>= <see cref="InteractPrompt(string, int)"/>(target, 1).</summary>
        public static string InteractPrompt(string target) => InteractPrompt(target, 1);

        /// <summary>
        /// [T5] "E: 앉기" / "E: 책 읽기" / "E: 판매대 보기" / "E: 잠자기" / "E: 편지 보기" (door); on day 13 the table is
        /// "E: 마지막 밤" and the bed "" (R-004). "" for anything else (Ordinal).
        /// </summary>
        public static string InteractPrompt(string target, int day)
        {
            bool lastNight = day == RuleConstants.BossDay;
            switch (target)
            {
                case InteractTargets.Table: return lastNight ? "E: 마지막 밤" : "E: 앉기";
                case InteractTargets.Bookshelf: return "E: 책 읽기";
                case InteractTargets.Counter: return "E: 판매대 보기";
                case InteractTargets.Bed: return lastNight ? "" : "E: 잠자기";
                case InteractTargets.Door: return "E: 편지 보기";
                default: return "";
            }
        }

        /// <summary>R-012: "이름 ★n (일치도 xx%)" or "구겨진 종이 (가장 비슷한 작품: 이름 xx%)" ("구겨진 종이" when there is no candidate).</summary>
        /// <exception cref="ArgumentNullException">r is null.</exception>
        public static string RecognitionLine(RecognitionResult r)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            if (r.IsPiece) return ModelName(r.ModelId) + " " + Stars(r.Grade) + " (일치도 " + Num(r.Percent) + "%)";
            if (r.BestModelId == null) return "구겨진 종이";
            return "구겨진 종이 (가장 비슷한 작품: " + ModelName(r.BestModelId) + " " + Num(r.Percent) + "%)";
        }

        /// <summary>F-006 step title "종이비행기 n / 6" (+ " — Ctrl을 누른 채 놓으세요" for a crease step).</summary>
        /// <exception cref="ArgumentNullException">step is null.</exception>
        public static string GuideTitle(GuideStep step)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            string title = ModelName(ModelIds.Plane) + " " + Num(step.Number) + " / " + Num(PlaneGuide.StepCount);
            return step.Kind == FoldStepKind.Crease ? title + CreaseGuideSuffix : title;
        }

        /// <summary>
        /// Settlement screen lines (R-016, F-011, C-370): "{d}일차 정산", per sale "{이름} ★{n} {k}번째 {P}원" (+ " (인기)") or
        /// "팔린 작품이 없어요", "합계 {T}원", [Paid] "빚 {Q}원 냄 → 남은 돈 {M}원" / [Failed] "빚 {Q}원 — 모자람 {S}원",
        /// "정산 후 돈 {M}원", then "내일의 인기: 「…」" / "마지막 밤이 밝아요" / "빚을 갚지 못했어요" / "돈이 모자라 공방 문을 닫았어요".
        /// </summary>
        /// <exception cref="ArgumentNullException">r is null.</exception>
        public static IReadOnlyList<string> SettlementLines(SettlementResult r)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            var lines = new List<string> { Num(r.SettledDay) + "일차 정산" };
            foreach (var sale in r.Lines)
                lines.Add(ModelName(sale.ModelId) + " " + Stars(sale.Grade) + " " + Num(sale.CopyIndex) + "번째 " + Won(sale.Price) +
                          (sale.Popular ? " (인기)" : ""));
            if (r.Lines.Count == 0) lines.Add("팔린 작품이 없어요");
            lines.Add("합계 " + Won(r.Total));
            if (r.Quota != null && r.Quota.Status == QuotaStatus.Paid)
                lines.Add("빚 " + Won(r.Quota.Quota.Amount) + " 냄 → 남은 돈 " + Won(r.MoneyAfter));
            else if (r.Quota != null && r.Quota.Status == QuotaStatus.Failed)
                lines.Add("빚 " + Won(r.Quota.Quota.Amount) + " — 모자람 " + Won(r.Quota.Shortfall));
            lines.Add("정산 후 돈 " + Won(r.MoneyAfter));
            switch (r.EndReason)
            {
                case RunEndReason.QuotaFailed: lines.Add("빚을 갚지 못했어요"); break;
                case RunEndReason.Bankrupt: lines.Add("돈이 모자라 공방 문을 닫았어요"); break;
                default:
                    lines.Add(r.NextDay == RuleConstants.BossDay ? "마지막 밤이 밝아요" : "내일의 인기: " + BookTitle(r.NextPopularBookId));
                    break;
            }
            return ReadOnly(lines);
        }

        /// <summary>
        /// Counter screen lines (F-011, C-370): "{d}일차 판매대" (13 "마지막 밤 판매대"), [popular] "오늘의 인기: 「…」", per piece
        /// "{이름} ★{n} 일치도 {xx}% · {k}번째 · 오늘 팔면 {P}원" (P = <see cref="DisplayedPiece.Price"/>) or "진열된 작품이 없어요"
        /// (13 "오늘 밤은 팔지 않아요"), [1~12] "합계 예상 {N}원", [T6, 13] "등불 기름 100원" (bought: "등불 기름 있음").
        /// </summary>
        /// <exception cref="ArgumentNullException">s is null.</exception>
        public static IReadOnlyList<string> CounterLines(GameSnapshot s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            bool lastNight = s.Day == RuleConstants.BossDay;
            var lines = new List<string> { lastNight ? "마지막 밤 판매대" : Num(s.Day) + "일차 판매대" };
            if (s.PopularBookId != null) lines.Add("오늘의 인기: " + BookTitle(s.PopularBookId));
            int total = 0;
            foreach (var piece in s.Display)
            {
                total += piece.Price;
                lines.Add(ModelName(piece.ModelId) + " " + Stars(piece.Grade) + " 일치도 " + Num(piece.Percent) + "% · " +
                          Num(piece.CopyIndex) + "번째 · 오늘 팔면 " + Won(piece.Price));
            }
            if (s.Display.Count == 0) lines.Add(lastNight ? "오늘 밤은 팔지 않아요" : "진열된 작품이 없어요");
            if (!lastNight) lines.Add("합계 예상 " + Won(total));
            else lines.Add(s.LampOil ? "등불 기름 있음" : "등불 기름 " + Won(RuleConstants.LampOilPrice));
            return ReadOnly(lines);
        }

        /// <summary>
        /// Result screen lines (R-020, F-012, C-370): [ending] name, text, [BAD-1] "{N}장 「…」에서 멈췄어요", [epilogue] the epilogue
        /// line; "최종 돈 {M}원"; per model in catalogue order with a completion or a sale "{이름}: ★3 a · ★2 b · ★1 c · 판매 s" (none:
        /// "완성한 작품이 없어요"); "실패 N", "총 판매액 N원", "총 종이값 N원", "총 책값 N원", "총 기름값 N원", "낸 빚 {count}번 · {total}원",
        /// "다시 하기 {N}번", [T6, the boss started] "보스 종이 {used}장 · 꺼진 등불 {lost}개 · 명중 {hits}번 · 용 {★n 또는 없음}".
        /// </summary>
        /// <exception cref="ArgumentNullException">s is null.</exception>
        public static IReadOnlyList<string> ResultLines(GameSnapshot s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var lines = new List<string>();
            var ending = s.EndingId == null ? null : EndingCatalog.Find(s.EndingId);
            if (ending != null)
            {
                lines.Add(ending.DisplayName);
                lines.Add(ending.Text);
                if (string.Equals(ending.Id, EndingIds.Debt, StringComparison.Ordinal))
                    lines.Add(Num(s.RetryChapter) + "장 " + ChapterName(s.RetryChapter) + "에서 멈췄어요");
                if (s.Epilogue) lines.Add(EndingCatalog.EpilogueText);
            }
            lines.Add("최종 돈 " + Won(s.Money));
            int modelLines = 0;
            foreach (var m in ModelCatalog.Models)
            {
                var c = s.Completions;
                int sold = s.Sales.Get(m.Id);
                if (c.Total(m.Id) == 0 && sold == 0) continue;
                lines.Add(m.DisplayName + ": ★3 " + Num(c.Get(m.Id, Grade.Star3)) + " · ★2 " + Num(c.Get(m.Id, Grade.Star2)) +
                          " · ★1 " + Num(c.Get(m.Id, Grade.Star1)) + " · 판매 " + Num(sold));
                modelLines++;
            }
            if (modelLines == 0) lines.Add("완성한 작품이 없어요");
            lines.Add("실패 " + Num(s.FailureCount));
            lines.Add("총 판매액 " + Won(s.TotalSales));
            lines.Add("총 종이값 " + Won(s.TotalPaperCost));
            lines.Add("총 책값 " + Won(s.TotalBookCost));
            lines.Add("총 기름값 " + Won(s.TotalOilCost));
            lines.Add("낸 빚 " + Num(s.QuotasPaidCount) + "번 · " + Won(s.QuotasPaidTotal));
            lines.Add("다시 하기 " + Num(s.RetryCount) + "번");
            if (s.Boss != null)
                lines.Add("보스 종이 " + Num(s.Boss.SheetsUsed) + "장 · 꺼진 등불 " + Num(s.Boss.LampsLost) + "개 · 명중 " + Num(s.Boss.Hits) +
                          "번 · 용 " + (s.Boss.DragonGrade == Grade.None ? "없음" : Stars(s.Boss.DragonGrade)));
            return ReadOnly(lines);
        }

        /// <summary>
        /// [T5] Result buttons (F-012, A3-17 — the first one is Enter): BAD-1 ["이 장 다시 하기 ({N}장)", "처음부터"],
        /// BAD-2 ["마지막 밤 다시 하기", "처음부터"], TRUE / GOOD ["처음부터"]; empty while the run is not over.
        /// </summary>
        /// <exception cref="ArgumentNullException">s is null.</exception>
        public static IReadOnlyList<string> ResultButtons(GameSnapshot s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var buttons = new List<string>();
            if (s.IsEnded)
            {
                if (string.Equals(s.EndingId, EndingIds.Debt, StringComparison.Ordinal))
                    buttons.Add("이 장 다시 하기 (" + Num(s.RetryChapter) + "장)");
                else if (string.Equals(s.EndingId, EndingIds.FoldedNight, StringComparison.Ordinal))
                    buttons.Add("마지막 밤 다시 하기");
                buttons.Add("처음부터");
            }
            return ReadOnly(buttons);
        }

        private static string Stars(Grade grade) => grade == Grade.None ? "" : "★" + Num((int)grade);

        private static string Num(int v) => v.ToString(CultureInfo.InvariantCulture);

        private static string Won(int v) => Num(v) + "원";

        private static IReadOnlyList<string> ReadOnly(List<string> lines) => new ReadOnlyCollection<string>(lines.ToArray());
    }
}
