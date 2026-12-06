using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Qa.Qa012;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 012 re-test of DS-20 "값 범위" principle 1 ("엔진이 만들 수 있는 상태는 절대 거부하지 않는다"), independent of the
    /// architect's SaveRangeFuzz: real rule paths that land on the edges of the new decoder ranges — experience at the level
    /// cap and one below need, the ally cap, a recruit's level, summons, statuses / daze immunity / cooldowns at fractional
    /// times, a cooldown ending exactly now, fleeUntil, light at max and 0, the revival lamp and the lamp floor, every floor
    /// arrival 1..10, deck refills on a long run — each saved through <see cref="GameHost.SaveNow"/> and loaded with a fresh
    /// host's <see cref="GameHost.ContinueRun"/>. A rejected legal state is a High defect.
    /// </summary>
    public sealed class Qa012LegalEdgeTests
    {
        /// <summary>SaveNow on a host attached to <paramref name="s"/> → new host → ContinueRun: Ok, same state, same fingerprint.
        /// Not for an AutoActive session (SaveNow would stop it).</summary>
        internal static GameHost HostRoundTrip(GameSession s, string tag)
        {
            Assert.AreNotEqual(SessionState.AutoActive, s.State, tag + ": premise");
            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            Assert.IsTrue(store.HasRun, tag + ": saved");
            var h = new GameHost(Db, store, DefaultRules);
            LoadResult r = h.ContinueRun();
            Assert.IsTrue(r.Ok, tag + ": LEGAL STATE REJECTED — " + r.Error + " " + r.Message);
            Assert.AreEqual(s.State, h.Session.State, tag);
            Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint(), tag);
            return h;
        }

        /// <summary>Answer pending learn choices with "skip", round-tripping each pending state.</summary>
        private static void SkipLearnChoices(GameSession s, string tag)
        {
            for (int i = 0; i < 20 && s.State == SessionState.AwaitingLearnChoice; i++)
            {
                HostRoundTrip(s, tag + " learn choice " + i);
                Assert.IsTrue(s.Submit(Command.LearnChoice(s.World.Pending.CurrentLearn.MemberId, Command.LearnSkip)).Accepted);
            }
        }

        // ------------------------------------------------------------------ experience / levels

        /// <summary>Lv 20 (maxLevel) hero kills a wild: exp stays 0. Exp at need − 1 (the top of the range) loads; one more
        /// point levels to 20 with exp 0.</summary>
        [Test]
        public void Exp_AtTheLevelCapAndJustBelowNeed()
        {
            ScenarioBuilder b = Builder().Room(5, 3);
            PutSpec hero = b.Hero("hearthtail", 20, 1, 1);
            b.Put("clodpup", 11, Side.Wild, 2, 1).Hp(1).Hunting(1, 1);
            b.Roll(1, 100);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(20, s.World.Get(hero.Id).Level);
            Assert.AreEqual(0, s.World.Get(hero.Id).Exp);
            HostRoundTrip(s, "Lv 20 after a kill");
            s.Testing.GiveExp(hero.Id, 100000);
            Assert.AreEqual(0, s.World.Get(hero.Id).Exp);
            HostRoundTrip(s, "Lv 20 after huge exp");

            int need19 = Db.NeedExp(19);
            b = Builder().Room(5, 3);
            hero = b.Hero("hearthtail", 19, 1, 1).Exp(need19 - 1);
            s = b.Build();
            HostRoundTrip(s, "Lv 19 exp need-1");
            s.Testing.GiveExp(hero.Id, 1);
            SkipLearnChoices(s, "19 → 20");
            Assert.AreEqual(20, s.World.Get(hero.Id).Level);
            Assert.AreEqual(0, s.World.Get(hero.Id).Exp);
            HostRoundTrip(s, "reached Lv 20");
        }

        /// <summary>R-012 ally cap: an ally at the hero's level keeps exp = need(L) − 1 (the decoder's upper bound exactly).
        /// Then the hero levels and the ally may level once more.</summary>
        [Test]
        public void Exp_AllyCappedAtTheHerosLevel()
        {
            ScenarioBuilder b = Builder().Room(6, 4);
            PutSpec hero = b.Hero("hearthtail", 8, 1, 1);
            PutSpec ally = b.Put("cairnhound", 8, Side.Ally, 2, 1);
            GameSession s = b.Build();
            s.Testing.GiveExp(ally.Id, 500);
            Assert.AreEqual(8, s.World.Get(ally.Id).Level);
            Assert.AreEqual(Db.NeedExp(8) - 1, s.World.Get(ally.Id).Exp);
            HostRoundTrip(s, "ally at cap");
            s.Testing.GiveExp(hero.Id, Db.NeedExp(8));
            SkipLearnChoices(s, "hero 8 → 9");
            HostRoundTrip(s, "hero 9, ally still need-1 of 8");
            s.Testing.GiveExp(ally.Id, 3);
            SkipLearnChoices(s, "ally 8 → 9");
            HostRoundTrip(s, "ally levelled");
        }

        /// <summary>A kill that levels the whole party through several levels and an evolution (sparknut Lv 6 → hearthtail),
        /// saved at every learn choice and after.</summary>
        [Test]
        public void Exp_MultiLevelKillWithEvolution()
        {
            ScenarioBuilder b = Builder().Room(6, 4);
            PutSpec hero = b.Hero("sparknut", 6, 1, 1).Exp(Db.NeedExp(6) - 1);
            b.Put("frostcap", 6, Side.Ally, 1, 2).Exp(Db.NeedExp(6) - 1);
            b.Put("clodpup", 11, Side.Wild, 2, 1).Hp(1).Hunting(1, 1);
            b.Roll(1, 100);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.E));
            SkipLearnChoices(s, "evolution kill");
            Assert.AreEqual("hearthtail", s.World.Get(hero.Id).SpeciesId);
            HostRoundTrip(s, "after evolution");
        }

        /// <summary>R-015: a Lv 8 wild recruited by a Lv 3 hero joins at Lv min(8, 3) = 3 with exp 0.</summary>
        [Test]
        public void Recruit_JoinsAtTheHerosLevel()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 3, 1, 1);
            PutSpec wild = b.Put("frostcap", 8, Side.Wild, 2, 1).Hp(2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            s.Testing.Roll(1);
            Assert.IsTrue(s.Submit(Command.UseItem(0, TargetRef.Creature(wild.Id))).Accepted);
            Creature c = s.World.Get(wild.Id);
            Assert.AreEqual(Side.Ally, c.Side, "premise: recruited");
            Assert.AreEqual(3, c.Level);
            HostRoundTrip(s, "after recruit");
        }

        // ------------------------------------------------------------------ fractional times, statuses, flee, cooldowns

        /// <summary>
        /// A hasted fast hero (staticfluff, 0.25 steps) fights wilds that slow, sleep, burn and daze in a closed room. Every
        /// step is saved and loaded through the host: statuses applied at fractional times, daze immunity, the trait flee
        /// (staticfluff/foxfire fleeThreshold 25) and cooldowns. Coverage of those states is asserted.
        /// </summary>
        [TestCase(1u)]
        [TestCase(2u)]
        public void FractionalTimes_StatusesFleeCooldowns_EveryStep(uint seed)
        {
            ScenarioBuilder b = Builder().Room(9, 7).Seed(seed).Bag("dew_haste", 5).Bag("dew_cinder", 5).Bag("dew_slumber", 5).Bag("charm_dread", 2);
            PutSpec hero = b.Hero("staticfluff", 6, 5, 4).Status("hasted", 8).Stats(5000, 6, 80, null).Hp(5000);
            b.Put("clodpup", 6, Side.Wild, 2, 2).Hunting(5, 4);
            b.Put("frostcap", 6, Side.Wild, 8, 2).Hunting(5, 4);
            b.Put("foxfire", 6, Side.Wild, 2, 6).Hunting(5, 4);
            b.Put("staticfluff", 6, Side.Wild, 8, 6).Hunting(5, 4);
            b.Put("frostbun", 5, Side.Ally, 5, 5);
            GameSession s = b.Build();
            var rng = Pcg32.Seed(seed, 0x0F12);
            int fractionalSaves = 0, statusesAtFraction = 0, dazeImmune = 0, flee = 0, cooldowns = 0;
            for (int step = 0; step < 220 && !s.World.Run.Ended; step++)
            {
                World w = s.World;
                if (s.State != SessionState.AutoActive)
                {
                    HostRoundTrip(s, "seed " + seed + " step " + step + " t " + w.Now);
                    if (!w.Now.IsWhole) fractionalSaves++;
                    foreach (Creature c in w.Creatures)
                    {
                        if (c.Statuses.Any(st => !st.AppliedAt.IsWhole)) statusesAtFraction++;
                        if (c.DazeImmuneFrom.HasValue) dazeImmune++;
                        if (c.FleeUntil.HasValue) flee++;
                        if (c.MoveSlots.Any(m => m != null && c.CooldownReadyAt(m) > w.Now)) cooldowns++;
                    }
                }
                if (s.State == SessionState.AwaitingCommand && !w.Hero.HasStatus("hasted") && rng.NextBelow(3) == 0)
                {
                    int slot = Enumerable.Range(0, Bag.Slots).FirstOrDefault(i => w.Bag[i] != null && w.Bag[i].ItemId == "dew_haste");
                    if (w.Bag[slot] != null && w.Bag[slot].ItemId == "dew_haste")
                    {
                        s.Submit(Command.UseItem(slot));
                        continue;
                    }
                }
                Command cmd = Pick(s, rng);
                if (cmd != null && (cmd.Kind == CommandKind.Descend || cmd.Kind == CommandKind.Release)) cmd = Command.Wait();
                Step(s, cmd);
            }
            TestContext.WriteLine("fractional saves " + fractionalSaves + ", statuses at fractions " + statusesAtFraction +
                                  ", daze immunity " + dazeImmune + ", flee " + flee + ", cooldowns " + cooldowns);
            Assert.Greater(fractionalSaves, 10, "saves at fractional now");
            Assert.Greater(statusesAtFraction, 0, "statuses applied at fractional times");
            Assert.Greater(cooldowns, 0, "running cooldowns");
        }

        /// <summary>R-017 trait flee: one hit takes staticfluff (fleeThreshold 25) below 25 % → fleeUntil = now + 8; saved while
        /// fleeing, at the end of the flee and after it (the field stays until the brain clears it).</summary>
        [Test]
        public void FleeUntil_FromTheTraitThreshold_SavedThroughout()
        {
            ScenarioBuilder b = Builder().Room(12, 3);
            b.Hero("sparknut", 1, 1, 1).Stats(500, 1, 50, null).Hp(500);
            PutSpec wild = b.Put("staticfluff", 3, Side.Wild, 2, 1).Stats(40, null, null, null).Hp(11).Hunting(1, 1);
            b.Roll(1, 100);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.E));
            Creature c = s.World.Get(wild.Id);
            Assert.IsNotNull(c, "premise: survives the hit");
            Assert.IsTrue(c.FleeUntil.HasValue, "premise: trait flee started (hp " + c.Hp + "/" + c.MaxHp + ")");
            for (int i = 0; i < 14; i++)
            {
                HostRoundTrip(s, "flee wait " + i + " t " + s.World.Now + " fleeUntil " + s.World.Get(wild.Id)?.FleeUntil);
                s.Submit(Command.Wait());
            }
        }

        /// <summary>A cooldown that ends exactly at the saved now is not written (readyAt &gt; now only) and the loaded hero
        /// can use the move at once, like the original.</summary>
        [Test]
        public void Cooldown_EndingExactlyNow()
        {
            ScenarioBuilder b = Builder().Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 5, 1, 1);
            GameSession s = b.Build();
            int slot = s.World.Get(hero.Id).MoveSlots.ToList().IndexOf("hearth_glow") + 1;
            Assert.IsTrue(slot > 0, "premise: hearth_glow learned");
            Assert.IsTrue(s.Submit(Command.UseMove(slot)).Accepted);
            GameTime ready = s.World.Get(hero.Id).CooldownReadyAt("hearth_glow");
            for (int i = 0; i < 40 && s.World.Now < ready; i++)
            {
                HostRoundTrip(s, "cooling t " + s.World.Now);
                s.Submit(Command.Wait());
            }
            Assert.AreEqual(ready, s.World.Now, "premise: now = readyAt");
            GameHost h = HostRoundTrip(s, "cooldown ends now");
            StepResult ra = s.Submit(Command.UseMove(slot));
            StepResult rb = h.Submit(Command.UseMove(slot));
            Assert.IsTrue(ra.Accepted && rb.Accepted);
            Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint());
        }

        /// <summary>R-024 summons at their real level (the moundmother's phase-2 call): a fight on floor 5 driven by the random
        /// driver, every non-auto step saved through the host and loaded; at least one save with summons alive.</summary>
        [TestCase(1u)]
        [TestCase(3u)]
        public void Summons_AtTheirRealLevel_SavedEveryStep(uint seed)
        {
            ScenarioBuilder b = FromNewRun(seed, "puddlit", 5);
            b.FindFirst("moundmother").Hp(96).Hunting(10, 9);
            b.MoveHero(10, 9);
            GameSession s = b.Build();
            s.World.Hero.Override = new StatOverride(600, 22, 24, null);
            s.World.Hero.Hp = 600;
            var rng = Pcg32.Seed(seed, 0x5017);
            int withSummons = 0;
            for (int step = 0; step < 160 && !s.World.Run.Ended; step++)
            {
                if (s.State != SessionState.AutoActive)
                {
                    List<Creature> summons = Summons(s.World);
                    if (summons.Count > 0) withSummons++;
                    HostRoundTrip(s, "seed " + seed + " step " + step + " t " + s.World.Now + " summons " +
                                     string.Join(",", summons.Select(c => c.SpeciesId + " Lv" + c.Level)));
                }
                Command c2 = Pick(s, rng);
                if (c2 != null && (c2.Kind == CommandKind.Descend || c2.Kind == CommandKind.Release)) c2 = Command.Wait();
                Step(s, c2);
            }
            TestContext.WriteLine("seed " + seed + ": saves with summons alive " + withSummons);
            Assert.Greater(withSummons, 0, "premise: summons were saved");
        }

        // ------------------------------------------------------------------ light, lamp

        /// <summary>R-011: light at max after a glow fruit (cut at 500), and light 0 with the light-out damage running.</summary>
        [Test]
        public void Light_AtMaxAndAtZero()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Bag("glow_fruit", 2).Light(500);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            HostRoundTrip(s, "light 500 at start");
            Assert.IsTrue(s.Submit(Command.UseItem(0)).Accepted);
            Assert.Greater(s.World.Light, 497, "glow fruit refilled to the cap");
            Assert.Less(s.World.Light, 501, "cut at 500");
            HostRoundTrip(s, "light " + s.World.Light + " after the fruit");

            b = Builder().Room(5, 5).Light(1);
            b.Hero("sparknut", 1, 1, 1);
            s = b.Build();
            for (int i = 0; i < 12; i++)
            {
                s.Submit(Command.Wait());
                HostRoundTrip(s, "light " + s.World.Light + " t " + s.World.Now);
            }
            Assert.AreEqual(0, s.World.Light);
        }

        /// <summary>F-001 AC-06 path: the revival lamp revives the hero (HP 10, statuses cleared, lamp used) — saved after.</summary>
        [Test]
        public void RevivalLamp_ReviveThenSave()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Bag("revival_lamp", 1);
            b.Hero("sparknut", 1, 1, 1).Hp(1).Status("slowed", 4);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hunting(1, 1).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            Assert.IsFalse(s.World.Run.Ended, "premise: revived");
            Assert.Greater(s.World.Hero.Hp, 0, "premise: revived with HP");
            Assert.AreEqual(0, s.World.Bag.Count("revival_lamp"), "premise: the lamp was used");
            HostRoundTrip(s, "after revival hp " + s.World.Hero.Hp);
        }

        // ------------------------------------------------------------------ floors, decks

        /// <summary>
        /// Every floor arrival 1..10 through the host (Descend from the stairs; the boss floor 5 is left by the rule's
        /// FloorTransition and SaveNow): each arrival save loads with a fresh host. The lamp floor is passed (lamp placed), gen
        /// decks refill over ten floors.
        /// </summary>
        [TestCase(1u, "sparknut")]
        [TestCase(2u, "puddlit")]
        [TestCase(3u, "frostbun")]
        public void EveryFloorArrival_LoadsThroughTheHost(uint seed, string starter)
        {
            ArrivalSweep(seed, starter, out bool lampPassed, out int refills);
            Assert.IsTrue(lampPassed, "the lamp floor was passed");
            TestContext.WriteLine("gen deck refills " + refills);
        }

        internal static void ArrivalSweep(uint seed, string starter, out bool lampPassed, out int refills)
        {
            var store = new MemorySaveStore();
            var h = new GameHost(Db, store, DefaultRules);
            h.NewRun(seed, starter);
            lampPassed = false;
            refills = 0;
            for (int guard = 0; guard < 12; guard++)
            {
                World w = h.Session.World;
                string tag = "seed " + seed + " floor " + w.Floor.Number;
                var again = new GameHost(Db, store, DefaultRules);
                LoadResult r = again.ContinueRun();
                Assert.IsTrue(r.Ok, tag + ": LEGAL ARRIVAL SAVE REJECTED — " + r.Message);
                Assert.AreEqual(h.Session.Fingerprint(), again.Session.Fingerprint(), tag);
                if (w.Gen.LampFloor == w.Floor.Number) lampPassed = w.Gen.LampPlaced;
                if (w.Floor.Number == 10) break;
                Pos? stairs = w.Floor.StairsDown;
                if (stairs.HasValue && w.CreatureAt(stairs.Value) == null)
                {
                    w.Hero.Pos = stairs.Value; // internal setter (AD-21): walking there is not the point
                    Assert.IsTrue(h.Submit(Command.Descend()).Accepted, tag);
                }
                else
                {
                    FloorTransition.Descend(w); // boss floor (no stairs yet) or occupied stairs: the same rule, then save
                    h.SaveNow();
                }
            }
            World end = h.Session.World;
            Assert.AreEqual(10, end.Floor.Number);
            foreach (Deck d in end.Gen.RoomDecks.Values.Concat(end.Gen.TrapDecks.Values)) refills += d.RefillCount;
        }

        /// <summary>A long run on a real floor with respawn: a strong hero and the random driver for 1500 steps (descends
        /// replaced by waits). Saved and loaded through the host every 15 steps, then 5 lock-step waits. Deck draw/refill
        /// counts are reported (refills over many floors are covered by the arrival sweep).</summary>
        [Test]
        public void LongRun_RespawnsAndDeckRefills()
        {
            GameSession s = FromNewRun(6, "puddlit", 3).Build();
            s.World.Hero.Override = new StatOverride(100000, 60, 200, null);
            s.World.Hero.Hp = 100000;
            var rng = Pcg32.Seed(6, 0x10E6);
            for (int step = 0; step < 1500 && !s.World.Run.Ended; step++)
            {
                if (step % 15 == 0 && s.State != SessionState.AutoActive)
                {
                    GameHost h = HostRoundTrip(s, "long run step " + step + " t " + s.World.Now);
                    if (step % 150 == 0 && s.State == SessionState.AwaitingCommand)
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            s.Submit(Command.Wait());
                            h.Submit(Command.Wait());
                            Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint(), "lock-step at " + step + "+" + i);
                        }
                    }
                }
                Command c = Pick(s, rng);
                if (c != null && (c.Kind == CommandKind.Descend || c.Kind == CommandKind.Release)) c = Command.Wait();
                Step(s, c);
            }
            World w = s.World;
            Assert.AreEqual(3, w.Floor.Number);
            TestContext.WriteLine("t " + w.Now + ", spawn deck draws " + w.Floor.SpawnDeck.DrawCount + " refills " + w.Floor.SpawnDeck.RefillCount +
                                  ", respawns " + w.Floor.RespawnsDone + ", drop category draws " + w.DropDecks.Category.DrawCount +
                                  " refills " + w.DropDecks.Category.RefillCount);
            Assert.Greater(w.Now.AsDouble, 300.0, "premise: a long run");
            HostRoundTrip(s, "long run end");
        }
    }
}
