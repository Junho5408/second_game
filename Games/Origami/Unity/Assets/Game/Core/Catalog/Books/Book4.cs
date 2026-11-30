using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B4 「바다」 (D-310, D-312, CONTENT §1·§2·§3): sailboat, fish, whale, boat (T8, ORIGAMI-049).
    /// Drop points are the CONTENT §2 literals or the exact t expressions of D-312 (whale = kite base + kite folded in half).
    /// fish carries the D16 landmark crease (step 3, DECISIONS 2026-11-30 "v3 대조 판정 3", CONTENT §0 C-3);
    /// sailboat step 3 is the only 위 N겹 step (위 1겹, CONTENT §4.2); fish and boat are 전체 겹 (CONTENT §0 C-6).
    /// </summary>
    internal static class Book4
    {
        internal static BookDraft Create() => new BookDraft("B4", "바다", 100, "위 1겹만 접기, 연 기본형 맛보기", null, "#2F8A6E",
            new[] { Sailboat(), Fish(), Whale(), Boat() });

        // Python: _TRI + [_DIAG, _fl(_on(C, _A, 0.68), _on(C, _B, 0.68), C, 1)] → drop (0.36, 0.36), 위 1겹
        private static ModelDraft Sailboat() => Model("sailboat", "돛단배", 20, 1, "삼각형 → 가운데 자국 → 위 1겹만 긴 변 너머로(돛)", 0,
            Concat(Tri, Diag, F(C, V(0.36, 0.36), false, 1)),
            new[]
            {
                "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 배 바닥이에요.",
                "삼각형을 반으로 접었다 펴서 가운데 자국(돛대)을 만들어요.",
                "맨 위 1겹만 집어 직각 꼭짓점을 가운데 자국을 따라 긴 변 너머로 접어요. 접는 선은 두 짧은 변 위, 꼭짓점에서 13.6cm인 곳을 지나요. 아래 겹은 그대로 — 돛단배 완성!",
            });

        // Python: [F(A, C), F(B, C), Cr((−1, 0), (0, −1)), _fl((−0.85, 0.15), (0.15, −0.85), C)] → drop (0.3, 0.3)
        private static ModelDraft Fish() => Model("fish", "물고기", 22, 1, "네 겹 정사각형 → 대각선 자국 → 모서리를 반대쪽 모서리 너머로(꼬리)", 0,
            new[]
            {
                F(A, C),
                F(B, C),
                Cr(V(-1, 0), V(0, -1)),
                F(C, V(0.3, 0.3)),
            },
            new[]
            {
                "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요.",
                "오른쪽 변을 왼쪽 변에 맞춰 한 번 더 반으로 접어요. 작은 정사각형이 돼요.",
                "작은 정사각형의 왼쪽 위 모서리를 오른쪽 아래 모서리에 맞춰 접었다 펴요. 왼쪽 아래에서 오른쪽 위로 가는 대각선 자국이 꼬리의 가운데 선이에요.",
                "왼쪽 아래 모서리를 대각선 자국을 따라 반대쪽 모서리 너머까지 접어 꼬리를 만들어요. 접는 선은 오른쪽 변의 아래에서 3cm, 위쪽 변의 왼쪽에서 3cm인 곳을 지나요. 물고기 완성!",
            });

        // Python: _KITE + [_KHALF]
        private static ModelDraft Whale() => Model("whale", "고래", 24, 2, "연 기본형 → 대각선으로 반", 0,
            Concat(Kite, KiteHalf),
            new[]
            {
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요. 왼쪽 아래에서 오른쪽 위로 가는 자국이 생겨요.",
                "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                "아래쪽 변도 대각선 자국에 맞춰 접어요. 모서리 끝이 첫 모서리 끝과 만나요. 연 모양(연 기본형)이에요.",
                "연을 대각선 자국을 따라 반으로 접어요. 오른쪽 옆 꼭짓점을 위쪽 옆 꼭짓점에 맞춰요. 고래 완성!",
            });

        // Python: _HALF + [F((−1, 0), (−0.6, −0.8)), F((1, 0), (0.6, −0.8)), _fl(…, C) → (−0.35, −0.35), _fl(…, B) → (0.35, −0.35)]
        private static ModelDraft Boat() => Model("boat", "통통배", 28, 3, "집의 지붕(자국 없이) → 아래 모서리 둘을 안쪽으로(뱃머리)", 0,
            Concat(Half, F(V(-1, 0), V(-0.6, -0.8)), F(V(1, 0), V(0.6, -0.8)), F(C, V(-0.35, -0.35)), F(B, V(0.35, -0.35))),
            new[]
            {
                "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
                "왼쪽 위 모서리를 접어 내려요. 끝을 왼쪽 변에서 4cm, 아래쪽 변에서 2cm인 곳에 놓아요(접는 선은 위쪽 변 가운데를 지나요).",
                "오른쪽 위 모서리도 똑같이 접어 내려요. 지붕 모양이 돼요.",
                "왼쪽 아래 모서리를 안쪽 위로 접어 뱃머리를 만들어요. 접는 선은 아래쪽 변의 왼쪽 끝에서 6.5cm인 곳을 지나 대각선 방향으로 가요.",
                "오른쪽 아래 모서리도 똑같이 접어요. 통통배 완성!",
            });
    }
}
