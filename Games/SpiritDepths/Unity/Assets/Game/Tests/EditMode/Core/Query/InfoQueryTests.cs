using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Query
{
    /// <summary>F-020 / IC-15 InfoQuery.Inspect: creature, item, terrain and trap panels; nothing changes (AC-01); unidentified
    /// items never show their effect (R-023, review 004 I-01).</summary>
    public class InfoQueryTests
    {
        private static ContentDb Db => TestContent.Db;

        private static ScenarioBuilder B() => new ScenarioBuilder(Db);

        private static CellInfo At(GameSession s, int x, int y) => InfoQuery.Inspect(s.World, new Pos(x, y));

        // ---- AC-01 ----

        [Test]
        public void F020_AC01_InspectChangesNeitherTimeNorState()
        {
            ScenarioBuilder b = B().Room(9, 5).Water((3, 3)).Trap("trap_spike", 4, 4, hidden: false).Item(5, 2, "dew_heal");
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4);
            GameSession s = b.Build();
            string before = s.Fingerprint();
            GameTime now = s.World.Now;

            for (int y = -1; y <= 7; y++)
            {
                for (int x = -1; x <= 11; x++) InfoQuery.Inspect(s.World, new Pos(x, y));
            }

            Assert.AreEqual(now, s.World.Now);
            Assert.AreEqual(before, s.Fingerprint());
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        // ---- AC-02 matchup hints ----

        [TestCase("frostcap", Matchup.Strong)]
        [TestCase("diverbug", Matchup.Weak)]
        [TestCase("clodpup", Matchup.Normal)]
        public void F020_AC02_MatchupHintPerHeroMove(string wildSpecies, Matchup expected)
        {
            ScenarioBuilder b = B().Room(9, 5);
            b.Hero("sparknut", 3, 1, 1).Moves("spark_flick", "cinder_nip");
            b.Put(wildSpecies, 1, Side.Wild, 3, 1).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            CreatureInfo c = At(s, 3, 1).Creature;

            Assert.IsNotNull(c);
            CollectionAssert.AreEqual(new[] { expected, expected }, c.HeroMoveMatchups);
        }

        // ---- AC-03 recruit chance ----

        [Test]
        public void F020_AC03_AdjacentClodpupAt4Of16Shows65()
        {
            ScenarioBuilder b = B().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4);
            GameSession s = b.Build();

            CreatureInfo c = At(s, 2, 1).Creature;

            Assert.AreEqual(16, c.MaxHp);
            Assert.AreEqual(4, c.Hp);
            Assert.IsTrue(c.CanRecruit);
            Assert.AreEqual(65, c.RecruitChance);
            Assert.AreEqual(SpiritDepths.Core.Rules.Recruit.RecruitRules.Chance(s.World, s.World.Get(c.Id)), c.RecruitChance, "R-015 value");
        }

        [Test]
        public void F020_AC03_BossShowsNoRecruitChance()
        {
            ScenarioBuilder b = B().Room(15, 12).Floor(5);
            b.Hero("hearthtail", 8, 10, 9);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Hunting(10, 8);
            GameSession s = b.Build();

            CreatureInfo c = At(s, 10, 7).Creature;

            Assert.IsNotNull(c);
            Assert.AreEqual(boss.Id, c.Id);
            Assert.IsTrue(c.IsBoss);
            Assert.IsFalse(c.CanRecruit);
            Assert.IsNull(c.RecruitChance);
            Assert.AreEqual(Db.Species("moundmother").BossDisplayLevel, c.DisplayLevel);
        }

        [Test]
        public void F020_SummonShowsNoRecruitChance()
        {
            ScenarioBuilder b = B().Room(9, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4).Summon();
            GameSession s = b.Build();

            CreatureInfo c = At(s, 2, 1).Creature;

            Assert.IsFalse(c.CanRecruit);
            Assert.IsNull(c.RecruitChance);
        }

        // ---- AC-04 / visibility ----

        [Test]
        public void F020_AC04_ACreatureOnARememberedCellIsNotShown()
        {
            ScenarioBuilder b = B().RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 15, 2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            Assert.IsNotNull(s.World.CreatureAt(new Pos(15, 2)), "premise: the wild is there");
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(15, 2)), "premise: out of sight");

            CellInfo info = At(s, 15, 2);

            Assert.AreEqual(CellVisibility.Remembered, info.Visibility);
            Assert.IsNull(info.Creature);
            Assert.AreEqual("바닥", info.TerrainName);
            Assert.AreEqual(InfoQuery.NotVisibleNote, info.TerrainEffect);
        }

        [Test]
        public void F020_AnUnvisitedCellIsUnknown()
        {
            ScenarioBuilder b = B().Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 15, 2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            CellInfo info = At(s, 15, 2);

            Assert.AreEqual(CellVisibility.Unknown, info.Visibility);
            Assert.AreEqual("아직 가 보지 않은 곳", info.TerrainName);
            Assert.IsNull(info.Creature);
            CollectionAssert.IsEmpty(info.Items);
            Assert.IsNull(info.Trap);
            Assert.AreEqual(CellVisibility.Unknown, At(s, -1, 0).Visibility, "outside the grid");
            Assert.AreEqual(CellVisibility.Unknown, At(s, 99, 99).Visibility);
        }

        [Test]
        public void F020_ARememberedCellShowsItsRememberedTopItemWithoutCount()
        {
            ScenarioBuilder b = B().Room(15, 3).Item(15, 2, "glow_fruit", 2).Item(15, 2, "bond_ribbon");
            b.Hero("sparknut", 1, 7, 2);
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(15, 2)), "premise: seen on arrival");
            Assert.IsTrue(s.Submit(Command.Move(Dir.W)).Accepted);
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(15, 2)), "premise: out of sight now");

            CellInfo info = At(s, 15, 2);

            Assert.AreEqual(CellVisibility.Remembered, info.Visibility);
            Assert.AreEqual(1, info.Items.Count, "only the remembered top item");
            Assert.AreEqual("bond_ribbon", info.Items[0].ItemId);
            Assert.AreEqual(0, info.Items[0].Count, "the count is not remembered");
        }

        // ---- creature panel ----

        [Test]
        public void F020_CreaturePanelFields()
        {
            ScenarioBuilder b = B().Room(9, 5);
            b.Hero("sparknut", 3, 1, 1).Moves("spark_flick", "cinder_nip").Cooldown("cinder_nip", 3).Knot("sturdy_knot");
            // Statuses on a wild that acts late (a dazed hero would lose its first turns during Build).
            PutSpec wild = b.Put("frostcap", 2, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100).Status("slowed", 4).Status("dazed", 2);
            GameSession s = b.Build();

            CreatureInfo hero = At(s, 1, 1).Creature;
            Assert.AreEqual("sparknut", hero.SpeciesId);
            Assert.AreEqual("불씨톨", hero.Name);
            Assert.AreEqual("fire", hero.ElementId);
            Assert.AreEqual(3, hero.Level);
            Assert.AreEqual(3, hero.DisplayLevel);
            Assert.IsFalse(hero.IsBoss);
            Assert.IsNull(hero.Ai, "AI state only for wilds");
            Assert.AreEqual("sturdy_knot", hero.KnotId);
            Assert.IsFalse(hero.CanRecruit);
            Assert.IsNull(hero.RecruitChance);
            Assert.AreEqual(Db.Progression.EvolveLevel, hero.EvolveLevel, "first-stage species");

            Assert.AreEqual(2, hero.Moves.Count);
            Assert.AreEqual(1, hero.Moves[0].Slot);
            Assert.AreEqual("spark_flick", hero.Moves[0].MoveId);
            Assert.AreEqual(Db.Move("spark_flick").Name, hero.Moves[0].Name);
            Assert.AreEqual("fire", hero.Moves[0].ElementId);
            Assert.IsTrue(hero.Moves[0].Ready);
            Assert.AreEqual(0, hero.Moves[0].CooldownTurnsLeft);
            Assert.AreEqual("cinder_nip", hero.Moves[1].MoveId);
            Assert.IsFalse(hero.Moves[1].Ready);
            Assert.AreEqual(3, hero.Moves[1].CooldownTurnsLeft);

            CreatureInfo w = At(s, 4, 1).Creature;
            var slowed = Find(w.Statuses, "slowed");
            Assert.AreEqual("둔화", slowed.Name);
            Assert.AreEqual(4, slowed.Remaining);
            Assert.IsFalse(slowed.CountsActions);
            var dazed = Find(w.Statuses, "dazed");
            Assert.AreEqual(2, dazed.Remaining);
            Assert.IsTrue(dazed.CountsActions);

            Assert.AreEqual(wild.Id, w.Id);
            Assert.AreEqual(WildAiState.Sleeping, w.Ai);
            Assert.IsNull(w.EvolveLevel, "single-stage species");
            Assert.IsTrue(w.CanRecruit);
        }

        private static StatusInfo Find(IReadOnlyList<StatusInfo> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].StatusId == id) return list[i];
            }
            Assert.Fail("no status " + id);
            return null;
        }

        // ---- items ----

        [Test]
        public void F020_StackedPileIsTopFirstWithCounts()
        {
            ScenarioBuilder b = B().Room(5, 3).Item(3, 2, "glow_fruit", 2).Item(3, 2, "bond_ribbon");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            CellInfo info = At(s, 3, 2);

            Assert.AreEqual(CellVisibility.Visible, info.Visibility);
            Assert.AreEqual(2, info.Items.Count);
            Assert.AreEqual("bond_ribbon", info.Items[0].ItemId, "top first");
            Assert.AreEqual(1, info.Items[0].Count);
            Assert.AreEqual("glow_fruit", info.Items[1].ItemId);
            Assert.AreEqual(2, info.Items[1].Count);
            Assert.AreEqual(Db.Item("glow_fruit").Name, info.Items[1].DisplayName);
            Assert.AreEqual(Db.Item("glow_fruit").Description, info.Items[1].Description);
            Assert.IsTrue(info.Items[1].Identified, "never-unidentified kinds count as identified");
        }

        /// <summary>R-023 / CONTENT §14 / review 004 I-01: no unidentified kind shows its real name or effect.</summary>
        [Test]
        public void R023_UnidentifiedItemsNeverLeakTheirEffect()
        {
            int checkedKinds = 0;
            for (int i = 0; i < Db.ItemList.Count; i++)
            {
                ItemDef def = Db.ItemList[i];
                if (!def.Unidentified) continue;
                ScenarioBuilder b = B().Room(5, 3).Item(3, 2, def.Id);
                b.Hero("sparknut", 1, 1, 2);
                GameSession s = b.Build();

                ItemInfo item = At(s, 3, 2).Items[0];

                Assert.AreEqual(def.Id, item.ItemId);
                Assert.IsFalse(item.Identified, def.Id);
                Assert.AreEqual(InfoQuery.UnidentifiedDescription, item.Description, def.Id);
                Assert.AreNotEqual(def.Description, item.Description, def.Id);
                Assert.AreNotEqual(def.Name, item.DisplayName, def.Id + ": the real name must not show");
                Assert.AreEqual(Texts.ItemName(s.World, def.Id), item.DisplayName, def.Id + ": the single shown-name source (AD-46)");
                checkedKinds++;
            }
            Assert.AreEqual(13, checkedKinds, "7 dews + 6 charms");
        }

        [Test]
        public void R023_IdentifiedItemsShowTheirNameAndEffect()
        {
            ScenarioBuilder b = B().Room(5, 3).Item(3, 2, "dew_heal").Identified("dew_heal");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            ItemInfo item = At(s, 3, 2).Items[0];

            Assert.IsTrue(item.Identified);
            Assert.AreEqual(Db.Item("dew_heal").Name, item.DisplayName);
            Assert.AreEqual(Db.Item("dew_heal").Description, item.Description);
        }

        // ---- terrain / traps ----

        [Test]
        public void F020_WaterShowsItsEffect()
        {
            ScenarioBuilder b = B().Room(5, 3).Water((3, 2));
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            CellInfo info = At(s, 3, 2);

            Assert.AreEqual(Tile.Water, info.Tile);
            Assert.AreEqual("얕은 물", info.TerrainName);
            Assert.AreEqual("그을음을 씻어 냄, 물 정령 AGI +3", info.TerrainEffect);
        }

        [Test]
        public void F020_AHiddenTrapIsNotShownARevealedOneIs()
        {
            ScenarioBuilder b = B().Room(5, 3).Trap("trap_spike", 2, 2, hidden: true).Trap("trap_bog", 3, 2, hidden: false);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            Assert.IsNull(At(s, 2, 2).Trap);
            TrapInfo bog = At(s, 3, 2).Trap;
            Assert.IsNotNull(bog);
            Assert.AreEqual("trap_bog", bog.TrapId);
            Assert.AreEqual("늪 함정", bog.Name);
            Assert.AreEqual(Db.Trap("trap_bog").Description, bog.Description);
        }

        [Test]
        public void F020_AHiddenSecretDoorLooksLikeAWall()
        {
            ScenarioBuilder b = B().Room(5, 3).SecretDoor((3, 2));
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            CellInfo info = At(s, 3, 2);

            Assert.AreEqual(Tile.Wall, info.Tile);
            Assert.AreEqual("벽", info.TerrainName);
            Assert.AreEqual(At(s, 0, 2).TerrainEffect, info.TerrainEffect, "same as a real wall");
        }

        [Test]
        public void F020_EveryTileHasAName()
        {
            foreach (Tile t in System.Enum.GetValues(typeof(Tile)))
            {
                Assert.IsFalse(string.IsNullOrEmpty(InfoQuery.TerrainNameOf(t)), t.ToString());
                Assert.IsNotNull(InfoQuery.TerrainEffectOf(t), t.ToString());
            }
        }

        [Test]
        public void IC15_NullWorldThrows()
        {
            Assert.Throws<System.ArgumentNullException>(() => InfoQuery.Inspect(null, new Pos(0, 0)));
        }
    }
}
