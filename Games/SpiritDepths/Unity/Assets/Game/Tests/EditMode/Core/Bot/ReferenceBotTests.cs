using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Bot;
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

namespace SpiritDepths.Tests.Bot
{
    /// <summary>CONTENT §13.2 reference bot rules (IC-16), F-025 AC-04 (a known unused spring instead of resting).</summary>
    public class ReferenceBotTests
    {
        private static ContentDb Db => TestContent.Db;

        private static ScenarioBuilder B() => new ScenarioBuilder(Db);

        private static string Decide(GameSession s) => new ReferenceBot().Decide(s).ToString();

        /// <summary>The hp% boundary tests below (35 / 60 / 65 / 70 %) are written for a max HP of 20; sparknut Lv1 has 24 since
        /// SPIRITDEPTHS-043, so those heroes get it through <c>Stats</c>.</summary>
        private const int MaxHp20 = 20;

        // ---- F-025 AC-04 ----

        /// <summary>Room*(9,3), (9,2) = down stairs, Spring((7,2)), sparknut Lv1 (max HP 24) at (1,2), light 500, no wild, no
        /// floor item, no unidentified item in the bag, before 500 turns on the floor (F-025 AC-04, SPIRITDEPTHS-043 values).</summary>
        private static GameSession SpringRoom(int hp, int light = 500, bool spring = true)
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Stairs(9, 2).Light(light);
            if (spring) b.Spring((7, 2));
            b.Hero("sparknut", 1, 1, 2).Hp(hp);
            return b.Build();
        }

        [Test]
        public void F025_AC04_Hp12_TravelsToTheSpringInsteadOfResting()
        {
            GameSession s = SpringRoom(12);
            Assert.AreEqual(24, s.World.Hero.MaxHp, "premise: hp% 50");

            Assert.AreEqual("Travel((7,2))", Decide(s));
        }

        [Test]
        public void F025_AC04_DrySpring_Rests()
        {
            GameSession s = SpringRoom(12);
            s.World.Floor.Grid.SetTile(new Pos(7, 2), Tile.SpringDry);

            Assert.AreEqual("Rest()", Decide(s));
        }

        [Test]
        public void F025_AC04_Hp7_NoHealingDew_TravelsToTheSpring()
        {
            GameSession s = SpringRoom(7);
            Assert.AreEqual(29, Targeting.HpPct(s.World.Hero), "premise: hp% 29 (rule 2)");

            Assert.AreEqual("Travel((7,2))", Decide(s));
        }

        [Test]
        public void F025_AC04_Hp18_GoesToTheStairsAroundTheSpring()
        {
            GameSession s = SpringRoom(18);
            Assert.AreEqual(75, Targeting.HpPct(s.World.Hero), "premise: hp% 75 (no rule 6)");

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
            Assert.AreEqual(18, s.World.Hero.Hp, "no spring heal");
        }

        // ---- F-025 AC-05: 희미할 때 쉬지 않음 (§13.2, SPIRITDEPTHS-043/045) ----
        // The AC-04 room with (7,2) a plain floor (no spring), HP 12 (hp% 50), no fruit, no unidentified item, every cell
        // remembered, before 500 turns. Without the rule (a) and (d) rest; (b), (e), (f) pin the rule's edges (threshold
        // ≤ lightDim, spring first, a fruit keeps the rest) and (c) keeps rule 3 ahead of it.

        [Test]
        public void F025_AC05_a_Light150WithoutFruit_SkipsTheRestOfRule6()
        {
            GameSession s = SpringRoom(12, light: 150, spring: false);
            Assert.AreEqual(150, Db.Balance.Get("lightDim"), "premise: lightDim 150");
            Assert.AreEqual(50, Targeting.HpPct(s.World.Hero), "premise: hp% 50 (rule 6 rests below 70)");

            Assert.AreEqual("Travel((9,2))", Decide(s), "rule 8: the stairs");
        }

