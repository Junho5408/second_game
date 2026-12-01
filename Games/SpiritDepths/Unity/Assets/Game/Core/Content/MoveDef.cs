using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>moves.json entry (DS-3).</summary>
    public sealed class MoveDef
    {
        public MoveDef(string id, string name, string elementId, MoveShape shape, int range, int power, int? accuracy, int cooldown, bool bossOnly, IReadOnlyList<MoveEffectDef> effects)
        {
            Id = id;
            Name = name;
            ElementId = elementId;
            Shape = shape;
            Range = range;
            Power = power;
            Accuracy = accuracy;
            Cooldown = cooldown;
            BossOnly = bossOnly;
            Effects = ContentLists.Of(effects);
        }

        public const string BumpId = "bump";

        public bool IsBump => Id == BumpId;

        public string Id { get; }

        public string Name { get; }

        public string ElementId { get; }

        public MoveShape Shape { get; }

        /// <summary>Burst: radius.</summary>
        public int Range { get; }

        public int Power { get; }

        /// <summary>Null = always succeeds (self/ally/summon).</summary>
        public int? Accuracy { get; }

        public int Cooldown { get; }

        public bool BossOnly { get; }

        public IReadOnlyList<MoveEffectDef> Effects { get; }
    }
}
