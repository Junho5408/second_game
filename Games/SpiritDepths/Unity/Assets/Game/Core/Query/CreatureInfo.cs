using System.Collections.Generic;
using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.Query
{
    /// <summary>
    /// A creature in party vision (F-020 생물, IC-15). Built by <see cref="InfoQuery.Inspect"/>; a snapshot (it does not follow
    /// later changes of the world).
    /// </summary>
    public sealed class CreatureInfo
    {
        internal CreatureInfo(int id, string speciesId, string name, string elementId, int level, int hp, int maxHp, bool isBoss,
            int displayLevel, IReadOnlyList<StatusInfo> statuses, WildAiState? ai, IReadOnlyList<MoveInfo> moves, string knotId,
            IReadOnlyList<Matchup> heroMoveMatchups, int? recruitChance, bool canRecruit, int? evolveLevel)
        {
            Id = id;
            SpeciesId = speciesId;
            Name = name;
            ElementId = elementId;
            Level = level;
            Hp = hp;
            MaxHp = maxHp;
            IsBoss = isBoss;
            DisplayLevel = displayLevel;
            Statuses = statuses;
            Ai = ai;
            Moves = moves;
            KnotId = knotId;
            HeroMoveMatchups = heroMoveMatchups;
            RecruitChance = recruitChance;
            CanRecruit = canRecruit;
            EvolveLevel = evolveLevel;
        }

        public int Id { get; }

        public string SpeciesId { get; }

        /// <summary>Species name (content).</summary>
        public string Name { get; }

        /// <summary>Current element (a boss in phase 2 may have changed it).</summary>
        public string ElementId { get; }

        /// <summary>Rule level.</summary>
        public int Level { get; }

        public int Hp { get; }

        public int MaxHp { get; }

        public bool IsBoss { get; }

        /// <summary>Level to show: a boss's species display level (CONTENT §10), otherwise <see cref="Level"/>.</summary>
        public int DisplayLevel { get; }

        /// <summary>In application order.</summary>
        public IReadOnlyList<StatusInfo> Statuses { get; }

        /// <summary>Wild AI state (자는 중/돌아다님/쫓음/살핌/도망); hero and allies → null.</summary>
        public WildAiState? Ai { get; }

        /// <summary>Known moves in slot order (empty slots left out).</summary>
        public IReadOnlyList<MoveInfo> Moves { get; }

        /// <summary>Worn knot item id; none → null.</summary>
        public string KnotId { get; }

        /// <summary>상성 힌트: one entry per non-empty hero move slot, in slot order (no hero → empty).</summary>
        public IReadOnlyList<Matchup> HeroMoveMatchups { get; }

        /// <summary>R-015 chance (%) for a recruitable wild (RecruitRules.Chance — the same value the ribbon rolls against,
        /// F-020 AC-03); bosses, summons, non-recruitable species, the hero and allies → null.</summary>
        public int? RecruitChance { get; }

        /// <summary>A wild that a ribbon could recruit (not a boss/summon, species recruitable). False → UI shows "불가".</summary>
        public bool CanRecruit { get; }

        /// <summary>Evolution level of a first-stage species (progression.json evolveLevel); otherwise null.</summary>
        public int? EvolveLevel { get; }
    }
}
