using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Rules.Growth;

namespace SpiritDepths.Tests.Rules.Recruit
{
    /// <summary>
    /// F-008 (R-015 recruiting with the bond ribbon, releasing). Base set-up of the spec: Room(5,5), hero sparknut Lv 1 at
    /// (1,1), bag ribbon 2 (slot 0). AC-07 (a fallen ally's knot) is P05's combat test (FaintTests).
    /// </summary>
    public class RecruitTests
    {
        private const int RibbonSlot = 0;

        private static ScenarioBuilder Base(out PutSpec hero, bool ai = false)
        {
            ScenarioBuilder b = GrowthFixtures.Builder(ai);
            b.Room(5, 5);
            hero = b.Hero("sparknut", 1, 1, 1);
            b.Bag("bond_ribbon", 2);
            return b;
        }

        private static Command Ribbon(PutSpec target) => Command.UseItem(RibbonSlot, TargetRef.Creature(target.Id));

        private static int Stat(GameSession s, int id, StatKind k) => StatCalculator.Get(s.World, s.World.Get(id), k);

        [TestCase("clodpup", 1, 0, false, false, 20)]
        [TestCase("clodpup", 1, 4, false, false, 65)]
        [TestCase("clodpup", 1, 4, true, false, 80)]
        [TestCase("clodpup", 1, 4, false, true, 80)]
        [TestCase("frostbun", 3, 13, false, false, 30)]
        [TestCase("clodpup", 6, 0, false, false, 5)]
        public void F008_AC01_RecruitChance(string species, int level, int hp, bool asleep, bool sleepingAi, int expected)
        {
            // hp 0 = full HP. clodpup Lv1 wild max 16 → HP 4 = 25 %. frostbun Lv3 wild max 26 → HP 13 = 50 %, Lv +2.
            // clodpup Lv6 = Lv +5. The bonus comes from the asleep status or from the AI state 자는 중.
            ScenarioBuilder b = Base(out _);
            PutSpec wild = b.Put(species, level, Side.Wild, 2, 1);
            if (hp > 0) wild.Hp(hp);
            if (asleep) wild.Status("asleep", 4);
            if (sleepingAi) wild.Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            Assert.AreEqual(expected, RecruitRules.Chance(s.World, s.World.Get(wild.Id)));
        }

        [Test]
        public void F008_AC02_Roll65RecruitsTheClodpup()
        {
            ScenarioBuilder b = Base(out PutSpec hero);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4).Status("soaked", 3);
            b.Roll(65);
            GameSession s = b.Build();

            StepResult r = s.Submit(Ribbon(wild));

