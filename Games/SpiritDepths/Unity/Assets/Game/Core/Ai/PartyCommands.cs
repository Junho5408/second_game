using System;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// Party orders (R-016, IC-11). Both commands take no time (the handlers spend nothing — RuleCosts.Free) and apply to the
    /// whole party. Changing the mode keeps the focus; the focus is released when its target faints (combat), when it is out
    /// of party vision for focusUnseenTurns whole times (<see cref="FocusPhase"/>) or on Descend (session).
    /// </summary>
    public static class PartyCommands
    {
        /// <summary>Party mode ← <paramref name="mode"/>; PartyModeChanged (also when it was already that mode).</summary>
        public static void SetMode(World w, PartyMode mode)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            w.Party.Mode = mode;
            w.Emit(new PartyModeChangedEvent(w.Now, mode));
        }

        /// <summary>None when <paramref name="wildId"/> is a living wild in party vision; otherwise NoTarget. Changes nothing.</summary>
        public static RejectReason ValidateFocus(World w, int wildId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature c = w.Get(wildId);
            if (c == null || c.Side != Side.Wild || w.Floor == null || !w.IsPartyVisible(c.Pos)) return RejectReason.NoTarget;
            return RejectReason.None;
        }

        /// <summary>Focus ← <paramref name="wildId"/> (unseen count 0); FocusChanged(id). Call after <see cref="ValidateFocus"/>.</summary>
        public static void SetFocus(World w, int wildId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            w.Party.FocusId = wildId;
            w.Party.FocusUnseenTurns = 0;
            w.Emit(new FocusChangedEvent(w.Now, wildId));
        }

        /// <summary>Releases the focus (FocusChanged(null)); none → nothing.</summary>
        internal static void ClearFocus(World w)
        {
            if (!w.Party.FocusId.HasValue) return;
            w.Party.FocusId = null;
            w.Party.FocusUnseenTurns = 0;
            w.Emit(new FocusChangedEvent(w.Now, null));
        }
    }
}