        [Test]
        public void F025_AC05_b_Light151_Rests()
        {
            GameSession s = SpringRoom(12, light: 151, spring: false);

            Assert.AreEqual("Rest()", Decide(s));
        }

        [Test]
        public void F025_AC05_c_Light150WithASmallFruit_EatsIt()
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Stairs(9, 2).Light(150).Bag("small_glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 2).Hp(12);
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(0)", Decide(s), "rule 3");
        }

        [Test]
        public void F025_AC05_d_Light0Hp7_SkipsTheRestOfRule2Too()
        {
            GameSession s = SpringRoom(7, light: 0, spring: false);
            Assert.AreEqual(29, Targeting.HpPct(s.World.Hero), "premise: hp% 29 (rule 2)");
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"), "premise: no healing dew");

            Assert.AreEqual("Travel((9,2))", Decide(s));
        }

        [Test]
        public void F025_AC05_e_AnUnusedSpringStillComesFirst()
        {
            GameSession s = SpringRoom(12, light: 150, spring: true);

            Assert.AreEqual("Travel((7,2))", Decide(s), "쉬기 대신 샘 before 희미할 때 쉬지 않음");
        }

        [Test]
        public void F025_AC05_f_AFruitInTheBagKeepsTheRest()
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Stairs(9, 2).Light(150).Bag("small_glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 2).Hp(7);
            GameSession s = b.Build();
            Assert.AreEqual(29, Targeting.HpPct(s.World.Hero), "premise: hp% 29");

            Assert.AreEqual("Rest()", Decide(s), "rule 2 before rule 3; a fruit in the bag → the dim rule does not apply");
        }

        [Test]
        public void F025_AC05_AGlowFruitAlsoCountsAsAFruit()
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Stairs(9, 2).Light(150).Bag("glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 2).Hp(7);

            Assert.AreEqual("Rest()", Decide(b.Build()), "빛열매 is a fruit too (§13.2 열매 = 빛열매·작은 빛열매)");
        }

        [Test]
        public void F025_AC05_TheThresholdIsReadFromTheBalanceData()
        {
            ContentDb db = SpiritDepths.Tests.Gen.GenFixtures.DbWith("balance", "values.lightDim", "120");
            ScenarioBuilder b = new ScenarioBuilder(db).RoomKnown(9, 3).Stairs(9, 2).Light(121);
            b.Hero("sparknut", 1, 1, 2).Hp(12);
            Assert.AreEqual("Rest()", new ReferenceBot().Decide(b.Build()).ToString(), "121 > lightDim 120");

            b = new ScenarioBuilder(db).RoomKnown(9, 3).Stairs(9, 2).Light(120);
            b.Hero("sparknut", 1, 1, 2).Hp(12);
            Assert.AreEqual("Travel((9,2))", new ReferenceBot().Decide(b.Build()).ToString(), "120 ≤ lightDim 120");
        }

        // ---- F-025 AC-07: 봉인 탐색 (§13.2 9번, SPIRITDEPTHS-049) ----

        /// <summary>Room*(13,4), Wall((9,1),(9,3),(9,4)), SecretDoor((9,2)), (12,2) = down stairs, sparknut Lv1 full HP at
        /// <paramref name="x"/>,2, light 500, no wild, no floor item, empty bag, start time = floor arrival time =
        /// <paramref name="start"/> (F-025 AC-07).</summary>
        private static GameSession SealedRoom(int x, double start = 0)
        {
            ScenarioBuilder b = B().RoomKnown(13, 4).Wall((9, 1), (9, 3), (9, 4)).SecretDoor((9, 2)).Stairs(12, 2).Light(500).Time(start);
            b.Hero("sparknut", 1, x, 2);
            GameSession s = b.Build();
            Assert.AreEqual(GameTime.FromDouble(start), s.World.Floor.ArrivalTime, "premise: start time = floor arrival time");
            Assert.AreEqual(Bag.Slots, s.World.Bag.FreeSlots, "premise: empty bag");
            return s;
        }

