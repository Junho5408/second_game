using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B6 「여름밤」 (D-310, D-312, CONTENT §1·§2·§3). Book order: blintz, tulip, star, cicada — T9 adds blintz and star.
    /// tulip and cicada are the v2 sequences letter for letter (CONTENT C-1; drop points are the v2 6-digit literals, D-111);
    /// only their base prices changed (tulip 36, cicada 52).
    /// </summary>
    internal static class Book6
    {
        internal static BookDraft Create() => new BookDraft("B6", "여름밤", 200, "방석 기본형, 다이아몬드 기본형, 위 1·2겹", null, "#2E3F7A",
            new[] { Tulip(), Cicada() });

        // Techniques = CONTENT §1 "접기 개요" without the designer's "v2 그대로:" provenance prefix (not player text).
        private static ModelDraft Tulip() => Model("tulip", "튤립", 36, 3, "다이아몬드 기본형 → 위 2겹 꽃잎 둘", 45,
            new[]
            {
                F(V(1, 1), C),
                F(V(-1, 1), C),
                F(V(1, -1), C),
                F(C, V(0.689655, -0.275862), false, 2),
                F(C, V(-0.275862, 0.689655), false, 2),
            },
            new[]
            {
                "대각선으로 반 접어 삼각형을 만들어요.",
                "왼쪽 위 꼭짓점을 직각 꼭짓점에 맞춰 접어요.",
                "오른쪽 꼭짓점도 같은 점으로. 작은 정사각형(다이아몬드 기본형)이 돼요.",
                "맨 위 덮개(2겹)만 집어서 끝을 오른쪽 바깥으로 접어 꽃잎을 만들어요. 접는 선은 오른쪽 아래 꼭짓점에서 가운데 대각선 위 (−0.3,−0.3)(꼭짓점 C에서 대각선을 따라 9.9cm)을 지나요. 아래 바닥은 그대로!",
                "남은 덮개(2겹)도 똑같이. 접는 선은 왼쪽 위 꼭짓점과, 첫 꽃잎 접는 선이 대각선과 만난 점을 지나요.",
            });

        private static ModelDraft Cicada() => Model("cicada", "매미", 52, 4,
            "다이아몬드 → 자국 둘 → 위 2겹 날개 둘 → 머리 → 옆 둘 산접기", 45,
            new[]
            {
                F(V(1, 1), C),
                F(V(-1, 1), C),
                F(V(1, -1), C),
                Cr(V(-1, 0), V(0, -1)),
                Cr(V(-1, 0), V(0, 0)),
                F(C, V(0.453858, -0.108926), false, 2),
                F(C, V(-0.108926, 0.453858), false, 2),
                F(C, V(-0.38, -0.38)),
                F(V(-1, 0), V(-0.5, -0.5), true),
                F(V(0, -1), V(-0.5, -0.5), true),
            },
            new[]
            {
                "대각선으로 반 접어 삼각형.",
                "왼쪽 위 꼭짓점을 직각 꼭짓점 C에 맞춰요.",
                "오른쪽 꼭짓점도 C로. 다이아몬드 기본형.",
                "다이아몬드를 대각선으로 반 접었다 펴서 몸통 가운데 자국을 만들어요.",
                "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 세로 자국을 만들어요. 두 자국이 가운데 (−0.5,−0.5)에서 만나요(9·10단계 기준점).",
                "맨 위 덮개(2겹)만 집어 끝 C를 오른쪽 바깥으로 접어 날개를 만들어요. 접는 선은 오른쪽 아래 꼭짓점에서 대각선 자국 위 (−0.38,−0.38)(C에서 대각선을 따라 8.8cm)을 지나요. 아래 바닥은 그대로!",
                "남은 덮개(2겹)로 반대쪽 날개. 접는 선은 왼쪽 위 꼭짓점과, 첫 날개 선이 대각선 자국과 만난 점을 지나요.",
                "머리: 바닥에 남은 C 끝을 두 날개 선이 만난 점까지 접어 올려요.",
                "왼쪽 옆 꼭짓점을 뒤로 접어 두 자국이 만나는 가운데 점에 맞춰요.",
                "오른쪽 옆도 뒤로 같은 점에 맞춰요. 매미 완성!",
            });
    }
}
