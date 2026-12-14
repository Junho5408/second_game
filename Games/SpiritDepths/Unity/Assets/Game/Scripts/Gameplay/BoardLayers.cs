namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// The 11 board drawing steps of PRESENTATION §1.4 as <c>SpriteRenderer.sortingOrder</c> bands (IC-21g, 058). Inside a band the
    /// value may grow: Creature = 500 + 1 + row (P-49, lower rows in front; the same row by id through the actor's z), and the tall
    /// grass front leaves of a row share that row's order just in front of its creatures (ruling E-3, review 066 R-9). A boss is drawn
    /// behind every creature and item at <c>Item − 5</c> (295), its shadow at <c>Item − 6</c> (066, P-49 / CONTENT §14).
    /// </summary>
    public static class BoardLayers
    {
        public const int Water = 0, Terrain = 100, Decal = 200, Item = 300, CreatureShadow = 400, Creature = 500,
                         Front = 600, Effect = 700, Fog = 800, AboveFog = 900, Cursor = 1000;
    }
}