        /// <summary>Bot commands with their decision times ("Move(E)@0"), each submitted; a Travel is continued until it stops
        /// and ends the list. <paramref name="freshBot"/>: a new ReferenceBot for every decision (memoryless — the commands must
        /// not depend on a bot instance's history).</summary>
        private static List<string> SealedSequence(GameSession s, bool freshBot = false)
        {
            var bot = new ReferenceBot();
            var seq = new List<string>();
            for (int i = 0; i < 40; i++)
            {
                Command c = (freshBot ? new ReferenceBot() : bot).Decide(s);
                seq.Add(c + "@" + s.World.Now.AsDouble.ToString(System.Globalization.CultureInfo.InvariantCulture));
                StepResult r = s.Submit(c);
                Assert.IsTrue(r.Accepted, c + " → " + r.Reject);
                while (s.State == SessionState.AutoActive) Assert.IsTrue(s.Continue().Accepted);
                if (c.Kind == CommandKind.Travel) break;
            }
            return seq;
        }

        private static readonly string[] SealedFromTheWest =
        {
            "Move(E)@0", "Move(E)@1", "Search()@2", "Search()@4", "Search()@6", "Move(E)@8", "Move(E)@9", "Move(E)@10",
            "Search()@11", "Travel((12,2))@13",
        };

        [Test]
        public void F025_AC07_a_FromTheWest_SpotS0ThenS1RevealsTheDoorThenTravels()
        {
            GameSession s = SealedRoom(1);

            List<string> seq = SealedSequence(s);

            CollectionAssert.AreEqual(SealedFromTheWest, seq, string.Join(" ", seq));
            Assert.AreEqual(Tile.Door, s.World.Floor.Grid[new Pos(9, 2)], "the Search at time 11 revealed the secret door");
            Assert.AreEqual(new Pos(12, 2), s.World.Hero.Pos, "the Travel reached the stairs");
        }

        [Test]
        public void F025_AC07_b_StartingOnTheDoorSpot_FollowsThePhaseOrder()
        {
            GameSession s = SealedRoom(6);

            List<string> seq = SealedSequence(s);

            CollectionAssert.AreEqual(new[]
            {
                "Move(W)@0", "Move(W)@1", "Move(W)@2", "Search()@3", "Search()@5", "Search()@7", "Move(E)@9", "Move(E)@10",
                "Move(E)@11", "Search()@12", "Travel((12,2))@14",
            }, seq, string.Join(" ", seq));
            Assert.AreEqual(Tile.Door, s.World.Floor.Grid[new Pos(9, 2)]);
        }

