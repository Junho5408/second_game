using static Origami.Core.Catalog.Books.BookAuthoring;

namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// BOSS 「마지막 쪽」 (D-310, CONTENT §3.1·§3.4, A3-12): not on the shelf, not sold (price 0), readable without owning it once the
    /// boss night reaches phase 2 (R-025); page 0 is the master's note (S10). Its only model is the dragon (T6, A3-14), the last model
    /// of the catalogue (CONTENT §1 row 25) and a recognition candidate only in boss phase 2 (R-013, A3-11).
    /// </summary>
    internal static class BossBook
    {
        internal static BookDraft Create() => new BookDraft("BOSS", "마지막 쪽", 0, "", "S10", "#8E2C48", new[] { Dragon() });

        // CONTENT §2 `dragon` (balance_check.py REF["dragon"]): kite base → double kite → mountain half along the diagonal →
        // head (mountain) and tail (valley). Steps 4~6 use the t formulas of D-312 (Python TQ, same operation order); steps 7·8
        // are the CONTENT literals (∓0.1, ∓0.1) (Python `_fl` reflection, 6-digit rounded).
        private static ModelDraft Dragon() => Model("dragon", "미완의 종이 용", 0, 4, "연 → 겹연 → 대각선으로 반 산접기 → 머리(산)·꼬리(골)", 0,
            Concat(
                Kite,
                F(V(1, 2 * T - 1), V(1 - 2 * T, 1 - 2 * T)),
                F(V(2 * T - 1, 1), V(1 - 2 * T, 1 - 2 * T)),
                F(V(T, -T), V(-T, T), true),
                F(C, V(-0.1, -0.1), true),
                F(TR, V(0.1, 0.1))),
            new[]
            {
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                "오른쪽 옆 꼭짓점을 대각선 자국 위로 접어요. 이번 접는 선은 위 꼭짓점(오른쪽 위 모서리)에서 시작해요.",
                "위쪽 옆 꼭짓점도 같은 점으로 접어요. 길쭉한 겹연이 돼요.",
                "겹연을 대각선 자국을 따라 뒤로 반 산접기해요. 4단계 접는 선 끝을 맞은편 끝에 맞춰요.",
                "아래 꼭짓점을 뒤로 산접기해 머리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데 1.4cm 앞이에요.",
                "위 꼭짓점을 앞으로 접어 꼬리를 만들어요. 끝은 대각선 자국 위, 한가운데 1.4cm 앞이에요. 스승의 용 완성!",
            });
    }
}
