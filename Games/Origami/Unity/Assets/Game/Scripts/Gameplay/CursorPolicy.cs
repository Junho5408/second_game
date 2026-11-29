using Origami.Core.Game;
using Origami.Core.Screens;
using UnityEngine;

namespace Origami.Runtime.Gameplay
{
    /// <summary>
    /// Cursor lock rule (C-193, F-002 AC-08): a pure function of the mode and the overlay — locked (hidden, mouse = look) only
    /// while walking with no overlay. The blend after standing up and the window focus are not inputs: the lock holds from the frame
    /// <c>Stand</c> is accepted (look input is ignored during the blend by <see cref="OrigamiApp"/>), and <see cref="OrigamiApp"/>
    /// overrides the result with "unlocked" while the window has no focus (<c>CursorLocked = !Unfocused ∧ Locked(...)</c>).
    /// </summary>
    public static class CursorPolicy
    {
        /// <summary>True only for <c>Walking</c> + <c>Overlay.None</c>; every other (also undefined) value → false.</summary>
        public static bool Locked(WorkshopMode mode, Overlay overlay) => mode == WorkshopMode.Walking && overlay == Overlay.None;

        /// <summary>Applies the lock to the real cursor: locked → <c>CursorLockMode.Locked</c> + hidden, else <c>None</c> + visible.</summary>
        public static void Apply(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
