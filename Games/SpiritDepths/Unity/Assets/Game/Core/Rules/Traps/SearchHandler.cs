using SpiritDepths.Core.Commands;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Traps
{
    /// <summary>`Search` command handler (IC-08 "명령 처리기 소유": P09 Traps) → <see cref="TrapRules.Search"/>. Stateless.</summary>
    internal sealed class SearchHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => TrapRules.ValidateSearch(w);

        public void Execute(World w, Command c) => TrapRules.Search(w);
    }
}
