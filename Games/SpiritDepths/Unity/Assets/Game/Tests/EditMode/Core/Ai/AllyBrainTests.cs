using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>F-009 (ally AI and party orders, R-016/R-018). FEATURE_SPECS: <c>Room(15,9)</c>. Wilds that must stay put get
    /// <c>Next(100)</c> (they do not act during the test).</summary>
    public sealed class AllyBrainTests
    {
        private static ScenarioBuilder Room()
        {
            ScenarioBuilder b = AiFixtures.Builder();
            b.Room(15, 9);
            return b;
        }

        [Test]
        public void F009_AC01_FollowWithoutEnemies_StepsTowardTheHeroUntilDistance2ThenWaits()
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 7, 5);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, ally);

            int[] expectedX = { 6, 5, 4, 3, 3, 3 };
            for (int i = 0; i < expectedX.Length; i++)
            {
                s.Submit(Command.Wait());
                Assert.AreEqual(new Pos(expectedX[i], 5), c.Pos, "after wait #" + (i + 1));
            }
            Assert.AreEqual(2, Pos.Chebyshev(c.Pos, s.World.Hero.Pos));
            Assert.AreEqual(AiFixtures.T(6), c.NextTime, "one action (step or wait) per turn");
        }

        [TestCase(5, false)]
        [TestCase(3, true)]
        public void F009_AC02_FollowTargetsOnlyWildsWithin3OfTheHeroOrAdjacentToTheAlly(int wildDistanceFromHero, bool engages)
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 5).Moves();
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 1 + wildDistanceFromHero, 5).Next(100);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, ally);
            Assert.Greater(Pos.Chebyshev(c.Pos, AiFixtures.C(s, wild).Pos), 1, "not adjacent to the ally");

            s.Submit(Command.Wait());

            if (engages) Assert.AreEqual(new Pos(3, 5), c.Pos, "approaches the wild (no move reaches it)");
            else Assert.AreEqual(new Pos(2, 5), c.Pos, "no candidate, hero within 2 → waits");
        }

        [Test]
        public void F009_AC03_FightApproachesAVisibleWildAtDistance7()
        {
            ScenarioBuilder b = Room();
            b.Mode(PartyMode.Fight);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 5).Moves();
            b.Put("clodpup", 1, Side.Wild, 9, 5).Next(100);
            GameSession s = b.Build();

            s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(3, 5), AiFixtures.C(s, ally).Pos);
        }

        [Test]
        public void F009_AC04_HoldKeepsTheAllyInPlaceForTenTurnsAgainstAFarWild()
        {
            ScenarioBuilder b = Room();
            b.Mode(PartyMode.Hold);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("sparknut", 1, Side.Ally, 2, 5);
            b.Put("clodpup", 1, Side.Wild, 9, 5).Next(100); // visible, out of spark_flick range (4)
            GameSession s = b.Build();

            StepResult r = AiFixtures.Waits(s, 10);

            Assert.AreEqual(new Pos(2, 5), AiFixtures.C(s, ally).Pos);
            Assert.AreEqual(AiFixtures.T(10), AiFixtures.C(s, ally).NextTime);
            Assert.AreEqual(0, AiFixtures.MovesBy(r, ally.Id).Count);
        }

        [TestCase(3, 5, "spark_flick")]
        [TestCase(5, 5, "spark_flick")]
        public void F009_AC04_HoldAttacksWithoutMoving(int wildX, int wildY, string expectedMove)
        {
            ScenarioBuilder b = Room();
            b.Mode(PartyMode.Hold);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("sparknut", 1, Side.Ally, 2, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, wildX, wildY).Next(100).Stats(50, null, null, null);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, ally.Id);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual(expectedMove, used[0].MoveId);
            Assert.AreEqual(AiFixtures.C(s, wild).Pos, used[0].TargetCell);
            Assert.AreEqual(new Pos(2, 5), AiFixtures.C(s, ally).Pos);
        }

        [Test]
        public void F009_AC05_FocusOnTheFarWild_AllyGoesForIt_FocusReleasedWhenItFaints_ModeKept()
        {
            ScenarioBuilder b = Room();
            b.Mode(PartyMode.Fight);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 5).Moves();
            PutSpec near = b.Put("clodpup", 1, Side.Wild, 4, 5).Next(100);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 8, 5).Next(100).Hp(1);
            b.Roll(1, 100); // the ally's basic attack on B: hit, V
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, ally);

            StepResult f = s.Submit(Command.Focus(far.Id));
            Assert.IsTrue(f.Accepted);
            Assert.AreEqual(far.Id, s.World.Party.FocusId);

            bool attackedNear = false;
            int before = Pos.Chebyshev(c.Pos, AiFixtures.C(s, far).Pos);
            s.Submit(Command.Wait());
            Assert.Less(Pos.Chebyshev(c.Pos, AiFixtures.C(s, far).Pos), before, "moves toward B, not A");
            for (int i = 0; i < 12 && s.World.Get(far.Id) != null; i++)
            {
                StepResult r = s.Submit(Command.Wait());
                foreach (AttackResolvedEvent a in AiFixtures.Events<AttackResolvedEvent>(r.Events))
                {
                    if (a.TargetId == near.Id) attackedNear = true;
                }
            }

            Assert.IsNull(s.World.Get(far.Id), "B fainted");
            Assert.IsFalse(attackedNear);
            Assert.IsNull(s.World.Party.FocusId, "focus released");
            Assert.AreEqual(PartyMode.Fight, s.World.Party.Mode, "mode kept");
        }

        [Test]
        public void R016_AllyTargetIsTheSmallestWalkingDistanceNotTheSmallestChebyshev()
        {
            ScenarioBuilder b = Room();
            b.Mode(PartyMode.Fight);
            b.Wall((5, 4), (6, 4), (7, 4), (8, 4), (9, 4));
            b.Hero("sparknut", 1, 7, 1); // sees A over the wall row
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 7, 5).Moves();
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 7, 3).Next(100);  // Chebyshev 2, walking 6 (around the wall)
            PutSpec bw = b.Put("clodpup", 1, Side.Wild, 11, 5).Next(100); // Chebyshev 4, walking 4
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(7, 3)));

            bool focused;
            Assert.AreSame(AiFixtures.C(s, bw), AllyBrain.PickTarget(s.World, AiFixtures.C(s, ally), out focused));
            Assert.IsFalse(focused);
            s.Submit(Command.Wait());
            Assert.AreEqual(new Pos(8, 5), AiFixtures.C(s, ally).Pos);
            Assert.IsNotNull(AiFixtures.C(s, a));
        }

        [TestCase(16, 5, 9)]
        [TestCase(5, 16, 7)]
        [TestCase(16, 16, 7)]
        public void R016_AllyTargetTieBreaks(int westHp, int eastHp, int expectedX)
        {
            ScenarioBuilder b = Room();
            b.Mode(PartyMode.Fight);
            b.Hero("sparknut", 1, 8, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 8, 5).Moves();
            b.Put("clodpup", 1, Side.Wild, 5, 5).Next(100).Hp(westHp);  // created first
            b.Put("clodpup", 1, Side.Wild, 11, 5).Next(100).Hp(eastHp); // same walking distance 3
            GameSession s = b.Build();

            s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(expectedX, 5), AiFixtures.C(s, ally).Pos);
        }

        [Test]
        public void R016_FocusIgnoresTheHoldMovementRule_TheAllyChasesTheFocus()
        {
            ScenarioBuilder b = Room();
            b.Mode(PartyMode.Hold);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 5).Moves();
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 8, 5).Next(100);
            GameSession s = b.Build();

            s.Submit(Command.Wait());
            Assert.AreEqual(new Pos(2, 5), AiFixtures.C(s, ally).Pos, "기다려 without focus: stays");

            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted);
            s.Submit(Command.Wait());
            Assert.AreEqual(new Pos(3, 5), AiFixtures.C(s, ally).Pos, "집중: 모드 이동 규칙 무시하고 쫓음");
            Assert.AreEqual(PartyMode.Hold, s.World.Party.Mode);
        }

        [Test]
        public void F009_AC06_FocusTargetOutOfPartyVisionForFiveWholeTimes_FocusReleased()
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 2, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 10, 5).Ai(WildAiState.Sleeping).Next(100); // d² 64: visible
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted);

            s.Submit(Command.Move(Dir.W)); // (1,5): d² 81 → out of sight; t1 counts 1
            Assert.IsFalse(s.World.IsPartyVisible(AiFixtures.C(s, wild).Pos));
            AiFixtures.Waits(s, 3); // t2..t4
            Assert.AreEqual(wild.Id, s.World.Party.FocusId);
            Assert.AreEqual(4, s.World.Party.FocusUnseenTurns);

            StepResult r = s.Submit(Command.Wait()); // t5: fifth consecutive whole time
            Assert.IsNull(s.World.Party.FocusId);
            Assert.AreEqual(0, s.World.Party.FocusUnseenTurns);
            List<FocusChangedEvent> changed = AiFixtures.Events<FocusChangedEvent>(r.Events);
            Assert.AreEqual(1, changed.Count);
            Assert.IsNull(changed[0].TargetId);
        }

        [Test]
        public void R016_FocusUnseenCountIgnoresFractionalPhaseTimes()
        {
            ScenarioBuilder b = Room();
            PutSpec hero = b.Hero("sparknut", 1, 2, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 10, 5).Ai(WildAiState.Sleeping).Next(100);
            b.ApplyAt(1.5, hero, "guarded", 3); // phase runs at 1.5, 2.5 (status events at fractional times, AD-42)
            b.ApplyAt(2.5, hero, "hasted", 3);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted);

            s.Submit(Command.Move(Dir.W)); // out of sight from t1
            AiFixtures.Waits(s, 2);         // t2, t3

            Assert.AreEqual(wild.Id, s.World.Party.FocusId);
            Assert.AreEqual(3, s.World.Party.FocusUnseenTurns, "whole times 1, 2, 3 only");
        }

        [Test]
        public void R016_FocusIsReleasedWhenItsTargetStopsBeingAWild()
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 2, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 5).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted);

            // Internal (AD-21): recruiting is P08's — the side change is what a successful recruit does to the creature.
            s.World.SetSide(AiFixtures.C(s, wild), Side.Ally);
            StepResult r = s.Submit(Command.Wait()); // the t1 whole time

            Assert.IsNull(s.World.Party.FocusId);
            List<FocusChangedEvent> changed = AiFixtures.Events<FocusChangedEvent>(r.Events);
            Assert.AreEqual(1, changed.Count);
            Assert.IsNull(changed[0].TargetId);
        }

        [Test]
        public void R016_FocusIsReleasedWhenItsTargetIsGone()
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 2, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 5).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted);

            // Internal (AD-21): a removal that does not go through combat (which clears the focus itself).
            s.World.RemoveCreature(AiFixtures.C(s, wild), RemovalReason.Fainted);
            StepResult r = s.Submit(Command.Wait());

            Assert.IsNull(s.World.Party.FocusId);
            Assert.AreEqual(1, AiFixtures.Events<FocusChangedEvent>(r.Events).Count);
        }

        [Test]
        public void R016_FocusTargetSeenAgainResetsTheUnseenCount()
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 2, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 10, 5).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            s.Submit(Command.Focus(wild.Id));

            s.Submit(Command.Move(Dir.W)); // unseen at t1
            AiFixtures.Waits(s, 2);         // t2, t3 → 3
            Assert.AreEqual(3, s.World.Party.FocusUnseenTurns);
            s.Submit(Command.Move(Dir.E)); // back in sight at t4 → 0
            Assert.AreEqual(0, s.World.Party.FocusUnseenTurns);
            s.Submit(Command.Move(Dir.W));
            AiFixtures.Waits(s, 3);         // t5..t8 unseen → 4
            Assert.AreEqual(wild.Id, s.World.Party.FocusId);
        }

        [Test]
        public void F009_AC07_AllyHealsTheHeroAtHp40PercentFirst()
        {
            ScenarioBuilder b = Room();
            // hp% exactly 40 (AC-07) needs max HP 20: sparknut Lv1 has 24 since SPIRITDEPTHS-043, so the max is set by Stats.
            b.Hero("sparknut", 1, 1, 5).Stats(20, null, null, null).Hp(8); // 8/20 = 40%
            PutSpec ally = b.Put("puddlit", 5, Side.Ally, 4, 5);
            b.Put("clodpup", 1, Side.Wild, 5, 5).Next(100); // adjacent to the ally
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { "splash_shot", "drench", "spring_mend" }, AiFixtures.C(s, ally).MoveSlots);

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, ally.Id);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual("spring_mend", used[0].MoveId);
            Assert.AreEqual(new Pos(1, 5), used[0].TargetCell);
            Assert.AreEqual(14, s.World.Hero.Hp, "+30% of 20");
        }

        [TestCase(false, "clay_shell")]
        [TestCase(true, "mud_toss")]
        public void F009_AC08_AllyClodpupUsesClayShellUnlessAlreadyGuarded(bool guarded, string expectedMove)
        {
            ScenarioBuilder b = Room();
            b.Mode(PartyMode.Fight);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 4, Side.Ally, 2, 5);
            if (guarded) ally.Status("guarded", 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5).Next(100).Stats(50, null, null, null); // distance 3
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, ally.Id);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual(expectedMove, used[0].MoveId);
            Assert.IsTrue(AiFixtures.C(s, ally).HasStatus("guarded"));
            Assert.IsNotNull(AiFixtures.C(s, wild));
        }

        [Test]
        public void F009_AC09_AllySparknutUsesSparkFlickOnAFrostcapAtDistance3()
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 2, 4); // the frostcap is within 3 of the hero (따라와 candidate)
            PutSpec ally = b.Put("sparknut", 1, Side.Ally, 2, 5);
            PutSpec cap = b.Put("frostcap", 1, Side.Wild, 5, 5).Next(100).Stats(50, null, null, null);
            GameSession s = b.Build();
            Creature user = AiFixtures.C(s, ally);
            Assert.AreEqual(1125, ActionScoring.ScoreX100(s.World, user, s.World.Content.Move("spark_flick"), AiFixtures.C(s, cap)),
                "6 × 150 × 125 / 10000 = 11.25");

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, ally.Id);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual("spark_flick", used[0].MoveId);
            Assert.AreEqual(new Pos(5, 5), used[0].TargetCell);
        }

        [Test]
        public void F009_AC10_PartyModeAndFocusTakeNoTime()
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 1, 5);
            b.Put("clodpup", 1, Side.Ally, 2, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 6, 5).Next(100);
            GameSession s = b.Build();
            GameTime heroNext = s.World.Hero.NextTime;

            StepResult m = s.Submit(Command.SetPartyMode(PartyMode.Hold));
            Assert.IsTrue(m.Accepted);
            Assert.AreEqual(PartyMode.Hold, s.World.Party.Mode);
            Assert.AreEqual(1, AiFixtures.Events<PartyModeChangedEvent>(m.Events).Count);
            StepResult f = s.Submit(Command.Focus(wild.Id));
            Assert.IsTrue(f.Accepted);
            Assert.AreEqual(wild.Id, s.World.Party.FocusId);

            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.AreEqual(heroNext, s.World.Hero.NextTime);
            Assert.AreEqual(SessionState.AwaitingCommand, f.State);
        }

        [Test]
        public void R016_FocusOnSomethingThatIsNotAVisibleWildIsRejected()
        {
            ScenarioBuilder b = Room();
            PutSpec hero = b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 5);
            PutSpec hidden = b.Put("clodpup", 1, Side.Wild, 15, 9).Next(100); // d² 212: not visible
            GameSession s = b.Build();

            AiFixtures.AssertRejected(s, Command.Focus(hidden.Id), RejectReason.NoTarget);
            AiFixtures.AssertRejected(s, Command.Focus(ally.Id), RejectReason.NoTarget);
            AiFixtures.AssertRejected(s, Command.Focus(hero.Id), RejectReason.NoTarget);
            AiFixtures.AssertRejected(s, Command.Focus(999), RejectReason.NoTarget);
        }

        [Test]
        public void F009_AC11_BothAlliesFollowDownTheStairsToEntranceNeighbourCells()
        {
            ContentDb db = AiFixtures.Db;
            // The floor-1 map of NewRun(3, puddlit): two free cells next to the entrance, far from the down stairs.
            World probe = GameSession.NewRun(db, 3, "puddlit").World;
            Pos entrance = probe.Floor.Arrival;
            Pos stairs = probe.Floor.StairsDown.Value;
            DistanceField toStairs = Walk(probe, stairs);
            var cells = new List<Pos>();
            for (int i = 0; i < Dirs.All.Count && cells.Count < 2; i++)
            {
                Pos p = entrance.Step(Dirs.All[i]);
                if (!probe.Floor.Grid.InBounds(p) || !Tiles.IsFloorLike(probe.Floor.Grid[p])) continue;
                if (probe.CreatureAt(p) != null || probe.Floor.TrapAt(p) != null) continue;
                cells.Add(p);
            }
            Assert.AreEqual(2, cells.Count, "two free cells next to the entrance");
            foreach (Pos p in cells) Assert.IsTrue(toStairs[p] >= 19, "walking distance to the down stairs ≥ 19 (was " + toStairs[p] + ")");

            ScenarioBuilder b = ScenarioBuilder.FromNewRun(db, 3, "puddlit", 1);
            PutSpec a1 = b.Put("clodpup", 1, Side.Ally, cells[0].X, cells[0].Y).Next(2);
            PutSpec a2 = b.Put("clodpup", 1, Side.Ally, cells[1].X, cells[1].Y).Next(3);
            b.MoveHero(stairs.X, stairs.Y);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Descend());

            Assert.IsTrue(r.Accepted);
            World w = s.World;
            Assert.AreEqual(2, w.Floor.Number);
            Assert.AreEqual(2, w.Allies.Count);
            DistanceField fromEntrance = Walk(w, w.Floor.Arrival);
            Assert.AreEqual(1, fromEntrance[AiFixtures.C(s, a1).Pos]);
            Assert.AreEqual(1, fromEntrance[AiFixtures.C(s, a2).Pos]);
            Assert.AreEqual(AiFixtures.T(2), AiFixtures.C(s, a1).NextTime);
            Assert.AreEqual(AiFixtures.T(3), AiFixtures.C(s, a2).NextTime);
        }

        /// <summary>_Part: the first sentence (a revealed trap is walked around). "숨은 함정은 밟으면 발동" is P09's (traps).</summary>
        [Test]
        public void F009_AC12_AllyWalksAroundARevealedTrap_Part()
        {
            ScenarioBuilder b = Room();
            b.Trap("trap_spike", 4, 5, false);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 5, 5);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, ally);

            var visited = new List<Pos>();
            for (int i = 0; i < 4; i++)
            {
                StepResult r = s.Submit(Command.Wait());
                visited.AddRange(AiFixtures.StepsOf(r, ally.Id));
                Assert.AreEqual(0, AiFixtures.Events<TrapTriggeredEvent>(r.Events).Count);
            }

            CollectionAssert.DoesNotContain(visited, new Pos(4, 5));
            Assert.AreEqual(2, Pos.Chebyshev(c.Pos, s.World.Hero.Pos), "still reached the hero");
            Assert.IsNotNull(s.World.Floor.TrapAt(new Pos(4, 5)), "the trap is still there");
        }

        [Test]
        public void F009_AC13_AnAllyOnAnItemCellLeavesTheItem()
        {
            ScenarioBuilder b = Room();
            b.Item(3, 5, "glow_fruit");
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 4, 5);
            GameSession s = b.Build();
            string bagBefore = BagText(s.World);

            AiFixtures.Waits(s, 3);

            Assert.AreEqual(new Pos(3, 5), AiFixtures.C(s, ally).Pos, "stands on the item cell (distance 2 → waits)");
            ItemPile pile = s.World.Floor.PileAt(new Pos(3, 5));
            Assert.IsNotNull(pile);
            Assert.AreEqual("glow_fruit", pile.Top.ItemId);
            Assert.AreEqual(bagBefore, BagText(s.World));
        }

        [Test]
        public void F009_AC14_SnowLullScoresZeroOnAnAsleepWild_AllyUsesTheBasicAttack()
        {
            ScenarioBuilder b = Room();
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("frostcap", 2, Side.Ally, 2, 5).Cooldown("frost_flick", 10);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 5).Next(100).Status("asleep", 3);
            b.Roll(100); // asleep target: always hit → V
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { "frost_flick", "snow_lull", null }, AiFixtures.C(s, ally).MoveSlots);
            Assert.AreEqual(0, ActionScoring.ScoreX100(s.World, AiFixtures.C(s, ally), s.World.Content.Move("snow_lull"), AiFixtures.C(s, wild)));

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, ally.Id);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual("bump", used[0].MoveId);
        }

        // ---- helpers ----

        private static DistanceField Walk(World w, Pos from)
        {
            TileGrid g = w.Floor.Grid;
            var d = new DistanceField(g.Width, g.Height);
            d.Compute(from, p => Tiles.Passable(g[p]));
            return d;
        }

        private static string BagText(World w)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Bag.Slots; i++)
            {
                ItemStack st = w.Bag[i];
                sb.Append(st == null ? "-" : st.ItemId + "x" + st.Count).Append(';');
            }
            return sb.ToString();
        }
    }
}
