using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>Run setup (IC-12 SetupRun, R-001 런 준비, R-023, R-024). Blank worlds come from the internal World.CreateBlank
    /// (AD-21) because the setup result is checked before any floor is generated.</summary>
    public class RunSetupTests
    {
        private static World SetUpWorld(uint seed, string starter) => GenFixtures.BlankWorld(seed, starter);

        [TestCase(1u)]
        [TestCase(2u)]
        [TestCase(3u)]
        public void F014_AC01_DewColoursAndCharmGlyphsAreDistinctPoolNamesAndDependOnlyOnTheSeed(uint seed)
        {
            ContentDb db = GenFixtures.Db;
            World a = SetUpWorld(seed, "sparknut");
            World b = SetUpWorld(seed, "frostbun");

            var colours = new List<string>();
            foreach (NamePoolEntry e in db.Names.DewColors) colours.Add(e.Id);
            var glyphs = new List<string>();
            foreach (NamePoolEntry e in db.Names.CharmGlyphs) glyphs.Add(e.Id);
            var dew = new List<string>();
            var charm = new List<string>();
            foreach (ItemDef d in db.ItemList)
            {
                if (!d.Unidentified) continue;
                string name = a.Identify.AssignedName[d.Id];
                Assert.AreEqual(name, b.Identify.AssignedName[d.Id], "same seed → same name whatever the starter: " + d.Id);
                if (d.Category == ItemCategory.Dew) dew.Add(name);
                else charm.Add(name);
            }
            Assert.AreEqual(7, dew.Count);
            Assert.AreEqual(6, charm.Count);
            CollectionAssert.AllItemsAreUnique(dew);
            CollectionAssert.AllItemsAreUnique(charm);
            CollectionAssert.IsSubsetOf(dew, colours);
            CollectionAssert.IsSubsetOf(charm, glyphs);
            Assert.AreEqual(13, a.Identify.AssignedName.Count, "only the 13 unidentified kinds get a name");
        }

        /// <summary>F-014 AC-02 light version (3 seeds): the heal dew gets a pool colour (the 100-seed spread is the Sim).</summary>
        [Test]
        public void F014_AC02_Light_HealDewGetsAPoolColour()
        {
            var seen = new HashSet<string>();
            for (uint seed = 1; seed <= 3; seed++) seen.Add(SetUpWorld(seed, "puddlit").Identify.AssignedName["dew_heal"]);
            Assert.Greater(seen.Count, 0);
            foreach (string c in seen) Assert.IsTrue(ColourIds().Contains(c), c);
        }

        private static List<string> ColourIds()
        {
            var list = new List<string>();
            foreach (NamePoolEntry e in GenFixtures.Db.Names.DewColors) list.Add(e.Id);
            return list;
        }

        [Test]
        public void F015_AC05_FirstFourteenGenerationCategoryDrawsAreOneFullDeck()
        {
            // F-015 AC-05 (SPIRITDEPTHS-043): fruit weight 1 → one full deck is 14 draws.
            World w = SetUpWorld(1, "sparknut");
            Deck deck = w.Gen.GenDecks.Category.Clone();
            var rng = new RngStream(StreamKind.Gen, Seeds.Create(1, StreamKind.Gen, 1, 0));
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < 14; i++)
            {
                string c = deck.Draw(rng);
                counts.TryGetValue(c, out int n);
                counts[c] = n + 1;
            }

            Assert.AreEqual(6, counts["dew"]);
            Assert.AreEqual(5, counts["charm"]);
            Assert.AreEqual(1, counts["fruit"]);
            Assert.AreEqual(1, counts["ribbon"]);
            Assert.AreEqual(1, counts["knot"]);
            Assert.AreEqual(14, deck.Remaining, "refilled right after the 14th draw (AD-04)");
        }

        [Test]
        public void R024_SetupFillsDecksGuaranteesAndTheLampFloor()
        {
            World w = SetUpWorld(5, "puddlit");
            GenState g = w.Gen;

            Assert.AreEqual(12, g.RoomDecks["moss"].Size);
            Assert.AreEqual(13, g.RoomDecks["kiln"].Size);
            Assert.AreEqual(8, g.TrapDecks["moss"].Size);
            Assert.AreEqual(9, g.TrapDecks["kiln"].Size);
            Assert.AreEqual(8, g.SpecialRoomDeck.Size);
            Assert.AreEqual(14, g.GenDecks.Category.Size);
            Assert.AreEqual(13, g.GenDecks.Kinds[ItemCategory.Dew].Size);
            Assert.AreEqual(3, g.GenDecks.Kinds[ItemCategory.Knot].Size);
            // §9 (SPIRITDEPTHS-043): bundle 0 (floors 1–4) = bond_ribbon 2 only; bundle 1 (floors 6–9) unchanged.
            Assert.AreEqual(2, g.GuaranteeRemaining["0:bond_ribbon"]);
            Assert.IsFalse(g.GuaranteeRemaining.ContainsKey("0:dew_sturdy"));
            Assert.IsFalse(g.GuaranteeRemaining.ContainsKey("0:charm_temper"));
            Assert.AreEqual(2, g.GuaranteeRemaining["1:dew_sturdy"]);
            Assert.AreEqual(3, g.GuaranteeRemaining["1:charm_temper"]);
            Assert.AreEqual(2, g.GuaranteeRemaining["1:bond_ribbon"]);
            Assert.AreEqual(4, g.GuaranteeRemaining.Count);
            CollectionAssert.Contains(new[] { 2, 3, 4, 6, 7, 8 }, g.LampFloor);
            Assert.IsFalse(g.LampPlaced);
            Assert.AreNotSame(g.GenDecks, w.DropDecks, "R-024: drop decks are separate decks");
            Assert.AreNotSame(g.GenDecks.Category, w.DropDecks.Category);
            Assert.AreEqual(14, w.DropDecks.Category.Size);
            Assert.AreEqual(0, w.DropDecks.Category.DrawCount);
        }

        [Test]
        public void R001_SetupRollsOnlyTheSetupStreamAndAddsNoCreature()
        {
            World plain = World.CreateBlank(GenFixtures.Db, GenFixtures.GenRules(), 9, "sparknut");
            World set = SetUpWorld(9, "sparknut");

            Assert.AreEqual(1, set.NextCreatureIdPeek);
            Assert.AreEqual(0, set.Creatures.Count);
            for (int i = 0; i < 5; i++) Assert.AreEqual(plain.Progress.Below(1000), set.Progress.Below(1000), "progress stream untouched");
        }

        [Test]
        public void R001_LampFloorsSpreadOverSeeds()
        {
            var floors = new HashSet<int>();
            for (uint seed = 1; seed <= 40; seed++) floors.Add(SetUpWorld(seed, "sparknut").Gen.LampFloor);
            Assert.Greater(floors.Count, 3, "the lamp floor is a uniform pick, not a constant");
        }
    }
}
