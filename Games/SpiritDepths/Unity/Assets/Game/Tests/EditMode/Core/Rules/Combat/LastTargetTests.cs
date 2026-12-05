using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Combat
{
    /// <summary>AD-27 / IC-10a: World.LastHeroTargetId is written only by MoveUse.Execute for the hero's melee/bolt/beam aimed
    /// at a cell holding a wild (hit or miss); bursts, self/ally moves, the basic attack, an aimed cell without a wild and wild
    /// users leave it unchanged; it is never cleared.</summary>
    public class LastTargetTests
    {
        private static GameSession Build(string heroSpecies, int level, string move, out PutSpec near, out PutSpec far)
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(9, 9);
            b.Hero(heroSpecies, level, 1, 1).Moves(move);
            near = b.Put("clodpup", 1, Side.Wild, 2, 1).Stats(60, null, null, null);
            far = b.Put("clodpup", 1, Side.Wild, 3, 1).Stats(60, null, null, null);
            return b.Build();
        }

        [Test]
        public void AD27_ABoltAimedAtAWildSetsItEvenWhenItMisses()
        {
            GameSession s = Build("sparknut", 1, "spark_flick", out PutSpec near, out _);
            Assert.IsNull(s.World.LastHeroTargetId);
            s.Testing.Roll(100); // 90 + 3×(6−4) = 96 → miss
            StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.IsFalse(BattleFixtures.Events<AttackResolvedEvent>(r.Events)[0].Hit);
            Assert.AreEqual(near.Id, s.World.LastHeroTargetId);
        }

        [Test]
        public void AD27_ABoltHitSetsTheAimedWild()
        {
            GameSession s = Build("sparknut", 1, "spark_flick", out PutSpec near, out _);
            s.Testing.Roll(1, 100);
            s.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.AreEqual(near.Id, s.World.LastHeroTargetId);
        }

        [Test]
        public void AD27_AnAimedCellWithoutAWildLeavesItUnchanged()
        {
            GameSession s = Build("sparknut", 1, "spark_flick", out PutSpec near, out _);
            s.Testing.Roll(1, 100);
            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 1))); // the shot stops at (2,1), the aimed cell is empty
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(near.Id, BattleFixtures.Events<AttackResolvedEvent>(r.Events)[0].TargetId);
            Assert.IsNull(s.World.LastHeroTargetId);
        }

        [Test]
        public void AD27_BeamAndMeleeSetIt()
        {
            GameSession beam = Build("stormjelly", 9, "bolt_line", out _, out PutSpec far);
            beam.Testing.Roll(1, 100, 1, 100);
            beam.Submit(Command.UseMove(1, new Pos(3, 1)));
            Assert.AreEqual(far.Id, beam.World.LastHeroTargetId);

            GameSession melee = Build("sparknut", 3, "cinder_nip", out PutSpec near, out _);
            melee.Testing.Roll(1, 100, 100);
            melee.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.AreEqual(near.Id, melee.World.LastHeroTargetId);
        }

        [Test]
        public void AD27_BurstBasicAttackAndSelfMovesDoNotChangeIt()
        {
            GameSession s = Build("hearthtail", 9, "ash_wave", out PutSpec near, out _);
            s.Testing.Roll(1, 100, 100);
            s.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.IsNull(s.World.LastHeroTargetId, "burst");
            s.Testing.Roll(1, 100);
            s.Submit(Command.Move(Dir.E));
            Assert.IsNull(s.World.LastHeroTargetId, "basic attack (Move)");

            GameSession self = Build("sparknut", 5, "hearth_glow", out _, out _);
            self.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.IsNull(self.World.LastHeroTargetId, "self");
        }

        [Test]
        public void AD27_ItIsKeptAfterTheTargetFaintsAndAfterLaterNonAimingMoves()
        {
            ScenarioBuilder b = BattleFixtures.Builder(r => r.Brains["wild"] = new MoveAtHeroBrain("mud_toss"));
            b.Room(9, 9);
            b.Hero("sparknut", 1, 1, 1).Moves("spark_flick").Stats(60, null, null, null);
            PutSpec weak = b.Put("clodpup", 1, Side.Wild, 3, 1).Hp(1).Moves();
            PutSpec shooter = b.Put("clodpup", 1, Side.Wild, 5, 5).Moves("mud_toss");
            GameSession s = b.Build();
            s.Testing.Roll(1, 100, /* the wild's mud_toss at the hero: miss */ 100);
            StepResult r = s.Submit(Command.UseMove(1, new Pos(3, 1)));
            Assert.IsNull(s.World.Get(weak.Id), "fainted");
            bool shot = false;
            foreach (MoveUsedEvent m in BattleFixtures.Events<MoveUsedEvent>(r.Events)) shot |= m.UserId == shooter.Id;
            Assert.IsTrue(shot, "the wild used its bolt at the hero in the same step");
            Assert.AreEqual(weak.Id, s.World.LastHeroTargetId, "not cleared when the creature is gone, not written by a wild");
            s.Submit(Command.Wait());
            Assert.AreEqual(weak.Id, s.World.LastHeroTargetId, "a Wait does not touch it");
        }
    }
}