        [Test]
        public void F025_AC07_c_TauCountsFromTheFloorArrival()
        {
            GameSession s = SealedRoom(1, start: 8);

            List<string> seq = SealedSequence(s);

            var shifted = new List<string>();
            foreach (string e in SealedFromTheWest)
            {
                int at = e.IndexOf('@');
                shifted.Add(e.Substring(0, at + 1) + (int.Parse(e.Substring(at + 1), System.Globalization.CultureInfo.InvariantCulture) + 8)
                    .ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            CollectionAssert.AreEqual(shifted, seq, string.Join(" ", seq));
        }

        [Test]
        public void F025_AC07_TheSealedSearchIsMemoryless_AFreshBotEveryDecisionGivesTheSameCommands()
        {
            CollectionAssert.AreEqual(SealedFromTheWest, SealedSequence(SealedRoom(1), freshBot: true));
        }

        /// <summary>QA 045 (review 045 W-1): §13.2 9번 봉인 탐색 5 — τ = floor((현재 시각 − 층 도착 시각) / 1턴), the floor of the
        /// difference, not the difference of the floors. GameTime counts quarter turns and 신속 makes Search cost 1.0, so a
        /// fractional arrival time happens in play. The AC-07 room (S_0 = (3,2), S_1 = (6,2), P = 8) at now 8.5 with the floor
        /// arrival at 0.75: τ = floor(7.75) = 7 → S_0. floor(8.5) − floor(0.75) = 8 (or rounding 7.75 to 8) would give S_1.</summary>
        private static GameSession SealedRoomFractional(int x)
        {
            ScenarioBuilder b = B().RoomKnown(13, 4).Wall((9, 1), (9, 3), (9, 4)).SecretDoor((9, 2)).Stairs(12, 2).Light(500)
                .Time(8.5).Spawning(0, 0.75);
            b.Hero("sparknut", 1, x, 2);
            GameSession s = b.Build();
            Assert.AreEqual(GameTime.FromDouble(8.5), s.World.Now, "premise: now 8.5");
            Assert.AreEqual(GameTime.FromDouble(0.75), s.World.Floor.ArrivalTime, "premise: floor arrival 0.75");
            Assert.AreEqual(1, s.World.Creatures.Count, "premise: the hero alone (no wild)");
            return s;
        }

        [Test]
        public void F025_AC07_TauIsTheFloorOfTheDifference_FractionalArrival_OnS0Searches()
        {
            Assert.AreEqual("Search()", Decide(SealedRoomFractional(3)), "τ 7 → S_0 = (3,2), the hero's own cell");
        }

        [Test]
        public void F025_AC07_TauIsTheFloorOfTheDifference_FractionalArrival_OnS1WalksBackToS0()
        {
            Assert.AreEqual("Move(W)", Decide(SealedRoomFractional(6)), "τ 7 → S_0 = (3,2): one step west from (6,2), not a Search on S_1");
        }

        [Test]
        public void F025_AC07_AMoveThatWouldBeRejected_IsASearch()
        {
            // §13.2 9번 봉인 탐색 6: the first step exists but the Move would be rejected (꽁꽁, R-003) → Search.
            ScenarioBuilder b = B().RoomKnown(13, 4).Wall((9, 1), (9, 3), (9, 4)).SecretDoor((9, 2)).Stairs(12, 2).Light(500);
            b.Hero("sparknut", 1, 1, 2).Status("icebound", 3);
            GameSession s = b.Build();
            Assert.AreNotEqual(RejectReason.None, s.World.Rules.CommandHandlers[CommandKind.Move].Validate(s.World, Command.Move(Dir.E)),
                "premise: the Move east is rejected");

            Assert.AreEqual("Search()", Decide(s));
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
            Assert.AreEqual(SessionState.AwaitingItemChoice, s.State, "premise: tempering asks for a target");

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

            // The hero stands on the sealed-search spot (3,1) of the 5×3 room (§13.2 9번 봉인 탐색, k = 1), so rule 9 searches.
            ScenarioBuilder alone = B().RoomKnown(5, 3).Mode(PartyMode.Follow);
            alone.Hero("sparknut", 1, 3, 1);
            Assert.AreEqual("Search()", Decide(alone.Build()), "no ally: the mode does not matter (F-025 AC-04 starts with the Travel); rule 9");
        }

        [Test]
        public void Rule2_LowHpDrinksAnIdentifiedHealingDew()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("glow_fruit", 1).Bag("dew_heal", 1).Identified("dew_heal");
            b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Hp(7); // 35 %
            b.Put("clodpup", 1, Side.Wild, 4, 2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(1)", Decide(s));
        }

        [Test]
        public void Rule2_AnUnidentifiedHealingDewIsNotDrunkAtLowHp()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("dew_heal", 1);
            b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Hp(7);
            GameSession s = b.Build();

            Assert.AreEqual("Rest()", Decide(s), "rule 2: no wild in sight → rest (rule 6 needs hp% > 60 for unknown items)");
        }

        [Test]
        public void Rule3_DimLightEatsTheSmallFruitFirst()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Light(150).Bag("glow_fruit", 1).Bag("small_glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(1)", Decide(s));
        }

        [Test]
        public void Rule3_LightAboveLightDimKeepsTheFruit()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Light(151).Bag("small_glow_fruit", 1).Stairs(5, 2);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("Travel((5,2))", Decide(s), "the fruit is kept; nothing else to do → the stairs");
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

