using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 030: the acceptance criteria added by design pass SPIRITDEPTHS-029 that the current code can run (F-001 AC-12,
    /// F-002 AC-09, F-010 AC-19/20/21, F-012 AC-08, F-023 AC-11, the condition-1 part of F-023 AC-12). Each test builds the
    /// AC's ScenarioBuilder setup literally with the default rule set and asserts the AC's numbers and conditions.
    /// Not here (need P08 PickUp / P09 light and traps): F-023 AC-12 pickup parts, F-023 AC-13, F-017 AC-09.
    /// </summary>
    public sealed class Qa029AcceptanceTests
    {
        private static ScenarioBuilder B() => new ScenarioBuilder(TestContent.Db, RuleSetFactory.CreateDefault());

        private static List<T> Of<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            foreach (GameEvent e in events)
            {
                if (e is T t) list.Add(t);
            }
            return list;
        }

        private static List<Creature> WildsOf(World w)
        {
            var list = new List<Creature>();
            foreach (Creature c in w.Creatures)
            {
                if (c.Side == Side.Wild) list.Add(c);
            }
            return list;
        }

        // =====================================================================================
        // F-001 AC-12 — hero and ally reach HP 0 in one action (R-008, R-027), no revival lamp
        // =====================================================================================

        [Test]
        public void F001_AC12a_TieAtDistance1_HeroFaintsFirst_AllyStaysInPartyAtHp0_LastAllyIsPuddlit()
        {
            ScenarioBuilder b = B();
            b.Room(7, 7);
            b.Hero("sparknut", 1, 3, 3).Hp(1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 5, 3).Hp(1).Next(30);
            b.Put("cairnhound", 9, Side.Wild, 4, 3).Ai(WildAiState.Hunting).Moves("quake_stomp");
            b.Roll(1, 100, 1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<RunEndedEvent> ended = Of<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count, "one RunEnded");
            Assert.AreEqual(RunResult.Defeat, ended[0].Result);
            Assert.AreEqual("돌무지견 · 쿵쿵 발구름", ended[0].Cause);
            Assert.AreEqual("돌무지견 · 쿵쿵 발구름", s.World.Run.DeathCause);
            Assert.AreEqual(SessionState.RunEnded, s.State);

            List<CreatureFaintedEvent> fainted = Of<CreatureFaintedEvent>(r.Events);
            Assert.AreEqual(1, fainted.Count, "faint processing only for the hero");
            Assert.AreEqual(Side.Hero, fainted[0].Side);

            Assert.AreEqual(1, s.World.Allies.Count, "the ally stays in the party");
            Assert.AreEqual(ally.Id, s.World.Allies[0].Id);
            Assert.AreEqual(0, s.World.Allies[0].Hp, "the ally stays at HP 0");
            CollectionAssert.AreEqual(new[] { "puddlit" }, s.World.Run.FinalAllySpeciesIds, "last ally = 퐁당이");
        }

        [Test]
        public void F001_AC12b_CloserAllyFaintsFirstAndLeaves_ThenHeroFaints_Defeat_NoLastAlly()
        {
            ScenarioBuilder b = B();
            b.Room(7, 7);
            b.Hero("sparknut", 1, 1, 3).Hp(1);
            b.Put("puddlit", 1, Side.Ally, 2, 3).Hp(1).Next(30);
            b.Put("flickfinch", 11, Side.Wild, 3, 3).Ai(WildAiState.Hunting).Moves("crackle_ring");
            b.Roll(1, 100, 1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<RunEndedEvent> ended = Of<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count, "one RunEnded");
            Assert.AreEqual(RunResult.Defeat, ended[0].Result);
            Assert.AreEqual(SessionState.RunEnded, s.State);

            List<CreatureFaintedEvent> fainted = Of<CreatureFaintedEvent>(r.Events);
            Assert.AreEqual(2, fainted.Count, "ally then hero");
            Assert.AreEqual(Side.Ally, fainted[0].Side, "the closer ally faints first");
            Assert.AreEqual(Side.Hero, fainted[1].Side, "then the hero");

            Assert.AreEqual(0, s.World.Allies.Count, "allies 0");
            Assert.AreEqual(0, s.World.Run.FinalAllySpeciesIds.Count, "last ally = 없음");
        }

        // =====================================================================================
        // F-002 AC-09 — the cost multiplier applies after the action is processed (R-002)
        // =====================================================================================

        [Test]
        public void F002_AC09_QuickCurrentHalvesItsOwnCost_HasteEndsWithTheTime5Tick()
        {
            ScenarioBuilder b = B();
            b.Room(5, 5);
            b.Hero("staticfluff", 6, 1, 1).Moves("quick_current");
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseMove(1, null));
            Assert.IsTrue(r.Accepted);
            Assert.IsTrue(s.World.Hero.HasStatus("hasted"), "hero hasted");
            Assert.AreEqual(GameTime.FromDouble(0.5), s.World.Now, "next command at 0.5 (×0.5 from this action)");

            for (int i = 0; i < 9; i++) s.Submit(Command.Wait());
            Assert.AreEqual(GameTime.FromDouble(5.0), s.World.Now, "9 Waits → 5.0");
            Assert.IsFalse(s.World.Hero.HasStatus("hasted"), "haste ended with the time-5 tick");

            s.Submit(Command.Wait());
            Assert.AreEqual(GameTime.FromDouble(6.0), s.World.Now, "no haste at 5.0 → next Wait 6.0");
        }

        // =====================================================================================
        // F-010 AC-19 — 살핌 센 수 and unseen damage (R-017)
        // =====================================================================================

        [Test]
        public void F010_AC19a_BurnTicksHuntThenInvestigateAgain_CountKeepsGrowing_WandersOnTheTime4Turn()
        {
            ScenarioBuilder b = B();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec p = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Investigating(16, 1).Status("burn", 3);
            GameSession s = b.Build();
            Creature c = s.World.Get(p.Id);
            var home = new Pos(16, 1);

            // after the k-th hero Wait: the wild has taken turns 0..k-1 and the tick at time k ran.
            s.Submit(Command.Wait());
            Assert.AreEqual(1, c.InvestigateWaits, "t0: arrival wait, count 1");
            Assert.AreEqual(15, c.Hp, "t1 tick");

            Assert.AreEqual(WildAiState.Hunting, c.Ai, "t1 tick: hunting at once");
            Assert.AreEqual(home, c.LastSeen, "t1 tick: last seen = own cell");

            // turns 1, 2, 3: start hunting (last seen = own cell = goal) → investigating in the same turn (goal and count
            // kept) → arrival wait. The tick of the next time (2, 3) then makes it hunt again; no tick at 4 (burn 3 over).
            int[] hp = { 14, 13, 13 };
            for (int k = 2; k <= 4; k++)
            {
                s.Submit(Command.Wait());
                string at = "t" + (k - 1);
                Assert.AreEqual(k, c.InvestigateWaits, at + ": count");
                Assert.AreEqual(home, c.AiGoal, at + ": goal kept (= own cell)");
                Assert.AreEqual(home, c.Pos, at + ": position");
                Assert.AreEqual(hp[k - 2], c.Hp, at + ": hp");
                if (k < 4)
                {
                    Assert.AreEqual(WildAiState.Hunting, c.Ai, "tick at " + k + ": hunting again");
                    Assert.AreEqual(home, c.LastSeen, "tick at " + k + ": last seen = own cell");
                }
                else
                {
                    Assert.AreEqual(WildAiState.Investigating, c.Ai, at + ": investigating (no tick at 4)");
                }
            }

            s.Submit(Command.Wait());
            Assert.AreEqual(WildAiState.Wandering, c.Ai, "t4: count 4 >= 3 → wandering");
            Assert.AreNotEqual(home, c.Pos, "t4: one step in the same turn");
        }

        [Test]
        public void F010_AC19a_Control_WithoutBurn_WandersOnTheTime3Turn()
        {
            ScenarioBuilder b = B();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec p = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Investigating(16, 1);
            GameSession s = b.Build();
            Creature c = s.World.Get(p.Id);

            s.Testing.Repeat(Command.Wait(), 3); // turns 0, 1, 2
            Assert.AreEqual(3, c.InvestigateWaits);
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(new Pos(16, 1), c.Pos);

            s.Submit(Command.Wait()); // turn 3
            Assert.AreEqual(WildAiState.Wandering, c.Ai, "no burn → wandering on the time-3 turn");
            Assert.AreNotEqual(new Pos(16, 1), c.Pos);
        }

        [Test]
        public void F010_AC19b_TickWhileWalking_LastSeenBecomesNewGoal_CountRestartsAt0ThenArrivalWait1()
        {
            ScenarioBuilder b = B();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec p = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Investigating(12, 1).Status("burn", 3);
            GameSession s = b.Build();
            Creature c = s.World.Get(p.Id);

            s.Submit(Command.Wait());
            Assert.AreEqual(new Pos(15, 1), c.Pos, "t0: moves to (15,1)");
            Assert.AreEqual(0, c.InvestigateWaits, "t0: count 0");

            Assert.AreEqual(WildAiState.Hunting, c.Ai, "t1 tick: hunting at once");
            Assert.AreEqual(new Pos(15, 1), c.LastSeen, "t1 tick: last seen = own cell (15,1) != goal (12,1)");

            s.Submit(Command.Wait()); // turn 1 (then the time-2 tick makes it hunt again: goal and count stay)
            Assert.AreEqual(new Pos(15, 1), c.AiGoal, "t1: goal = last seen (15,1)");
            Assert.AreEqual(new Pos(15, 1), c.Pos, "t1: arrival wait");
            Assert.AreEqual(1, c.InvestigateWaits, "t1: count 1");
        }

        // =====================================================================================
        // F-010 AC-20 — no AI decision on asleep / dazed turns (R-009)
        // =====================================================================================

        [Test]
        public void F010_AC20a_AsleepTurnsSkipTheWakeRoll_RollUsedOnTheTime2Turn()
        {
            ScenarioBuilder b = B();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec p = b.Put("clodpup", 1, Side.Wild, 5, 1).Moves().Ai(WildAiState.Sleeping).Status("asleep", 2);
            b.Roll(1);
            GameSession s = b.Build();
            Creature c = s.World.Get(p.Id);

            s.Submit(Command.Wait());
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "t0: no wake roll");
            Assert.AreEqual(WildAiState.Sleeping, c.Ai, "t0");
            Assert.AreEqual(new Pos(5, 1), c.Pos, "t0");

            s.Submit(Command.Wait());
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "t1: no wake roll");
            Assert.AreEqual(WildAiState.Sleeping, c.Ai, "t1");
            Assert.AreEqual(new Pos(5, 1), c.Pos, "t1");

            s.Submit(Command.Wait());
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining, "t2: wake roll 1 used");
            Assert.AreEqual(WildAiState.Hunting, c.Ai, "t2: hunting");
        }

        [Test]
        public void F010_AC20b_DazedTurnWaitsWithoutRoll_AttacksOnTheTime1Turn()
        {
            ScenarioBuilder b = B();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec p = b.Put("clodpup", 1, Side.Wild, 2, 1).Moves().Ai(WildAiState.Hunting).Status("dazed", 1);
            b.Roll(1, 100);
            GameSession s = b.Build();
            Creature c = s.World.Get(p.Id);
            int hp0 = s.World.Hero.Hp;

            s.Submit(Command.Wait());
            Assert.AreEqual(2, s.World.Progress.ForcedRemaining, "t0: no attack roll");
            Assert.AreEqual(hp0, s.World.Hero.Hp, "t0: no attack");
            Assert.IsFalse(c.HasStatus("dazed"), "t0: dazed gone");
            Assert.AreEqual(GameTime.FromDouble(1.0), c.NextTime, "t0: next 1.0");

            s.Submit(Command.Wait());
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining, "t1: Roll(1, 100) used");
            Assert.Less(s.World.Hero.Hp, hp0, "t1: basic attack hits");
        }

        [Test]
        public void F010_AC20c_DazedWanderingWildIgnoresTheVisibleHero_HuntsAndStepsOnTheTime1Turn()
        {
            ScenarioBuilder b = B();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec p = b.Put("clodpup", 1, Side.Wild, 6, 1).Moves().Ai(WildAiState.Wandering).Status("dazed", 1);
            GameSession s = b.Build();
            Creature c = s.World.Get(p.Id);

            s.Submit(Command.Wait());
            Assert.AreEqual(new Pos(6, 1), c.Pos, "t0: waits");
            Assert.AreEqual(WildAiState.Wandering, c.Ai, "t0: still wandering");

            s.Submit(Command.Wait());
            Assert.AreEqual(WildAiState.Hunting, c.Ai, "t1: hunting");
            Assert.AreEqual(new Pos(5, 1), c.Pos, "t1: steps to (5,1) in the same turn");
        }

        // =====================================================================================
        // F-010 AC-21 — status-only move score (R-018)
        // =====================================================================================

        [Test]
        public void F010_AC21_SnowLullScoresEightX100_With1Or3AdjacentHostiles_And0IfHeroAlreadyAsleep()
        {
            // 3 adjacent hostiles: hero + 2 allies
            ScenarioBuilder b3 = B();
            b3.Room(9, 9);
            b3.Hero("sparknut", 1, 4, 4);
            b3.Put("puddlit", 1, Side.Ally, 4, 5).Next(30);
            b3.Put("puddlit", 1, Side.Ally, 5, 5).Next(30);
            PutSpec f3 = b3.Put("frostcap", 2, Side.Wild, 5, 4).Moves("snow_lull").Next(30);
            World w3 = b3.BuildWithoutStart().World; // score the set-up state (no time runs)
            Assert.AreEqual(800, ActionScoring.ScoreX100(w3, w3.Get(f3.Id), w3.Content.Move("snow_lull"), w3.Hero), "3 adjacent");

            // 1 adjacent hostile: hero only
            ScenarioBuilder b1 = B();
            b1.Room(9, 9);
            b1.Hero("sparknut", 1, 4, 4);
            PutSpec f1 = b1.Put("frostcap", 2, Side.Wild, 5, 4).Moves("snow_lull").Next(30);
            World w1 = b1.BuildWithoutStart().World;
            Assert.AreEqual(800, ActionScoring.ScoreX100(w1, w1.Get(f1.Id), w1.Content.Move("snow_lull"), w1.Hero), "1 adjacent");

            // hero already asleep → 0 (AC-15)
            ScenarioBuilder b0 = B();
            b0.Room(9, 9);
            b0.Hero("sparknut", 1, 4, 4).Status("asleep", 3);
            PutSpec f0 = b0.Put("frostcap", 2, Side.Wild, 5, 4).Moves("snow_lull").Next(30);
            World w0 = b0.BuildWithoutStart().World; // Build() would run the asleep hero's forced waits
            Assert.IsTrue(w0.Hero.HasStatus("asleep"), "precondition: hero asleep");
            Assert.AreEqual(0, ActionScoring.ScoreX100(w0, w0.Get(f0.Id), w0.Content.Move("snow_lull"), w0.Hero), "hero asleep");
        }

        // =====================================================================================
        // F-012 AC-08 — an unreachable cell is a respawn candidate (R-021)
        // =====================================================================================

        [Test]
        public void F012_AC08_RespawnAtTime60BehindTheWall_CountsAsLivingWild()
        {
            for (uint seed = 1; seed <= 10; seed++)
            {
                ScenarioBuilder b = B().Room(20, 3).Spawning(1, 0).Wall((3, 1), (3, 2), (3, 3)).Seed(seed);
                b.Hero("sparknut", 1, 1, 2);
                GameSession s = b.Build();

                StepResult r = s.Testing.WaitUntil(61);
                List<CreatureSpawnedEvent> spawned = Of<CreatureSpawnedEvent>(r.Events);
                Assert.AreEqual(1, spawned.Count, "seed " + seed + ": one spawn by time 61");
                Assert.AreEqual(GameTime.FromDouble(60), spawned[0].Time, "seed " + seed + ": at time 60");
                Assert.AreEqual(Side.Wild, spawned[0].Side, "seed " + seed);
                Assert.Greater(spawned[0].Cell.X, 3, "seed " + seed + ": x >= 4 (behind the wall)");
                List<Creature> wilds = WildsOf(s.World);
                Assert.AreEqual(1, wilds.Count, "seed " + seed);
                Assert.AreEqual(spawned[0].Id, wilds[0].Id, "seed " + seed);
                Assert.AreEqual(WildAiState.Wandering, wilds[0].Ai, "seed " + seed + ": spawned wandering");

                // the spawned (unreachable) wild counts as living: no spawn at 120
                StepResult r2 = s.Testing.WaitUntil(121);
                Assert.AreEqual(0, Of<CreatureSpawnedEvent>(r2.Events).Count, "seed " + seed + ": living 1 = initial 1 → no spawn at 120");
            }
        }

        // =====================================================================================
        // F-023 AC-11 — the run ends during Travel
        // =====================================================================================

        [Test]
        public void F023_AC11_RunEndsOnTheFirstTravelStep_OneRunEnded_NoAutoStopped_ThenTravelRejected()
        {
            ScenarioBuilder b = B();
            b.RoomKnown(15, 3);
            b.Hero("puddlit", 1, 1, 2).Hp(1).Status("burn", 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Travel(new Pos(15, 2)));
            Assert.AreNotEqual(SessionState.AutoActive, s.State, "the run ends on the first step (no further Continue)");

            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "first step to (2,2)");
            Assert.AreEqual(0, s.World.Hero.Hp, "time-1 burn tick → HP 0");
            List<RunEndedEvent> ended = Of<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count, "one RunEnded");
            Assert.AreEqual(RunResult.Defeat, ended[0].Result);
            Assert.AreEqual(0, Of<AutoStoppedEvent>(r.Events).Count, "no AutoStopped");
            Assert.IsNull(r.AutoStop);
            Assert.AreEqual(SessionState.RunEnded, s.State);

            StepResult again = s.Submit(Command.Travel(new Pos(15, 2)));
            Assert.IsFalse(again.Accepted);
            Assert.AreEqual(RejectReason.RunEnded, again.Reject);
        }

        // =====================================================================================
        // F-023 AC-12 (condition-1 part) — another stop condition on the arrival step: no pickup
        // =====================================================================================

        [Test]
        public void F023_AC12_Condition1OnTheArrivalStep_StopsAsNewWildSeen_NoPickup_Time4()
        {
            ScenarioBuilder b = B();
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Item(5, 2, "dew_heal");
            b.Put("frostcap", 1, Side.Wild, 13, 2).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            var events = new List<GameEvent>(s.Submit(Command.Travel(new Pos(5, 2))).Events);
            if (s.State == SessionState.AutoActive) events.AddRange(s.RunAuto().Events);

            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "4 steps to (5,2)");
            Assert.AreEqual(GameTime.FromDouble(4), s.World.Now, "time 4");
            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count, "one AutoStopped");
            Assert.AreEqual(AutoStopReason.NewWildSeen, stops[0].Reason, "condition 1");
            Assert.AreEqual(AutoStopReason.NewWildSeen, s.LastResult.AutoStop);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);

            ItemPile pile = s.World.Floor.PileAt(new Pos(5, 2));
            Assert.IsNotNull(pile, "healing dew still on the floor");
            Assert.AreEqual("dew_heal", pile.Top.ItemId);
            Assert.AreEqual(1, pile.Top.Count);
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"), "bag unchanged");
            Assert.AreEqual(Bag.Slots, s.World.Bag.FreeSlots, "bag unchanged (empty)");
        }
    }
}
