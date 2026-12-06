using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>
    /// Review 008 round 1: boundaries and negatives of R-016 steps 2·3 and the R-018 wild pre-checks (T-4), the 따라와
    /// "adjacent to the ally" and 기다려 reach filters (T-6), and the beam hit count (T-7).
    /// </summary>
    public sealed class SupportStepBoundaryTests
    {
        private static string OnlyMoveBy(StepResult r, int id)
        {
            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, id);
            return used.Count == 1 ? used[0].MoveId : used.Count == 0 ? null : "many";
        }

        // ---- T-4: self buff distance (wild buffRange 3, R-018) ----

        [TestCase(3, true)]
        [TestCase(4, false)]
        public void F010_AC12_WildSelfBuffOnlyWithAPartyMemberSeenWithin3(int distance, bool buffs)
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 4, Side.Wild, 1 + distance, 1).Ai(WildAiState.Hunting).Moves("clay_shell");
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(buffs ? "clay_shell" : null, OnlyMoveBy(r, pup.Id));
            Assert.AreEqual(buffs ? new Pos(1 + distance, 1) : new Pos(distance, 1), AiFixtures.C(s, pup).Pos, "no buff → approaches");
        }

        // ---- T-4: ally self buff distance (R-016 step 3) ----

        [TestCase(3, true)]
        [TestCase(4, false)]
        public void F009_AC08_AllySelfBuffOnlyWithAVisibleWildWithin3(int distance, bool buffs)
        {
            var b = AiFixtures.Builder();
            b.Room(15, 9);
            b.Mode(PartyMode.Fight);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 4, Side.Ally, 2, 5).Moves("clay_shell");
            b.Put("clodpup", 1, Side.Wild, 2 + distance, 5).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(buffs ? "clay_shell" : null, OnlyMoveBy(r, ally.Id));
            Assert.AreEqual(buffs ? new Pos(2, 5) : new Pos(3, 5), AiFixtures.C(s, ally).Pos, "no buff → approaches (Fight)");
        }

        // ---- T-4: ally heal threshold (R-016 step 2, allyHealHpPct 40) ----

        [TestCase(8, "spring_mend")]  // 8/20 = 40%
        [TestCase(9, "splash_shot")]  // 9/20 = 45% → no heal; attacks the wild adjacent to it
        [TestCase(20, "splash_shot")] // full HP party: never a heal
        public void F009_AC07_AllyHealsOnlyAtOrBelow40Percent(int heroHp, string expected)
        {
            var b = AiFixtures.Builder();
            b.Room(15, 9);
            // Max HP 20 keeps the 40% / 45% boundary exact (sparknut Lv1 has 24 since SPIRITDEPTHS-043).
            b.Hero("sparknut", 1, 1, 5).Stats(20, null, null, null).Hp(heroHp);
            PutSpec ally = b.Put("puddlit", 5, Side.Ally, 4, 5);
            b.Put("clodpup", 1, Side.Wild, 5, 5).Next(100).Stats(50, null, null, null); // adjacent to the ally (따라와 candidate)
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(expected, OnlyMoveBy(r, ally.Id));
        }

        // ---- T-4: wild self heal (R-018 "회복 기술은 자신 hp% ≤ 40일 때 자신에게") ----

        [TestCase(12, "spring_mend", 21)] // 12/30 = 40% → +30% of 30
        [TestCase(13, "splash_shot", 13)] // 43% → attacks the hero
        public void R018_WildHealsItselfAtOrBelow40Percent(int hp, string expected, int hpAfter)
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1).Stats(50, null, 99, null);
            PutSpec wild = b.Put("puddlit", 5, Side.Wild, 4, 1).Ai(WildAiState.Hunting).Moves("splash_shot", "spring_mend").Hp(hp);
            GameSession s = b.Build();
            Assert.AreEqual(30, AiFixtures.C(s, wild).MaxHp);

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(expected, OnlyMoveBy(r, wild.Id));
            Assert.AreEqual(hpAfter, AiFixtures.C(s, wild).Hp);
        }

        // ---- T-6 ----

        [Test]
        public void F009_AC02_FollowTargetsAWildAdjacentToTheAllyEvenAtDistance5FromTheHero()
        {
            var b = AiFixtures.Builder();
            b.Room(15, 9);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 5, 5).Moves();
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 6, 5).Next(100).Stats(50, null, null, null); // hero distance 5
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, ally.Id);
            Assert.AreEqual(1, used.Count, "attacks instead of walking back to the hero (distance 4 > 2)");
            Assert.AreEqual("bump", used[0].MoveId);
            Assert.AreEqual(AiFixtures.C(s, wild).Pos, used[0].TargetCell);
        }

        [Test]
        public void F009_AC04_HoldTargetsOnlyReachableWilds_NotACloserUnreachableOne()
        {
            var b = AiFixtures.Builder();
            b.Room(15, 9);
            b.Mode(PartyMode.Hold);
            b.Wall((5, 4));
            b.Hero("sparknut", 1, 5, 1); // sees A over the wall
            PutSpec ally = b.Put("sparknut", 1, Side.Ally, 5, 5);
            b.Put("clodpup", 1, Side.Wild, 5, 3).Next(100);                                       // A: walking 2, line blocked by the wall
            PutSpec bw = b.Put("clodpup", 1, Side.Wild, 9, 5).Next(100).Stats(50, null, null, null); // B: walking 4, spark_flick range 4
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(5, 3)));

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, ally.Id);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual("spark_flick", used[0].MoveId);
            Assert.AreEqual(AiFixtures.C(s, bw).Pos, used[0].TargetCell);
        }

        // ---- C-2 (DECISIONS): a status-only move scores 800 whatever the number of hostiles it hits ----

        [TestCase(1)]
        [TestCase(3)]
        public void R018_Score_StatusOnlyBurstIs800WhateverTheHostilesHit(int hostiles)
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("frostcap", 2, Side.Ally, 4, 3).Next(100);
            PutSpec t = b.Put("clodpup", 1, Side.Wild, 3, 3).Next(100);
            if (hostiles >= 2) b.Put("clodpup", 1, Side.Wild, 5, 3).Next(100);
            if (hostiles >= 3) b.Put("clodpup", 1, Side.Wild, 4, 2).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            MoveDef lull = w.Content.Move("snow_lull");
            Assert.AreEqual(hostiles, MoveUseTargets(w, w.Get(u.Id), lull), "snow_lull (burst 1) hits that many hostiles");

            Assert.AreEqual(800, ActionScoring.ScoreX100(w, w.Get(u.Id), lull, w.Get(t.Id)));
        }

        private static int MoveUseTargets(World w, Creature user, MoveDef move) =>
            MoveUse.Targets(w, user, move, null).Count;

        // ---- T-7: beam × hostiles hit ----

        [Test]
        public void R018_Score_BeamTimesTheHostilesHit()
        {
            var b = AiFixtures.Builder();
            b.Room(12, 5);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec u = b.Put("stormjelly", 9, Side.Ally, 2, 3).Next(100).Moves("bolt_line");
            PutSpec t1 = b.Put("clodpup", 1, Side.Wild, 4, 3).Next(100);
            b.Put("clodpup", 1, Side.Wild, 6, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            // bolt_line (electric 11) on earth (67), STAB 125: 11 × 67 × 125 × 2 hit / 100 = 1842.5 → 1842
            Assert.AreEqual(1842, ActionScoring.ScoreX100(w, w.Get(u.Id), w.Content.Move("bolt_line"), w.Get(t1.Id)));
        }
    }
}
