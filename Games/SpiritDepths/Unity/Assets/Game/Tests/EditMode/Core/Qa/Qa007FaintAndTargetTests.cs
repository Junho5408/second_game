using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 007: multi-target faint ordering and the death cause through a session (R-008, R-010, R-027, AD-35), no effect
    /// rolls on fainted targets (R-008 ③), and World.LastHeroTargetId (AD-27).
    /// </summary>
    public class Qa007FaintAndTargetTests
    {
        /// <summary>Uses one move at the hero's cell (or untargeted) when valid, otherwise waits.</summary>
        private sealed class FixedMoveBrain : IAiBrain
        {
            private readonly string _move;
            private readonly bool _aimAtWild;

            internal FixedMoveBrain(string move, bool aimAtWild = false)
            {
                _move = move;
                _aimAtWild = aimAtWild;
            }

            public void TakeTurn(World w, Creature self)
            {
                Pos? aim = null;
                MoveDef m = w.Content.Move(_move);
                if (m.Shape == MoveShape.Melee || m.Shape == MoveShape.Bolt || m.Shape == MoveShape.Beam)
                {
                    foreach (Creature c in w.Creatures)
                    {
                        bool wanted = _aimAtWild ? c.Side == Side.Wild : c.Side == Side.Hero;
                        if (wanted) { aim = c.Pos; break; }
                    }
                }
                if (m.IsBump && aim.HasValue && Pos.Chebyshev(self.Pos, aim.Value) == 1) w.Rules.Combat.Bump(w, self, w.CreatureAt(aim.Value));
                else if (!m.IsBump && MoveUse.ValidateMove(w, self, _move, aim) == RejectReason.None) MoveUse.Execute(w, self, _move, aim);
                else ActionClock.Wait(w, self);
            }
        }

        private static List<int> FaintedIds(IReadOnlyList<GameEvent> events)
        {
            var ids = new List<int>();
            foreach (CreatureFaintedEvent e in Qa007.Of<CreatureFaintedEvent>(events)) ids.Add(e.Id);
            return ids;
        }

        // ------------------------------------------------------------------ faint ordering

        [Test]
        public void R008_BurstFaintsResolveAfterAllTargetsByDistanceThenCreation()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9);
            b.Hero("stormjelly", 12, 5, 5).Moves("crackle_ring");
            PutSpec w1 = b.Put("clodpup", 1, Side.Wild, 3, 3).Hp(1); // distance 2, created first
            PutSpec w2 = b.Put("clodpup", 1, Side.Wild, 6, 6).Hp(1); // distance 1
            PutSpec w3 = b.Put("clodpup", 1, Side.Wild, 4, 5).Hp(1); // distance 1, created later
            PutSpec w4 = b.Put("clodpup", 1, Side.Wild, 7, 4).Hp(1); // distance 2, created last
            b.Roll(1, 100, 1, 100, 1, 100, 1, 100, 42);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1));
            var hitOrder = new List<int>();
            foreach (AttackResolvedEvent e in Qa007.Of<AttackResolvedEvent>(r.Events)) hitOrder.Add(e.TargetId);
            CollectionAssert.AreEqual(new[] { w2.Id, w3.Id, w1.Id, w4.Id }, hitOrder, "roll order: distance → creation");
            CollectionAssert.AreEqual(new[] { w2.Id, w3.Id, w1.Id, w4.Id }, FaintedIds(r.Events), "faint order = target order");
            int lastAttack = -1, firstFaint = int.MaxValue;
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i].Kind == EventKind.AttackResolved) lastAttack = i;
                if (r.Events[i].Kind == EventKind.CreatureFainted && i < firstFaint) firstFaint = i;
            }
            Assert.Less(lastAttack, firstFaint, "faints after every target's ①–③");
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no dazed roll on fainted targets (the spare 42 stays)");
            Assert.AreEqual(0, s.World.PendingFaints.Count);
            Assert.AreEqual(1, s.World.Creatures.Count);
        }

        [Test]
        public void R008_MixedBurstRollsTheEffectOnlyForTheSurvivor()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(7, 7);
            b.Hero("wellfawn", 9, 3, 3).Moves("ripple_ring");
            PutSpec dies = b.Put("clodpup", 1, Side.Wild, 4, 3).Hp(1);
            PutSpec lives = b.Put("clodpup", 1, Side.Wild, 2, 3).Stats(99, null, null, null);
            b.Roll(1, 100, 1, 100, 30, 5); // dies: hit, V (no ③) · lives: hit, V, ③ 30 ≤ 30 → soaked · spare 5
            GameSession s = b.Build();
            s.Submit(Command.UseMove(1));
            Assert.IsNull(s.World.Get(dies.Id));
            Assert.IsTrue(s.World.Get(lives.Id).HasStatus("soaked"));
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void R008_AMissRollsNothingElseAndChance100StillRolls()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(7, 7);
            b.Hero("puddlit", 3, 1, 1).Moves("drench", "splash_shot");
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 1).Stats(99, null, null, null);
            b.Roll(100, 100, 100); // drench: 100 + 3×(6 − 4) → 100: roll 100 hits, V, ③ 100 ≤ 100
            GameSession s = b.Build();
            s.Submit(Command.UseMove(1, new Pos(3, 1)));
            Assert.IsTrue(s.World.Get(wild.Id).HasStatus("soaked"));
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining, "③ rolled even at 100%");

            ScenarioBuilder b2 = Qa007.Builder();
            b2.Room(7, 7);
            b2.Hero("sparknut", 3, 1, 1).Moves("cinder_nip");
            PutSpec w2 = b2.Put("frostbun", 9, Side.Wild, 2, 1).Stats(99, null, null, null); // AGI floor(4+0.5×8)=8, sparknut L3 AGI 7
            b2.Roll(93, 7); // chance 95 + 3×(7−8) = 92 → 93 misses; the 7 stays
            GameSession s2 = b2.Build();
            StepResult r = s2.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.IsFalse(Qa007.Of<AttackResolvedEvent>(r.Events)[0].Hit);
            Assert.AreEqual(99, s2.World.Get(w2.Id).Hp);
            Assert.AreEqual(1, s2.World.Progress.ForcedRemaining);
            Assert.AreEqual(GameTime.FromTurns(3), s2.World.Hero.CooldownReadyAt("cinder_nip"), "a miss starts the cooldown");
        }

        [Test]
        public void R008_ImmuneTargetStillConsumesTheEffectRoll()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(7, 7);
            b.Hero("puddlit", 3, 1, 1).Moves("drench");
            PutSpec wild = b.Put("diverbug", 3, Side.Wild, 3, 1).Stats(99, null, null, null); // water: immune to soaked
            b.Roll(1, 100, 1, 9);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(3, 1)));
            Assert.IsFalse(s.World.Get(wild.Id).HasStatus("soaked"));
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "the effect roll was used, the 9 stays");
            List<StatusResistedEvent> res = Qa007.Of<StatusResistedEvent>(r.Events);
            Assert.AreEqual(1, res.Count);
            Assert.AreEqual(ResistReason.Immune, res[0].Reason);
        }

        // ------------------------------------------------------------------ death through the session

        [Test]
        public void R027_HeroAndAllyFallingToOneBurstHeroFirstEndsTheRunOnce()
        {
            ScenarioBuilder b = Qa007.Builder(r => r.Brains["wild"] = new FixedMoveBrain("quake_stomp"));
            b.Room(7, 7);
            PutSpec hero = b.Hero("sparknut", 1, 3, 3).Hp(1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 5, 3).Hp(1).Next(30);
            b.Put("cairnhound", 9, Side.Wild, 4, 3).Moves("quake_stomp");
            b.Roll(1, 100, 1, 100); // equal distance 1: party order → hero first, then ally
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            List<RunEndedEvent> ended = Qa007.Of<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count);
            Assert.AreEqual(RunResult.Defeat, ended[0].Result);
            Assert.AreEqual("돌무지견 · 쿵쿵 발구름", ended[0].Cause);
            Assert.AreEqual("돌무지견 · 쿵쿵 발구름", s.World.Run.DeathCause);
            CollectionAssert.AreEqual(new[] { hero.Id }, FaintedIds(r.Events), "after the hero's faint ends the run, the rest is dropped");
            Assert.AreEqual(0, s.World.PendingFaints.Count);
            Assert.AreEqual(SessionState.RunEnded, s.State);
            Assert.AreEqual(RejectReason.RunEnded, s.Submit(Command.Wait()).Reject);
            Assert.AreEqual(0, Qa007.Of<RunEndedEvent>(s.Submit(Command.Wait()).Events).Count);
        }

        [Test]
        public void R027_AllyCloserFaintsFirstThenTheHeroEndsTheRun()
        {
            ScenarioBuilder b = Qa007.Builder(r => r.Brains["wild"] = new FixedMoveBrain("crackle_ring"));
            b.Room(7, 7);
            PutSpec hero = b.Hero("sparknut", 1, 1, 3).Hp(1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 2, 3).Hp(1).Next(30);
            b.Put("flickfinch", 11, Side.Wild, 3, 3).Moves("crackle_ring");
            b.Roll(1, 100, 1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            CollectionAssert.AreEqual(new[] { ally.Id, hero.Id }, FaintedIds(r.Events));
            List<RunEndedEvent> ended = Qa007.Of<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count);
            Assert.AreEqual("번쩍깃새 · 지지직 고리", ended[0].Cause);
            Assert.AreEqual(0, s.World.Allies.Count, "the ally left the party (R-010)");
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [TestCase("clodpup", "bump", "흙강아지 · 기본 공격")]
        [TestCase("frostbun", "warmth_steal", "서리토 · 온기 훔치기")]
        [TestCase("sparknut", "spark_flick", "불씨톨 · 불티 튕기기")]
        [TestCase("staticfluff", "static_tap", "찌릿솜 · 정전기 톡")]
        public void R027_DeathCauseNamesTheKillerAndMove(string species, string move, string cause)
        {
            ScenarioBuilder b = Qa007.Builder(r => r.Brains["wild"] = new FixedMoveBrain(move));
            b.Room(7, 7);
            b.Hero("puddlit", 1, 1, 1).Hp(1);
            b.Put(species, 5, Side.Wild, 2, 1).Moves(move == "bump" ? new string[0] : new[] { move });
            b.Roll(1, 100, 50);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            List<RunEndedEvent> ended = Qa007.Of<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count, move);
            Assert.AreEqual(cause, ended[0].Cause);
            Assert.AreEqual(cause, s.World.Run.DeathCause);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual(0, s.World.PendingFaints.Count);
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no ③ roll on the fainted hero (the 50 stays)");
            Assert.AreEqual(EventKind.RunEnded, LastRuleKind(r.Events));
        }

        [Test]
        public void R027_BurnDeathAtATimeEventStopsTheRestOfThatTime()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(7, 7);
            b.Hero("puddlit", 1, 1, 1).Hp(1).Status("burn", 3);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5).Hp(1).Status("burn", 3); // also due at 1, after the hero
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            List<RunEndedEvent> ended = Qa007.Of<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count);
            Assert.AreEqual("그을음", ended[0].Cause);
            Assert.IsNotNull(s.World.Get(wild.Id), "the wild's tick at the same time is not processed (R-002)");
            Assert.AreEqual(1, s.World.Get(wild.Id).Hp);
        }

        private static EventKind LastRuleKind(IReadOnlyList<GameEvent> events)
        {
            for (int i = events.Count - 1; i >= 0; i--)
                if (events[i].Kind != EventKind.LogLine) return events[i].Kind;
            return EventKind.LogLine;
        }

        // ------------------------------------------------------------------ AD-27 LastHeroTargetId

        private static GameSession TargetWorld(out PutSpec a, out PutSpec c, out PutSpec ally, System.Action<RuleSet> extra = null)
        {
            ScenarioBuilder b = Qa007.Builder(extra);
            b.Room(9, 9);
            b.Hero("hearthtail", 13, 1, 1).Moves("spark_flick", "bonfire_lance", "ash_wave").Stats(300, null, null, null);
            a = b.Put("flickfinch", 15, Side.Wild, 3, 1).Stats(300, null, null, null); // AGI 22: spark_flick 90 + 3×(15 − 22) = 69
            c = b.Put("clodpup", 1, Side.Wild, 1, 4).Stats(300, null, null, null);
            ally = b.Put("puddlit", 5, Side.Ally, 2, 2).Moves("splash_shot", "spring_mend");
            return b.Build();
        }

        [Test]
        public void AD27_SetByAimedBoltAndBeamHitOrMissAndKeptAfterTheTargetFaints()
        {
            GameSession s = TargetWorld(out PutSpec a, out PutSpec c, out _);
            Assert.IsNull(s.World.LastHeroTargetId);
            s.Testing.Roll(100); // miss (chance < 100)
            Assert.IsTrue(s.Submit(Command.UseMove(1, new Pos(3, 1))).Accepted);
            Assert.AreEqual(a.Id, s.World.LastHeroTargetId, "a miss still records the aimed wild");
            s.Testing.Roll(1, 100);
            Assert.IsTrue(s.Submit(Command.UseMove(2, new Pos(1, 4))).Accepted);
            Assert.AreEqual(c.Id, s.World.LastHeroTargetId);
            s.Testing.WaitUntil(9);
            s.Testing.SetHp(c.Id, 1); // (after the wait: a random 30% burn from the first lance must not kill it early)
            s.Testing.Roll(1, 100, 100);
            StepResult again = s.Submit(Command.UseMove(2, new Pos(1, 4)));
            Assert.IsTrue(again.Accepted, again.Reject + " at " + s.World.Now);
            Assert.IsNull(s.World.Get(c.Id), "fainted");
            Assert.AreEqual(c.Id, s.World.LastHeroTargetId, "never cleared");
        }

        [Test]
        public void AD27_UnchangedByBurstBumpEmptyAimRejectionsAndOthersMoves()
        {
            var allyBrain = new FixedMoveBrain("splash_shot", aimAtWild: true);
            var wildBrain = new FixedMoveBrain("spark_flick");
            GameSession s = TargetWorld(out PutSpec a, out PutSpec c, out PutSpec ally, r =>
            {
                r.Brains["ally"] = allyBrain;
                r.Brains["wild"] = wildBrain;
            });
            s.Testing.Roll(1, 100);
            s.Submit(Command.UseMove(1, new Pos(3, 1)));
            Assert.AreEqual(a.Id, s.World.LastHeroTargetId);
            int set = a.Id;

            s.Testing.Roll(1, 100);
            Assert.IsTrue(s.Submit(Command.UseMove(2, new Pos(1, 3))).Accepted, "beam aimed at the empty cell in front of c");
            Assert.AreEqual(set, s.World.LastHeroTargetId, "aimed cell without a wild → unchanged (c is hit but not aimed)");

            Assert.IsTrue(s.Submit(Command.UseMove(3)).Accepted, "burst (nobody within 1)");
            Assert.AreEqual(set, s.World.LastHeroTargetId);

            Assert.AreEqual(RejectReason.OnCooldown, s.Submit(Command.UseMove(2, new Pos(1, 4))).Reject);
            Assert.AreEqual(set, s.World.LastHeroTargetId, "a rejected command changes nothing");

            Assert.AreEqual(RejectReason.NoTarget, s.Submit(Command.UseMove(1, new Pos(2, 2))).Reject, "bolt at the ally");
            Assert.AreEqual(set, s.World.LastHeroTargetId);

            // the basic attack (Move into the wild) does not change it: move next to c first
            Assert.IsTrue(s.Submit(Command.Move(Dir.S)).Accepted);
            Assert.IsTrue(s.Submit(Command.Move(Dir.S)).Accepted);
            Assert.AreEqual(new Pos(1, 3), s.World.Hero.Pos);
            s.Testing.Roll(1, 100);
            StepResult bump = s.Submit(Command.Move(Dir.S));
            Assert.IsTrue(bump.Accepted);
            Assert.AreEqual(c.Id, Qa007.Of<AttackResolvedEvent>(bump.Events)[0].TargetId);
            Assert.AreEqual(set, s.World.LastHeroTargetId, "bump");

            // the ally's and the wilds' own aimed moves (they acted meanwhile) never write it
            StepResult waited = s.Testing.WaitUntil(30);
            int allyShots = 0, wildShots = 0;
            foreach (MoveUsedEvent e in Qa007.Of<MoveUsedEvent>(waited.Events))
            {
                if (e.UserId == ally.Id) allyShots++;
                else if (e.UserId != s.World.Hero.Id) wildShots++;
            }
            Assert.Greater(allyShots, 0, "the ally aimed bolts at wilds");
            Assert.Greater(wildShots, 0, "the wilds aimed bolts at the hero");
            Assert.AreEqual(set, s.World.LastHeroTargetId);
        }

        [Test]
        public void AD27_BurstSelfAndAllyMovesGivenAWildCellStillLeaveItUnchanged()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9);
            b.Hero("puddlit", 9, 2, 2).Moves("ripple_ring", "spring_mend", "drench").Stats(300, null, null, null);
            PutSpec near = b.Put("clodpup", 1, Side.Wild, 3, 2).Stats(300, null, null, null);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 2, 5).Stats(300, null, null, null);
            GameSession s = b.Build();
            s.Testing.Roll(1, 100, 100);
            Assert.IsTrue(s.Submit(Command.UseMove(3, new Pos(2, 5))).Accepted);
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId);
            s.Testing.Roll(1, 100, 100);
            StepResult burst = s.Submit(Command.UseMove(1, new Pos(3, 2))); // a burst handed the near wild's cell
            Assert.IsTrue(burst.Accepted);
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId, "burst: unchanged even with a wild cell as target");
            StepResult ally = s.Submit(Command.UseMove(2, new Pos(3, 2))); // ally move aimed at a wild: rejected or self — never sets
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId, "ally move: unchanged (" + ally.Accepted + "/" + ally.Reject + ")");
        }
    }
}
