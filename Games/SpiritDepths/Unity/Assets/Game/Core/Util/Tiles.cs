namespace SpiritDepths.Core.Util
{
    /// <summary>Static terrain properties (R-003, R-004). Occupancy-dependent rules (open doors) are the caller's job.</summary>
    public static class Tiles
    {
        /// <summary>False for Wall and SecretDoor (hidden secret door), true otherwise.</summary>
        public static bool Passable(Tile t) => t != Tile.Wall && t != Tile.SecretDoor;

        /// <summary>Floor, ShortGrass, TallGrass, Water, Ash, Spring, SpringDry (candidate cells for items, creatures, traps).</summary>
        public static bool IsFloorLike(Tile t)
        {
            switch (t)
            {
                case Tile.Floor:
                case Tile.ShortGrass:
                case Tile.TallGrass:
                case Tile.Water:
                case Tile.Ash:
                case Tile.Spring:
                case Tile.SpringDry:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Wall, SecretDoor, TallGrass, Door. Door blocks only when closed — the caller decides by occupancy.</summary>
        public static bool BlocksSightBase(Tile t) =>
            t == Tile.Wall || t == Tile.SecretDoor || t == Tile.TallGrass || t == Tile.Door;

        /// <summary>Wall, SecretDoor, Door (closed — caller decides by occupancy). Tall grass does not block lines.</summary>
        public static bool BlocksLineBase(Tile t) =>
            t == Tile.Wall || t == Tile.SecretDoor || t == Tile.Door;
    }
}
