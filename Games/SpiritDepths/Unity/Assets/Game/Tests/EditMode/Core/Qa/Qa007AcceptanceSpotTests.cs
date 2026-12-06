using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 007: independent re-runs of selected F-004 / F-005 / F-006 acceptance criteria exactly as written in FEATURE_SPECS
    /// (numbers from the spec text, not from the developer's tests).
    /// </summary>
    public class Qa007AcceptanceSpotTests
    {
        private static GameSession F004(string wildSpecies, int wx, int wy, System.Action<PutSpec, PutSpec> tweak, params int[] rolls)
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Moves("spark_flick");
            PutSpec wild = b.Put(wildSpecies, 1, Side.Wild, wx, wy).Ai(WildAiState.Hunting);
            tweak?.Invoke(hero, wild);
            b.Roll(rolls);
            return b.Build();
        }

        [Test]
        public void F004_AC01_AC02_AC03_BasicAttackOnClodpup()
        {
            GameSession s = F004("clodpup", 2, 1, null, 96, 100);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(10, s.World.Creatures[1].Hp, "AC-01: damage 6, HP 10");

            s = F004("clodpup", 2, 1, null, 97);
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(16, s.World.Creatures[1].Hp, "AC-02: miss");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.IsFalse(Qa007.Of<AttackResolvedEvent>(r.Events)[0].Hit);

            s = F004("clodpup", 2, 1, null, 1, 110);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(16 - 7, s.World.Creatures[1].Hp, "AC-03: V110 → 7");
            s = F004("clodpup", 2, 1, null, 1, 90);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(16 - 6, s.World.Creatures[1].Hp, "AC-03: V90 → 6");
        }

        [Test]
        public void F004_AC04_AC05_AC10_SparkFlickEffectiveness()
        {
            GameSession s = F004("frostcap", 4, 1, null, 99, 100);
            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 1)));
            Assert.AreEqual(16, Qa007.Of<AttackResolvedEvent>(r.Events)[0].Damage, "AC-04");
            Assert.AreEqual(1, Qa007.Of<CreatureFaintedEvent>(r.Events).Count, "frostcap fainted");
            Assert.IsTrue(Qa007.Lines(r.Events).Exists(l => l.Contains("상성 유리!")));

            s = F004("diverbug", 4, 1, null, 90, 100);
            r = s.Submit(Command.UseMove(1, new Pos(4, 1)));
            Assert.AreEqual(6, Qa007.Of<AttackResolvedEvent>(r.Events)[0].Damage, "AC-05");
            Assert.AreEqual(5, s.World.Creatures[1].Hp);
            Assert.IsTrue(Qa007.Lines(r.Events).Exists(l => l.Contains("상성 불리…")));

            s = F004("frostcap", 4, 1, (h, w) => h.Knot("resonance_knot"), 99, 100);
            r = s.Submit(Command.UseMove(1, new Pos(4, 1)));
            Assert.AreEqual(19, Qa007.Of<AttackResolvedEvent>(r.Events)[0].Damage, "AC-10");
        }

        [Test]
        public void F004_AC06_AC07_AC09_AC11_Edges()
        {
            GameSession s = F004("clodpup", 2, 1, (h, w) => { h.Stats(20, 1, 4, 6); w.Stats(50, 1, 40, 6); }, 1, 90);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(49, s.World.Creatures[1].Hp, "AC-06: minimum 1");

            s = F004("clodpup", 2, 1, (h, w) => { h.Stats(null, null, null, 0); w.Stats(null, null, null, 40); }, 20, 100);
            Assert.IsTrue(Qa007.Of<AttackResolvedEvent>(s.Submit(Command.Move(Dir.E)).Events)[0].Hit, "AC-07: 20 hits");
            s = F004("clodpup", 2, 1, (h, w) => { h.Stats(null, null, null, 0); w.Stats(null, null, null, 40); }, 21);
            Assert.IsFalse(Qa007.Of<AttackResolvedEvent>(s.Submit(Command.Move(Dir.E)).Events)[0].Hit, "AC-07: 21 misses");
            s = F004("clodpup", 2, 1, (h, w) => { h.Stats(null, null, null, 30); w.Stats(null, null, null, 0); }, 100, 100);
            Assert.IsTrue(Qa007.Of<AttackResolvedEvent>(s.Submit(Command.Move(Dir.E)).Events)[0].Hit, "AC-07: 100 hits");

            // AC-09: the wild's basic attack on the hero: chance 84, Roll(84, 100) → damage 5, hero HP 24 → 19
            ScenarioBuilder b = Qa007.Builder(r => r.Brains["wild"] = new BumpBrain());
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Moves();
            b.Roll(84, 100);
            s = b.Build();
            s.Submit(Command.Wait());
            Assert.AreEqual(19, s.World.Hero.Hp, "AC-09");

            s = F004("clodpup", 2, 1, (h, w) => w.Status("guarded", 5), 96, 100);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(16 - 5, s.World.Creatures[1].Hp, "AC-11 guarded");
            s = F004("clodpup", 2, 1, (h, w) => h.Status("empowered", 5), 96, 100);
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(16 - 8, s.World.Creatures[1].Hp, "AC-11 empowered");
        }

        private sealed class BumpBrain : IAiBrain
        {
            public void TakeTurn(World w, Creature self)
            {
                if (Pos.Chebyshev(self.Pos, w.Hero.Pos) == 1) w.Rules.Combat.Bump(w, self, w.Hero);
                else SpiritDepths.Core.Rules.Movement.ActionClock.Wait(w, self);
            }
        }

        [Test]
        public void F005_AC11_WarmthStealHealsHalfOfTheHpActuallyLost()
        {
            foreach (int wildHp in new[] { 16, 5 })
            {
                ScenarioBuilder b = Qa007.Builder();
                b.Room(9, 9);
                b.Hero("frostbun", 1, 1, 1).Hp(10).Moves("warmth_steal");
                PutSpec w = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(wildHp);
                b.Roll(1, 100);
                GameSession s = b.Build();
                StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1)));
                Assert.AreEqual(16, Qa007.Of<AttackResolvedEvent>(r.Events)[0].Damage);
                Assert.IsNull(s.World.Get(w.Id));
                Assert.AreEqual(wildHp == 16 ? 18 : 12, s.World.Hero.Hp, "heal floor(lost × 50/100)");
            }
        }

        [Test]
        public void F005_AC12_AC16_CinderNipAndSnowLull()
        {
            foreach (int third in new[] { 30, 31 })
            {
                ScenarioBuilder b = Qa007.Builder();
                b.Room(9, 9);
                b.Hero("sparknut", 3, 1, 1).Moves("cinder_nip");
                PutSpec w = b.Put("clodpup", 1, Side.Wild, 2, 1);
                b.Roll(1, 100, third);
                GameSession s = b.Build();
                StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1)));
                Assert.AreEqual(14, Qa007.Of<AttackResolvedEvent>(r.Events)[0].Damage);
                Assert.AreEqual(third == 30, s.World.Get(w.Id).HasStatus("burn"));
            }
            ScenarioBuilder b2 = Qa007.Builder();
            b2.Room(9, 9);
            b2.Hero("frostcap", 2, 1, 1).Moves("snow_lull");
            PutSpec w2 = b2.Put("clodpup", 1, Side.Wild, 2, 1);
            b2.Roll(72, 100);
            GameSession s2 = b2.Build();
            StepResult r2 = s2.Submit(Command.UseMove(1));
            AttackResolvedEvent ar = Qa007.Of<AttackResolvedEvent>(r2.Events)[0];
            Assert.IsTrue(ar.Hit);
            Assert.AreEqual(0, ar.Damage);
            List<StatusAppliedEvent> applied = Qa007.Of<StatusAppliedEvent>(r2.Events);
            Assert.AreEqual("asleep", applied[0].StatusId);
            Assert.AreEqual(4, applied[0].Amount, "꾸벅잠 4");
            Assert.AreEqual(3, s2.World.Get(w2.Id).FindStatus("asleep").ActionsLeft, "the wild's own turn at 0 (after the hero) used one");
            Assert.AreEqual(16, s2.World.Get(w2.Id).Hp);
            Assert.AreEqual(0, s2.World.Progress.ForcedRemaining, "72 = hit, 100 = effect (no V)");
        }

        [Test]
        public void F005_AC06_AC17_BeamsOnAndOffAxis()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9);
            b.Hero("stormjelly", 9, 1, 5).Moves("bolt_line");
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 3, 5).Stats(99, null, null, null);
            PutSpec c = b.Put("clodpup", 1, Side.Wild, 5, 5).Stats(99, null, null, null);
            PutSpec d = b.Put("clodpup", 1, Side.Wild, 7, 5).Stats(99, null, null, null);
            PutSpec e = b.Put("clodpup", 1, Side.Wild, 8, 5).Stats(99, null, null, null);
            b.Roll(1, 100, 1, 100, 1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(3, 5)));
            var ids = new List<int>();
            foreach (AttackResolvedEvent x in Qa007.Of<AttackResolvedEvent>(r.Events)) ids.Add(x.TargetId);
            CollectionAssert.AreEqual(new[] { a.Id, c.Id, d.Id }, ids, "AC-06");
            Assert.AreEqual(99, s.World.Get(e.Id).Hp);

            b = Qa007.Builder();
            b.Room(9, 9);
            b.Hero("stormjelly", 9, 1, 1).Moves("bolt_line");
            PutSpec p = b.Put("clodpup", 1, Side.Wild, 3, 2).Stats(99, null, null, null);
            PutSpec q = b.Put("clodpup", 1, Side.Wild, 6, 3).Stats(99, null, null, null);
            PutSpec off = b.Put("clodpup", 1, Side.Wild, 6, 2).Stats(99, null, null, null);
            b.Roll(1, 100, 1, 100);
            s = b.Build();
            Assert.AreEqual(RejectReason.NoTarget, s.Submit(Command.UseMove(1, new Pos(8, 1))).Reject, "AC-17 distance 7");
            r = s.Submit(Command.UseMove(1, new Pos(4, 2)));
            ids.Clear();
            foreach (AttackResolvedEvent x in Qa007.Of<AttackResolvedEvent>(r.Events)) ids.Add(x.TargetId);
            CollectionAssert.AreEqual(new[] { p.Id, q.Id }, ids, "AC-17");
            Assert.AreEqual(99, s.World.Get(off.Id).Hp);
            var area = Qa007.Of<MoveUsedEvent>(r.Events)[0].Area;
            CollectionAssert.AreEqual(new[] { new Pos(2, 1), new Pos(3, 2), new Pos(4, 2), new Pos(5, 2), new Pos(6, 3), new Pos(7, 3) }, area);
        }

        [Test]
        public void F006_AC07_FractionalReapplyHpSequence()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec w = b.Put("frostbun", 1, Side.Ally, 3, 3); // ally: HP 25/25 (no wild scaling)
            b.ApplyAt(0, w, "burn", 3);
            b.ApplyAt(1.5, w, "burn", 3);
            GameSession s = b.Build();
            var hp = new List<string>();
            var all = new List<GameEvent>(s.LastResult.Events);
            while (s.World.Now < GameTime.FromTurns(7)) all.AddRange(s.Submit(Command.Wait()).Events);
            foreach (HpChangedEvent e in Qa007.Of<HpChangedEvent>(all)) if (e.Id == w.Id) hp.Add(e.Time + ":" + e.HpAfter);
            CollectionAssert.AreEqual(new[]
            {
                GameTime.FromTurns(1) + ":24", GameTime.FromDouble(2.5) + ":23", GameTime.FromDouble(3.5) + ":22", GameTime.FromDouble(4.5) + ":21",
            }, hp);
            Assert.IsFalse(s.World.Get(w.Id).HasStatus("burn"));
        }

        [Test]
        public void F006_AC12_HeroBurnDeathFirstTheAllyTickIsNotProcessed()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("puddlit", 1, 1, 1).Hp(1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1).Hp(1);
            b.ApplyAt(9, hero, "burn", 3);
            b.ApplyAt(9, ally, "burn", 3);
            GameSession s = b.Build();
            StepResult r = s.Testing.WaitUntil(11);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual(GameTime.FromTurns(10), s.World.Now);
            Assert.AreEqual(1, s.World.Get(ally.Id).Hp, "the ally's tick at 10 is not processed");
            CollectionAssert.AreEqual(new[] { "clodpup" }, s.World.Run.FinalAllySpeciesIds);
            Assert.AreEqual("그을음", s.World.Run.DeathCause);
            Assert.AreEqual(1, Qa007.Of<RunEndedEvent>(r.Events).Count);
        }
    }
}
