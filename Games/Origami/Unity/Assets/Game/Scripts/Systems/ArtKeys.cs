using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// The only place with Resources keys of the imported art (ARCHITECTURE §14.2, C-196, <c>Art/ASSETS.md</c>).
    /// Key = <c>"&lt;Set&gt;/&lt;Name&gt;"</c> without extension. Models load with <c>Resources.Load&lt;GameObject&gt;</c>
    /// (<see cref="ModelFit"/>), textures with <c>Resources.Load&lt;Texture2D&gt;</c>.
    /// <para>
    /// ORIGAMI-028: the night workshop uses only the Poly Haven / ambientCG / OpenGameArt CC0 sets of ORIGAMI-024/026
    /// (<c>Props</c>, <c>PropsSmall</c>, <c>Surfaces</c>, <c>Paper</c>). The ORIGAMI-018 Kenney keys (<c>Workshop/…</c>), the Crafter
    /// (<c>Characters/…</c>) and the old ambientCG surfaces (<c>Surfaces/WoodFloor</c>, <c>Surfaces/PlasterWall</c>) are gone from
    /// here and from every test, so ORIGAMI-032 can delete those files without touching code.
    /// </para>
    /// </summary>
    public static class ArtKeys
    {
        // ---- models: desk corner (ORIGAMI-024)
        public const string Desk = "Props/Desk";
        public const string Stool = "Props/Stool";
        public const string OilLamp = "Props/OilLamp";
        public const string BrassJug = "PropsSmall/BrassJug";
        /// <summary>Not placed (modern pens / yellow sticky block, review ORIGAMI-025 F-1); the assets stay.</summary>
        public const string Notepads = "PropsSmall/Notepads", Pencils = "PropsSmall/Pencils";

        // ---- models: rest of the room (ORIGAMI-026)
        public const string Bed = "Props/Bed";
        public const string Bookshelf = "Props/Bookshelf";
        public const string Counter = "Props/Counter";
        public const string Lantern = "Props/Lantern";
        public const string Crate = "Props/Crate";
        public const string PocketWatch = "PropsSmall/PocketWatch";
        public const string Spectacles = "PropsSmall/Spectacles";
        /// <summary>OBJ + MTL (OpenGameArt), no normal map.</summary>
        public const string Scissors = "PropsSmall/Scissors";

        // ---- surfaces (albedo + OpenGL normal map; Resources.Load<Texture2D>)
        public const string RedBrickAlbedo = "Surfaces/RedBrick_Albedo", RedBrickNormal = "Surfaces/RedBrick_NormalGL";
        public const string OldPlasterAlbedo = "Surfaces/OldPlaster_Albedo", OldPlasterNormal = "Surfaces/OldPlaster_NormalGL";
        public const string DarkPlanksAlbedo = "Surfaces/DarkPlanks_Albedo", DarkPlanksNormal = "Surfaces/DarkPlanks_NormalGL";
        public const string DarkWoodAlbedo = "Surfaces/DarkWood_Albedo", DarkWoodNormal = "Surfaces/DarkWood_NormalGL";
        public const string PineDoorAlbedo = "Surfaces/PineDoor_Albedo", PineDoorNormal = "Surfaces/PineDoor_NormalGL";
        public const string HearthStoneAlbedo = "Surfaces/HearthStone_Albedo", HearthStoneNormal = "Surfaces/HearthStone_NormalGL";
        public const string FireboxBrickAlbedo = "Surfaces/FireboxBrick_Albedo", FireboxBrickNormal = "Surfaces/FireboxBrick_NormalGL";
        public const string LogBarkAlbedo = "Surfaces/LogBark_Albedo", LogBarkNormal = "Surfaces/LogBark_NormalGL";
        public const string WroughtIronAlbedo = "Surfaces/WroughtIron_Albedo", WroughtIronNormal = "Surfaces/WroughtIron_NormalGL";
        public const string RugWeaveAlbedo = "Surfaces/RugWeave_Albedo", RugWeaveNormal = "Surfaces/RugWeave_NormalGL";
        public const string PaperFibreAlbedo = "Paper/PaperFibre_Albedo", PaperFibreNormal = "Paper/PaperFibre_NormalGL";

        // ---- textures of code-built props
        public const string ChalkboardAlbedo = "Props/Chalkboard_Albedo", ChalkboardNormal = "Props/Chalkboard_NormalGL";
        public const string BookClothRedAlbedo = "PropsSmall/BookClothRed_Albedo", BookClothGreenAlbedo = "PropsSmall/BookClothGreen_Albedo";
        public const string BookClothNormal = "PropsSmall/BookCloth_NormalGL", BookPagesAlbedo = "PropsSmall/BookPages_Albedo";
        /// <summary>The brass jug's own maps, reused for code-built brass (candle holder, door knob, chalkboard corners; ASSETS.md).</summary>
        public const string BrassAlbedo = "PropsSmall/BrassJug_Albedo", BrassNormal = "PropsSmall/BrassJug_NormalGL",
            BrassMetalGloss = "PropsSmall/BrassJug_MetalGloss";

        /// <summary>
        /// Metres covered by one repeat of the surface textures (ASSETS.md "Surfaces and paper", "Textures for code-built parts").
        /// <see cref="OldPlasterTile"/> is 2.0 since the ORIGAMI-026 re-source (was 2.23, review ORIGAMI-026 W-4).
        /// </summary>
        public const float RedBrickTile = 2.0f, OldPlasterTile = 2.0f, DarkPlanksTile = 2.0f, DarkWoodTile = 3.0f, HearthStoneTile = 2.0f,
            FireboxBrickTile = 2.1f, LogBarkTile = 1.0f, WroughtIronTile = 2.2f, RugWeaveTile = 0.40f, BookClothTile = 0.30f;

        /// <summary>Every model key the workshop may load (ASSETS.md order). No <c>Workshop/</c> or <c>Characters/</c> key.</summary>
        public static readonly IReadOnlyList<string> Models = new ReadOnlyCollection<string>(new[]
        {
            Desk, Stool, OilLamp, Notepads, BrassJug, Pencils,
            Bed, Bookshelf, Counter, Lantern, Crate, PocketWatch, Spectacles, Scissors,
        });

        /// <summary>Every texture key the workshop may load (surfaces, paper, code-built props, brass maps).</summary>
        public static readonly IReadOnlyList<string> Textures = new ReadOnlyCollection<string>(new[]
        {
            RedBrickAlbedo, RedBrickNormal, OldPlasterAlbedo, OldPlasterNormal, DarkPlanksAlbedo, DarkPlanksNormal,
            DarkWoodAlbedo, DarkWoodNormal, PineDoorAlbedo, PineDoorNormal, HearthStoneAlbedo, HearthStoneNormal,
            FireboxBrickAlbedo, FireboxBrickNormal, LogBarkAlbedo, LogBarkNormal, WroughtIronAlbedo, WroughtIronNormal,
            RugWeaveAlbedo, RugWeaveNormal, PaperFibreAlbedo, PaperFibreNormal,
            ChalkboardAlbedo, ChalkboardNormal, BookClothRedAlbedo, BookClothGreenAlbedo, BookClothNormal, BookPagesAlbedo,
            BrassAlbedo, BrassNormal, BrassMetalGloss,
        });

        /// <summary>Resources set folders of the removed legacy art (ORIGAMI-032 deletes them); no key above may start with these.</summary>
        public static readonly IReadOnlyList<string> RemovedSetPrefixes = new ReadOnlyCollection<string>(new[]
        {
            "Workshop/", "Characters/", "Surfaces/WoodFloor", "Surfaces/PlasterWall",
        });
    }
}
