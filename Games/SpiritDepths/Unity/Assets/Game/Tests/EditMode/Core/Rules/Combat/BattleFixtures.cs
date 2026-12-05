using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Moves;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Rules.Combat
{
    /// <summary>
    /// P05 test rules: session-only rules (IC-08 — no install results of other modules) plus the same objects the three P05
    /// install partials add (InstallTests checks the default rule set holds them). Wilds have no brain unless a test adds one,
    /// so they wait (deterministic whatever P06 installs later).
    /// </summary>
    internal static class BattleFixtures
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

        internal static List<string> Lines(StepResult r)
        {
            var list = new List<string>();
            foreach (LogLineEvent l in Events<LogLineEvent>(r.Events)) list.Add(l.Text);
            return list;
        }

        internal static bool AnyLineContains(StepResult r, string text)
        {
            foreach (string l in Lines(r))
            {
                if (l.Contains(text)) return true;
            }
            return false;
        }

        /// <summary>Event kinds without log lines (rule events in order).</summary>
        internal static List<EventKind> RuleKinds(IReadOnlyList<GameEvent> events)
        {
            var list = new List<EventKind>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != EventKind.LogLine) list.Add(events[i].Kind);
            }
            return list;
        }

        /// <summary>Rejection check (CODING_CONVENTION §2): reason + same fingerprint + same time.</summary>
        internal static void AssertRejected(GameSession s, Command c, RejectReason reason)
        {
            string before = s.Fingerprint();
            var now = s.World.Now;
            StepResult r = s.Submit(c);
            NUnit.Framework.Assert.IsFalse(r.Accepted, c + " should be rejected");
            NUnit.Framework.Assert.AreEqual(reason, r.Reject);
            NUnit.Framework.Assert.AreEqual(before, s.Fingerprint(), "a rejection changes nothing");
            NUnit.Framework.Assert.AreEqual(now, s.World.Now);
        }
    }

    /// <summary>Counts the turns of creatures using its brain id; each turn is a wait.</summary>
    internal sealed class CountingBrain : IAiBrain
    {
        internal readonly List<int> Turns = new List<int>();

        public void TakeTurn(World w, Creature self)
        {
            Turns.Add(self.Id);
            ActionClock.Wait(w, self);
        }
    }

    /// <summary>A wild that bumps the hero when adjacent (otherwise waits) — stands in for the P06 AI.</summary>
    internal sealed class BumpHeroBrain : IAiBrain
    {
        public void TakeTurn(World w, Creature self)
        {
            Creature hero = w.Hero;
            if (hero != null && SpiritDepths.Core.Util.Pos.Chebyshev(self.Pos, hero.Pos) == 1) w.Rules.Combat.Bump(w, self, hero);
            else ActionClock.Wait(w, self);
        }
    }

    /// <summary>A wild that uses one move at the hero's cell when valid (otherwise waits).</summary>
    internal sealed class MoveAtHeroBrain : IAiBrain
    {
        private readonly string _moveId;

        internal MoveAtHeroBrain(string moveId)
        {
            _moveId = moveId;
        }

        public void TakeTurn(World w, Creature self)
        {
            Creature hero = w.Hero;
            if (hero != null && MoveUse.ValidateMove(w, self, _moveId, hero.Pos) == RejectReason.None) MoveUse.Execute(w, self, _moveId, hero.Pos);
            else ActionClock.Wait(w, self);
        }
    }
}
