using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>floors.json row (DS-8). Boss rows have only Floor, RegionId, Kind, BossSpeciesId (numbers 0, empty deck).</summary>
    public sealed class FloorDef
    {
        public FloorDef(int floor, string regionId, FloorKind kind, int normalRooms, int initialWilds, int levelMin, int levelMax, int traps, int randomItemsMin, int randomItemsMax, int specialRooms, int secretRoomPct, int sleepPct, IReadOnlyList<WeightedId> spawnDeck, string bossSpeciesId)
        {
            Floor = floor;
            RegionId = regionId;
            Kind = kind;
            NormalRooms = normalRooms;
            InitialWilds = initialWilds;
            LevelMin = levelMin;
            LevelMax = levelMax;
            Traps = traps;
            RandomItemsMin = randomItemsMin;
            RandomItemsMax = randomItemsMax;
            SpecialRooms = specialRooms;
            SecretRoomPct = secretRoomPct;
            SleepPct = sleepPct;
            SpawnDeck = ContentLists.Of(spawnDeck);
            BossSpeciesId = bossSpeciesId;
        }

        public const string Unchosen1 = "@unchosen1";
        public const string Unchosen2 = "@unchosen2";

        public int Floor { get; }

        public string RegionId { get; }

        public FloorKind Kind { get; }

        public int NormalRooms { get; }

        public int InitialWilds { get; }

        public int LevelMin { get; }

        public int LevelMax { get; }

        public int Traps { get; }

        public int RandomItemsMin { get; }

        public int RandomItemsMax { get; }

        public int SpecialRooms { get; }

        public int SecretRoomPct { get; }

        public int SleepPct { get; }

        /// <summary>Id = species id or "@unchosen1" / "@unchosen2".</summary>
        public IReadOnlyList<WeightedId> SpawnDeck { get; }

        /// <summary>Boss floors only; null otherwise.</summary>
        public string BossSpeciesId { get; }
    }
}
