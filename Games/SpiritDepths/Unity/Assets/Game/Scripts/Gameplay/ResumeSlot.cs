using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// F-028 "이어 가기" (IC-21d, review 057 R-2): the one interrupted Travel / Travel(…, descend) / Approach that R sends again.
    /// Runtime only — not Core state, never saved.
    /// <list type="bullet">
    /// <item>Stored (<see cref="OnResult"/>): the result of the running automatic Travel / Approach has an AutoStopped with reason 1–6
    /// (F-023 conditions) or Interrupted → <see cref="Pending"/> = that same command (same destination / target). Arrived, NoStep (7),
    /// TargetLost, a run end and an Approach that ended with its attack (no stop event) store nothing; Rest never does.</item>
    /// <item>Cleared: a new Travel / Approach that Core <b>accepted</b> (<see cref="OnResult"/> — QA 059 BUG-059-1: a rejected one
    /// (Icebound, NoPath, NoTarget …) changes no cell and keeps the slot); R's own resend (the router clears the slot before it sends,
    /// QA 059 §4); a <c>Move</c> that changed the hero's cell (step, swap); FloorEntered; RunEnded; <see cref="Clear"/> (title,
    /// AttachHost).</item>
    /// <item>Kept: a basic attack (Move, same cell), skills, items, Wait, Rest, Search, windows, rejected new commands.</item>
    /// </list>
    /// </summary>
    public sealed class ResumeSlot
    {
        /// <summary>The command R sends; none → null.</summary>
        public Command Pending { get; private set; }

        /// <summary>
        /// Just before a command goes to Core (IC-21d). Since 060 (QA 059 BUG-059-1) this empties nothing: the slot is emptied by
        /// <see cref="OnResult"/> when Core <b>accepted</b> a Travel / Approach, never before Core judged it. Kept so the router's
        /// order (IC-21d "Execute") stays as written; <see cref="LastIssued"/> is for tests.
        /// </summary>
        public void OnIssued(Command c) => LastIssued = c;

        /// <summary>The command of the last <see cref="OnIssued"/> (tests).</summary>
        public Command LastIssued { get; private set; }

        public void OnResult(Command autoCommand, Command issued, StepResult r, Pos heroBefore, World after)
        {
            if (r == null) return;
            AutoStopReason? stop = null;
            for (int i = 0; i < r.Events.Count; i++)
            {
                GameEvent e = r.Events[i];
                if (e.Kind == EventKind.FloorEntered || e.Kind == EventKind.RunEnded)
                {
                    Pending = null;
                    return;
                }
                if (e is AutoStoppedEvent a) stop = a.Reason;
            }
            if (issued != null && issued.Kind == CommandKind.Move && r.Accepted && after?.Hero != null && after.Hero.Pos != heroBefore)
                Pending = null;
            // BUG-059-1: an accepted new Travel / Approach empties the slot; a rejected one keeps it. A stop in this same result
            // stores the command again just below.
            if (issued != null && (issued.Kind == CommandKind.Travel || issued.Kind == CommandKind.Approach) && r.Accepted)
                Pending = null;
            if (autoCommand != null && (autoCommand.Kind == CommandKind.Travel || autoCommand.Kind == CommandKind.Approach) &&
                stop.HasValue && Stores(stop.Value))
                Pending = autoCommand;
        }

        /// <summary>Empties the slot (back to the title, AttachHost, continue).</summary>
        public void Clear() => Pending = null;

        /// <summary>F-023 conditions 1–6 and an input stop are resumable; arrival, no step (7), target lost and rest ends are not.</summary>
        public static bool Stores(AutoStopReason reason)
        {
            switch (reason)
            {
                case AutoStopReason.NewWildSeen:
                case AutoStopReason.WildAdjacent:
                case AutoStopReason.PartyHurt:
                case AutoStopReason.LightBand:
                case AutoStopReason.GrowthOrChoice:
                case AutoStopReason.TrapEvent:
                case AutoStopReason.Interrupted:
                    return true;
                default:
                    return false;
            }
        }
    }
}
