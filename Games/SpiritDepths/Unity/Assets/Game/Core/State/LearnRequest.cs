using System;

namespace SpiritDepths.Core.State
{
    /// <summary>A move waiting to be learned (R-013, AD-16).</summary>
    public sealed class LearnRequest
    {
        internal LearnRequest(int memberId, string moveId)
        {
            MemberId = memberId;
            MoveId = moveId ?? throw new ArgumentNullException(nameof(moveId));
        }

        public int MemberId { get; }

        public string MoveId { get; }
    }
}
