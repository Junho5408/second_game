using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Bot
{
    /// <summary>CONTENT §13.2 reference bot rules (IC-16), F-025 AC-04 (a known unused spring instead of resting).</summary>
    public class ReferenceBotTests
    {
        private static ContentDb Db => TestContent.Db;

        private static ScenarioBuilder B() => new ScenarioBuilder(Db);

        private static string Decide(GameSession s) => new ReferenceBot().Decide(s).ToString();

        // ---- F-025 AC-04 ----

        /// <summary>Room*(9,3), (9,2) = down stairs, Spring((7,2)), sparknut Lv1 (max HP 20) at (1,2), light 500, no wild, no
        /// floor item, no unidentified item in the bag, before 500 turns on the floor.</summary>
        private static GameSession SpringRoom(int hp)
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Stairs(9, 2).Spring((7, 2)).Light(500);
            b.Hero("sparknut", 1, 1, 2).Hp(hp);
            return b.Build();
        }

        [Test]
        public void F025_AC04_Hp10_TravelsToTheSpringInsteadOfResting()
        {
            GameSession s = SpringRoom(10);
            Assert.AreEqual(20, s.World.Hero.MaxHp, "premise: hp% 50");

            Assert.AreEqual("Travel((7,2))", Decide(s));
        }

        [Test]
        public void F025_AC04_DrySpring_Rests()
        {
            GameSession s = SpringRoom(10);
            s.World.Floor.Grid.SetTile(new Pos(7, 2), Tile.SpringDry);

            Assert.AreEqual("Rest()", Decide(s));
        }

        [Test]
        public void F025_AC04_Hp6_NoHealingDew_TravelsToTheSpring()
        {
            GameSession s = SpringRoom(6);

            Assert.AreEqual("Travel((7,2))", Decide(s));
        }

        [Test]
        public void F025_AC04_Hp15_GoesToTheStairsAroundTheSpring()
        {
            GameSession s = SpringRoom(15);

            Command c = new ReferenceBot().Decide(s);
            Assert.AreEqual("Travel((9,2))", c.ToString());

            // R-019 / AD-56: that Travel steps around the spring (it is not its destination) and arrives on the stairs.
            var visited = new List<Pos>();
            int heroId = s.World.Hero.Id;
            Collect(s.Submit(c), heroId, visited);
            while (s.State == SessionState.AutoActive) Collect(s.Continue(), heroId, visited);
            Assert.AreEqual(new Pos(9, 2), s.World.Hero.Pos);
            CollectionAssert.DoesNotContain(visited, new Pos(7, 2));
            Assert.AreEqual(Tile.Spring, s.World.Floor.Grid[new Pos(7, 2)], "unused");
            Assert.AreEqual(15, s.World.Hero.Hp, "no spring heal");
        }

        private static void Collect(StepResult r, int heroId, List<Pos> visited)
        {
            Assert.IsTrue(r.Accepted, r.Reject.ToString());
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is CreatureMovedEvent m && m.Id == heroId) visited.Add(m.To);
            }
        }

        // ---- other §13.2 rules ----

        [Test]
        public void Rule0_AnItemChoiceTakesTheFirstCandidate()
        {
            ScenarioBuilder b = B().Room(5, 3).Bag("charm_temper", 1).Identified("charm_temper");
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Ally, 2, 2);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.UseItem(0)).Accepted);
            Assume.That(s.State == SessionState.AwaitingItemChoice, "premise: tempering asks for a target");

            Command c = new ReferenceBot().Decide(s);

            Assert.AreEqual(CommandKind.ChooseItemTarget, c.Kind);
            Assert.AreEqual(s.World.Pending.Item.Candidates[0], c.Choice);
        }

        [Test]
        public void Rule1_ALearnChoiceReplacesTheLowestScoringSlotWhenTheNewMoveScoresHigher()
        {
            ScenarioBuilder b = B().Room(5, 3);
            PutSpec hero = b.Hero("sparknut", 2, 1, 2).Moves("ash_wave", "hearth_glow", "bonfire_lance");
            GameSession s = b.Build();
            s.Testing.GiveExp(hero.Id, 15); // Lv3 → cinder_nip 9 × 1.25 = 11.25 > hearth_glow (self: 8) < ash_wave 12.5
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State, "premise");

            Assert.AreEqual("LearnChoice(#" + hero.Id + ",2)", Decide(s));
        }

        [Test]
        public void Rule1_TheFirstLowestSlotIsReplaced_AWeakDamageMoveScoresBelowAStatusMove()
        {
            ScenarioBuilder b = B().Room(5, 3);
            PutSpec hero = b.Hero("sparknut", 2, 1, 2).Moves("spark_flick", "hearth_glow", "spark_flick");
            GameSession s = b.Build();
            s.Testing.GiveExp(hero.Id, 15); // spark_flick 6 × 1.25 = 7.5 < 8: slot 1 (the first of the two lowest)
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State, "premise");

            Assert.AreEqual("LearnChoice(#" + hero.Id + ",1)", Decide(s));
        }

        [Test]
        public void Rule1_ALearnChoiceIsSkippedWhenNoSlotScoresLower()
        {
            ScenarioBuilder b = B().Room(5, 3);
            PutSpec hero = b.Hero("sparknut", 2, 1, 2).Moves("bonfire_lance", "ash_wave", "boulder_ram");
            GameSession s = b.Build();
            s.Testing.GiveExp(hero.Id, 15);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State, "premise");

            Assert.AreEqual("LearnChoice(#" + hero.Id + "," + Command.LearnSkip + ")", Decide(s));
        }

        [Test]
        public void Rule1_BotScore()
        {
            ScenarioBuilder b = B().Room(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            World w = s.World;

            Assert.AreEqual(6 * 125, ReferenceBot.BotScoreX100(w, w.Hero, "spark_flick"), "fire on fire: × 1.25");
            Assert.AreEqual(6 * 100, ReferenceBot.BotScoreX100(w, w.Hero, "splash_shot"));
            Assert.AreEqual(800, ReferenceBot.BotScoreX100(w, w.Hero, "hearth_glow"), "self → 8");
            Assert.AreEqual(800, ReferenceBot.BotScoreX100(w, w.Hero, "spring_mend"), "ally → 8");
            Assert.AreEqual(800, ReferenceBot.BotScoreX100(w, w.Hero, "snow_lull"), "status (power 0) → 8");
        }

        [Test]
        public void PartyModeIsAlwaysFight()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Mode(PartyMode.Follow);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Ally, 2, 2);
            GameSession s = b.Build();

            Assert.AreEqual("SetPartyMode(Fight)", Decide(s));

            ScenarioBuilder alone = B().RoomKnown(5, 3).Mode(PartyMode.Follow);
            alone.Hero("sparknut", 1, 1, 2);
            Assert.AreEqual("Wait()", Decide(alone.Build()), "no ally: the mode does not matter (F-025 AC-04 starts with the Travel)");
        }

        [Test]
        public void Rule2_LowHpDrinksAnIdentifiedHealingDew()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("glow_fruit", 1).Bag("dew_heal", 1).Identified("dew_heal");
            b.Hero("sparknut", 1, 1, 2).Hp(7); // 35 %
            b.Put("clodpup", 1, Side.Wild, 4, 2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(1)", Decide(s));
        }

        [Test]
        public void Rule2_AnUnidentifiedHealingDewIsNotDrunkAtLowHp()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("dew_heal", 1);
            b.Hero("sparknut", 1, 1, 2).Hp(7);
            GameSession s = b.Build();

            Assert.AreEqual("Rest()", Decide(s), "rule 2: no wild in sight → rest (rule 6 needs hp% > 60 for unknown items)");
        }

        [Test]
        public void Rule3_DimLightEatsTheSmallFruitFirst()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Light(100).Bag("glow_fruit", 1).Bag("small_glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(1)", Decide(s));
        }

        [Test]
        public void Rule3_LightAbove100KeepsTheFruit()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Light(101).Bag("small_glow_fruit", 1).Stairs(5, 2);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreNotEqual("UseItem(0)", Decide(s));
        }

        [Test]
        public void Rule4_IdentifiedSturdyDewIsDrunk()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("dew_sturdy", 1).Identified("dew_sturdy");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(0)", Decide(s));
        }

        [Test]
        public void Knots_TheHeroWithoutAKnotEquipsTheFirstOne()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("glow_fruit", 1).Bag("nimble_knot", 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("Equip(1,#" + hero.Id + ")", Decide(s));
        }

        [Test]
        public void Rule5_RibbonForAnAdjacentWeakRecruitableWild()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 2).Hp(6).Ai(WildAiState.Sleeping); // 37 %
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(0,#" + wild.Id + ")", Decide(s));
        }

        [Test]
        public void Rule5_NoRibbonAbove40Pct_AttacksInstead()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 2, 2).Hp(7).Ai(WildAiState.Sleeping); // 43 %
            GameSession s = b.Build();

            Command c = new ReferenceBot().Decide(s);

            Assert.IsTrue(c.Kind == CommandKind.UseMove || c.Kind == CommandKind.Move, c.ToString());
            if (c.Kind == CommandKind.Move) Assert.AreEqual(Dir.E, c.Dir, "the basic attack bumps the wild");
        }

        [Test]
        public void Rule5_AnOutOfReachWildIsApproached()
        {
            ScenarioBuilder b = B().RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2).Moves("cinder_nip"); // melee only
            b.Put("clodpup", 1, Side.Wild, 6, 2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            Assert.AreEqual("Move(E)", Decide(s));
        }

        [Test]
        public void Rule6_UnknownItemIsTriedAboveSixtyPct()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("glow_fruit", 1).Bag("charm_map", 1).Bag("dew_haste", 1);
            b.Hero("sparknut", 1, 1, 2).Hp(13); // 65 %
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(1)", Decide(s));
        }

        [Test]
        public void Rule6_BelowSeventyPctRests()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2).Hp(13);
            GameSession s = b.Build();

            Assert.AreEqual("Rest()", Decide(s));
        }

        [Test]
        public void Rule7_TravelsToAVisibleItemThenPicksItUp()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Item(4, 2, "glow_fruit");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("Travel((4,2))", Decide(s));

            ScenarioBuilder b2 = B().RoomKnown(5, 3).Item(1, 2, "glow_fruit");
            b2.Hero("sparknut", 1, 1, 2);
            Assert.AreEqual("PickUp()", Decide(b2.Build()));
        }

        [Test]
        public void Rule7_AFullBagIgnoresTheItem()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Item(4, 2, "glow_fruit").Stairs(5, 3).FillBag("bond_ribbon");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("Travel((5,3))", Decide(s), "no frontier, item ignored → stairs");
        }

        [Test]
        public void Rule8_ExploresTheNearestFrontierThenTheStairs()
        {
            ScenarioBuilder b = B().Room(15, 3).Stairs(3, 2);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Command c = new ReferenceBot().Decide(s);

            Assert.AreEqual(CommandKind.Travel, c.Kind);
            Assert.IsTrue(s.World.IsRemembered(c.Cell.Value));
            Assert.AreNotEqual(new Pos(3, 2), c.Cell.Value, "unexplored cells first");
        }

        [Test]
        public void Rule8_After500TurnsOnTheFloorHeadsForTheStairs()
        {
            ScenarioBuilder b = B().Room(15, 3).Stairs(3, 2).Time(600).Spawning(0, 0);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("Travel((3,2))", Decide(s));
        }

        [Test]
        public void Rule8_OnTheStairsDescends()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Stairs(1, 2);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("Descend()", Decide(s));
        }

        [Test]
        public void NothingToDo_Waits()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("Wait()", Decide(s), "no stairs, nothing unexplored, full HP");
        }

        [Test]
        public void DecideDoesNotChangeTheSession()
        {
            ScenarioBuilder b = B().Room(9, 5).Item(4, 2, "glow_fruit").Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 6, 4).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            string before = s.Fingerprint();

            new ReferenceBot().Decide(s);

            Assert.AreEqual(before, s.Fingerprint());
        }

        [Test]
        public void EveryDecisionIsAccepted()
        {
            GameSession s = GameSession.NewRun(Db, 3, "puddlit");
            var bot = new ReferenceBot();
            for (int i = 0; i < 200 && !s.World.Run.Ended; i++)
            {
                Command c = bot.Decide(s);
                StepResult r = s.Submit(c);
                Assert.IsTrue(r.Accepted, i + ": " + c + " → " + r.Reject);
                if (s.State == SessionState.AutoActive) s.RunAuto();
            }
        }

        [Test]
        public void AnEndedRunThrows()
        {
            ScenarioBuilder b = B().Room(5, 5).Roll(1, 100);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Moves();
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            Assume.That(s.World.Run.Ended, "premise: F-001 AC-05 defeat");

            Assert.Throws<InvalidOperationException>(() => new ReferenceBot().Decide(s));
            Assert.Throws<ArgumentNullException>(() => new ReferenceBot().Decide(null));
        }
    }
}
