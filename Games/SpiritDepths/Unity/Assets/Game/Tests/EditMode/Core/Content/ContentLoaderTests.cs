using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Content
{
    public class ContentLoaderTests
    {
        private static string Describe(IReadOnlyList<ContentError> errors)
        {
            var parts = new List<string>();
            foreach (ContentError e in errors) parts.Add(e.ToString());
            return string.Join("\n", parts);
        }

        [Test]
        public void IC03_ValidFixtureLoadsWithoutErrors()
        {
            new FixtureSource().Load(out IReadOnlyList<ContentError> errors);
            Assert.AreEqual(0, errors.Count, Describe(errors));
        }

        [Test]
        public void IC03_ContentFilesListsTheFifteenFiles()
        {
            CollectionAssert.AreEqual(new[]
            {
                "elements", "species", "moves", "statuses", "items", "traps", "names", "floors",
                "regions", "rooms", "item_decks", "bosses", "progression", "balance", "guides",
            }, new List<string>(ContentFiles.All));
        }

        [Test]
        public void IC03_LoaderReadsAllFifteenFiles()
        {
            var seen = new List<string>();
            var source = new RecordingSource(new FixtureSource(), seen);
            ContentLoader.Load(source);
            CollectionAssert.AreEqual(ContentFiles.All, seen);
        }

        [Test]
        public void IC03_LoadedDefinitions()
        {
            ContentDb db = FixtureSource.ValidDb();
            Assert.AreEqual(16, db.SpeciesList.Count);
            Assert.AreEqual(31, db.MoveList.Count);
            Assert.AreEqual(11, db.StatusList.Count);
            Assert.AreEqual(20, db.ItemList.Count);
            Assert.AreEqual(4, db.TrapList.Count);
            Assert.AreEqual(6, db.ElementList.Count);
            Assert.AreEqual(10, db.Floors.Count);
            Assert.AreEqual(2, db.Regions.Count);
            Assert.AreEqual(9, db.RoomTypes.Count);
            Assert.AreEqual(2, db.Bosses.Count);
            Assert.AreEqual(12, db.Guides.Count);

            SpeciesDef s = db.Species("sparknut");
            Assert.AreEqual("불씨톨", s.Name);
            Assert.AreEqual("fire", s.ElementId);
            Assert.AreEqual(SpeciesStage.First, s.Stage);
            Assert.AreEqual("hearthtail", s.EvolvesToId);
            Assert.IsNull(s.EvolvesFromId);
            Assert.AreEqual(20, s.Base.Hp);
            Assert.AreEqual(7, s.Base.Get(StatKind.Atk));
            Assert.AreEqual(40, s.Growth.HpTenths);
            Assert.AreEqual(15, s.Growth.GetTenths(StatKind.Atk));
            Assert.AreEqual(9, s.Growth.DefTenths);
            Assert.IsFalse(s.Fast);
            Assert.IsNull(s.FleeThresholdPct);
            Assert.IsTrue(s.IsStarter);
            Assert.AreEqual(0, s.StarterOrder);
            Assert.AreEqual(3, s.Learnset.Count);
            Assert.AreEqual("cinder_nip", s.Learnset[1].MoveId);
            Assert.AreEqual(3, s.Learnset[1].Level);
            Assert.AreEqual("sparknut", db.Species("hearthtail").EvolvesFromId);
            Assert.AreEqual(-1, db.Species("hearthtail").StarterOrder);

            SpeciesDef fluff = db.Species("staticfluff");
            Assert.IsTrue(fluff.Fast);
            Assert.AreEqual(25, fluff.FleeThresholdPct);

            SpeciesDef boss = db.Species("bellcrab");
            Assert.AreEqual(SpeciesStage.Boss, boss.Stage);
            Assert.AreEqual(0, boss.Growth.HpTenths);
            Assert.AreEqual(15, boss.BossDisplayLevel);
            Assert.AreEqual("bellcrab", boss.BossScriptId);
            Assert.AreEqual(2, boss.BossPhases.Count);
            Assert.AreEqual("fire", boss.BossPhases[1].ElementId);
            Assert.AreEqual(120, boss.BossPhases[1].AtkPct);
            Assert.AreEqual("molten_rain", boss.BossPhases[1].Moves[0]);
            Assert.IsFalse(boss.Recruitable);

            CollectionAssert.AreEqual(new[] { "sparknut", "puddlit", "frostbun" }, new List<string> { db.Starters[0].Id, db.Starters[1].Id, db.Starters[2].Id });
        }

        [Test]
        public void IC03_LoadedMovesStatusesItems()
        {
            ContentDb db = FixtureSource.ValidDb();
            MoveDef bump = db.Move("bump");
            Assert.IsTrue(bump.IsBump);
            Assert.AreEqual(MoveShape.Melee, bump.Shape);
            Assert.AreEqual(90, bump.Accuracy);
            MoveDef glow = db.Move("hearth_glow");
            Assert.IsNull(glow.Accuracy);
            Assert.AreEqual(MoveShape.Self, glow.Shape);
            Assert.AreEqual("selfStatus", glow.Effects[0].Type);
            Assert.AreEqual("empowered", glow.Effects[0].StatusId);
            Assert.AreEqual(5, glow.Effects[0].Turns);
            Assert.IsNull(glow.Effects[0].ChancePct);
            MoveDef nip = db.Move("cinder_nip");
            Assert.AreEqual(30, nip.Effects[0].ChancePct);
            MoveDef call = db.Move("burrow_call");
            Assert.IsTrue(call.BossOnly);
            Assert.AreEqual("clodpup", call.Effects[0].SpeciesId);
            Assert.AreEqual(5, call.Effects[0].Level);
            Assert.AreEqual(2, call.Effects[0].Max);
            Assert.AreEqual(4, call.Effects[0].Cap);
            Assert.AreEqual(50, db.Move("warmth_steal").Effects[0].Pct);

            StatusDef soaked = db.Status("soaked");
            Assert.IsTrue(soaked.IsBad);
            Assert.AreEqual(StatusTiming.Turns, soaked.Timing);
            Assert.AreEqual("water", soaked.ImmuneElementId);
            Assert.AreEqual(-4, soaked.Params["agiDelta"]);
            Assert.AreEqual(StatusTiming.Actions, db.Status("dazed").Timing);
            Assert.IsFalse(db.Status("hasted").IsBad);

            ItemDef lamp = db.Item("revival_lamp");
            Assert.AreEqual(ItemCategory.Special, lamp.Category);
            Assert.AreEqual(50, lamp.Params["hpPct"]);
            Assert.IsTrue(db.Item("dew_heal").Unidentified);
            Assert.AreEqual(20, db.Item("dew_heal").StackMax);
            Assert.AreEqual(15, db.Trap("trap_spike").Params["damagePct"]);
        }

        [Test]
        public void IC03_LoadedFloorsRegionsDecksBosses()
        {
            ContentDb db = FixtureSource.ValidDb();
            FloorDef f1 = db.Floor(1);
            Assert.AreEqual(FloorKind.Normal, f1.Kind);
            Assert.AreEqual("moss", f1.RegionId);
            Assert.AreEqual(70, f1.SleepPct);
            Assert.AreEqual(6, f1.SpawnDeck.Count);
            Assert.AreEqual(FloorDef.Unchosen2, f1.SpawnDeck[5].Id);
            FloorDef f5 = db.Floor(5);
            Assert.AreEqual(FloorKind.Boss, f5.Kind);
            Assert.AreEqual("moundmother", f5.BossSpeciesId);
            Assert.AreEqual(0, f5.SpawnDeck.Count);

            Assert.AreEqual("bgm_boss", db.BossMusicId);
            Assert.AreEqual(5, db.Region("kiln").RoomDeck.Count);
            Assert.AreEqual("special", db.RoomType("room_vault").Kind);
            Assert.AreEqual(2, db.RoomType("room_vault").Params["items"]);
            Assert.AreEqual(3, db.SpecialRoomDeck.Count);
            Assert.AreEqual(40, db.Layout.MapWidth);
            Assert.AreEqual(100, db.Layout.MaxAttempts);

            ItemDecksDef d = db.ItemDecks;
            Assert.AreEqual("dew", d.CategoryDeck[0].Id);
            Assert.AreEqual(ItemCategory.Knot, d.KindDecks[4].Category);
            Assert.AreEqual(2, d.Bundles.Count);
            Assert.AreEqual("charm_temper", d.Bundles[0].Items[1].ItemId);
            Assert.AreEqual(3, d.Bundles[0].Items[1].Count);
            Assert.AreEqual("glow_fruit", d.FloorFruitItemId);
            Assert.AreEqual("revival_lamp", d.LampItemId);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 6, 7, 8 }, new List<int>(d.LampFloors));
            Assert.AreEqual(10, d.DropChancePct);

            BossDef b1 = db.BossForFloor(5);
            Assert.AreEqual("moundmother", b1.SpeciesId);
            Assert.AreEqual(new Pos(10, 7), b1.BossCell);
            Assert.AreEqual(new Pos(10, 19), b1.ArrivalCell);
            Assert.AreEqual(new Pos(10, 4), b1.StairsCell);
            Assert.AreEqual("guarded", b1.Phase2SelfStatusId);
            Assert.AreEqual("burrow_call", b1.Phase2ForcedMoveId);
            Assert.AreEqual(new Pos(10, 18), b1.ExpectedAllyCells[0]);
            BossDef b2 = db.BossForFloor(10);
            Assert.AreEqual(new Pos(10, 8), b2.BossCell);
            Assert.IsNull(b2.StairsCell);
            Assert.IsNull(b2.Phase2SelfStatusId);
            Assert.IsTrue(b2.Victory);
            Assert.IsNull(db.BossForFloor(3));

            Assert.AreEqual(20, db.Progression.MaxLevel);
            Assert.AreEqual(3, db.Progression.Decay.Count);
            Assert.IsNull(db.Progression.Decay[2].maxDiff);
            Assert.AreEqual(50, db.Progression.Decay[1].pct);
            Assert.AreEqual(10, db.NeedExp(1));
            Assert.AreEqual(45, db.NeedExp(8));
            Assert.AreEqual(75, db.Balance.Get("wildHpPct"));
            Assert.AreEqual(38, db.Balance.All.Count);
            Assert.AreEqual("G12", db.Guides[11].Id);
        }

        [Test]
        public void IC03_LookupsThrowOrReturnNullForUnknownIds()
        {
            ContentDb db = FixtureSource.ValidDb();
            Assert.Throws<KeyNotFoundException>(() => db.Species("nope"));
            Assert.Throws<KeyNotFoundException>(() => db.Move("nope"));
            Assert.Throws<KeyNotFoundException>(() => db.Status("nope"));
            Assert.Throws<KeyNotFoundException>(() => db.Item("nope"));
            Assert.Throws<KeyNotFoundException>(() => db.Trap("nope"));
            Assert.Throws<KeyNotFoundException>(() => db.Region("nope"));
            Assert.Throws<KeyNotFoundException>(() => db.RoomType("nope"));
            Assert.Throws<KeyNotFoundException>(() => db.Floor(11));
            Assert.Throws<KeyNotFoundException>(() => db.Balance.Get("nope"));
            Assert.IsFalse(db.TryGetSpecies("nope", out SpeciesDef s));
            Assert.IsNull(s);
            Assert.IsTrue(db.TryGetMove("geyser", out MoveDef m));
            Assert.AreEqual("geyser", m.Id);
            Assert.IsTrue(db.TryGetItem("dew_heal", out _));
            Assert.IsTrue(db.TryGetStatus("burn", out _));
            Assert.IsTrue(db.TryGetTrap("trap_bog", out _));
            Assert.IsTrue(db.TryGetRegion("moss", out _));
            Assert.IsTrue(db.TryGetRoomType("room_ash", out _));
            Assert.IsTrue(db.TryGetElement("plain", out ElementDef plain));
            Assert.IsTrue(plain.IsPlain);
        }

        [Test]
        public void IC03_LoadThrowsContentExceptionWithAllErrors()
        {
            FixtureSource src = new FixtureSource()
                .Set("species", "species[0].base.hp", "0")
                .Set("moves", "moves[1].power", "-1");
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(src));
            Assert.AreEqual(2, e.Errors.Count, e.Message);
            Assert.AreEqual("species.json species[0].base.hp: must be >= 1", e.Errors[0].ToString());
            StringAssert.Contains("moves.json moves[1].power", e.Message);
        }

        [Test]
        public void IC03_LoadUncheckedReturnsPartialDatabase()
        {
            ContentDb db = ContentLoader.LoadUnchecked(new FixtureSource(empty: true), out IReadOnlyList<ContentError> errors);
            Assert.IsNotNull(db);
            Assert.AreEqual(0, db.SpeciesList.Count);
            Assert.Greater(errors.Count, 15);
            Assert.AreEqual("elements.json: file is missing", errors[0].ToString());
        }

        private sealed class RecordingSource : IContentSource
        {
            private readonly IContentSource _inner;
            private readonly List<string> _seen;

            internal RecordingSource(IContentSource inner, List<string> seen)
            {
                _inner = inner;
                _seen = seen;
            }

            public string Read(string fileName)
            {
                _seen.Add(fileName);
                return _inner.Read(fileName);
            }
        }
    }
}
