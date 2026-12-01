using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Internal construction arguments for <see cref="World.AddCreature"/> (IC-07, AD-21). Optional fields default to the
    /// species/side-derived values noted on each field.
    /// </summary>
    internal sealed class CreatureInit
    {
        internal CreatureInit(string speciesId, int level, Side side, Pos pos, GameTime nextTime)
        {
            SpeciesId = speciesId ?? throw new ArgumentNullException(nameof(speciesId));
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "level must be >= 1");
            Level = level;
            Side = side;
            Pos = pos;
            NextTime = nextTime;
        }

        internal string SpeciesId { get; }
        internal int Level { get; }
        internal Side Side { get; }
        internal Pos Pos { get; }
        internal GameTime NextTime { get; }

        /// <summary>null = maximum HP.</summary>
        internal int? Hp { get; set; }

        /// <summary>null = R-021 default (non-boss: last 3 lineage moves with level ≤ Lv; boss: current phase moves).</summary>
        internal IReadOnlyList<string> MoveSlots { get; set; }

        /// <summary>Wild AI state. Default Wandering.</summary>
        internal WildAiState Ai { get; set; } = WildAiState.Wandering;

        /// <summary>null = species stage is Boss.</summary>
        internal bool? IsBoss { get; set; }

        internal bool IsSummon { get; set; }

        /// <summary>null = derived from side ("hero" / "ally" / "wild", or "boss" for a wild boss).</summary>
        internal string BrainId { get; set; }

        /// <summary>null = species element (boss: element of the current phase).</summary>
        internal string ElementId { get; set; }

        internal int Exp { get; set; }

        /// <summary>0 = default (1 for a boss, 0 otherwise).</summary>
        internal int BossPhase { get; set; }

        internal string KnotId { get; set; }
        internal int PermHp { get; set; }
        internal int PermAtk { get; set; }
        internal int PermDef { get; set; }
        internal StatOverride Override { get; set; }
    }
}
