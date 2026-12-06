using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Moves;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>
    /// P06 test rules: session-only rules (IC-08 — no install results of later modules such as regen, light, traps, growth
    /// or boss scripts) plus the objects the P05 installs and the P06 install (<see cref="RuleSetFactory"/> AiInstall) add.
    /// <see cref="AiInstallTests"/> checks that the default rule set holds the same AI objects.
    /// </summary>
    internal static class AiFixtures
    {
        internal static ContentDb Db => TestContent.Db;

        internal static RuleSet Rules(Action<RuleSet> extra = null)
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            // = CombatInstall
            r.Combat = new CombatRules();
            r.CommandHandlers[CommandKind.UseMove] = new UseMoveHandler();
            // = StatusInstall
            var status = new StatusRules();
            r.Status = status;
            r.SubCatalogs.Add(status);
            r.TimePhases.Add(new StatusTickPhase(status));
            r.StatSources.Add(new StatusStatSource(status, StatStage.StatusAdd));
            r.StatSources.Add(new StatusStatSource(status, StatStage.StatusMul));
            r.DamageListeners.Add(new StatusDamageListener(status));
            // = MovesInstall
            r.MoveEffects["status"] = new StatusMoveEffect();
            r.MoveEffects["selfStatus"] = new SelfStatusMoveEffect();
            r.MoveEffects["healPct"] = new HealPctMoveEffect();
            r.MoveEffects["drain"] = new DrainMoveEffect();
            // = AiInstall (P06)
            r.Brains["wild"] = new WildBrain();
            r.Brains["ally"] = new AllyBrain();
            r.Brains["boss"] = new BossBrain();
            r.DamageListeners.Add(new AiOnDamageListener());
            r.TimePhases.Add(new FocusPhase());
            r.CommandHandlers[CommandKind.SetPartyMode] = new SetPartyModeHandler();
            r.CommandHandlers[CommandKind.Focus] = new FocusHandler();
            extra?.Invoke(r);
            r.Freeze();
            return r;
        }

        /// <summary>Builder with <see cref="Rules"/>.</summary>
        internal static ScenarioBuilder Builder(Action<RuleSet> extra = null) => new ScenarioBuilder(Db, Rules(extra));

        internal static List<T> Events<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T t) list.Add(t);
            }
            return list;
        }

        /// <summary>The MoveUsed events of <paramref name="userId"/>.</summary>
        internal static List<MoveUsedEvent> MovesBy(StepResult r, int userId)
        {
            var list = new List<MoveUsedEvent>();
            foreach (MoveUsedEvent e in Events<MoveUsedEvent>(r.Events))
            {
                if (e.UserId == userId) list.Add(e);
            }
            return list;
        }

        /// <summary>The cells <paramref name="id"/> stepped into (CreatureMoved Step), in order.</summary>
        internal static List<Pos> StepsOf(StepResult r, int id)
        {
            var list = new List<Pos>();
            foreach (CreatureMovedEvent e in Events<CreatureMovedEvent>(r.Events))
            {
                if (e.Id == id && e.How == MoveKind.Step) list.Add(e.To);
            }
            return list;
        }

        internal static Creature C(GameSession s, PutSpec p) => s.World.Get(p.Id);

        internal static GameTime T(double t) => GameTime.FromDouble(t);

        /// <summary>Rejection: reason, fingerprint and time unchanged (R-029).</summary>
        internal static void AssertRejected(GameSession s, Command c, RejectReason reason)
        {
            string before = s.Fingerprint();
            GameTime now = s.World.Now;
            StepResult r = s.Submit(c);
            Assert.IsFalse(r.Accepted);
            Assert.AreEqual(reason, r.Reject);
            Assert.AreEqual(before, s.Fingerprint());
            Assert.AreEqual(now, s.World.Now);
        }

        /// <summary>Hero waits <paramref name="n"/> times (each must be accepted).</summary>
        internal static StepResult Waits(GameSession s, int n)
        {
            StepResult last = null;
            for (int i = 0; i < n; i++)
            {
                last = s.Submit(Command.Wait());
                Assert.IsTrue(last.Accepted, "wait #" + (i + 1));
            }
            return last;
        }
    }
}
