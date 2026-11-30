using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B2 「문방구」 (D-310, D-312, CONTENT §1·§2·§3.1·§3.2) [T7]: pencil, rocket, crown, cup.
    /// Drop points are the CONTENT §2 literals written exactly; rocket uses −t like plane (it is plane steps 1·3~5); cup steps 3·4
    /// are the Python <c>_snapfix</c> values (see <see cref="Cup"/>).
    /// </summary>
    internal static class Book2
    {
        internal static BookDraft Create() => new BookDraft("B2", "문방구", 30, "반 접은 직사각형, 모서리를 가운데 선으로", null, "#3E6E8C",
            new[] { Pencil(), Rocket(), Crown(), Cup() });

        // Techniques = CONTENT §1 "접기 개요".
        private static ModelDraft Pencil() => Model("pencil", "연필", 10, 1, "반 → 오른쪽 모서리 둘을 가로 가운데로 → 왼쪽 끝 3cm", 0,
            Concat(Half, F(V(1, 0), V(0.5, -0.5)), F(V(1, -1), V(0.5, -0.5)), F(V(-1, 0), V(-0.4, 0))),
            new[]
            {
                "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
                "오른쪽 위 모서리를 접어 내려요. 접는 선은 위쪽 변의 오른쪽 끝에서 5cm인 곳과 오른쪽 변 한가운데를 지나요.",
                "오른쪽 아래 모서리도 같은 점(첫 모서리 끝)으로 접어 올려요. 연필 끝이 뾰족해져요.",
                "왼쪽 끝을 3cm 접어 넣어 지우개 쪽을 만들어요. 연필 완성!",
            });

        // Python: [_P[0], _P[2], _P[3], _P[4]] (plane steps 1, 3, 4, 5).
        private static ModelDraft Rocket() => Model("rocket", "로켓", 9, 2, "가운데 자국 → 오른쪽 위 모서리만 → 비스듬한 변 둘을 자국으로", 0,
            new[]
            {
                Cr(A, TR),
                F(TR, O),
                F(V(-1, 0), V(0, -T)),
                F(V(1, 0), V(0, -T)),
            },
            new[]
            {
                "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요.",
                "오른쪽 위 모서리만 가운데 자국 위, 종이 한가운데로 접어요. 왼쪽 위 모서리는 그대로!",
                "왼쪽 변 가운데를 가운데 자국 위로 접어요. 접는 선은 위쪽 변 가운데에서 비스듬히 내려가요.",
                "오른쪽 비스듬한 변도 가운데 자국에 맞춰 접어요. 로켓 완성!",
            });

        private static ModelDraft Crown() => Model("crown", "왕관", 11, 2, "반 → 가운데 자국 → 아래 모서리 둘을 위쪽 변 너머로", 0,
            Concat(Half, Cr(V(-1, 0), V(1, 0)), F(C, V(-0.6, 0.2)), F(B, V(0.6, 0.2))),
            new[]
            {
                "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
                "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 가운데 세로 자국을 만들어요. 왕관의 가운데 선이에요.",
                "왼쪽 아래 모서리를 위쪽 변 너머로 접어 올려요. 끝은 가운데 자국에서 6cm, 위쪽 변 위로 2cm에 놓아요(접는 선은 오른쪽 아래 모서리를 지나요).",
                "오른쪽 아래 모서리도 똑같이 가운데 자국 반대쪽 6cm, 위쪽 변 위로 2cm에 놓아요. 왕관 완성!",
            });

        /// <summary>
        /// Steps 3·4 drop points are the points the R-021 magnet gives for the prototype inputs (CONTENT §0 C-5, Python
        /// <c>_snapfix</c>), as Python <c>repr</c> 17-digit literals (D-312):
        /// <c>cd Games/Origami/Docs/design &amp;&amp; python3 -I -c "import balance_check as bc; print(bc.REF['cup'])"</c>.
        /// </summary>
        private static ModelDraft Cup() => Model("cup", "컵", 12, 1, "삼각형 → 두 꼭짓점을 맞은편 변으로 → 직각 꼭짓점을 위로", 0,
            Concat(Tri,
                F(A, V(-0.17, -1)),
                F(B, V(-1.0, -0.17222500000000007)),
                F(C, V(-0.17224236271461257, -0.16686360645793874))),
            new[]
            {
                "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 컵 입구예요.",
                "왼쪽 위 꼭짓점을 아래쪽 변 위, 직각 꼭짓점에서 8.3cm인 곳으로 접어 내려요.",
                "오른쪽 꼭짓점을 왼쪽 변 위, 2단계 접는 선이 끝나는 점에 맞춰 접어요.",
                "직각 꼭짓점을 접어 올려요. 접는 선은 두 덮개 끝(아래쪽 변 위·왼쪽 변 위의 두 점)을 지나요. 컵 완성!",
            });
    }
}
