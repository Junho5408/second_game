namespace SpiritDepths.Core.Util
{
    /// <summary>
    /// Terrain kind. Lives in Util because events (TileChangedEvent, P01) and the map (P03) both use it (review 002 M-02).
    /// Pillar (P) is Wall. Ash = decorative ash floor (rules treat it as Floor). SecretDoor = hidden secret door
    /// (becomes Door when revealed). A door is open while a creature stands on it (R-003) — not stored in the tile.
    /// </summary>
    public enum Tile : byte
    {
        Wall,
        Floor,
        Door,
        TallGrass,
        ShortGrass,
        Water,
        StairsUp,
        StairsDown,
        SecretDoor,
        Spring,
        SpringDry,
        Ash,
    }
}
