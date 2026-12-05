using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// Run setup (IC-12 SetupRun, R-001 "런 준비", R-023, R-024). Rolls only on the Setup stream Seeds.Create(seed, Setup), in
    /// this order: (1) unidentified names — each dew in item definition order takes a uniform colour among the colours not yet
    /// taken (names.json order), then each charm a glyph the same way; (2) the revival lamp floor = uniform pick of lamp.floors.
    /// Then, without rolls: fresh generation state (room deck per region and trap deck per region in regions.json order,
    /// special room deck, generation item decks, guarantee counts "&lt;bundle&gt;:&lt;item&gt;") and fresh drop decks.
    /// The starter does not take part (F-014 AC-01).
    /// </summary>
    internal static class RunSetup
    {
        internal static void Apply(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            ContentDb db = w.Content;
            var rng = new RngStream(StreamKind.Setup, Seeds.Create(w.Run.Seed, StreamKind.Setup));
            AssignNames(w, rng, ItemCategory.Dew, db.Names.DewColors);
            AssignNames(w, rng, ItemCategory.Charm, db.Names.CharmGlyphs);

            var gen = new GenState();
            for (int i = 0; i < db.Regions.Count; i++)
            {
                RegionDef r = db.Regions[i];
                if (r.RoomDeck.Count > 0) gen.SetRoomDeck(r.Id, NewDeck(r.RoomDeck));
                if (r.TrapDeck.Count > 0) gen.SetTrapDeck(r.Id, NewDeck(r.TrapDeck));
            }
            gen.SpecialRoomDeck = NewDeck(db.SpecialRoomDeck);
            gen.GenDecks = NewItemDecks(db);
            IReadOnlyList<GuaranteeBundleDef> bundles = db.ItemDecks.Bundles;
            for (int b = 0; b < bundles.Count; b++)
            {
                for (int i = 0; i < bundles[b].Items.Count; i++)
                {
                    ItemCount ic = bundles[b].Items[i];
                    gen.GuaranteeRemaining.TryGetValue(GenState.GuaranteeKey(b, ic.ItemId), out int already);
                    gen.SetGuarantee(b, ic.ItemId, already + ic.Count);
                }
            }
            IReadOnlyList<int> lampFloors = db.ItemDecks.LampFloors;
            gen.LampFloor = lampFloors.Count == 0 ? 0 : lampFloors[rng.Below(lampFloors.Count)];
            gen.LampPlaced = false;
            w.Gen = gen;
            w.DropDecks = NewItemDecks(db);
        }

        /// <summary>A deck in definition order (CONTENT §7.2, §8, §9).</summary>
        internal static Deck NewDeck(IReadOnlyList<WeightedId> cards)
        {
            var list = new List<DeckCard>(cards.Count);
            for (int i = 0; i < cards.Count; i++) list.Add(new DeckCard(cards[i].Id, cards[i].Weight));
            return new Deck(list);
        }

        /// <summary>Category deck + one kind deck per category (item_decks.json, R-024). Used for both generation and drops.</summary>
        internal static ItemDeckState NewItemDecks(ContentDb db)
        {
            var s = new ItemDeckState { Category = NewDeck(db.ItemDecks.CategoryDeck) };
            for (int i = 0; i < db.ItemDecks.KindDecks.Count; i++)
            {
                KindDeckDef k = db.ItemDecks.KindDecks[i];
                s.SetKind(k.Category, NewDeck(k.Kinds));
            }
            return s;
        }

        private static void AssignNames(World w, RngStream rng, ItemCategory category, IReadOnlyList<NamePoolEntry> pool)
        {
            var free = new List<string>(pool.Count);
            for (int i = 0; i < pool.Count; i++) free.Add(pool[i].Id);
            IReadOnlyList<ItemDef> items = w.Content.ItemList;
            for (int i = 0; i < items.Count; i++)
            {
                ItemDef d = items[i];
                if (!d.Unidentified || d.Category != category) continue;
                if (free.Count == 0) throw new InvalidOperationException("name pool for " + category + " is too small");
                int k = rng.Below(free.Count);
                w.Identify.Assign(d.Id, free[k]);
                free.RemoveAt(k);
            }
        }
    }
}
