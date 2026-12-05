using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Combat
{
    /// <summary>
    /// R-006 / R-008 rules the AC tests do not pin down (review 007 B-1, T-1, T-2, T-3, T-6): always-hit "자는 중" is wild-only,
    /// no effect roll on a fainted target, immune effects still roll, target order (distance → creation / party order),
    /// ValidateMove's NotSupported and CanUse → NoTarget. Every forced-roll list leaves a spare value where an extra roll
    /// would otherwise be invisible.
    /// </summary>
    public class RollRuleTests
    {
        private sealed class NeverUsable : IMoveEffect
        {
            public void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess)
            {
            }

            public bool CanUse(World w, Creature user, MoveDef move, MoveEffectDef effect) => false;
        }

        private static List<AttackResolvedEvent> Attacks(StepResult r) => BattleFixtures.Events<AttackResolvedEvent>(r.Events);

        [Test]
        public void R006_SleepingAiIsAlwaysHitOnlyForWilds()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 3).Next(50).Ai(WildAiState.Sleeping); // e.g. recruited while asleep
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 3).Ai(WildAiState.Hunting);
            b.Roll(100); // as the hit roll: 90 + 3×(4−4) = 90 → miss
            World w = b.Build().World;
            Creature a = w.Get(ally.Id);
            Assert.IsFalse(HitRules.IsAlwaysHit(w, w.Content.Move("bump"), a), "an ally is never \"자는 중\"");
            w.Rules.Combat.Bump(w, w.Get(wild.Id), a);
            AttackResolvedEvent res = BattleFixtures.Events<AttackResolvedEvent>(w.PendingEvents)[0];
            Assert.IsFalse(res.AlwaysHit);
            Assert.IsFalse(res.Hit, "the forced 100 was the hit roll");
            Assert.AreEqual(22, a.Hp);
            Assert.AreEqual(0, w.Progress.ForcedRemaining);
        }

        [Test]
        public void R008_NoEffectRollOnAFaintedTarget()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 3, 1, 1).Moves("cinder_nip");
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(1);
            b.Roll(1, 100, 5); // 5 would be a successful burn roll (30%)
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.IsNull(s.World.Get(pup.Id), "fainted");
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "③ was not rolled for the fainted target");
            Assert.AreEqual(0, BattleFixtures.Events<StatusAppliedEvent>(r.Events).Count);
            Assert.AreEqual(0, BattleFixtures.Events<StatusResistedEvent>(r.Events).Count);
        }

        [Test]
        public void R008_ImmuneEffectStillRollsAndLogsImmune()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 3, 1, 1).Moves("cinder_nip");
            PutSpec fox = b.Put("foxfire", 1, Side.Wild, 2, 1).Stats(60, null, null, null); // fire: immune to burn
            b.Roll(1, 100, 30, 5);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "hit, V and the effect roll 30 were used");
            StatusResistedEvent resisted = BattleFixtures.Events<StatusResistedEvent>(r.Events)[0];
            Assert.AreEqual("burn", resisted.StatusId);
            Assert.AreEqual(ResistReason.Immune, resisted.Reason);
            Assert.IsTrue(BattleFixtures.AnyLineContains(r, "면역"));
            Assert.IsFalse(s.World.Get(fox.Id).HasStatus("burn"));
        }

        [Test]
        public void R008_TargetsAreOrderedByDistanceThenCreation()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(7, 7);
            b.Hero("stormjelly", 12, 3, 3).Moves("crackle_ring"); // burst radius 2
            PutSpec farFirst = b.Put("clodpup", 1, Side.Wild, 5, 3).Stats(60, null, null, null);  // Id 2, distance 2
            PutSpec nearB = b.Put("clodpup", 1, Side.Wild, 4, 4).Stats(60, null, null, null);     // Id 3, distance 1
            PutSpec nearA = b.Put("clodpup", 1, Side.Wild, 2, 2).Stats(60, null, null, null);     // Id 4, distance 1
            // per target: hit, V, dazed 30% (100 fails) — the V differs so each roll set is visible on its target
            b.Roll(1, 90, 100, 1, 100, 100, 1, 110, 100, 7);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1));
            List<AttackResolvedEvent> a = Attacks(r);
            CollectionAssert.AreEqual(new[] { nearB.Id, nearA.Id, farFirst.Id }, new[] { a[0].TargetId, a[1].TargetId, a[2].TargetId },
                "distance first, then creation order among equal distances");
            Assert.Less(a[0].Damage, a[1].Damage, "V 90 went to the first target");
            Assert.Less(a[1].Damage, a[2].Damage, "V 110 went to the last target");
            Assert.AreEqual(60 - a[0].Damage, s.World.Get(nearB.Id).Hp);
            Assert.AreEqual(60 - a[2].Damage, s.World.Get(farFirst.Id).Hp);
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void R008_PartyTargetsAtEqualDistanceFollowPartyOrder()
        {
            ScenarioBuilder b = BattleFixtures.Builder(r => r.Brains["wild"] = new MoveAtHeroBrain("ash_wave"));
            b.Room(5, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 3).Next(50).Stats(60, null, null, null);  // Id 1
            PutSpec hero = b.Hero("frostbun", 1, 3, 2).Stats(60, null, null, null);                    // Id 2
            b.Put("hearthtail", 9, Side.Wild, 3, 3).Moves("ash_wave");                                // adjacent to both
            b.Roll(1, 100, 100, 1, 100, 100, 7); // per target: hit, V, burn 20% (fails)
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            List<AttackResolvedEvent> a = Attacks(r);
            Assert.AreEqual(2, a.Count);
            Assert.AreEqual(hero.Id, a[0].TargetId, "the hero comes first in party order despite the larger Id");
            Assert.AreEqual(ally.Id, a[1].TargetId);
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void R008_AnUnregisteredEffectTypeIsNotSupported()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("moundmother", 8, Side.Wild, 3, 3);
            World w = b.Build().World;
            // burrow_call's "summon" effect is P10's — not registered in the P05 rules.
            Assert.AreEqual(RejectReason.NotSupported, MoveUse.ValidateMove(w, w.Get(boss.Id), "burrow_call", null));
            Assert.AreEqual(RejectReason.None, MoveUse.ValidateMove(w, w.Get(boss.Id), "mound_quake", null));
        }

        [Test]
        public void R008_AnEffectThatCannotBeUsedRejectsWithNoTarget()
        {
            ScenarioBuilder b = BattleFixtures.Builder(r => r.MoveEffects["selfStatus"] = new NeverUsable());
            b.Room(5, 5);
            b.Hero("sparknut", 5, 1, 1).Moves("hearth_glow");
            GameSession s = b.Build();
            BattleFixtures.AssertRejected(s, Command.UseMove(1), RejectReason.NoTarget);
        }
    }
}
