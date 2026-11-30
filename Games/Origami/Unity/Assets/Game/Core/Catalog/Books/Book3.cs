using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B3 「동물 얼굴」 (D-310, D-312, CONTENT §1·§2·§3). Book order: rabbit, fox, cat, dog [T7: rabbit, fox, cat].
    /// dog is the v2 sequence letter for letter (CONTENT C-1). The contents page carries the S4 margin note (CONTENT §3.4).
    /// The new drop points are the CONTENT §2 literals (Python <c>_fl</c> 6-digit values), written exactly (D-312).
    /// </summary>
    internal static class Book3
    {
        internal static BookDraft Create() => new BookDraft("B3", "동물 얼굴", 60, "삼각형 기본형, 기준 자국", "S4", "#C9952F",
            new[] { Rabbit(), Fox(), Cat(), Dog() });

        // Techniques = CONTENT §1 "접기 개요".
        private static ModelDraft Rabbit() => Model("rabbit", "토끼", 15, 2, "삼각형 → 가운데 자국 → 두 꼭짓점을 바깥으로(귀)", 0,
            Concat(Tri, Diag, F(A, V(-1.362353, 0.430588)), F(B, V(0.430588, -1.362353))),
            new[]
            {
                "대각선으로 반 접어 삼각형을 만들어요.",
                "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요. 두 귀를 똑같이 세울 기준선이에요.",
                "왼쪽 위 꼭짓점을 바깥으로 접어 귀를 세워요. 접는 선은 짧은 변 위 꼭짓점에서 4cm인 곳부터 긴 변 가운데를 1.4cm 지난 곳까지예요.",
                "오른쪽 꼭짓점도 가운데 자국을 사이에 두고 똑같이 접어요. 토끼 완성!",
            });

        private static ModelDraft Fox() => Model("fox", "여우", 16, 1, "삼각형 → 두 꼭짓점을 안쪽으로(귀) → 직각 꼭짓점을 긴 변 가운데로", 0,
            Concat(Tri, F(A, V(-0.28, -0.44)), F(B, V(-0.44, -0.28)), F(C, O)),
            new[]
            {
                "대각선으로 반 접어 삼각형을 만들어요.",
                "왼쪽 위 꼭짓점을 안쪽 아래로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 9cm인 곳부터 긴 변 위 꼭짓점에서 8.5cm인 곳까지예요.",
                "오른쪽 꼭짓점도 똑같이 안쪽으로 접어요.",
                "직각 꼭짓점을 긴 변 한가운데까지 접어 올려 얼굴을 만들어요. 여우 완성!",
            });

        private static ModelDraft Cat() => Model("cat", "고양이", 17, 1, "삼각형 → 직각 꼭짓점 산접기 → 두 꼭짓점을 안쪽으로(귀)", 0,
            Concat(Tri, F(C, V(-0.4, -0.4), mountain: true), F(A, V(-0.446154, 0.169231)), F(B, V(0.169231, -0.446154))),
            new[]
            {
                "대각선으로 반 접어 삼각형을 만들어요.",
                "직각 꼭짓점을 뒤로 산접기해요. 접는 선은 두 짧은 변 위, 꼭짓점에서 6cm인 곳을 지나요.",
                "왼쪽 위 꼭짓점을 안쪽으로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 6cm인 곳부터 긴 변 위 꼭짓점에서 5.1cm인 곳까지예요.",
                "오른쪽 꼭짓점도 똑같이 접어요. 고양이 완성!",
            });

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
