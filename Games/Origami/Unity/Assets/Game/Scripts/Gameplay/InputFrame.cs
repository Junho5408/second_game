using Origami.Core.Screens;
using Origami.Runtime.Folding;
using UnityEngine;

namespace Origami.Runtime.Gameplay
{
    /// <summary>
    /// Input of one frame for <see cref="OrigamiApp.ProcessFrame"/> (C-193). Filled by <see cref="InputReader.Read"/> in the
    /// game, built directly by PlayMode tests (batch mode has no real input).
    /// </summary>
    public struct InputFrame
    {
        /// <summary>
        /// View-relative move: x = right (D/→ +1, A/← −1), y = forward (W/↑ +1, S/↓ −1); opposite keys together = 0.
        /// <see cref="OrigamiApp"/> turns it into a world direction with the look yaw (the pitch is not used).
        /// </summary>
        public Vector2 Move;

        /// <summary>
        /// Look input in degrees after the sensitivity: x = Δyaw (+ = right), y = Δpitch (+ = up), no inversion.
        /// <see cref="InputReader"/> fills it only while <see cref="OrigamiApp.CursorLocked"/>; the app ignores it whenever the
        /// cursor is not locked, outside walking, during the 0.6 s sit/stand blend and without focus.
        /// </summary>
        public Vector2 Look;

        /// <summary>The window has no focus (<c>!Application.isFocused</c>): move/look are zeroed and the cursor is unlocked this frame (F-002 AC-09).</summary>
        public bool Unfocused;

        /// <summary>Keys pressed this frame (GetKeyDown): Esc, Return/KeypadEnter, E, Space, X, Z/Backspace, R, F, B, G, Q, ←, →.</summary>
        public GameKeys Keys;

        /// <summary>Mouse for the folding table (paper point from <see cref="FoldTable.ScreenToPaper"/>).</summary>
        public PointerFrame Pointer;
    }
}
