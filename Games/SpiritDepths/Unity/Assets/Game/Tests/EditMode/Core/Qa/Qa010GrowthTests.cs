using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Growth;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 010 — R-012 experience (decay, party order, ally cap, CONTENT §11 table), R-013 learn queue (several members and
    /// levels, LearnPending for every command, R-013 "새 기술 재사용 대기 없음" — review W-6), R-014 evolution timing. Real default
    /// rule set without brains (<see cref="Qa010.NoAi"/>). Expected values are computed by hand (comments) or by the
    /// reference model in <see cref="Qa010"/>.
    /// </summary>
    public class Qa010GrowthTests
    {
        // ---------------------------------------------------------------- R-012 formula and table

        [Test]
        public void R012_KillExp_EveryReceiverAndWildLevel_MatchesTheHandFormula()
        {
            for (int r = 1; r <= 20; r++)
            {
                for (int w = 1; w <= 20; w++)
                    Assert.AreEqual(Qa010.KillExp(r, w), GrowthRules.KillExp(r, w, Qa008.Db.Progression), "receiver " + r + " wild " + w);
            }
            // anchors typed by hand (CONTENT §11, R-012)
            Assert.AreEqual(3, GrowthRules.KillExp(1, 1, Qa008.Db.Progression));
            Assert.AreEqual(22, GrowthRules.KillExp(1, 20, Qa008.Db.Progression), "negative difference → 100 %");
            Assert.AreEqual(4, GrowthRules.KillExp(4, 2, Qa008.Db.Progression), "diff 2 → 100 %");
            Assert.AreEqual(2, GrowthRules.KillExp(5, 2, Qa008.Db.Progression), "diff 3 → floor(4 × 50 / 100)");
            Assert.AreEqual(1, GrowthRules.KillExp(5, 1, Qa008.Db.Progression), "diff 4 → floor(3 × 50 / 100)");
            Assert.AreEqual(0, GrowthRules.KillExp(6, 1, Qa008.Db.Progression), "diff 5 → 0");
        }

        /// <summary>CONTENT §11 cumulative column: exactly cum(L) from Lv 1 → Lv L with 0; cum(L) − 1 → Lv L−1 with need(L−1) − 1.</summary>
        [Test]
        public void R012_CumulativeTable_FromLv1([Range(2, 20)] int level)
        {
            GameSession exact = HeroOnly("foxfire", 1).Build();
            exact.Testing.GiveExp(exact.World.Hero.Id, Qa010.Cumulative[level]);
            Assert.AreEqual(level, exact.World.Hero.Level, "cum " + Qa010.Cumulative[level]);
            Assert.AreEqual(0, exact.World.Hero.Exp);

            GameSession below = HeroOnly("foxfire", 1).Build();
            below.Testing.GiveExp(below.World.Hero.Id, Qa010.Cumulative[level] - 1);
            Assert.AreEqual(level - 1, below.World.Hero.Level);
            Assert.AreEqual(Qa010.Need(level - 1) - 1, below.World.Hero.Exp);
        }

        [Test]
        public void R012_Lv20_KeepsZero_AndOverflowIsDropped()
        {
            GameSession s = HeroOnly("foxfire", 1).Build();
            s.Testing.GiveExp(s.World.Hero.Id, 1045 + 500);
            Assert.AreEqual(20, s.World.Hero.Level);
            Assert.AreEqual(0, s.World.Hero.Exp);
            StepResult r = s.Testing.GiveExp(s.World.Hero.Id, 3);
            Assert.AreEqual(20, s.World.Hero.Level);
            Assert.AreEqual(0, s.World.Hero.Exp);
            Assert.AreEqual(0, Qa010.Of<LeveledUpEvent>(r.Events).Count);
        }

        // ---------------------------------------------------------------- R-012 over many kills

        /// <summary>
        /// Hand-computed kill sequence. Hero sparknut Lv 1 exp 0, ally clodpup Lv 1 exp 9. Each row: wild Lv → (hero Lv, exp),
        /// (ally Lv, exp). need: 10, 15, 20, 25, 30, 35. Decay by the receiver's own level.
        /// </summary>
        [Test]
        public void R012_HandComputedKillSequence_PartyOrder_AllyCap_Decay()
        {
            int[,] rows =
            {
                // wild, heroLv, heroExp, allyLv, allyExp
                { 1, 1, 3, 1, 9 },    // +3 each; ally 12 ≥ 10 but Lv1 ≥ hero Lv1 → need−1 = 9
                { 1, 1, 6, 1, 9 },    // again capped
                { 2, 2, 0, 2, 3 },    // +4: hero 10 → Lv2·0 first, then ally 13 (Lv1 < 2) → Lv2·3
                { 3, 2, 5, 2, 8 },    // +5
                { 3, 2, 10, 2, 13 },  // +5
                { 3, 3, 0, 3, 3 },    // +5: hero 15 → Lv3·0; ally 18 → Lv3·3
                { 8, 3, 10, 3, 13 },  // +10 (negative difference = 100 %)
                { 8, 4, 0, 4, 3 },    // +10: hero 20 → Lv4·0; ally 23 → Lv4·3
                { 1, 4, 1, 4, 4 },    // diff 3 → floor(3 × 50 %) = 1
                { 1, 4, 2, 4, 5 },
                { 20, 4, 24, 4, 24 }, // +22: hero 24 < 25; ally 27 ≥ 25 but Lv4 ≥ hero Lv4 → 24
                { 20, 5, 21, 5, 21 }, // +22: hero 46 → Lv5·21; ally 46 → Lv5·21 (cap = the hero's new Lv5)
                { 12, 6, 5, 6, 5 },   // +14: 35 → Lv6·5 both
                { 1, 6, 5, 6, 5 },    // diff 5 → 0, nothing
                { 2, 6, 7, 6, 7 },    // diff 4 → floor(4 × 50 %) = 2
                { 3, 6, 9, 6, 9 },    // diff 3 → floor(5 × 50 %) = 2
                { 4, 6, 15, 6, 15 },  // diff 2 → 6
            };
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2).Exp(9);
            GameSession s = b.Build();

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                StepResult r = Qa010.SpawnAndKill(s, "clodpup", rows[i, 0]);
                string at = "kill #" + (i + 1) + " (wild Lv " + rows[i, 0] + ")";
                Assert.AreEqual(SessionState.AwaitingCommand, r.State, at + ": no learn choice in this sequence");
                Assert.AreEqual(rows[i, 1], Qa010.C(s, hero).Level, at + " hero Lv");
                Assert.AreEqual(rows[i, 2], Qa010.C(s, hero).Exp, at + " hero exp");
                Assert.AreEqual(rows[i, 3], Qa010.C(s, ally).Level, at + " ally Lv");
                Assert.AreEqual(rows[i, 4], Qa010.C(s, ally).Exp, at + " ally exp");
                List<ExpGainedEvent> gained = Qa010.Of<ExpGainedEvent>(r.Events);
                if (gained.Count > 0) Assert.AreEqual(hero.Id, gained[0].Id, at + ": the hero first");
            }
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", "hearth_glow" }, Qa010.Moves(Qa010.C(s, hero)));
            CollectionAssert.AreEqual(new[] { "mud_toss", "clay_shell", "sludge_snare" }, Qa010.Moves(Qa010.C(s, ally)));
        }

        /// <summary>An ally lower than the hero gets its own (undecayed) amount: hero Lv6 / ally Lv1 kill a Lv3 → 2 and 5.</summary>
        [Test]
        public void R012_DecayUsesEachReceiversOwnLevel()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 6, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2);
            GameSession s = b.Build();

            StepResult r = Qa010.SpawnAndKill(s, "clodpup", 3);

            List<ExpGainedEvent> g = Qa010.Of<ExpGainedEvent>(r.Events);
            Assert.AreEqual(2, g.Count);
            Assert.AreEqual(2, g[0].Amount, "hero: diff 3 → floor(5 × 50 / 100)");
            Assert.AreEqual(5, g[1].Amount, "ally: diff −2 → 5");
        }

        /// <summary>
        /// 90 kills of pseudo-random wild levels (fixed Pcg32 stream) with a hero and two allies (3 members); after every kill
        /// each member's level and experience equal the R-012 reference model (party order, cap at the hero's current level,
        /// decay, Lv 20). Learn choices are skipped. Crosses evolution for all three.
        /// </summary>
        [Test]
        public void R012_NinetyKills_ThreeMembers_MatchTheReferenceModel()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec a1 = b.Put("clodpup", 1, Side.Ally, 1, 2).Exp(4);
            PutSpec a2 = b.Put("frostbun", 1, Side.Ally, 2, 2);
            GameSession s = b.Build();
            var ids = new[] { hero.Id, a1.Id, a2.Id };
            var lv = new[] { 1, 1, 1 };
            var exp = new[] { 0, 4, 0 };
            Pcg32 rng = Pcg32.Seed(1010, 7);

            for (int k = 0; k < 90; k++)
            {
                int wl = 1 + rng.NextBelow(20);
                if (k % 7 == 0) wl = 1 + rng.NextBelow(3); // low wilds for the decay rows
                Qa010.SpawnAndKill(s, "clodpup", wl);
                for (int m = 0; m < 3; m++)
                {
                    int amount = Qa010.KillExp(lv[m], wl);
                    (lv[m], exp[m]) = Qa010.Gain(lv[m], exp[m], amount, m > 0, lv[0]);
                }
                Qa010.SkipAllLearns(s);
                for (int m = 0; m < 3; m++)
                {
                    Creature c = s.World.Get(ids[m]);
                    Assert.AreEqual(lv[m], c.Level, "kill " + k + " (Lv " + wl + ") member " + m + " Lv");
                    Assert.AreEqual(exp[m], c.Exp, "kill " + k + " (Lv " + wl + ") member " + m + " exp");
                    Assert.LessOrEqual(c.Level, s.World.Hero.Level, "an ally never passes the hero");
                }
            }
            Assert.AreEqual(lv[0] >= 7 ? "hearthtail" : "sparknut", s.World.Get(hero.Id).SpeciesId);
            Assert.AreEqual(lv[1] >= 7 ? "cairnhound" : "clodpup", s.World.Get(a1.Id).SpeciesId);
            Assert.AreEqual(lv[2] >= 7 ? "iciclehare" : "frostbun", s.World.Get(a2.Id).SpeciesId);
            Assert.GreaterOrEqual(lv[0], 7, "premise: the sequence crosses the evolve level");
        }

        /// <summary>R-012 "원인 무관": a wild that faints from a burn tick (a time event, no killer) still gives the party experience.</summary>
        [Test]
        public void R012_AWildKilledByABurnTickGivesExperience()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2);
            PutSpec wild = b.Put("clodpup", 2, Side.Wild, 6, 6).Hp(1).Status("burn", 3);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.IsNull(s.World.Get(wild.Id), "burned to 0 at t1");
            Assert.AreEqual(4, Qa010.C(s, hero).Exp);
            Assert.AreEqual(4, Qa010.C(s, ally).Exp);
            Assert.AreEqual(2, Qa010.Of<ExpGainedEvent>(r.Events).Count);
        }

        // ---------------------------------------------------------------- R-013 learn queue

        /// <summary>Both hearthtail Lv10 exp 54 (need 55) with full slots kill a Lv20 (+22): both reach Lv11 (boulder_ram) — the
        /// ally's cap is the hero's new Lv11. Hero's choice first; the ally's is announced only after the hero answered.</summary>
        private static GameSession BothAt11(out PutSpec hero, out PutSpec ally, out StepResult kill)
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9).Bag("bond_ribbon", 2).Bag("sturdy_knot", 1).Item(1, 1, "glow_fruit").Stairs(5, 5);
            hero = b.Hero("hearthtail", 10, 1, 1).Moves("spark_flick", "cinder_nip", "hearth_glow").Exp(54);
            ally = b.Put("hearthtail", 10, Side.Ally, 1, 2).Moves("spark_flick", "cinder_nip", "hearth_glow").Exp(54);
            b.Put("clodpup", 1, Side.Wild, 6, 6);
            GameSession s = b.Build();
            kill = Qa010.SpawnAndKill(s, "clodpup", 20);
            return s;
        }

        [Test]
        public void R013_TwoMembersWaiting_HeroFirst_ThenAlly_NoTimePasses()
        {
            GameSession s = BothAt11(out PutSpec hero, out PutSpec ally, out StepResult kill);
            GameTime t = s.World.Now;

            Assert.AreEqual(11, Qa010.C(s, hero).Level);
            Assert.AreEqual(21, Qa010.C(s, hero).Exp);
            Assert.AreEqual(11, Qa010.C(s, ally).Level);
            Assert.AreEqual(21, Qa010.C(s, ally).Exp);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, kill.State);
            List<LearnChoiceRequiredEvent> req = Qa010.Of<LearnChoiceRequiredEvent>(kill.Events);
            Assert.AreEqual(1, req.Count);
            Assert.AreEqual(hero.Id, req[0].Id);
            Assert.AreEqual("boulder_ram", req[0].MoveId);
            Assert.AreEqual(2, s.World.Pending.LearnQueue.Count, "hero's and ally's requests queued, R-012 order");
            Assert.AreEqual(ally.Id, s.World.Pending.LearnQueue[1].MemberId);

            Qa010.Rejected(s, Command.LearnChoice(ally.Id, 1), RejectReason.InvalidChoice);
            StepResult first = s.Submit(Command.LearnChoice(hero.Id, Command.LearnSkip));
            Assert.IsTrue(first.Accepted);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, first.State);
            Assert.AreEqual(1, Qa010.Of<LearnSkippedEvent>(first.Events).Count);
            List<LearnChoiceRequiredEvent> req2 = Qa010.Of<LearnChoiceRequiredEvent>(first.Events);
            Assert.AreEqual(1, req2.Count);
            Assert.AreEqual(ally.Id, req2[0].Id);
            Qa010.Rejected(s, Command.LearnChoice(hero.Id, 1), RejectReason.InvalidChoice);
            Assert.AreEqual(t, s.World.Now, "no time flows between the two choices");

            StepResult second = s.Submit(Command.LearnChoice(ally.Id, 2));
            Assert.IsTrue(second.Accepted);
            Assert.AreEqual(SessionState.AwaitingCommand, second.State);
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", "hearth_glow" }, Qa010.Moves(Qa010.C(s, hero)), "skip");
            CollectionAssert.AreEqual(new[] { "spark_flick", "boulder_ram", "hearth_glow" }, Qa010.Moves(Qa010.C(s, ally)));
            MoveLearnedEvent learned = Qa010.Of<MoveLearnedEvent>(second.Events)[0];
            Assert.AreEqual(2, learned.Slot);
            Assert.AreEqual("cinder_nip", learned.ReplacedMoveId);
            Assert.AreEqual(t + GameTime.FromTurns(1), Qa010.C(s, hero).NextTime, "LearnChoice adds nothing to the kill's 1.0");
            Assert.AreEqual(t + GameTime.FromTurns(1), s.World.Now, "after the last answer time resumes up to the hero's turn");
        }

        /// <summary>R-029: while a learn choice waits, every other command kind is LearnPending (before ItemChoicePending,
        /// NoChoicePending and every command-specific reason).</summary>
        [Test]
        public void R029_LearnPending_RejectsEveryOtherCommandKind()
        {
            GameSession s = BothAt11(out PutSpec hero, out PutSpec ally, out _);
            int wild = 0;
            foreach (Creature c in s.World.Creatures)
            {
                if (c.Side == Side.Wild) wild = c.Id;
            }
            var commands = new List<Command>
            {
                Command.Move(Dir.E), Command.Move(Dir.N), Command.Wait(), Command.Rest(), Command.Search(), Command.PickUp(),
                Command.UseItem(0, TargetRef.Creature(wild)), Command.UseItem(15), Command.UseItem(-1),
                Command.ChooseItemTarget(ChoiceRef.Creature(hero.Id)), Command.Throw(0, new Pos(3, 1)), Command.Drop(0), Command.Drop(15),
                Command.Equip(1, hero.Id), Command.Unequip(hero.Id), Command.Descend(), Command.Travel(new Pos(5, 5)),
                Command.SetPartyMode(PartyMode.Hold), Command.Focus(wild), Command.Release(ally.Id), Command.UseMove(1),
            };
            foreach (Command c in commands) Qa010.Rejected(s, c, RejectReason.LearnPending);
            Assert.AreEqual(hero.Id, s.World.Pending.CurrentLearn.MemberId, "the choice is still the hero's");
        }

        [TestCase(-1)]
        [TestCase(4)]
        [TestCase(99)]
        public void R013_InvalidSlotOrUnknownMember_InvalidChoice_ChoiceKept(int slot)
        {
            GameSession s = BothAt11(out PutSpec hero, out _, out _);
            Qa010.Rejected(s, Command.LearnChoice(hero.Id, slot), RejectReason.InvalidChoice);
            Qa010.Rejected(s, Command.LearnChoice(999, 1), RejectReason.InvalidChoice);
            Assert.AreEqual("boulder_ram", s.World.Pending.CurrentLearn.MoveId);
            Assert.IsTrue(s.Submit(Command.LearnChoice(hero.Id, 3)).Accepted, "a valid answer still works");
        }

        /// <summary>One member, three levels in one gain (Lv8 → 11: ash_wave at 9, boulder_ram at 11): two choices in level
        /// order. The second may forget the move the first one learned.</summary>
        [Test]
        public void R013_OneMemberTwoQueuedChoices_InLevelOrder()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("hearthtail", 8, 1, 1).Moves("spark_flick", "cinder_nip", "hearth_glow");
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(hero.Id, 45 + 50 + 55);

            Assert.AreEqual(11, Qa010.C(s, hero).Level);
            Assert.AreEqual(0, Qa010.C(s, hero).Exp);
            Assert.AreEqual("ash_wave", Qa010.Of<LearnChoiceRequiredEvent>(r.Events)[0].MoveId);
            StepResult first = s.Submit(Command.LearnChoice(hero.Id, 1));
            Assert.AreEqual(SessionState.AwaitingLearnChoice, first.State);
            Assert.AreEqual("boulder_ram", Qa010.Of<LearnChoiceRequiredEvent>(first.Events)[0].MoveId);
            CollectionAssert.AreEqual(new[] { "ash_wave", "cinder_nip", "hearth_glow" }, Qa010.Moves(Qa010.C(s, hero)));
            StepResult second = s.Submit(Command.LearnChoice(hero.Id, 1));
            Assert.AreEqual(SessionState.AwaitingCommand, second.State);
            CollectionAssert.AreEqual(new[] { "boulder_ram", "cinder_nip", "hearth_glow" }, Qa010.Moves(Qa010.C(s, hero)));
            Assert.AreEqual("ash_wave", Qa010.Of<MoveLearnedEvent>(second.Events)[0].ReplacedMoveId);
        }

        /// <summary>Review W-6: a move that had a cooldown entry from an earlier time it was known has none once relearned —
        /// through a learn choice and through an empty slot. Other moves keep their cooldown.</summary>
        [Test]
        public void R013_RelearnedMoveHasNoCooldown_ByChoice()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("hearthtail", 8, 1, 1).Moves("spark_flick", "cinder_nip", "hearth_glow")
                .Cooldown("ash_wave", 50).Cooldown("cinder_nip", 40);
            b.Put("clodpup", 5, Side.Wild, 2, 1).Stats(500, null, null, null);
            GameSession s = b.Build();
            Assert.AreEqual(GameTime.FromTurns(50), Qa010.C(s, hero).CooldownReadyAt("ash_wave"), "premise");

            s.Testing.GiveExp(hero.Id, 45);
            Assert.IsTrue(s.Submit(Command.LearnChoice(hero.Id, 1)).Accepted);

            Creature h = Qa010.C(s, hero);
            Assert.IsTrue(h.CooldownReadyAt("ash_wave") <= s.World.Now, "no cooldown on the relearned move");
            Assert.AreEqual(GameTime.FromTurns(40), h.CooldownReadyAt("cinder_nip"), "a kept move keeps its cooldown");
            s.Testing.Roll(1, 100);
            StepResult used = s.Submit(Command.UseMove(1));
            Assert.IsTrue(used.Accepted, "ash_wave usable at once: " + used.Reject);
            Qa010.Rejected(s, Command.UseMove(2, new Pos(2, 1)), RejectReason.OnCooldown);
        }

        [Test]
        public void R013_RelearnedMoveHasNoCooldown_ByEmptySlot()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 2, 1, 1).Moves("spark_flick").Cooldown("cinder_nip", 50).Cooldown("spark_flick", 30);
            b.Put("clodpup", 5, Side.Wild, 2, 1).Stats(500, null, null, null);
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(hero.Id, 15);

            Assert.AreEqual(3, Qa010.C(s, hero).Level);
            MoveLearnedEvent learned = Qa010.Of<MoveLearnedEvent>(r.Events)[0];
            Assert.AreEqual("cinder_nip", learned.MoveId);
            Assert.AreEqual(2, learned.Slot);
            Assert.IsTrue(Qa010.C(s, hero).CooldownReadyAt("cinder_nip") <= s.World.Now);
            Assert.AreEqual(GameTime.FromTurns(30), Qa010.C(s, hero).CooldownReadyAt("spark_flick"));
            s.Testing.Roll(1, 100);
            StepResult used = s.Submit(Command.UseMove(2, new Pos(2, 1)));
            Assert.IsTrue(used.Accepted, "cinder_nip usable at once: " + used.Reject);
        }

        /// <summary>R-013 / R-002: a learn choice created by a time event (burn kill at t1) stops the timetable before anyone
        /// acts at t1; after the answer the hero acts first at t1 and the wilds of t1 follow.</summary>
        [Test]
        public void R013_ChoiceFromATimeEvent_StopsBeforeAnyoneActsAtThatTime()
        {
            var log = new List<string>();
            var rules = Qa008.DefaultWith(r =>
            {
                r.Brains.Clear();
                r.Brains["wild"] = new QaBrain("wild", log);
            });
            var b = new ScenarioBuilder(Qa008.Db, rules);
            b.Room(9, 9);
            PutSpec hero = b.Hero("hearthtail", 8, 1, 1).Moves("spark_flick", "cinder_nip", "hearth_glow").Exp(40);
            b.Put("clodpup", 8, Side.Wild, 6, 6).Hp(1).Status("burn", 3).Next(1);
            PutSpec witness = b.Put("clodpup", 1, Side.Wild, 8, 8).Next(1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(SessionState.AwaitingLearnChoice, r.State);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(9, Qa010.C(s, hero).Level);
            CollectionAssert.IsEmpty(log, "nobody acted at t1 while the choice waits");
            Assert.AreEqual(GameTime.FromTurns(1), Qa010.C(s, witness).NextTime);

            StepResult answered = s.Submit(Command.LearnChoice(hero.Id, Command.LearnSkip));
            Assert.AreEqual(SessionState.AwaitingCommand, answered.State);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now, "the hero's turn at t1 comes first");
            CollectionAssert.IsEmpty(log);
            s.Submit(Command.Wait());
            CollectionAssert.AreEqual(new[] { "wild#" + witness.Id + "@1" }, log);
        }

        // ---------------------------------------------------------------- R-014 evolution timing

        /// <summary>sparknut Lv4 + 175 (= 25+30+35+40+45) → Lv9. Order: ExpGained, (LeveledUp, HpChanged) × 5 with Evolved +
        /// HpChanged(Evolve) right after Lv7, then the queued moves (hearth_glow into slot 3, ash_wave → choice).</summary>
        [Test]
        public void R014_EvolutionHappensRightAfterLv7_ThenTheLearnQueue()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 4, 1, 1);
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", null }, Qa010.Moves(Qa010.C(s, hero)), "premise");

            StepResult r = s.Testing.GiveExp(hero.Id, 175);

            CollectionAssert.AreEqual(new[]
            {
                EventKind.ExpGained,
                EventKind.LeveledUp, EventKind.HpChanged,
                EventKind.LeveledUp, EventKind.HpChanged,
                EventKind.LeveledUp, EventKind.HpChanged,
                EventKind.Evolved, EventKind.HpChanged,
                EventKind.LeveledUp, EventKind.HpChanged,
                EventKind.LeveledUp, EventKind.HpChanged,
                EventKind.MoveLearned, EventKind.LearnChoiceRequired,
            }, Qa010.Kinds(r.Events));
            List<LeveledUpEvent> ups = Qa010.Of<LeveledUpEvent>(r.Events);
            CollectionAssert.AreEqual(new[] { 5, 6, 7, 8, 9 }, ups.ConvertAll(e => e.Level));
            Creature h = Qa010.C(s, hero);
            Assert.AreEqual("hearthtail", h.SpeciesId);
            Assert.AreEqual(9, h.Level);
            Assert.AreEqual(0, h.Exp);
            Assert.AreEqual(Qa007.HandMaxHp("hearthtail", 9, false), h.MaxHp, "60");
            Assert.AreEqual(h.MaxHp, h.Hp, "full HP stays full");
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", "hearth_glow" }, Qa010.Moves(h));
            Assert.AreEqual("ash_wave", s.World.Pending.CurrentLearn.MoveId);
        }

        /// <summary>A capped ally at Lv6 does not evolve; once the hero is Lv7, one more point → Lv7 → evolves (once).</summary>
        [Test]
        public void R014_CappedAllyEvolvesOnlyWhenTheCapLifts()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 6, 1, 1);
            PutSpec ally = b.Put("clodpup", 6, Side.Ally, 1, 2).Exp(34);
            GameSession s = b.Build();

            StepResult capped = s.Testing.GiveExp(ally.Id, 10);
            Assert.AreEqual(6, Qa010.C(s, ally).Level);
            Assert.AreEqual(34, Qa010.C(s, ally).Exp);
            Assert.AreEqual("clodpup", Qa010.C(s, ally).SpeciesId);
            Assert.AreEqual(0, Qa010.Of<EvolvedEvent>(capped.Events).Count);

            s.Testing.GiveExp(hero.Id, 35);
            Assert.AreEqual("hearthtail", Qa010.C(s, hero).SpeciesId);
            StepResult up = s.Testing.GiveExp(ally.Id, 1);
            Assert.AreEqual(7, Qa010.C(s, ally).Level);
            Assert.AreEqual(0, Qa010.C(s, ally).Exp);
            Assert.AreEqual("cairnhound", Qa010.C(s, ally).SpeciesId);
            Assert.AreEqual(1, Qa010.Of<EvolvedEvent>(up.Events).Count);
        }

        /// <summary>R-014 "Lv ≥ 진화 레벨": a first-stage ally already at Lv8 (recruited at the hero's level) evolves at its next
        /// level-up (Lv9) and the new species' Lv9 move (quake_stomp) is handled in the same gain (slots full → choice).</summary>
        [Test]
        public void R014_FirstStageAboveTheEvolveLevel_EvolvesOnItsNextLevelUp_AndLearnsTheNewSpeciesMove()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            b.Hero("sparknut", 12, 1, 1);
            PutSpec ally = b.Put("clodpup", 8, Side.Ally, 1, 2);
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { "mud_toss", "clay_shell", "sludge_snare" }, Qa010.Moves(Qa010.C(s, ally)), "premise");

            StepResult r = s.Testing.GiveExp(ally.Id, 45);

            Assert.AreEqual(9, Qa010.C(s, ally).Level);
            Assert.AreEqual("cairnhound", Qa010.C(s, ally).SpeciesId);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, r.State);
            Assert.AreEqual("quake_stomp", s.World.Pending.CurrentLearn.MoveId);
            Assert.AreEqual(ally.Id, s.World.Pending.CurrentLearn.MemberId);
        }

        /// <summary>Second-stage species (recruited as the evolved form) and single-stage species never evolve.</summary>
        [TestCase("cairnhound")]
        [TestCase("frostcap")]
        public void R014_NoEvolutionForSecondOrSingleStage(string species)
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(9, 9);
            b.Hero("sparknut", 15, 1, 1);
            PutSpec ally = b.Put(species, 3, Side.Ally, 1, 2);
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(ally.Id, Qa010.Cumulative[12] - Qa010.Cumulative[3]);
            Qa010.SkipAllLearns(s);

            Assert.AreEqual(12, Qa010.C(s, ally).Level);
            Assert.AreEqual(species, Qa010.C(s, ally).SpeciesId);
            Assert.AreEqual(0, Qa010.Of<EvolvedEvent>(r.Events).Count);
        }

        [Test]
        public void R014_SparknutToLv20_EvolvesExactlyOnce()
        {
            GameSession s = HeroOnly("sparknut", 1).Build();
            StepResult r = s.Testing.GiveExp(s.World.Hero.Id, 1045);
            var all = new List<GameEvent>(r.Events);
            while (s.State == SessionState.AwaitingLearnChoice)
                all.AddRange(s.Submit(Command.LearnChoice(s.World.Pending.CurrentLearn.MemberId, Command.LearnSkip)).Events);
            Assert.AreEqual(20, s.World.Hero.Level);
            Assert.AreEqual("hearthtail", s.World.Hero.SpeciesId);
            Assert.AreEqual(1, Qa010.Of<EvolvedEvent>(all).Count);
            Assert.AreEqual(19, Qa010.Of<LeveledUpEvent>(all).Count);
        }

        // ----------------------------------------------------------------

        private static ScenarioBuilder HeroOnly(string species, int level)
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(5, 5);
            b.Hero(species, level, 1, 1);
            return b;
        }
    }
}
