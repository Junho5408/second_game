using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Origami.Core.Book;
using Origami.Core.Folding;
using Origami.Core.Run;

namespace Origami.Runtime.Book
{
    /// <summary>
    /// Fixed book wording (DECISIONS "책·대화상자 고정 문구", review ORIGAMI-011 W-2; v3 C-392). The CONTENT §3 sentences
    /// (<see cref="Sealed"/>, <see cref="CompletePrice"/>, <see cref="Buy"/>) are copied verbatim from the spec and checked as strings by
    /// the PlayMode tests; the next-quota line uses the HUD form of C-370 ("다음 빚: N일 밤 Q원"). The other labels are presentation
    /// only. Numbers use the invariant culture.
    /// </summary>
    internal static class BookTexts
    {
        /// <summary>CONTENT §3.2 (v3): the only content of every page except 0 of a book that is not owned.</summary>
        public const string Sealed = "봉인됨 — 이 책을 사세요";

        /// <summary>CONTENT §3.2 / F-008 buy button on a locked book's cover (page 0).</summary>
        public const string Buy = "사기";

        /// <summary>CONTENT §3.2: the complete page of the BOSS pages ("스승의 용") instead of the sale price.</summary>
        public const string MasterDragon = "스승의 용";

        public const string SymbolsTitle = "접기 기호";
        public const string PrevButton = "← 앞";
        public const string NextButton = "뒤 →";

        /// <summary>Label of the BOSS spine (the shelf spines show the book number 1–6).</summary>
        public const string BossSpineLabel = "용";

        /// <summary>Row labels of the page-1 symbol picture (CONTENT §3.2 "1쪽 접기 기호"), top to bottom.</summary>
        public static readonly IReadOnlyList<string> SymbolLabels = new[]
        {
            "골접기 — 긴 점선 (— — —)",
            "산접기 — 점-선 (—·—·)",
            "접었다 펴기 — 점선 + 왕복 화살표 (Ctrl을 누른 채 놓기)",
            "위 n겹만 — 화살표 꼬리에 \"n겹\" (끄는 중 휠)",
            "자국 선 — 가는 실선",
            "자석 기준점 — 작은 원",
        };

        /// <summary>CONTENT §3.2 complete page: "판매대에서 기본 N원".</summary>
        public static string CompletePrice(int basePrice) => "판매대에서 기본 " + Won(basePrice);

        /// <summary>"N원".</summary>
        public static string Won(int amount) => Num(amount) + "원";

        /// <summary>Book title "「이름」" (page 0).</summary>
        public static string BookTitle(string name) => "「" + (name ?? "") + "」";

        /// <summary>Page 0 "가르치는 것" line: "기법: …"; "" when the book has none (BOSS).</summary>
        public static string Teaches(string teaches) => string.IsNullOrEmpty(teaches) ? "" : "기법: " + teaches;

        /// <summary>Locked cover: the book price "책값 N원" (F-007 AC-09 "30").</summary>
        public static string BookPrice(int price) => "책값 " + Won(price);

        /// <summary>Locked cover: the next quota "다음 빚: N일 밤 Q원" (C-370 HUD form; F-007 AC-09 "3 · 30"); "" without a quota.</summary>
        public static string NextQuota(QuotaInfo q) => q == null ? "" : "다음 빚: " + Num(q.Night) + "일 밤 " + Won(q.Amount);

        /// <summary>Contents button of a readable book: "이름  N쪽" (the cover page inside the book).</summary>
        public static string ContentsLabel(ContentsEntry e) => e.Name + "  " + Num(e.CoverPage) + "쪽";

        public static string Stars(int n)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < n; i++) sb.Append('★');
            return sb.ToString();
        }

        public static string Difficulty(int n) => "난이도 " + Stars(n);
        public static string ActionCount(int n) => "동작 " + Num(n) + "번";
        public static string Techniques(string t) => "기법: " + (t ?? "");
        public static string BasePrice(int n) => "기본가 " + Won(n);
        public static string Money(int n) => "가진 돈 " + Won(n);
        public static string CompleteTitle(string name) => name + " 완성";
        public static string PageNumber(int page) => Num(page);

        /// <summary>"위 n겹" for top-n folds (also drawn in the diagram), "" for whole-stack folds.</summary>
        public static string LayerLabel(int layers) => layers > 0 ? "위 " + Num(layers) + "겹" : "";

        /// <summary>Action summary of a step: "골접기 · 전체", "산접기 · 위 2겹", "접었다 펴기 · 전체".</summary>
        public static string ActionLine(FoldStep step)
        {
            string kind = step.Kind == FoldStepKind.Crease ? "접었다 펴기" : step.Mountain ? "산접기" : "골접기";
            return kind + " · " + (step.Layers > 0 ? LayerLabel(step.Layers) : "전체");
        }

        private static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
