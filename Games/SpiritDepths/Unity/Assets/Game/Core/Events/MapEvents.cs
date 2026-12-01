using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>문 열림·닫힘</summary>
    public sealed class DoorChangedEvent : GameEvent
    {
        public DoorChangedEvent(GameTime time, Pos cell, bool open)
            : base(time)
        {
            Cell = cell;
            Open = open;
        }

        public override EventKind Kind => EventKind.DoorChanged;

        public Pos Cell { get; }

        public bool Open { get; }
    }

    /// <summary>풀 밟힘, 샘 마름, 비밀 문 드러남, 계단 생김</summary>
    public sealed class TileChangedEvent : GameEvent
    {
        public TileChangedEvent(GameTime time, Pos cell, Tile newTile)
            : base(time)
        {
            Cell = cell;
            NewTile = newTile;
        }

        public override EventKind Kind => EventKind.TileChanged;

        public Pos Cell { get; }

        public Tile NewTile { get; }
    }

    /// <summary>파티 시야·기억이 바뀐 걸음 뒤 (Runtime이 World에서 다시 읽음)</summary>
    public sealed class VisionChangedEvent : GameEvent
    {
        public VisionChangedEvent(GameTime time)
            : base(time)
        {
        }

        public override EventKind Kind => EventKind.VisionChanged;
    }
}
