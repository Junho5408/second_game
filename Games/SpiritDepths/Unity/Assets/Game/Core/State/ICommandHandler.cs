using SpiritDepths.Core.Commands;

namespace SpiritDepths.Core.State
{
    /// <summary>Command handler registered in <see cref="RuleSet.CommandHandlers"/> (IC-08). Stateless.</summary>
    public interface ICommandHandler
    {
        /// <summary>None = accepted. Must not change state (R-029).</summary>
        RejectReason Validate(World w, Command c);

        /// <summary>Called only after Validate returned None. Spends time itself (ActionClock).</summary>
        void Execute(World w, Command c);
    }
}
