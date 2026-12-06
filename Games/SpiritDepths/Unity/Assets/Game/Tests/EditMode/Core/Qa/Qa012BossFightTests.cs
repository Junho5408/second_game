using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Qa.Qa012;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 012 boss fights on the real floor-5 / floor-10 maps (FromNewRun) through <see cref="GameHost"/>, played to the end
    /// with ordinary commands (no forced rolls except where a single hit is the point): phase 2 at the first HP ≤ 50 %, the
    /// moundmother's summons and cap, the defeat reward / stairs / experience and the next floor; the bellcrab's phase 2 and
    /// the victory through EndInVictory (AD-35: RunEnded once from the Session, the host deletes the save and records the
    /// win). Arrival on both boss floors saves (R-028). F-018 AC-01·02·04·07·09, F-015 AC-08, R-026, R-027, F-001 AC-07.
    /// </summary>
    public sealed class Qa012BossFightTests
    {
        // ------------------------------------------------------------------ arrival

        /// <summary>F-018 AC-01 (and its floor-10 twin): descending through the host onto a boss floor builds the bosses.json
        /// map, the boss asleep on 'B' acting at arrival + 1.0, no stairs down, no items, no other wilds, the two allies on
        /// (10,18)·(10,17) — and the host saves right after arrival (R-028 "일반·보스 모두"), a save that loads to the same
        /// fingerprint.</summary>
        [TestCase(5, "moundmother", 7)]
        [TestCase(10, "bellcrab", 8)]
        public void BossFloorArrival_ThroughTheHost_BuildsTheMapAndSaves(int floor, string species, int bossY)
        {
            GameSession s = FromNewRun(12, "frostbun", floor - 1).Build();
            World w = s.World;
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(s, store);
            Pos stairs = w.Floor.StairsDown.Value;
            w.Hero.Pos = stairs;
            var free = new List<Pos>();
            foreach (Dir d in Dirs.All)
            {
                Pos p = stairs.Step(d);
                if (Tiles.Passable(w.Floor.Grid[p]) && w.CreatureAt(p) == null) free.Add(p);
            }
            Creature a1 = w.AddCreature(new CreatureInit("clodpup", 3, Side.Ally, free[0], w.Now));
            Creature a2 = w.AddCreature(new CreatureInit("staticfluff", 3, Side.Ally, free[1], w.Now));
            int writes = store.RunWrites;

            StepResult r = h.Submit(Command.Descend());

            Assert.IsTrue(r.Accepted, r.Reject.ToString());
            FloorState f = w.Floor;
            Assert.AreEqual(floor, f.Number);
            Assert.AreEqual(FloorKind.Boss, f.Kind);
            BossDef def = Db.BossForFloor(floor);
            for (int y = 0; y < f.Grid.Height; y++)
            {
                for (int x = 0; x < f.Grid.Width; x++)
                {
                    char c = def.MapRows[y][x];
                    Tile expected = c == '<' ? Tile.StairsUp : c == 'w' ? Tile.Water : (c == '.' || c == 'B' || c == 'x') ? Tile.Floor : Tile.Wall;
                    Assert.AreEqual(expected, f.Grid[new Pos(x, y)], "(" + x + "," + y + ")");
                }
            }
            List<Creature> wilds = w.Creatures.Where(c => c.Side == Side.Wild).ToList();
            Assert.AreEqual(1, wilds.Count, "only the boss");
            Creature boss = wilds[0];
            Assert.AreEqual(species, boss.SpeciesId);
            Assert.IsTrue(boss.IsBoss);
            Assert.AreEqual(1, boss.BossPhase);
            Assert.AreEqual(new Pos(10, bossY), boss.Pos);
            Assert.AreEqual(WildAiState.Sleeping, boss.Ai);
            Assert.AreEqual(f.ArrivalTime + T(1), boss.NextTime);
            Assert.AreEqual(boss.MaxHp, boss.Hp);
            Assert.IsNull(f.StairsDown);
            Assert.IsEmpty(f.Piles);
            Assert.AreEqual(new Pos(10, 19), w.Hero.Pos);
            Assert.AreEqual(new Pos(10, 18), w.Get(a1.Id).Pos);
            Assert.AreEqual(new Pos(10, 17), w.Get(a2.Id).Pos);

            Assert.AreEqual(writes + 1, store.RunWrites, "saved on boss-floor arrival");
            Assert.AreEqual(SaveSlotStatus.Resumable, h.SaveStatus);
            LoadResult loaded = SaveCodec.Decode(store.ReadRun(), Db, DefaultRules);
            Assert.IsTrue(loaded.Ok, loaded.Message);
            Assert.AreEqual(s.Fingerprint(), WorldJson.Encode(loaded.World));
        }

        // ------------------------------------------------------------------ phase threshold

        /// <summary>R-026 / F-018 AC-02·07: the phase changes on the first HP ≤ 50 % of max (moundmother 180 → 90, bellcrab
        /// 360 → 180), not one point above. A 1-damage bump (hero ATK 1) from start HP.</summary>
        [TestCase("moundmother", 92, 91, false, 90)]
        [TestCase("moundmother", 91, 90, true, 90)]
        [TestCase("bellcrab", 182, 181, false, 100)]
        [TestCase("bellcrab", 181, 180, true, 100)]
        public void Phase2_AtTheSpecThresholdOnly(string species, int startHp, int afterHp, bool phase2, int variance)
        {
            ScenarioBuilder b = Builder().Room(15, 12);
            b.Hero("sparknut", 1, 10, 8).Stats(null, 1, null, null);
            PutSpec boss = b.Put(species, 1, Side.Wild, 10, 7).Hp(startHp).Hunting(10, 8).Next(100);
            b.Roll(1, variance); // ATK 1 vs DEF 13 / 20: 1 damage (R-007)
            GameSession s = b.Build();
            Creature c = s.World.Get(boss.Id);

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.AreEqual(afterHp, c.Hp, "premise: 1 damage");
            Assert.AreEqual(phase2 ? 2 : 1, c.BossPhase);
            Assert.AreEqual(phase2 ? 1 : 0, Of<BossPhaseChangedEvent>(r.Events).Count);
            Assert.AreEqual(phase2 && species == "bellcrab" ? "fire" : species == "bellcrab" ? "electric" : "earth", c.ElementId);
        }

        // ------------------------------------------------------------------ full fights

        /// <summary>
        /// The moundmother fought to the end on the real floor 5 through the host: phase 2 exactly once, at the first HP ≤ 90
        /// (the previous HP was above 90) with guarded 10 and the forced burrow_call; summons are clodpup Lv 5 on the boss's
        /// neighbours, never more than 4 alive; the defeat dispels every summon, stacks dew_sturdy / bond_ribbon / glow_fruit on
        /// the defeat cell (glow fruit on top), opens (10,4) and gives each living party member 40 exp. The stairs then lead to
        /// floor 6 and the host saves on arrival.
        /// </summary>
        [TestCase(2u, "sparknut")]
        [TestCase(7u, "puddlit")]
        public void Moundmother_FoughtToTheEnd_ThenFloor6(uint seed, string starter)
        {
            ScenarioBuilder b = FromNewRun(seed, starter, 5);
            PutSpec boss = b.FindFirst("moundmother").Hunting(10, 8);
            b.MoveHero(10, 8);
            PutSpec ally = b.Put("frostcap", 6, Side.Ally, 9, 9).Stats(300, 1, 60, null).Hp(300).Moves();
            GameSession s = b.Build();
            World w = s.World;
            w.Hero.Override = new StatOverride(900, 3, 60, null);
            w.Hero.Hp = 900;
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(s, store);
            Creature m = w.Get(boss.Id);
            int lastHp = m.Hp;
            int phaseChanges = 0, summonsSpawned = 0, maxAlive = 0, defeats = 0, step = 0;
            Pos defeatCell = m.Pos;
            StepResult last = null;
            var pcg = Pcg32.Seed(seed, 5);
            for (; step < 2000 && w.Get(boss.Id) != null; step++)
            {
                Assert.AreNotEqual(SessionState.AwaitingItemChoice, s.State);
                Command c = s.State == SessionState.AwaitingLearnChoice
                    ? Command.LearnChoice(w.Pending.CurrentLearn.MemberId, Command.LearnSkip)
                    : AttackOrApproach(w, m, pcg);
                defeatCell = m.Pos;
                last = h.Submit(c);
                Assert.IsFalse(w.Run.Ended, "the hero survives (step " + step + ")");
                foreach (GameEvent e in last.Events)
                {
                    if (e is HpChangedEvent hp && hp.Id == boss.Id)
                    {
                        bool crossed = lastHp * 100 > m.MaxHp * 50 && hp.HpAfter * 100 <= m.MaxHp * 50 && hp.HpAfter > 0;
                        if (crossed)
                        {
                            BossPhaseChangedEvent pc = Of<BossPhaseChangedEvent>(last.Events).SingleOrDefault();
                            Assert.IsNotNull(pc, "phase change in the step that first brought HP to " + hp.HpAfter);
                            Assert.AreEqual(2, pc.Phase);
                        }
                        lastHp = hp.HpAfter;
                    }
                    if (e is BossPhaseChangedEvent)
                    {
                        phaseChanges++;
                        Assert.IsTrue(m.Hp * 100 <= m.MaxHp * 50, "phase 2 at HP " + m.Hp);
                        Assert.AreEqual(10, m.FindStatus("guarded")?.Duration ?? -1, "guarded 10 on entry");
                        CollectionAssert.Contains(m.MoveSlots, "burrow_call");
                    }
                    if (e is CreatureSpawnedEvent sp && sp.Reason == SpawnReason.Summon)
                    {
                        summonsSpawned++;
                        Creature sc = w.Get(sp.Id);
                        Assert.AreEqual("clodpup", sc.SpeciesId);
                        Assert.AreEqual(5, sc.Level);
                        Assert.IsTrue(sc.IsSummon);
                        Assert.AreEqual(1, Pos.Chebyshev(sp.Cell, m.Pos), "a neighbour of the boss");
                    }
                    if (e is BossDefeatedEvent) defeats++;
                }
                maxAlive = System.Math.Max(maxAlive, Summons(w).Count);
            }
            TestContext.WriteLine("steps " + step + ", summons spawned " + summonsSpawned + ", max alive " + maxAlive);
            Assert.IsNull(w.Get(boss.Id), "the boss is defeated within the step budget");
            Assert.AreEqual(1, phaseChanges, "phase 2 exactly once");
            Assert.AreEqual(1, defeats);
            Assert.IsTrue(summonsSpawned >= 2, "burrow_call summoned (" + summonsSpawned + ")");
            Assert.IsTrue(maxAlive <= 4, "cap 4 (" + maxAlive + ")");
            Assert.AreEqual(0, Summons(w).Count, "summons dispelled");
            Assert.AreEqual(0, Of<ExpGainedEvent>(last.Events).Count(e => e.Id != w.Hero.Id && e.Id != ally.Id), "no summon exp");
            Assert.AreEqual(40, Of<ExpGainedEvent>(last.Events).Single(e => e.Id == w.Hero.Id).Amount);
            if (w.Get(ally.Id) != null) Assert.AreEqual(40, Of<ExpGainedEvent>(last.Events).Single(e => e.Id == ally.Id).Amount);
            ItemPile pile = w.Floor.PileAt(defeatCell);
            Assert.IsNotNull(pile, "reward on the defeat cell " + defeatCell);
            CollectionAssert.AreEqual(new[] { "dew_sturdy", "bond_ribbon", "glow_fruit" }, pile.Stacks.Select(t => t.ItemId).ToArray());
            Assert.AreEqual(Tile.StairsDown, w.Floor.Grid[new Pos(10, 4)]);
            Assert.AreEqual(new Pos(10, 4), w.Floor.StairsDown);
            Assert.IsFalse(w.Run.Ended);
            Assert.IsNull(RoundTripProblem(w), "the cleared boss floor saves");

            int writes = store.RunWrites;
            DescendNow(h);
            Assert.AreEqual(6, w.Floor.Number);
            Assert.AreEqual(FloorKind.Normal, w.Floor.Kind);
            Assert.AreEqual(writes + 1, store.RunWrites, "saved on floor-6 arrival");
            LoadResult r = new GameHost(Db, store, DefaultRules).ContinueRun();
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(6, r.World.Floor.Number);
            Assert.IsTrue(r.World.Run.MaxFloorReached >= 6, "max floor " + r.World.Run.MaxFloorReached);
        }

        /// <summary>
        /// The bellcrab fought to the end on the real floor 10 through the host: phase 2 once at the first HP ≤ 180 — element
        /// fire, statuses gone, ATK 43 (= floor(36 × 120 / 100), SPIRITDEPTHS-043) at the base level, moves [molten_rain, ash_wave, cinder_nip]; the kill ends the run in
        /// victory through EndInVictory (AD-35): one RunEnded after BossDefeated in that step, result Victory, no death cause,
        /// final allies = the party at that moment; the host deletes the save and records the win (F-001 AC-07, R-027);
        /// further commands are RunEnded.
        /// </summary>
        [TestCase(3u, "frostbun")]
        [TestCase(11u, "sparknut")]
        public void Bellcrab_FoughtToVictory_ThroughTheHost(uint seed, string starter)
        {
            ScenarioBuilder b = FromNewRun(seed, starter, 10);
            PutSpec boss = b.FindFirst("bellcrab").Hunting(10, 9).Status("slowed", 30);
            b.MoveHero(10, 9);
            b.Put("clodpup", 8, Side.Ally, 9, 11);
            GameSession s = b.Build();
            World w = s.World;
            w.Hero.Override = new StatOverride(2000, 40, 90, null);
            w.Hero.Hp = 2000;
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(s, store);
            h.SaveNow();
            Assert.IsTrue(store.HasRun);
            int winsBefore = h.Profile.WinsOf(starter);
            Creature crab = w.Get(boss.Id);
            Assert.AreEqual(36, StatCalculator.Get(w, crab, StatKind.Atk), "premise: phase-1 ATK");
            int lastHp = crab.Hp, phaseChanges = 0, step = 0;
            StepResult last = null;
            var pcg = Pcg32.Seed(seed, 10);
            for (; step < 3000 && !w.Run.Ended; step++)
            {
                Command c = s.State == SessionState.AwaitingLearnChoice
                    ? Command.LearnChoice(w.Pending.CurrentLearn.MemberId, Command.LearnSkip)
                    : AttackOrApproach(w, crab, pcg);
                last = h.Submit(c);
                foreach (GameEvent e in last.Events)
                {
                    if (e is HpChangedEvent hp && hp.Id == boss.Id)
                    {
                        if (lastHp > 180 && hp.HpAfter <= 180 && hp.HpAfter > 0)
                            Assert.AreEqual(1, Of<BossPhaseChangedEvent>(last.Events).Count, "phase change at HP " + hp.HpAfter);
                        lastHp = hp.HpAfter;
                    }
                    if (!(e is BossPhaseChangedEvent pc)) continue;
                    phaseChanges++;
                    Assert.AreEqual("fire", pc.ElementId);
                    Assert.AreEqual("fire", crab.ElementId);
                    Assert.IsEmpty(crab.Statuses, "statuses cleared (slowed 30 was on)");
                    Assert.AreEqual(43, StatCalculator.Get(w, crab, StatKind.Atk));
                    CollectionAssert.AreEqual(new[] { "molten_rain", "ash_wave", "cinder_nip" }, crab.MoveSlots.ToArray());
                }
            }
            TestContext.WriteLine("steps " + step);
            Assert.IsTrue(w.Run.Ended, "the run ends within the step budget");
            Assert.AreEqual(1, phaseChanges);
            Assert.AreEqual(RunResult.Victory, w.Run.Result);
            Assert.IsNull(w.Run.DeathCause);
            Assert.IsFalse(w.Run.EndPending, "the Session consumed the hand-over (AD-35)");
            Assert.IsNull(w.Get(boss.Id));
            Assert.AreEqual(1, Of<RunEndedEvent>(last.Events).Count, "RunEnded once");
            Assert.AreEqual(RunResult.Victory, Of<RunEndedEvent>(last.Events)[0].Result);
            List<GameEvent> ev = last.Events.ToList();
            Assert.Less(ev.FindIndex(e => e is BossDefeatedEvent), ev.FindIndex(e => e is RunEndedEvent));
            CollectionAssert.AreEqual(w.Allies.Select(a => a.SpeciesId).ToArray(), w.Run.FinalAllySpeciesIds.ToArray());
            Assert.AreEqual(SessionState.RunEnded, s.State);

            Assert.IsFalse(store.HasRun, "save deleted on victory");
            Assert.AreEqual(SaveSlotStatus.None, h.SaveStatus);
            Assert.AreEqual(winsBefore + 1, h.Profile.WinsOf(starter));
            RunRecord rec = h.Profile.Recent[0];
            Assert.AreEqual(RunResult.Victory, rec.Result);
            Assert.AreEqual(10, rec.Floor);
            Assert.IsNull(rec.Cause);
            Assert.AreEqual(seed, rec.Seed);
            CollectionAssert.AreEqual(w.Run.FinalAllySpeciesIds.ToArray(), rec.AllySpeciesIds.ToArray());
            Profile reread = new GameHost(Db, store, DefaultRules).Profile;
            Assert.AreEqual(1, reread.Wins);
            Assert.AreEqual(10, reread.BestFloor);
            Assert.AreEqual(RejectReason.RunEnded, h.Submit(Command.Wait()).Reject);
        }

        /// <summary>R-027: a bellcrab that dies to a burn tick (a time event, no attacker) still ends the run in victory, and
        /// the host records it.</summary>
        [Test]
        public void Bellcrab_DiesToABurnTick_IsVictory()
        {
            ScenarioBuilder b = Builder().Room(15, 12).Floor(10);
            b.Hero("sparknut", 1, 2, 2);
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 12, 9).Phase(2).Hp(1).Ai(WildAiState.Sleeping).Next(100).Status("burn", 3);
            GameSession s = b.Build();
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(s, store);
            h.SaveNow();

            StepResult r = h.Submit(Command.Wait());

            Assert.IsNull(s.World.Get(boss.Id), "burn tick killed it");
            Assert.AreEqual(RunResult.Victory, s.World.Run.Result);
            Assert.AreEqual(1, Of<RunEndedEvent>(r.Events).Count);
            Assert.IsFalse(store.HasRun);
            Assert.AreEqual(1, h.Profile.Wins);
        }

        /// <summary>R-027: a bellcrab killed by an ally's attack is a victory too.</summary>
        [Test]
        public void Bellcrab_KilledByAnAlly_IsVictory()
        {
            ScenarioBuilder b = Builder().Room(15, 12).Floor(10).Mode(PartyMode.Fight);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 10, Side.Ally, 10, 9).Stats(null, 200, null, null).Moves();
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 11, 9).Phase(2).Hp(1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(s, store);
            for (int i = 0; i < 20 && !s.World.Run.Ended; i++) h.Submit(Command.Wait());

            Assert.IsNull(s.World.Get(boss.Id));
            Assert.AreEqual(RunResult.Victory, s.World.Run.Result);
            CollectionAssert.AreEqual(new[] { "clodpup" }, s.World.Run.FinalAllySpeciesIds.ToArray());
            Assert.AreEqual(1, h.Profile.Wins);
            CollectionAssert.AreEqual(new[] { "clodpup" }, h.Profile.Recent[0].AllySpeciesIds.ToArray());
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Bump the boss when adjacent, else bump an adjacent summon now and then, else step toward the boss
        /// (sideways when blocked).</summary>
        private static Command AttackOrApproach(World w, Creature boss, Pcg32 rng)
        {
            Creature hero = w.Hero;
            if (Pos.Chebyshev(hero.Pos, boss.Pos) == 1 && Dirs.TryBetween(hero.Pos, boss.Pos, out Dir d)) return Command.Move(d);
            foreach (Creature c in w.Creatures)
            {
                if (c.IsSummon && Pos.Chebyshev(hero.Pos, c.Pos) == 1 && rng.NextBelow(2) == 0 && Dirs.TryBetween(hero.Pos, c.Pos, out Dir sd))
                    return Command.Move(sd);
            }
            Dir toward = Toward(hero.Pos, boss.Pos);
            Pos next = hero.Pos.Step(toward);
            if (Tiles.Passable(w.Floor.Grid[next]) && (w.CreatureAt(next) == null || w.CreatureAt(next).Side != Side.Wild)) return Command.Move(toward);
            return Command.Move(RandomDir(rng));
        }
    }
}
