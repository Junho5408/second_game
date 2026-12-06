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
            GameSession s = Build("sparknut", 1, "spark_flick", out PutSpec near, out PutSpec far);
            s.Testing.Roll(1, 100);
            s.Submit(Command.UseMove(1, new Pos(3, 1))); // aimed at the far wild; the shot hits the near one
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId, "the aimed wild, not the one hit");
            s.Submit(Command.Wait());
            s.Testing.Roll(1, 100);
            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 1))); // the shot stops at (2,1), the aimed cell is empty
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(near.Id, BattleFixtures.Events<AttackResolvedEvent>(r.Events)[0].TargetId);
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId, "unchanged (neither cleared nor set to the creature hit)");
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
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(9, 9);
            b.Hero("hearthtail", 9, 1, 1).Moves("spark_flick", "ash_wave", "hearth_glow");
            PutSpec near = b.Put("clodpup", 1, Side.Wild, 2, 1).Stats(300, null, null, null); // survives three hits
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 3, 1).Stats(60, null, null, null);
            GameSession s = b.Build();
            s.Testing.Roll(1, 100);
            s.Submit(Command.UseMove(1, new Pos(3, 1)));
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId, "set first, so a wrong write to the near wild is visible");
            s.Testing.Roll(1, 100, 100);
            Assert.IsTrue(s.Submit(Command.UseMove(2, new Pos(2, 1))).Accepted); // burst aimed at the near wild
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId, "burst");
            s.Testing.Roll(1, 100);
            s.Submit(Command.Move(Dir.E)); // basic attack on the near wild
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId, "basic attack (Move)");
            Assert.IsTrue(s.Submit(Command.UseMove(3, new Pos(2, 1))).Accepted); // self move with a wild on the given cell
            Assert.AreEqual(far.Id, s.World.LastHeroTargetId, "self");
            Assert.IsNotNull(s.World.Get(near.Id));
        }

        [Test]
        public void AD27_AnAllyMoveDoesNotChangeIt()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(9, 9);
            b.Hero("puddlit", 5, 1, 1).Moves("splash_shot", "spring_mend");
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2).Next(50).Hp(5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 1).Stats(60, null, null, null);
            GameSession s = b.Build();
            s.Testing.Roll(1, 100);
            s.Submit(Command.UseMove(1, new Pos(3, 1)));
            Assert.AreEqual(wild.Id, s.World.LastHeroTargetId);
            Assert.IsTrue(s.Submit(Command.UseMove(2, new Pos(1, 2))).Accepted); // spring_mend (ally shape)
            Assert.Greater(s.World.Get(ally.Id).Hp, 5, "healed");
            Assert.AreEqual(wild.Id, s.World.LastHeroTargetId, "ally shape");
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