            Assert.IsTrue(r.Accepted);
            Creature c = s.World.Get(wild.Id);
            Assert.AreEqual(Side.Ally, c.Side);
            CollectionAssert.AreEqual(new[] { c }, s.World.Allies);
            Assert.AreEqual(22, c.MaxHp);
            Assert.AreEqual(5, c.Hp);
            Assert.AreEqual(6, Stat(s, wild.Id, StatKind.Atk));
            Assert.AreEqual(0, c.Statuses.Count, "no status");
            Assert.AreEqual(1, s.World.Bag.Count("bond_ribbon"));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime, "time +1");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            var attempt = GrowthFixtures.Events<RecruitAttemptedEvent>(r.Events);
            Assert.AreEqual(1, attempt.Count);
            Assert.AreEqual(65, attempt[0].ChancePct);
            Assert.IsTrue(attempt[0].Success);
            Assert.AreEqual(1, attempt[0].NewLevel);
        }

        /// <summary>IC-05 events of a success, in order: ItemUsed → RecruitAttempted → HpChanged(Recruit) → StatusRemoved(Recruit) → VisionChanged.</summary>
        [Test]
        public void R015_SuccessEventsInOrder()
        {
            ScenarioBuilder b = Base(out PutSpec hero);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4).Status("soaked", 3);
            b.Roll(65);
            GameSession s = b.Build();

            StepResult r = s.Submit(Ribbon(wild));

            CollectionAssert.AreEqual(new[]
            {
                EventKind.ItemUsed, EventKind.RecruitAttempted, EventKind.HpChanged, EventKind.StatusRemoved, EventKind.VisionChanged,
            }, GrowthFixtures.RuleKinds(r.Events));
            var used = GrowthFixtures.Events<ItemUsedEvent>(r.Events)[0];
            Assert.AreEqual(hero.Id, used.UserId);
            Assert.AreEqual("bond_ribbon", used.ItemId);
            Assert.AreEqual(wild.Id, used.TargetId);
            var hp = GrowthFixtures.Events<HpChangedEvent>(r.Events)[0];
            Assert.AreEqual(HpCause.Recruit, hp.Cause);
            Assert.AreEqual(1, hp.Delta);
            Assert.AreEqual(5, hp.HpAfter);
            Assert.AreEqual(22, hp.MaxHp);
            var removed = GrowthFixtures.Events<StatusRemovedEvent>(r.Events)[0];
            Assert.AreEqual(RemoveReason.Recruit, removed.Reason);
            Assert.AreEqual(1, GrowthFixtures.CountLines(r, "동료가 되었다"));
        }

        [Test]
        public void F008_AC03_Roll66FailsAndTheClodpupHunts()
        {
            ScenarioBuilder b = Base(out PutSpec hero);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4);
            b.Roll(66);
            GameSession s = b.Build();

            StepResult r = s.Submit(Ribbon(wild));

            Assert.IsTrue(r.Accepted);
            Creature c = s.World.Get(wild.Id);
            Assert.AreEqual(Side.Wild, c.Side);
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(0, s.World.Allies.Count);
            Assert.AreEqual(1, s.World.Bag.Count("bond_ribbon"));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime);
            var attempt = GrowthFixtures.Events<RecruitAttemptedEvent>(r.Events);
            Assert.IsFalse(attempt[0].Success);
            Assert.AreEqual(65, attempt[0].ChancePct);
        }

        [Test]
        public void F008_AC04_RejectsNoTargetNotRecruitableAndPartyFull()
        {
            // distance 2 → NoTarget, ribbons still 2
            ScenarioBuilder b = Base(out _);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 3, 1);
            GameSession s = b.Build();
            GrowthFixtures.AssertRejected(s, Ribbon(far), RejectReason.NoTarget);
            GrowthFixtures.AssertRejected(s, Command.UseItem(RibbonSlot), RejectReason.NoTarget);
            Assert.AreEqual(2, s.World.Bag.Count("bond_ribbon"));

            // boss and summon → NotRecruitable
            b = Base(out _);
            PutSpec boss = b.Put("moundmother", 5, Side.Wild, 2, 1);
            PutSpec summon = b.Put("clodpup", 1, Side.Wild, 2, 2).Summon();
            s = b.Build();
            GrowthFixtures.AssertRejected(s, Ribbon(boss), RejectReason.NotRecruitable);
            GrowthFixtures.AssertRejected(s, Ribbon(summon), RejectReason.NotRecruitable);

            // two allies → PartyFull
            b = Base(out _);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2);
            b.Put("frostcap", 1, Side.Ally, 1, 3);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1);
            s = b.Build();
            GrowthFixtures.AssertRejected(s, Ribbon(wild), RejectReason.PartyFull);
            GrowthFixtures.AssertRejected(s, Ribbon(ally), RejectReason.NoTarget);
            Assert.AreEqual(2, s.World.Bag.Count("bond_ribbon"));
        }

        [Test]
        public void F008_AC05_AFailedRibbonWakesAnAsleepWild()
        {
            ScenarioBuilder b = Base(out _);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Status("asleep", 4).Ai(WildAiState.Sleeping);
            b.Roll(51); // chance = 20 + 0 + 15 (asleep / 자는 중) = 35
            GameSession s = b.Build();

            StepResult r = s.Submit(Ribbon(wild));

            Creature c = s.World.Get(wild.Id);
            Assert.AreEqual(Side.Wild, c.Side);
            Assert.IsFalse(c.HasStatus("asleep"));
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            var removed = GrowthFixtures.Events<StatusRemovedEvent>(r.Events);
            Assert.AreEqual(1, removed.Count);
            Assert.AreEqual("asleep", removed[0].StatusId);
            Assert.AreEqual(35, GrowthFixtures.Events<RecruitAttemptedEvent>(r.Events)[0].ChancePct);
        }

        [Test]
        public void F008_AC06_ReleaseSendsTheKnotToTheBag()
        {
            ScenarioBuilder b = Base(out PutSpec hero);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2).Knot("sturdy_knot");
            GameSession s = b.Build();
            GameTime before = s.World.Now;

            StepResult r = s.Submit(Command.Release(ally.Id));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(0, s.World.Allies.Count);
            Assert.IsNull(s.World.Get(ally.Id));
            Assert.AreEqual(1, s.World.Bag.Count("sturdy_knot"));
            Assert.AreEqual(before, s.World.Now, "time unchanged");
            Assert.AreEqual(before, s.World.Get(hero.Id).NextTime);
            Assert.AreEqual(1, GrowthFixtures.Events<AllyReleasedEvent>(r.Events).Count);
            var removed = GrowthFixtures.Events<CreatureRemovedEvent>(r.Events);
            Assert.AreEqual(RemovalReason.Released, removed[0].Reason);
        }

        [Test]
        public void F008_AC06_ReleaseWithAFullBagDropsTheKnotOnTheHeroCell()
        {
            ScenarioBuilder b = Base(out _);
            b.FillBag();
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2).Knot("sturdy_knot");
            GameSession s = b.Build();
            Assert.AreEqual(0, s.World.Bag.FreeSlots);

            StepResult r = s.Submit(Command.Release(ally.Id));

            Assert.AreEqual(0, s.World.Bag.Count("sturdy_knot"));
            ItemPile pile = s.World.Floor.PileAt(new Pos(1, 1));
            Assert.IsNotNull(pile);
            Assert.AreEqual("sturdy_knot", pile.Top.ItemId);
            Assert.AreEqual(1, pile.Top.Count);
            var placed = GrowthFixtures.Events<ItemPlacedEvent>(r.Events);
            Assert.AreEqual(PlaceReason.BagOverflow, placed[0].Reason);
        }

        [Test]
        public void R015_ReleaseNeedsAnAlly()
        {
            ScenarioBuilder b = Base(out PutSpec hero);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 3);
            GameSession s = b.Build();
            GrowthFixtures.AssertRejected(s, Command.Release(wild.Id), RejectReason.NoTarget);
            GrowthFixtures.AssertRejected(s, Command.Release(hero.Id), RejectReason.NoTarget);
            GrowthFixtures.AssertRejected(s, Command.Release(99), RejectReason.NoTarget);
        }

        /// <summary>
        /// The recruited ally follows the current party mode (Hold: it stays while the hero walks away — with Follow it
        /// comes along, the control case) and gets experience from the next kill. AI installed (P06 ally brain).
        /// </summary>
        [TestCase(PartyMode.Hold)]
        [TestCase(PartyMode.Follow)]
        public void F008_AC08_TheNewAllyFollowsThePartyModeAndEarnsExperience(PartyMode mode)
        {
            // Room(9,9) instead of (5,5): the prey (never acting, Next=100) is out of the held ally's reach (distance 6 > mud_toss 4).
            ScenarioBuilder b = GrowthFixtures.Builder(ai: true);
            b.Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            b.Bag("bond_ribbon", 2);
            b.Mode(mode);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4);
            PutSpec prey = b.Put("clodpup", 1, Side.Wild, 1, 7).Hp(1).Next(100);
            b.Roll(65);
            GameSession s = b.Build();
            s.Submit(Ribbon(wild));
            Assert.AreEqual(Side.Ally, s.World.Get(wild.Id).Side);

            for (int i = 0; i < 5; i++) Assert.IsTrue(s.Submit(Command.Move(Dir.S)).Accepted);

            Creature ally = s.World.Get(wild.Id);
            if (mode == PartyMode.Hold)
            {
                Assert.AreEqual(new Pos(2, 1), ally.Pos, "Hold: the new ally waits");
                StepResult kill = GrowthFixtures.KillWith(s, Dir.S);
                Assert.IsNull(s.World.Get(prey.Id));
                Assert.AreEqual(3, s.World.Get(wild.Id).Exp, "the next kill gives the new ally experience");
                Assert.AreEqual(2, GrowthFixtures.Events<ExpGainedEvent>(kill.Events).Count);
            }
            else
            {
                Assert.AreNotEqual(new Pos(2, 1), ally.Pos, "Follow: the new ally comes along");
            }
        }

        [TestCase(44, true)]
        [TestCase(45, false)]
        public void F008_AC09_AHigherLevelTargetIsRecruitedAtTheHeroLevel(int roll, bool success)
        {
            ScenarioBuilder b = Base(out _);
            PutSpec wild = b.Put("clodpup", 3, Side.Wild, 2, 1).Hp(6).Exp(7);
            b.Roll(roll);
            GameSession s = b.Build();
            Assert.AreEqual(23, s.World.Get(wild.Id).MaxHp);
            Assert.AreEqual(44, RecruitRules.Chance(s.World, s.World.Get(wild.Id)));

            s.Submit(Ribbon(wild));

            Creature c = s.World.Get(wild.Id);
            if (!success)
            {
                Assert.AreEqual(Side.Wild, c.Side);
                Assert.AreEqual(3, c.Level);
                return;
            }
            Assert.AreEqual(Side.Ally, c.Side);
            Assert.AreEqual(1, c.Level);
            Assert.AreEqual(22, c.MaxHp);
            Assert.AreEqual(5, c.Hp, "floor(22 × 26 / 100)");
            Assert.AreEqual(6, Stat(s, wild.Id, StatKind.Atk));
            Assert.AreEqual(6, Stat(s, wild.Id, StatKind.Def));
            Assert.AreEqual(4, Stat(s, wild.Id, StatKind.Agi));
            Assert.AreEqual(0, c.Exp);
            CollectionAssert.AreEqual(new[] { "mud_toss", null, null }, GrowthFixtures.Moves(c));
        }

        [Test]
        public void F008_AC10_KnownMovesAreKeptAndSkippedLater()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 3, 1, 1);
            b.Bag("bond_ribbon", 2);
            PutSpec wild = b.Put("clodpup", 5, Side.Wild, 2, 1);
            b.Roll(5);
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { "mud_toss", "clay_shell", null }, GrowthFixtures.Moves(s.World.Get(wild.Id)));
            Assert.AreEqual(5, RecruitRules.Chance(s.World, s.World.Get(wild.Id)));

            s.Submit(Ribbon(wild));

            Creature c = s.World.Get(wild.Id);
            Assert.AreEqual(Side.Ally, c.Side);
            Assert.AreEqual(3, c.Level);
            Assert.AreEqual(31, c.MaxHp);
            Assert.AreEqual(31, c.Hp);
            Assert.AreEqual(8, Stat(s, wild.Id, StatKind.Atk));
            Assert.AreEqual(8, Stat(s, wild.Id, StatKind.Def));
            Assert.AreEqual(4, Stat(s, wild.Id, StatKind.Agi));
            CollectionAssert.AreEqual(new[] { "mud_toss", "clay_shell", null }, GrowthFixtures.Moves(c));

            s.Testing.GiveExp(hero.Id, 20); // hero Lv 4 so that the ally may reach Lv 4 (R-012 cap)
            StepResult r = s.Testing.GiveExp(wild.Id, 20);

            Assert.AreEqual(4, c.Level);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State, "no learn choice");
            var skipped = GrowthFixtures.Events<LearnSkippedEvent>(r.Events);
            Assert.AreEqual(1, skipped.Count);
            Assert.AreEqual("clay_shell", skipped[0].MoveId);
            Assert.IsTrue(skipped[0].AlreadyKnown);
            CollectionAssert.AreEqual(new[] { "mud_toss", "clay_shell", null }, GrowthFixtures.Moves(c));
        }

        /// <summary>Records when allies act (then waits 1.0).</summary>
        private sealed class AllyTurnRecorder : IAiBrain
        {
            internal readonly List<GameTime> Turns = new List<GameTime>();

            public void TakeTurn(World w, Creature self)
            {
                Turns.Add(w.Now);
                ActionClock.Wait(w, self);
            }
        }

        [Test]
        public void F008_AC11_TheRecruitKeepsItsNextActionTime()
        {
            var allies = new AllyTurnRecorder();
            ScenarioBuilder b = GrowthFixtures.Builder(extra: r => r.Brains["ally"] = allies);
            b.Room(5, 5).Time(3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.Bag("bond_ribbon", 2);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4).Next(3.5);
            b.Roll(1);
            GameSession s = b.Build();
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now);

            s.Submit(Ribbon(wild));

            Assert.AreEqual(Side.Ally, s.World.Get(wild.Id).Side);
            CollectionAssert.AreEqual(new[] { GameTime.FromDouble(3.5) }, allies.Turns, "the ally's first action is at 3.5");
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Get(hero.Id).NextTime);
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now);
        }

        /// <summary>R-015 step 5: recruiting a dazed wild removes dazed and starts the daze immunity (R-009) at that moment.</summary>
        [Test]
        public void R015_RecruitingADazedWildStartsItsDazeImmunity()
        {
            ScenarioBuilder b = Base(out _);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Status("dazed", 2);
            b.Roll(1);
            GameSession s = b.Build();

            s.Submit(Ribbon(wild));

            Creature c = s.World.Get(wild.Id);
            Assert.AreEqual(Side.Ally, c.Side);
            Assert.IsFalse(c.HasStatus("dazed"));
            Assert.AreEqual(GameTime.Zero, c.DazeImmuneFrom);
        }

        /// <summary>R-016 / IC-07 SetSide: a focus on the recruited creature is released at the next whole time (AI focus phase).</summary>
        [Test]
        public void R016_AFocusOnTheRecruitIsReleased()
        {
            ScenarioBuilder b = Base(out _, ai: true);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(4);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted);
            s.Testing.Roll(1);

            s.Submit(Ribbon(wild));

            Assert.AreEqual(Side.Ally, s.World.Get(wild.Id).Side);
            Assert.IsNull(s.World.Party.FocusId);
        }

        /// <summary>BUG-SPIRITDEPTHS-010-1 (review W-5): a recruit's wild-only AI fields equal those of an ally created as an
        /// ally — the trait-flee flag included.</summary>
        [Test]
        public void R015_ARecruitHasTheWildAiFieldsOfAPutAlly()
        {
            ScenarioBuilder b = Base(out _);
            PutSpec wild = b.Put("foxfire", 1, Side.Wild, 2, 1).Hunting(3, 3);
            PutSpec put = b.Put("foxfire", 1, Side.Ally, 1, 2);
            b.Roll(1);
            GameSession s = b.Build();
            Creature c = s.World.Get(wild.Id);
            // internal setters (AD-21): ScenarioBuilder has no notation for these wild-only fields
            c.TraitFleeUsed = true;
            c.FleeUntil = GameTime.FromTurns(9);
            c.AiGoal = new Pos(4, 4);
            c.InvestigateWaits = 2;

            s.Submit(Ribbon(wild));

            Creature a = s.World.Get(put.Id);
            Assert.AreEqual(Side.Ally, c.Side);
            Assert.IsFalse(c.TraitFleeUsed);
            Assert.AreEqual(a.TraitFleeUsed, c.TraitFleeUsed);
            Assert.AreEqual(a.Ai, c.Ai);
            Assert.AreEqual(a.AiGoal, c.AiGoal);
            Assert.AreEqual(a.LastSeen, c.LastSeen);
            Assert.AreEqual(a.InvestigateWaits, c.InvestigateWaits);
            Assert.AreEqual(a.FleeUntil, c.FleeUntil);
            Assert.AreEqual(a.BrainId, c.BrainId);
        }

        [Test]
        public void R001_TheSameRecruitGivesTheSameState()
        {
            string Play()
            {
                ScenarioBuilder b = Base(out _);
                PutSpec wild = b.Put("clodpup", 3, Side.Wild, 2, 1).Hp(6).Status("soaked", 2);
                b.Roll(44);
                GameSession s = b.Build();
                s.Submit(Ribbon(wild));
                s.Submit(Command.Wait());
                return s.Fingerprint();
            }

            Assert.AreEqual(Play(), Play());
        }
    }
}
