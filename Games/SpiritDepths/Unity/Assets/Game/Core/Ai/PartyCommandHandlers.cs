using SpiritDepths.Core.Commands;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Ai
{
    // The two command handlers owned by the AI module (IC-08 "명령 처리기 소유": P06 SetPartyMode·Focus). Internal and
    // stateless; one file because they are tiny (CODING_CONVENTION §1.1 applies to public types). Time 0 (R-016).

    /// <summary>SetPartyMode(mode) — never rejected.</summary>
    internal sealed class SetPartyModeHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => RejectReason.None;

        public void Execute(World w, Command c) => PartyCommands.SetMode(w, c.Mode);
    }

    /// <summary>Focus(wild) — NoTarget unless a wild in party vision.</summary>
    internal sealed class FocusHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => PartyCommands.ValidateFocus(w, c.CreatureId);

        public void Execute(World w, Command c) => PartyCommands.SetFocus(w, c.CreatureId);
    }
}
