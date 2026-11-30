namespace Origami.Core.Catalog
{
    /// <summary>
    /// Model IDs (C-120, C-320, CONTENT_SPECS §1). Lower-case, fixed. The v2 five plus the v3 twenty [T3]; which book holds a
    /// model (and whether it exists yet) is decided by <see cref="BookCatalog"/>, not by this list.
    /// </summary>
    public static class ModelIds
    {
        public const string Plane = "plane", House = "house", Tulip = "tulip", Dog = "dog", Cicada = "cicada";

        // [T3] v3 (CONTENT §1 catalogue order)
        public const string Envelope = "envelope", Hat = "hat",
            Pencil = "pencil", Rocket = "rocket", Crown = "crown", Cup = "cup",
            Rabbit = "rabbit", Fox = "fox", Cat = "cat",
            Sailboat = "sailboat", Fish = "fish", Whale = "whale", Boat = "boat",
            IceCream = "icecream", Tie = "tie", Penguin = "penguin", Bird = "bird",
            Blintz = "blintz", Star = "star",
            Dragon = "dragon";
    }
}
