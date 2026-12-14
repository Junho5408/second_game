using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// One presentation art set (DS-33, AD-76): its ids must be all present or all absent. <see cref="Name"/> = the DS-33 table name
    /// ("creature_clips", …). Immutable.
    /// </summary>
    public sealed class MediaSet
    {
        internal MediaSet(string name, IReadOnlyList<string> ids)
        {
            Name = name;
            Ids = ids;
        }

        public string Name { get; }

        /// <summary>The set's sprite ids in DS-33 table order.</summary>
        public IReadOnlyList<string> Ids { get; }

        public override string ToString() => Name + " (" + Ids.Count + ")";
    }
}
