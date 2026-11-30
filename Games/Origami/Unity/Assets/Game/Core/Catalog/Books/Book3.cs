using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B3 「동물 얼굴」 (D-310, D-312, CONTENT §1·§2·§3). Book order: rabbit, fox, cat, dog — T7 adds rabbit, fox, cat before dog.
    /// dog is the v2 sequence letter for letter (CONTENT C-1). The contents page carries the S4 margin note (CONTENT §3.4).
    /// </summary>
    internal static class Book3
    {
        internal static BookDraft Create() => new BookDraft("B3", "동물 얼굴", 60, "삼각형 기본형, 기준 자국", "S4", "#C08A2E",
            new[] { Dog() });

        // Techniques = CONTENT §1 "접기 개요" without the designer's "v2 그대로:" provenance prefix (not player text).
        private static ModelDraft Dog() => Model("dog", "강아지 얼굴", 18, 3, "삼각형 → 자국 둘 → 귀 둘 → 턱", 0,
            new[]
            {
                F(V(1, 1), C),
                Cr(V(-1, 1), V(1, -1)),
                Cr(C, V(0, 0)),
                F(V(-1, 1), V(-1.4, 0.0)),
                F(V(1, -1), V(0.0, -1.4)),
                F(C, V(-0.5, -0.5)),
            },
            new[]
            {
                "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 강아지 머리 윗선이에요.",
                "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요.",
                "아래 꼭짓점을 긴 변 가운데에 맞춰 접었다 펴서 가로 자국을 만들어요.",
                "왼쪽 꼭짓점을 바깥 아래로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 5.8cm 지점부터 긴 변 가운데 바로 옆(0.5cm)까지.",
                "오른쪽 귀도 똑같이.",
                "아래 꼭짓점을 두 자국이 만나는 점까지 접어 올려 턱을 만들어요.",
            });
    }
}
