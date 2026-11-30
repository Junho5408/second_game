using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B5 「연 접기」 (D-310, D-312, CONTENT §1·§2·§3; price 200, CONTENT C-7): icecream, tie, penguin, bird (T8, ORIGAMI-049).
    /// Every model starts with <see cref="BookAuthoring.Kite"/>, whose drop point is the exact (t, t), t = √2 − 1 (CONTENT §0 C-5);
    /// the remaining drop points are the CONTENT §2 literals. No 위 N겹 step; bird step 5 is the only mountain fold.
    /// </summary>
    internal static class Book5
    {
        internal static BookDraft Create() => new BookDraft("B5", "연 접기", 200, "연 기본형, 기준점에 맞춘 꼭짓점", null, "#7A4E8C",
            new[] { IceCream(), Tie(), Penguin(), Bird() });

        // Python: _KITE + [Cr(TR, C), _fl((0.2, 0.8), (0.8, 0.2), TR)] → drop (0, 0)
        private static ModelDraft IceCream() => Model("icecream", "아이스크림", 26, 2, "연 기본형 → 가로 자국 → 위 꼭짓점을 두 자국의 교차점으로", 0,
            Concat(Kite, Cr(TR, C), F(TR, O)),
            new[]
            {
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                "위 꼭짓점(오른쪽 위 모서리)을 아래 꼭짓점에 맞춰 접었다 펴요. 가로지르는 자국이 대각선 자국과 만나는 점이 다음 단계의 기준점이에요.",
                "위 꼭짓점을 두 자국이 만나는 점까지 접어 내려요. 아이스크림 완성!",
            });

        // Python: _KITE + [Cr(TR, C), _fl((−0.3, 0.5), (0.5, −0.3), TR)] → drop (−0.8, −0.8)
        private static ModelDraft Tie() => Model("tie", "넥타이", 28, 3, "연 기본형 → 가로 자국 → 위 꼭짓점을 아래 꼭짓점 가까이로", 0,
            Concat(Kite, Cr(TR, C), F(TR, V(-0.8, -0.8))),
            new[]
            {
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                "위 꼭짓점을 아래 꼭짓점에 맞춰 접었다 펴서 가로지르는 자국을 만들어요.",
                "위 꼭짓점을 대각선 자국을 따라 아래 꼭짓점 2.8cm 앞까지 접어 내려요. 접는 선은 가로 자국보다 1.4cm 위에 나란히 지나요. 넥타이 완성!",
            });

        // Python: _KITE + [_fl((−0.7, −0.1), (−0.1, −0.7), C)] → drop (0.2, 0.2)
        private static ModelDraft Penguin() => Model("penguin", "펭귄", 30, 1, "연 기본형 → 아래 꼭짓점을 한가운데 너머로(부리)", 0,
            Concat(Kite, F(C, V(0.2, 0.2))),
            new[]
            {
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                "아래 꼭짓점을 대각선 자국을 따라 접어 올려 부리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데에서 2.8cm 더 간 곳이에요. 펭귄 완성!",
            });

        // Python: _KITE + [_KHALF, _fl((−0.45, −0.45), (−0.15, −0.75), C, 0, True)] → drop (0.1, 0.1), mountain
        private static ModelDraft Bird() => Model("bird", "새", 34, 2, "연 기본형 → 대각선으로 반 → 아래 꼭짓점 산접기(머리)", 0,
            Concat(Kite, KiteHalf, F(C, V(0.1, 0.1), true)),
            new[]
            {
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                "연을 대각선 자국을 따라 반으로 접어요. 오른쪽 옆 꼭짓점을 위쪽 옆 꼭짓점에 맞춰요.",
                "아래 꼭짓점을 뒤로 산접기해 머리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데에서 1.4cm 더 간 곳이에요. 새 완성!",
            });
    }
}
