using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B6 「여름밤」 (D-310, D-312, CONTENT §1·§2·§3; price 200): blintz, tulip, star, cicada (blintz and star: T9, ORIGAMI-050).
    /// tulip and cicada are the v2 sequences letter for letter (CONTENT C-1; drop points are the v2 6-digit literals, D-111);
    /// only their base prices changed (tulip 36, cicada 52). blintz = <see cref="BookAuthoring.Blintz"/>; star = the blintz base
    /// plus four 위 1겹 flaps (Python <c>_flapout</c>, k = 0.12 → drop (±0.88, ±0.88), the same literal as the Python 6-digit value).
    /// </summary>
    internal static class Book6
    {
        internal static BookDraft Create() => new BookDraft("B6", "여름밤", 200, "방석 기본형, 다이아몬드 기본형, 위 1·2겹", null, "#2E3F7A",
            new[] { BlintzModel(), Tulip(), Star(), Cicada() });

        // Python: _BLZ
        private static ModelDraft BlintzModel() => Model("blintz", "방석", 30, 2, "두 대각선 자국 → 네 모서리를 한가운데로", 0,
            Blintz,
            new[]
            {
                "왼쪽 아래 모서리를 오른쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 접었다 펴요. 두 자국이 만나는 점이 종이 한가운데예요.",
                "왼쪽 아래 모서리를 한가운데 점으로 접어요.",
                "오른쪽 아래 모서리도 한가운데로.",
                "오른쪽 위 모서리도 한가운데로.",
                "왼쪽 위 모서리도 한가운데로. 방석 완성!",
            });

        // Python: _BLZ + [_flapout((−1, 1)), _flapout((1, 1)), _flapout((1, −1)), _flapout((−1, −1))]. Each flap: grab the centre,
        // top 1 layer, fold line parallel to the flap's outer edge (0.12 of the way to the centre) → drop = (±0.88, ±0.88).
        private static ModelDraft Star() => Model("star", "별", 44, 3, "방석 → 덮개 넷을 위 1겹씩 바깥으로(뿔)", 0,
            Concat(Blintz, F(O, V(-0.88, 0.88), false, 1), F(O, V(0.88, 0.88), false, 1), F(O, V(0.88, -0.88), false, 1),
                F(O, V(-0.88, -0.88), false, 1)),
            new[]
            {
                "왼쪽 아래 모서리를 오른쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 접었다 펴요. 두 자국이 만나는 점이 종이 한가운데예요.",
                "왼쪽 아래 모서리를 한가운데 점으로 접어요.",
                "오른쪽 아래 모서리도 한가운데로.",
                "오른쪽 위 모서리도 한가운데로.",
                "왼쪽 위 모서리도 한가운데로. 방석 기본형이에요.",
                "가운데에서 맨 위 1겹(마지막에 접은 덮개)만 집어 끝을 왼쪽 위 바깥으로 접어 별의 첫 뿔을 만들어요. 접는 선은 덮개 바깥 변과 나란히, 변에서 0.85cm 안쪽이에요.",
                "다음 덮개도 맨 위 1겹만 집어 오른쪽 위 바깥으로 똑같이 접어요.",
                "다음 덮개는 오른쪽 아래 바깥으로.",
                "마지막 덮개는 왼쪽 아래 바깥으로. 별 완성!",
            });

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
