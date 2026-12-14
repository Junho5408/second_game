namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// The 11 board drawing steps of PRESENTATION §1.4 as <c>SpriteRenderer.sortingOrder</c> bands (IC-21g, 058). Inside a band the
    /// value may grow (Creature: 500 + row order, P-49 — bosses at the front of the band, i.e. drawn behind the other creatures).
    /// </summary>
    public static class BoardLayers
    {
        public const int Water = 0, Terrain = 100, Decal = 200, Item = 300, CreatureShadow = 400, Creature = 500,
                         Front = 600, Effect = 700, Fog = 800, AboveFog = 900, Cursor = 1000;
    }
}
