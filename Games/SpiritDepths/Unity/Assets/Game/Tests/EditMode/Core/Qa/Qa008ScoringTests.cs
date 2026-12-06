using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 008: R-018 scoring edges (one floor at the end, status-only 800 vs damage, immunity → 0, cooldown and range limits,
    /// zero-score shapes, burst counting hostiles only, same-side targets) and "brains use only the moves they know"
    /// (QA 007 O-3). Expected values are computed by hand from R-018 / CONTENT, not from the code.
    /// </summary>
    public sealed class Qa008ScoringTests
    {
        /// <summary>warmth_steal (ice melee 9, drain) by an ice user (S 125) on a fire target (E 67): 9 × 67 × 125 = 75375;
        /// × 1.2 / 100 = 904.5 → 904 (one floor at the end, AD-15). Flooring first would give floor(753.75) × 1.2 = 903.6 → 903.</summary>
        [Test]
        public void R018_DrainScoreIsFlooredOnceAtTheEnd()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec user = b.Put("frostbun", 5, Side.Wild, 2, 1).Moves("warmth_steal").Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual(67, w.Content.Elements.Multiplier("ice", "fire"), "premise");

            int score = ActionScoring.ScoreX100(w, Qa008.C(s, user), w.Content.Move("warmth_steal"), w.Hero);

            Assert.AreEqual(904, score);
        }

        /// <summary>frostcap Lv2 next to a fire hero: snow_lull (status only) 800 &gt; frost_flick 7 × 67 × 125 / 100 = 586 &gt;
        /// basic attack 4 × 100 × 100 / 100 = 400. Asleep hero → snow_lull 0 → frost_flick. frost_flick cooling down → basic attack.</summary>
        [Test]
        public void R018_StatusOnlyBeatsAWeakDamageMove_ThenTheDamageMove_ThenTheBasicAttack()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec user = b.Put("frostcap", 2, Side.Wild, 2, 1).Moves("frost_flick", "snow_lull").Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, user);
            Assert.AreEqual(586, ActionScoring.ScoreX100(w, c, w.Content.Move("frost_flick"), w.Hero));
            Assert.AreEqual(800, ActionScoring.ScoreX100(w, c, w.Content.Move("snow_lull"), w.Hero));
            Assert.AreEqual(400, ActionScoring.ScoreX100(w, c, w.Content.Move("bump"), w.Hero));

            Assert.AreEqual("snow_lull", ActionScoring.Choose(w, c, w.Hero).MoveId);
            Assert.IsNull(ActionScoring.Choose(w, c, w.Hero).TargetCell, "burst: no aim cell");

            new PutSpec(w.Hero.Id, w).Status("asleep", 2);
            Assert.AreEqual(0, ActionScoring.ScoreX100(w, c, w.Content.Move("snow_lull"), w.Hero));
            ActionChoice ch = ActionScoring.Choose(w, c, w.Hero);
            Assert.AreEqual("frost_flick", ch.MoveId);
            Assert.AreEqual(w.Hero.Pos, ch.TargetCell);

            new PutSpec(c.Id, w).Cooldown("frost_flick", 5);
            Assert.AreEqual("bump", ActionScoring.Choose(w, c, w.Hero).MoveId, "a move that is not ready is no candidate");
        }

        [Test]
        public void R018_StatusOnlyMoveOnAnImmuneBoss_ScoresZero_TheAllyUsesTheBasicAttack()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("frostcap", 2, Side.Ally, 3, 1).Moves("snow_lull").Next(100);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            Assert.AreEqual(0, ActionScoring.ScoreX100(w, Qa008.C(s, ally), w.Content.Move("snow_lull"), Qa008.C(s, boss)), "R-009 boss: 꾸벅잠 면역");
            Assert.AreEqual("bump", ActionScoring.Choose(w, Qa008.C(s, ally), Qa008.C(s, boss)).MoveId);
        }

        [TestCase(2, "frost_flick")]
        [TestCase(3, null)]
        public void R018_BoltRangeEdge(int distance, string expected)
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec user = b.Put("frostcap", 1, Side.Wild, 1 + distance, 1).Moves("frost_flick").Hunting(1, 1);
            GameSession s = b.Build();
            World w = s.World;
            ActionChoice ch = ActionScoring.Choose(w, Qa008.C(s, user), w.Hero);
            Assert.AreEqual(expected != null, ch.HasAction);
            Assert.AreEqual(expected, ch.MoveId);

            StepResult r = s.Submit(Command.Wait());
            if (expected == null) CollectionAssert.AreEqual(new[] { new Pos(distance, 1) }, Qa008.StepsOf(r, user.Id), "no candidate → one step");
            else Assert.AreEqual("frost_flick", Qa008.Of<MoveUsedEvent>(r.Events)[0].MoveId);
        }

        [TestCase("clay_shell")]
        [TestCase("spring_mend")]
        [TestCase("burrow_call")]
        [TestCase("hearth_glow")]
        public void R018_SelfAllySummonShapesScoreZero(string moveId)
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec user = b.Put("clodpup", 1, Side.Wild, 2, 1).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual(0, ActionScoring.ScoreX100(w, Qa008.C(s, user), w.Content.Move(moveId), w.Hero));
        }

        /// <summary>An ally's ash_wave (fire burst 10, S 125) with two earth wilds and the hero around it: 10 × 100 × 125 / 100 ×
        /// 2 hostiles = 2500 — the hero inside the burst is not a hostile and does not count.</summary>
        [Test]
        public void R018_AllyBurstCountsOnlyHostiles()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 3);
            b.Hero("sparknut", 1, 2, 2);
            PutSpec ally = b.Put("sparknut", 1, Side.Ally, 3, 2).Moves("ash_wave").Next(100);
            PutSpec w1 = b.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            b.Put("clodpup", 1, Side.Wild, 4, 3).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            Assert.AreEqual(2500, ActionScoring.ScoreX100(w, Qa008.C(s, ally), w.Content.Move("ash_wave"), Qa008.C(s, w1)));
        }

        [Test]
        public void R018_WildsNeverChooseAnActionAgainstAnotherWild()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 5, 1).Moves("mud_toss").Next(100);
            PutSpec other = b.Put("clodpup", 1, Side.Wild, 6, 1).Next(100);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 8, 1).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            Assert.IsFalse(ActionScoring.Choose(w, Qa008.C(s, a), Qa008.C(s, other)).HasAction, "adjacent wild: no basic attack");
            Assert.IsFalse(ActionScoring.Choose(w, Qa008.C(s, a), Qa008.C(s, far)).HasAction, "bolt at a wild: no candidate");
        }

        /// <summary>QA 007 O-3: MoveUse does not check that the user knows a move, so the brains must only offer their own slots.
        /// A hunting clodpup that knows only mud_toss, in range of bonfire_lance-worthy scores, uses mud_toss; one that knows
        /// nothing at distance 3 steps.</summary>
        [Test]
        public void O3_BrainsOnlyUseTheirOwnSlots()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec knows = b.Put("clodpup", 1, Side.Wild, 4, 1).Moves("mud_toss").Hunting(1, 2);
            PutSpec none = b.Put("clodpup", 1, Side.Wild, 4, 3).Moves().Hunting(1, 2);
            b.Roll(1, 100, 100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.Greater(ActionScoring.ScoreX100(w, Qa008.C(s, knows), w.Content.Move("bonfire_lance"), w.Hero),
                           ActionScoring.ScoreX100(w, Qa008.C(s, knows), w.Content.Move("mud_toss"), w.Hero), "premise: an unknown move would score higher");

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = Qa008.Of<MoveUsedEvent>(r.Events);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual(knows.Id, used[0].UserId);
            Assert.AreEqual("mud_toss", used[0].MoveId);
            Assert.AreEqual(1, Qa008.StepsOf(r, none.Id).Count, "no move known, not adjacent → one step");
        }
    }
}
