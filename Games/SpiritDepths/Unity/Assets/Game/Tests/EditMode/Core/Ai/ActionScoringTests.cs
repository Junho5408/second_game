using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>R-018 scores (× 100) and candidate rules of <see cref="ActionScoring"/>.</summary>
    public sealed class ActionScoringTests
    {
        private static GameSession Duel(string user, int level, Side side, (int x, int y) userCell, string target, (int x, int y) targetCell,
            out PutSpec u, out PutSpec t, int w = 9, int h = 5)
        {
            var b = AiFixtures.Builder();
            b.Room(w, h);
            if (side == Side.Wild)
            {
                b.Hero("sparknut", 1, targetCell.x, targetCell.y);
                t = null;
                u = b.Put(user, level, Side.Wild, userCell.x, userCell.y).Next(100);
            }
            else
            {
                b.Hero("sparknut", 1, 1, h);
                u = b.Put(user, level, Side.Ally, userCell.x, userCell.y).Next(100);
                t = b.Put(target, 1, Side.Wild, targetCell.x, targetCell.y).Next(100);
            }
            return b.Build();
        }

        [TestCase("spark_flick", "frostcap", 1125, TestName = "R018_Score_SparkFlickOnIce_6x150x125")]
        [TestCase("spark_flick", "diverbug", 502, TestName = "R018_Score_SparkFlickOnWater_6x67x125_Floored")]
        [TestCase("bump", "frostcap", 400, TestName = "R018_Score_BasicAttack_4x100x100")]
        [TestCase("hearth_glow", "frostcap", 0, TestName = "R018_Score_SelfMoveIsZero")]
        public void R018_DamageScores(string moveId, string targetSpecies, int expected)
        {
            GameSession s = Duel("sparknut", 5, Side.Ally, (2, 2), targetSpecies, (3, 2), out PutSpec u, out PutSpec t);
            World w = s.World;
            Assert.AreEqual(expected, ActionScoring.ScoreX100(w, w.Get(u.Id), w.Content.Move(moveId), w.Get(t.Id)));
        }

        [Test]
        public void R018_Score_DrainTimesOnePointTwo()
        {
            // warmth_steal (ice, power 9, drain) by a frostcap (ice → STAB 125) on a clodpup (ice → earth 150):
            // 9 × 150 × 125 / 100 = 1687.5 → × 12 / 10 = 2025 (one floor at the end)
            GameSession s = Duel("frostcap", 5, Side.Ally, (2, 2), "clodpup", (3, 2), out PutSpec u, out PutSpec t);
            World w = s.World;
            Assert.AreEqual(2025, ActionScoring.ScoreX100(w, w.Get(u.Id), w.Content.Move("warmth_steal"), w.Get(t.Id)));
        }

        [Test]
        public void R018_Score_BurstTimesTheHostilesHit()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("wellfawn", 9, Side.Ally, 4, 3).Next(100).Moves("ripple_ring");
            PutSpec t1 = b.Put("sparknut", 1, Side.Wild, 3, 3).Next(100);
            b.Put("sparknut", 1, Side.Wild, 5, 3).Next(100);
            b.Put("sparknut", 1, Side.Wild, 7, 3).Next(100); // out of the radius 1
            GameSession s = b.Build();
            World w = s.World;
            // ripple_ring (water 9) on fire (150), STAB 125: 9 × 150 × 125 / 100 = 1687.5 → × 2 hit = 3375
            Assert.AreEqual(3375, ActionScoring.ScoreX100(w, w.Get(u.Id), w.Content.Move("ripple_ring"), w.Get(t1.Id)));
            ActionChoice c = ActionScoring.Choose(w, w.Get(u.Id), w.Get(t1.Id));
            Assert.IsTrue(c.HasAction);
            Assert.AreEqual("ripple_ring", c.MoveId);
            Assert.IsNull(c.TargetCell, "a burst has no aim cell");
        }

        [Test]
        public void R018_StatusOnlyMove_8WhenTheTargetLacksItAndIsNotImmune_Else0()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("frostcap", 2, Side.Ally, 4, 3).Next(100);
            PutSpec plain = b.Put("clodpup", 1, Side.Wild, 3, 3).Next(100);
            PutSpec asleep = b.Put("clodpup", 1, Side.Wild, 5, 3).Next(100).Status("asleep", 2);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 4, 5).Next(100); // asleep: boss-immune
            GameSession s = b.Build();
            World w = s.World;
            MoveDef lull = w.Content.Move("snow_lull");
            Assert.AreEqual(800, ActionScoring.ScoreX100(w, w.Get(u.Id), lull, w.Get(plain.Id)));
            Assert.AreEqual(0, ActionScoring.ScoreX100(w, w.Get(u.Id), lull, w.Get(asleep.Id)));
            Assert.AreEqual(0, ActionScoring.ScoreX100(w, w.Get(u.Id), lull, w.Get(boss.Id)));
        }

        [TestCase("zap_shot", "splash_shot", "zap_shot")]
        [TestCase("splash_shot", "zap_shot", "splash_shot")]
        public void R018_TieBetweenSlots_TheLowerSlotWins(string slot1, string slot2, string expected)
        {
            // electric 6 and water 6 on an ice frostcap (both 100), earth user (no STAB): 600 each
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("clodpup", 1, Side.Ally, 3, 3).Next(100).Moves(slot1, slot2);
            PutSpec t = b.Put("frostcap", 1, Side.Wild, 5, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual(600, ActionScoring.ScoreX100(w, w.Get(u.Id), w.Content.Move(slot1), w.Get(t.Id)));
            Assert.AreEqual(600, ActionScoring.ScoreX100(w, w.Get(u.Id), w.Content.Move(slot2), w.Get(t.Id)));

            Assert.AreEqual(expected, ActionScoring.Choose(w, w.Get(u.Id), w.Get(t.Id)).MoveId);
        }

        [Test]
        public void R018_TieBetweenASlotAndTheBasicAttack_TheSlotWins()
        {
            // sludge_snare (earth 4) by a fire user on an earth target: 4 × 100 × 100 / 100 = 400 = the basic attack
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("sparknut", 1, Side.Ally, 4, 3).Next(100).Moves("sludge_snare");
            PutSpec t = b.Put("clodpup", 1, Side.Wild, 5, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual(400, ActionScoring.ScoreX100(w, w.Get(u.Id), w.Content.Move("sludge_snare"), w.Get(t.Id)));

            ActionChoice c = ActionScoring.Choose(w, w.Get(u.Id), w.Get(t.Id));
            Assert.AreEqual("sludge_snare", c.MoveId);
            Assert.AreEqual(new Pos(5, 3), c.TargetCell);
        }

        [Test]
        public void R018_TheBasicAttackWhenItScoresHigher()
        {
            // sludge_snare (earth 4) by a fire user on an ice frostcap (67): 4 × 67 × 100 / 100 = 268 < the basic attack's 400
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("sparknut", 1, Side.Ally, 4, 3).Next(100).Moves("sludge_snare");
            PutSpec t = b.Put("frostcap", 1, Side.Wild, 5, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual(268, ActionScoring.ScoreX100(w, w.Get(u.Id), w.Content.Move("sludge_snare"), w.Get(t.Id)));

            ActionChoice c = ActionScoring.Choose(w, w.Get(u.Id), w.Get(t.Id));
            Assert.AreEqual("bump", c.MoveId);
            Assert.AreEqual(new Pos(5, 3), c.TargetCell);
        }

        [Test]
        public void R018_OnlyKnownReadyMovesThatHitTheTargetAreCandidates()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("sparknut", 1, Side.Ally, 2, 3).Next(100).Cooldown("spark_flick", 5);
            PutSpec t = b.Put("frostcap", 1, Side.Wild, 4, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            ActionChoice cooling = ActionScoring.Choose(w, w.Get(u.Id), w.Get(t.Id));
            Assert.IsFalse(cooling.HasAction, "spark_flick cooling down, the basic attack does not reach");
            Assert.IsNull(cooling.MoveId);
            Assert.IsFalse(ActionScoring.Choose(w, w.Get(u.Id), w.Hero).HasAction, "never a party member");
        }

        [Test]
        public void R018_ABoltBlockedByAnotherHostileDoesNotCountForTheTargetBehind()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("sparknut", 1, Side.Ally, 2, 3).Next(100);
            b.Put("clodpup", 1, Side.Wild, 3, 3).Next(100);
            PutSpec behind = b.Put("frostcap", 1, Side.Wild, 4, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            Assert.IsFalse(ActionScoring.Choose(w, w.Get(u.Id), w.Get(behind.Id)).HasAction,
                "the bolt stops at the first hostile — it cannot hit the frostcap");
        }

        [Test]
        public void R018_AWildBossChoosesOnlyFromItsOwnPhaseMoves()
        {
            // QA 007 O-3: MoveUse.ValidateMove does not check that the user knows a move; Choose only looks at the slots.
            GameSession s = Duel("moundmother", 1, Side.Wild, (3, 3), null, (2, 3), out PutSpec u, out _);
            World w = s.World;
            Creature boss = w.Get(u.Id);
            CollectionAssert.AreEqual(new[] { "mud_toss", "sludge_snare", "mound_quake" }, boss.MoveSlots);
            ActionChoice c = ActionScoring.Choose(w, boss, w.Hero);
            // mound_quake (earth 12, burst 2) on the fire hero: 12 × 100 × 125 / 100 = 1500 > mud_toss 750 > sludge_snare 500
            Assert.AreEqual("mound_quake", c.MoveId);
            Assert.IsNull(c.TargetCell);
        }
    }
}
