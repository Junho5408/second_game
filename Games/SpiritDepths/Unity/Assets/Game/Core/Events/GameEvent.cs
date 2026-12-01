using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>
    /// Base of every event (IC-05). Every event is a <c>sealed class &lt;Name&gt;Event : GameEvent</c> whose constructor takes
    /// (GameTime time, fields in the IC-05 table order). Events are raised after the state change and carry the values
    /// after it (CODING_CONVENTION §1.8). List fields are read-only copies.
    /// </summary>
    public abstract class GameEvent
    {
        protected GameEvent(GameTime time)
        {
            Time = time;
        }

        public GameTime Time { get; }

        public abstract EventKind Kind { get; }
    }
}
