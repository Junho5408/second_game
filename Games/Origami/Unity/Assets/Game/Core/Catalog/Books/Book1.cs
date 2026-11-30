using System;
using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B1 「첫걸음」 (D-310, D-312, CONTENT §1·§2·§3): plane, house, envelope, hat.
    /// plane and house are the v2 sequences letter for letter (CONTENT C-1, D-312 "v2 D-111 그대로": k = 1 − √2 and
    /// x₀ = 2·tan(π/8) as computed doubles, exactly as in the v2 ModelCatalog).
    /// </summary>
    internal static class Book1
    {
        // D-111 (v2): computed doubles, no rounding.
        private static readonly double K = 1 - Math.Sqrt(2);
        private static readonly double X0 = 2 * Math.Tan(Math.PI / 8);

        internal static BookDraft Create() => new BookDraft("B1", "첫걸음", 0, "접었다 펴기, 자국 자석", null, "#B5452E",
            new[] { Plane(), House(), Envelope(), Hat() });

        // Techniques = CONTENT §1 "접기 개요" without the designer's "v2 그대로(…):" provenance prefix (not player text).
        private static ModelDraft Plane() => Model("plane", "종이비행기", 6, 3, "가운데 자국 → 위 모서리 둘 → 비스듬한 변 둘 → 반", 0,
            new[]
            {
                Cr(V(-1, 1), V(1, 1)),
                F(V(-1, 1), V(0, 0)),
                F(V(1, 1), V(0, 0)),
                F(V(-1, 0), V(0, K)),
                F(V(1, 0), V(0, K)),
                F(V(-X0, -1), V(X0, -1)),
            },
            new[]
            {
                "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요. (Ctrl을 누른 채 놓기)",
                "왼쪽 위 모서리를 가운데 자국 위, 종이 한가운데로 접어요.",
                "오른쪽 위 모서리도 같은 점(왼쪽 모서리 끝)으로 접어요.",
                "왼쪽 비스듬한 변을 가운데 자국에 맞춰 접어요. 접는 선은 위 꼭짓점에서 시작해요.",
                "오른쪽도 똑같이. 모서리를 왼쪽 모서리 끝에 맞춰요.",
                "가운데 자국을 따라 반으로 접어요.",
            });

        private static ModelDraft House() => Model("house", "집", 8, 2, "반 → 자국 둘 → 지붕 둘", 0,
            new[]
            {
                F(V(-1, 1), V(-1, -1)),
                Cr(V(-1, 0), V(1, 0)),
                Cr(V(-1, -1), V(-1, 0)),
                F(V(-1, 0), V(-0.6, -0.8)),
                F(V(1, 0), V(0.6, -0.8)),
            },
            new[]
            {
                "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
                "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 가운데 세로 자국을 만들어요(두 겹 함께).",
                "아래쪽 변을 위쪽 변에 맞춰 접었다 펴서 가로 자국을 만들어요.",
                "왼쪽 위 모서리를 접어 내려요. 접는 선이 위쪽 변의 세로 자국 끝과 왼쪽 변의 가로 자국 끝을 지나요.",
                "오른쪽도 똑같이. 지붕 완성!",
            });

        private static ModelDraft Envelope() => Model("envelope", "편지봉투", 5, 1,
            "비행기 1~3단계: 가운데 자국 → 위 모서리 둘 → 뾰족한 오각형", 0,
            new[]
            {
                Cr(V(-1, 1), V(1, 1)),
                F(V(-1, 1), V(0, 0)),
                F(V(1, 1), V(0, 0)),
            },
            new[]
            {
                "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요.",
                "왼쪽 위 모서리를 가운데 자국 위, 종이 한가운데로 접어요.",
                "오른쪽 위 모서리도 같은 점(왼쪽 모서리 끝)으로 접어요. 뾰족한 봉투 덮개 완성!",
            });

        private static ModelDraft Hat() => Model("hat", "고깔모자", 5, 1, "삼각형 → 가운데 자국 → 직각 꼭짓점을 긴 변 너머로", 0,
            Concat(Tri, Diag, F(C, V(0.2, 0.2))),
            new[]
            {
                "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 모자 챙이에요.",
                "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요. 모자의 한가운데 선이에요.",
                "직각 꼭짓점을 가운데 자국을 따라 긴 변 너머로 접어 올려요. 접는 선은 두 짧은 변 위, 꼭짓점에서 12cm인 곳을 지나요. 고깔모자 완성!",
            });
    }
}