        // ---- R-3: guards, boundaries, order, "nearest" ----

        [Test]
        public void Rule2_LowHpWithAWildInSight_FightsInsteadOfResting()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Spring((4, 3));
            b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Hp(7).Moves(); // 35 %, basic attack only, no healing dew
            b.Put("clodpup", 1, Side.Wild, 2, 2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            Assert.AreEqual("Move(E)", Decide(s), "rule 5 (bump), not Rest / Travel to the spring");
        }

        [Test]
        public void Rule2_BeforeRule3_TheHealingDewBeforeTheFruit()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Light(150).Bag("small_glow_fruit", 1).Bag("dew_heal", 1).Identified("dew_heal");
            b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Hp(7);
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(1)", Decide(s));
        }

        [Test]
        public void Rule4_IdentifiedTemperingCharmIsRead()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("glow_fruit", 1).Bag("charm_temper", 1).Identified("charm_temper");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(1)", Decide(s));
        }

        [Test]
        public void Rule6_HpExactly60_DoesNotTryTheUnknownItem()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("dew_haste", 1);
            b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Hp(12); // 60 %
            GameSession s = b.Build();

            Assert.AreEqual("Rest()", Decide(s), "hp% > 60 is false; hp% < 70 → rest");
        }

        [Test]
        public void Rule6_HpExactly70_DoesNotRest()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Stairs(5, 2);
            b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Hp(14); // 70 %
            GameSession s = b.Build();

            Assert.AreEqual("Travel((5,2))", Decide(s));
        }

        [Test]
        public void Rule5_TheNearestWildIsTheTarget()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2).Moves(); // basic attack only
            b.Put("clodpup", 1, Side.Wild, 4, 3).Ai(WildAiState.Sleeping); // distance 3, created first
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping); // distance 1
            GameSession s = b.Build();

            Assert.AreEqual("Move(NE)", Decide(s), "bump the adjacent wild, not a step toward the far one");
        }

        [Test]
        public void Rule5_EqualDistance_TheLowerHpPctWild()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2).Moves();
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping);        // distance 1, hp% 100
            b.Put("clodpup", 1, Side.Wild, 2, 3).Hp(8).Ai(WildAiState.Sleeping);  // distance 1, hp% 50
            GameSession s = b.Build();

            Assert.AreEqual("Move(SE)", Decide(s));
        }

        [Test]
        public void Rule7_TheNearestItem()
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Item(7, 2, "glow_fruit").Item(3, 2, "glow_fruit");
            b.Hero("sparknut", 1, 1, 2);

            Assert.AreEqual("Travel((3,2))", Decide(b.Build()));
        }

        [Test]
        public void Rule7_EqualDistance_TheSmallerYXItem()
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Item(3, 3, "glow_fruit").Item(3, 1, "glow_fruit");
            b.Hero("sparknut", 1, 1, 2);

            Assert.AreEqual("Travel((3,1))", Decide(b.Build()));
        }

        // ---- knots (R-2: decided from the bag, review 013) ----

        [Test]
        public void Knots_APreferredKindInTheBagIsEquipped()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Stairs(5, 2).Bag("glow_fruit", 1).Bag("sturdy_knot", 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 2).Knot("nimble_knot");
            GameSession s = b.Build();

            Assert.AreEqual("Equip(1,#" + hero.Id + ")", Decide(s));
            Assert.IsTrue(s.Submit(Command.Equip(1, hero.Id)).Accepted);
            Assert.AreEqual(1, s.World.Bag.Count("nimble_knot"), "premise: the old knot is back in the bag");
            Assert.AreEqual("Travel((5,2))", Decide(s), "no swap back");
        }

        [Test]
        public void Knots_TheSameKindIsNeverEquipped()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Stairs(5, 2).Bag("sturdy_knot", 1);
            b.Hero("sparknut", 1, 1, 2).Knot("sturdy_knot");

            Assert.AreEqual("Travel((5,2))", Decide(b.Build()));
        }

        [Test]
        public void Knots_ALessPreferredKindDoesNotReplaceTheWornOne()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Stairs(5, 2).Bag("resonance_knot", 1).Bag("nimble_knot", 1);
            b.Hero("sparknut", 1, 1, 2).Knot("sturdy_knot");

            Assert.AreEqual("Travel((5,2))", Decide(b.Build()));
        }

        [Test]
        public void Knots_TheMostPreferredOfSeveral()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Bag("resonance_knot", 1).Bag("sturdy_knot", 1).Bag("nimble_knot", 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 2);

            Assert.AreEqual("Equip(1,#" + hero.Id + ")", Decide(b.Build()));
        }

        [Test]
        public void Knots_PickedUpAtLowHp_IsStillEquippedLater()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3).Item(1, 2, "sturdy_knot");
            PutSpec hero = b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Knot("nimble_knot").Hp(7); // 35 %, no healing dew
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.PickUp()).Accepted);

            Assert.AreEqual("Rest()", Decide(s), "rule 2 comes first");

            s.Testing.SetHp(hero.Id, 20);
            Assert.IsTrue(s.Submit(Command.Wait()).Accepted, "another step: the pickup is no longer the last result");
            Assert.AreEqual("Equip(0,#" + hero.Id + ")", Decide(s));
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

            Assert.AreEqual("UseMove(1,(2,2))", Decide(s), "R-018 choice on the wild: spark_flick");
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
            b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Hp(13); // 65 %
            GameSession s = b.Build();

            Assert.AreEqual("UseItem(1)", Decide(s));
        }

        [Test]
        public void Rule6_BelowSeventyPctRests()
        {
            ScenarioBuilder b = B().RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2).Stats(MaxHp20, null, null, null).Hp(13);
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

        /// <summary>A big remembered room where <paramref name="forget"/> cells are made unremembered (frontiers). The cells are
        /// far outside the hero's sight, so arrival does not remember them again.</summary>
        private static GameSession Forgetting(int w, int h, int heroX, int heroY, (int x, int y)[] walls, params (int x, int y)[] forget)
        {
            ScenarioBuilder b = B().RoomKnown(w, h);
            if (walls != null) b.Wall(walls);
            b.Hero("sparknut", 1, heroX, heroY);
            GameSession s = b.Build();
            foreach ((int x, int y) in forget)
            {
                Assert.IsFalse(s.World.IsPartyVisible(new Pos(x, y)), "premise: out of sight");
                s.World.Floor.SetRemembered(new Pos(x, y), false); // internal (AD-21): an unexplored cell at an exact place
            }
            return s;
        }

        [Test]
        public void Rule8_EqualWalkingDistance_TheSmallerYXFrontierWins()
        {
            // Frontiers at walking distance 10: around (12,1) → (11,1), (11,2); around (1,12) → (1,11), (2,11).
            // (y, x) order picks (11,1); an (x, y) order would pick (1,11).
            GameSession s = Forgetting(30, 30, 1, 1, null, (12, 1), (1, 12));

            Assert.AreEqual("Travel((11,1))", Decide(s));
        }

        [Test]
        public void Rule8_TheWalkingNearestFrontierWins_NotTheChebyshevNearest()
        {
            // A wall column x = 12 (y 1..19) with a gap at y = 20. Frontier A next to (13,1) is 12 cells away in a straight line but
            // about 37 steps to walk; frontier B next to (1,17) is 15 steps away.
            var wall = new (int x, int y)[19];
            for (int i = 0; i < wall.Length; i++) wall[i] = (12, i + 1);
            GameSession s = Forgetting(30, 20, 1, 1, wall, (13, 1), (1, 17));

            Assert.AreEqual("Travel((1,16))", Decide(s));
        }

        [Test]
        public void Rule8_NothingUnexplored_TravelsToTheStairs()
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Stairs(9, 2);
            b.Hero("sparknut", 1, 1, 2);

            Assert.AreEqual("Travel((9,2))", Decide(b.Build()));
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
        public void Rule9_NothingToDoAndNoPath_SealedSearch_WalksToTheSpotAndSearchesThere()
        {
            // §13.2 9번 봉인 탐색 (SPIRITDEPTHS-049): no stairs, nothing unexplored, full HP → no rule-9 target. A = the 5×3 room,
            // B = the 20 wall cells around it (x 0–6, y 0–4). (3,1), (3,2) and (3,3) each cover all 20 within radius 3; the
            // first in (y, x) order is the spot: S_0 = (3,1), k = 1.
            ScenarioBuilder b = B().RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            Assert.AreEqual("Move(NE)", Decide(b.Build()), "off the spot: one step toward (3,1)");

            b = B().RoomKnown(5, 3);
            b.Hero("sparknut", 1, 3, 1);
            Assert.AreEqual("Search()", Decide(b.Build()), "on the spot: Search");
        }

        /// <summary>Review 013 W-1 (seed 37): a revealed trap in a one-cell corridor cuts Travel off from the unexplored part.
        /// Rule 9 walks across it instead of waiting until the light runs out.</summary>
        [Test]
        public void Rule9_ARevealedTrapInACorridor_WalksOnTowardTheFrontier()
        {
            ScenarioBuilder b = B().Room(20, 1).Trap("trap_spike", 3, 1, hidden: false);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsRemembered(new Pos(15, 1)), "premise: the far end is unexplored");
            Assert.IsFalse(s.World.Floor.StairsDown.HasValue && s.World.IsRemembered(s.World.Floor.StairsDown.Value), "premise: no known stairs");

            Assert.AreEqual("Move(E)", Decide(s));

            // Played on: the bot steps onto the trap and goes on exploring instead of waiting.
            var bot = new ReferenceBot();
            for (int i = 0; i < 6 && !s.World.Run.Ended; i++)
            {
                Command c = bot.Decide(s);
                Assert.AreNotEqual(CommandKind.Wait, c.Kind, i + ": " + c);
                Assert.IsTrue(s.Submit(c).Accepted, i + ": " + c);
                if (s.State == SessionState.AutoActive) s.RunAuto();
            }
            Assert.Greater(s.World.Hero.Pos.X, 3, "past the trap");
        }

        [Test]
        public void Rule9_OnlyTheStairsBehindARevealedTrap_WalksTowardThem()
        {
            ScenarioBuilder b = B().RoomKnown(9, 1).Trap("trap_spike", 3, 1, hidden: false).Stairs(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            Assert.AreEqual("Move(E)", Decide(s));

            // QA 045 (review 045 W-2): the case above cannot tell the stairs target from 봉인 탐색 — a bot that ignored the stairs
            // would be sealed, and its S_0 = (3,1) is east of (1,1) too. Here the trap is at (7,1) and the hero at (6,1): the
            // stairs (9,1) are east, while the sealed search's goal at τ 0 would be S_0 = (3,1) to the west (spots (3,1), (7,1)).
            b = B().RoomKnown(9, 1).Trap("trap_spike", 7, 1, hidden: false).Stairs(9, 1);
            b.Hero("sparknut", 1, 6, 1);
            s = b.Build();
            Assert.IsFalse(s.World.Rules.CommandHandlers[CommandKind.Travel].Validate(s.World, Command.Travel(new Pos(9, 1))) == RejectReason.None,
                "premise: the revealed trap cuts the Travel to the stairs (rule 8 gives nothing)");

            Assert.AreEqual("Move(E)", Decide(s), "rule 9 walks toward the stairs across the trap");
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
            Assert.IsTrue(s.World.Run.Ended, "premise: F-001 AC-05 defeat");

            Assert.Throws<InvalidOperationException>(() => new ReferenceBot().Decide(s));
            Assert.Throws<ArgumentNullException>(() => new ReferenceBot().Decide(null));
        }
    }
}
