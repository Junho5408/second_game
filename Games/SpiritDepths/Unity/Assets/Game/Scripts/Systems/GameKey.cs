namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Logical keys (IC-18, F-024 table + F-022/F-026 window keys, W2-02). <see cref="InputReader"/> turns
    /// <c>Input.GetKeyDown</c> into these; WASD and the arrows stay separate (mapping is <c>InputMapper</c>'s job).
    /// W3-01: the number row goes up to 9 (menus and choice windows number their entries 1..9; a 10th entry is reached with
    /// the arrows + Enter or the mouse). 49 values (0..48) — bit i of <see cref="InputFrame.KeyBits"/> is (GameKey)i.
    /// </summary>
    public enum GameKey
    {
        None = 0,

        // arrows
        Up, Down, Left, Right,

        // orthogonal / diagonal moves (W·A·S·D also move inside the bag grid)
        W, A, S, D, Q, E, Z, C,

        // numeric keypad (Num5 = wait)
        Num1, Num2, Num3, Num4, Num5, Num6, Num7, Num8, Num9,

        // number row: moves 1..3, menu and choice entries 1..9 (learn window 4 = do not learn)
        Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,

        // Enter = Return or KeypadEnter, Greater = the '>' character (Shift + .)
        Space, Enter, Escape, Tab, Greater,

        // rest, pick up, bag, party, search, info cursor, log, no, yes
        R, G, I, P, F, X, L, N, Y,

        // party modes Follow/Fight/Hold and Focus
        F1, F2, F3, F4,
    }
}
