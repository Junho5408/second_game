using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>floors.json (CONTENT §7, §7.1), regions.json (§7.2, §5.4) and rooms.json (§7.2, §8, R-020).</summary>
    public class FloorDataTests
    {
        // §7: floor, region, rooms, initial wilds, Lv min–max, traps, random items min–max, special rooms, secret %, sleep % (R-017)
        [TestCase(1, "moss", 5, 2, 1, 1, 1, 3, 4, 1, 0, 70)]
        [TestCase(2, "moss", 5, 5, 1, 2, 2, 3, 4, 1, 35, 60)]
        [TestCase(3, "moss", 6, 5, 2, 4, 2, 3, 4, 1, 35, 60)]
        [TestCase(4, "moss", 6, 6, 4, 5, 3, 3, 4, 1, 35, 60)]
        [TestCase(6, "kiln", 6, 7, 7, 8, 3, 3, 4, 1, 35, 30)]
        [TestCase(7, "kiln", 7, 8, 8, 9, 4, 3, 4, 1, 35, 30)]
        [TestCase(8, "kiln", 7, 8, 9, 10, 4, 3, 4, 1, 35, 30)]
        [TestCase(9, "kiln", 7, 9, 10, 11, 5, 3, 4, 1, 35, 30)]
        public void Content7_NormalFloorRow(int floor, string region, int rooms, int wilds, int lvMin, int lvMax, int traps,
            int itemsMin, int itemsMax, int special, int secretPct, int sleepPct)
        {
            FloorDef f = TestContent.Db.Floor(floor);
            Assert.AreEqual(FloorKind.Normal, f.Kind);
            Assert.AreEqual(region, f.RegionId);
            Assert.AreEqual(new[] { rooms, wilds, lvMin, lvMax, traps, itemsMin, itemsMax, special, secretPct, sleepPct }, new[]
            {
                f.NormalRooms, f.InitialWilds, f.LevelMin, f.LevelMax, f.Traps, f.RandomItemsMin, f.RandomItemsMax,
                f.SpecialRooms, f.SecretRoomPct, f.SleepPct,
            });
            Assert.IsNull(f.BossSpeciesId);
        }

        [TestCase(5, "moss", "moundmother")]
        [TestCase(10, "kiln", "bellcrab")]
        public void Content7_BossFloorRow(int floor, string region, string boss)
        {
            FloorDef f = TestContent.Db.Floor(floor);
            Assert.AreEqual(FloorKind.Boss, f.Kind);
            Assert.AreEqual(region, f.RegionId);
            Assert.AreEqual(boss, f.BossSpeciesId);
            Assert.AreEqual(0, f.Traps);
            Assert.AreEqual(0, f.RandomItemsMax);
            Assert.AreEqual(0, f.SpawnDeck.Count);
        }

        [Test]
        public void Content7_TenFloorsInOrder()
        {
            var numbers = new List<int>();
            foreach (FloorDef f in TestContent.Db.Floors) numbers.Add(f.Floor);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, numbers);
        }

        // §7.1 rows: deck in table column order (weight 0 columns omitted, DS-8) and the "합" column
        [TestCase(1, "frostcap 3, diverbug 1, clodpup 3, staticfluff 1, @unchosen1 1, @unchosen2 1", 10)]
        [TestCase(2, "frostcap 3, diverbug 1, clodpup 3, staticfluff 2, @unchosen1 1, @unchosen2 1", 11)]
        [TestCase(3, "frostcap 2, diverbug 2, clodpup 2, staticfluff 2, foxfire 2, @unchosen1 1, @unchosen2 1", 12)]
        [TestCase(4, "frostcap 2, diverbug 2, clodpup 1, staticfluff 3, foxfire 2, @unchosen1 1, @unchosen2 1", 12)]
        [TestCase(6, "frostcap 1, diverbug 2, foxfire 3, flickfinch 2, cairnhound 2, stormjelly 1, @unchosen1 1, @unchosen2 1", 13)]
        [TestCase(7, "frostcap 1, diverbug 1, foxfire 3, flickfinch 3, cairnhound 2, stormjelly 2, @unchosen1 1, @unchosen2 1", 14)]
        [TestCase(8, "frostcap 1, diverbug 1, foxfire 2, flickfinch 3, cairnhound 3, stormjelly 2, @unchosen1 1, @unchosen2 1", 14)]
        [TestCase(9, "frostcap 1, diverbug 1, foxfire 2, flickfinch 2, cairnhound 3, stormjelly 3, @unchosen1 1, @unchosen2 1", 14)]
        public void Content7_1_SpawnDeck(int floor, string deck, int sum)
        {
            FloorDef f = TestContent.Db.Floor(floor);
            Assert.AreEqual(deck, ContentDataFormat.Deck(f.SpawnDeck));
            Assert.AreEqual(sum, ContentDataFormat.DeckSum(f.SpawnDeck));
        }

        // §7.2 / §5.4: region, floors, palette, music, room deck, trap deck (sum 8 / 9)
        [TestCase(0, "moss", "이끼 굴", "1 2 3 4 5", "moss", "bgm_moss",
            "room_empty 4, room_pillars 2, room_grass 3, room_pond 3",
            "trap_spike 3, trap_bog 3, trap_alarm 1, trap_warp 1", 8)]
        [TestCase(1, "kiln", "가마 광맥", "6 7 8 9 10", "kiln", "bgm_kiln",
            "room_empty 4, room_pillars 4, room_grass 1, room_pond 1, room_ash 3",
            "trap_spike 3, trap_bog 2, trap_alarm 2, trap_warp 2", 9)]
        public void Content7_2_RegionRow(int index, string id, string name, string floors, string palette, string music,
            string roomDeck, string trapDeck, int trapSum)
        {
            RegionDef r = TestContent.Db.Regions[index];
            Assert.AreEqual(id, r.Id);
            Assert.AreEqual(name, r.Name);
            Assert.AreEqual(floors, ContentDataFormat.Ints(r.Floors));
            Assert.AreEqual(palette, r.PaletteId);
            Assert.AreEqual(music, r.MusicId);
            Assert.AreEqual(roomDeck, ContentDataFormat.Deck(r.RoomDeck));
            Assert.AreEqual(trapDeck, ContentDataFormat.Deck(r.TrapDeck));
            Assert.AreEqual(trapSum, ContentDataFormat.DeckSum(r.TrapDeck));
        }

        [Test]
        public void Content7_2_BossMusic()
        {
            Assert.AreEqual("bgm_boss", TestContent.Db.BossMusicId);
        }

        // id, name, kind, params (sorted key=value)
        [TestCase(0, "room_empty", "빈 방", "normal", "")]
        [TestCase(1, "room_pillars", "기둥 방", "normal", "minInner=6, pillarsMax=4, pillarsMin=2")]
        [TestCase(2, "room_grass", "풀숲 방", "normal", "maxPct=60, minPct=40")]
        [TestCase(3, "room_pond", "물웅덩이 방", "normal", "maxPct=50, minPct=30")]
        [TestCase(4, "room_ash", "잿더미 방", "normal", "")]
        [TestCase(5, "room_shrine", "샘터", "special", "")]
        [TestCase(6, "room_nest", "둥지", "special", "items=1, levelBonus=0, wilds=1")]
        [TestCase(7, "room_vault", "보물방", "special", "guardians=1, items=2, levelBonus=1")]
        [TestCase(8, "room_secret", "비밀 방", "secret", "extraKnotPct=30, items=1")]
        public void Content8_RoomTypeRow(int index, string id, string name, string kind, string parameters)
        {
            RoomTypeDef r = TestContent.Db.RoomTypes[index];
            Assert.AreEqual(id, r.Id);
            Assert.AreEqual(name, r.Name);
            Assert.AreEqual(kind, r.Kind);
            Assert.AreEqual(parameters, ContentDataFormat.Params(r.Params));
        }

        [Test]
        public void Content8_SpecialRoomDeck()
        {
            Assert.AreEqual("room_shrine 3, room_nest 3, room_vault 2", ContentDataFormat.Deck(TestContent.Db.SpecialRoomDeck));
        }

        [Test]
        public void R020_Layout()
        {
            LayoutDef l = TestContent.Db.Layout;
            Assert.AreEqual(new[] { 40, 30, 4, 8, 4, 6, 20, 8, 2, 100 }, new[]
            {
                l.MapWidth, l.MapHeight, l.RoomMin, l.RoomMax, l.EndRoomMin, l.EndRoomMax, l.MinStairsWalk, l.MinWildWalk,
                l.TrapClearance, l.MaxAttempts,
            });
        }
    }
}
