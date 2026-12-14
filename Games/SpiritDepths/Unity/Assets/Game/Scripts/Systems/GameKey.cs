namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Physical keys (IC-21d, F-027 5): every key that can be bound in the key table plus the fixed keys. <see cref="InputReader"/>
    /// turns the legacy Input Manager into these; modifier keys are not read (Shift + '.' is <see cref="Period"/>). The profile
    /// stores keys by <b>name</b> (<c>Enum.ToString</c>) — the numeric order is not a contract. <see cref="Enter"/> is the main
    /// Return key; the keypad Enter is <see cref="NumEnter"/> (a fixed "confirm" in windows and the cursor, nothing on the game
    /// screen). <see cref="KeySet"/> holds up to 128 values.
    /// </summary>
    public enum GameKey
    {
        None = 0,

        // arrows
        Up, Down, Left, Right,

        // letters bound by default (W·A·S·D also move inside the bag grid)
        W, A, S, D, Q, E, Z, C,

        // numeric keypad (fixed: directions, 5 = wait / pick up underfoot)
        Num1, Num2, Num3, Num4, Num5, Num6, Num7, Num8, Num9,

        // number row
        Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,

        Space, Enter, Escape, Tab,

        R, G, I, P, F, X, L, N, Y,

        F1, F2, F3, F4,

        // contract sync 12 (058): the rest of F-027 5
        B, H, J, K, M, O, T, U, V,
        Alpha0,
        F5, F6, F7, F8, F9, F10, F11, F12,
        Backquote, Minus, Equals, LeftBracket, RightBracket, Backslash, Semicolon, Quote, Comma, Period, Slash,
        Insert, Home, End, PageUp, PageDown, Backspace, Delete,
        Num0, NumPeriod, NumMultiply, NumDivide, NumPlus, NumMinus, NumEnter,
    }
}
