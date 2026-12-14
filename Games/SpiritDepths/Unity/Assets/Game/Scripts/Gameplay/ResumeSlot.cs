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
    /// <item>Cleared: a new Travel / Approach is issued (<see cref="OnIssued"/>, also the resend itself); a <c>Move</c> that changed
    /// the hero's cell (step, swap); FloorEntered; RunEnded; <see cref="Clear"/> (title, AttachHost).</item>
    /// <item>Kept: a basic attack (Move, same cell), skills, items, Wait, Rest, Search, windows, rejected commands.</item>
    /// </list>
    /// </summary>
    public sealed class ResumeSlot
    {
        /// <summary>The command R sends; none → null.</summary>
        public Command Pending { get; private set; }

        /// <summary>Right before a command goes to Core: a new Travel (any form) or Approach empties the slot.</summary>
        public void OnIssued(Command c)
        {
            if (c != null && (c.Kind == CommandKind.Travel || c.Kind == CommandKind.Approach)) Pending = null;
        }

        /// <summary>
        /// Every result that went through the router (see class remarks). <paramref name="autoCommand"/> = the Travel / Approach that
        /// started the automatic action this result belongs to (null when none); <paramref name="issued"/> = the command sent for this
        /// result (null for Continue / StopAuto); <paramref name="heroBefore"/> = the hero's cell before it; <paramref name="after"/>
        /// = the world after it.
        /// </summary>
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
