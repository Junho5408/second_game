using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Growth;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.Rules.Moves;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Rules.Growth
{
    /// <summary>
    /// P08 test rules (shared by the Growth, Recruit and Inventory test folders): session-only rules (IC-08 — no install
    /// results of later modules such as drops, regen, light, traps or boss scripts) plus the objects the P05 installs, the
    /// three P08 installs and — only when asked — the P06 AI install add. Without AI, wilds and allies wait, so forced
    /// rolls are consumed only by the hero's actions. <see cref="P08InstallTests"/> checks that the default rule set holds the
    /// same P08 objects.
    /// </summary>
    internal static class GrowthFixtures
    {
        internal static ContentDb Db => TestContent.Db;

        internal static RuleSet Rules(bool ai = false, Action<RuleSet> extra = null)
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
            if (ai)
            {
                // = AiInstall (P06)
                r.Brains["wild"] = new WildBrain();
                r.Brains["ally"] = new AllyBrain();
                r.Brains["boss"] = new BossBrain();
                r.DamageListeners.Add(new AiOnDamageListener());
                r.TimePhases.Add(new FocusPhase());
                r.CommandHandlers[CommandKind.SetPartyMode] = new SetPartyModeHandler();
                r.CommandHandlers[CommandKind.Focus] = new FocusHandler();
            }
            // = GrowthInstall
            r.Growth = new GrowthSlot();
            r.KillRewards.Add(new ExpReward());
            r.CommandHandlers[CommandKind.LearnChoice] = new LearnChoiceHandler();
            // = RecruitInstall
            r.CommandHandlers[CommandKind.Release] = new ReleaseHandler();
            // = InventoryInstall
            r.CommandHandlers[CommandKind.PickUp] = new PickUpHandler();
            r.CommandHandlers[CommandKind.Drop] = new DropHandler();
            r.CommandHandlers[CommandKind.UseItem] = new UseItemHandler();
            r.CommandHandlers[CommandKind.ChooseItemTarget] = new ChooseItemTargetHandler();
            r.ItemEffects["bond_ribbon"] = new RibbonEffect();
            extra?.Invoke(r);
            r.Freeze();
            return r;
        }

        internal static ScenarioBuilder Builder(bool ai = false, Action<RuleSet> extra = null) => new ScenarioBuilder(Db, Rules(ai, extra));

        internal static List<T> Events<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T t) list.Add(t);
            }
            return list;
        }

        internal static int CountLines(StepResult r, string text)
        {
            int n = 0;
            foreach (LogLineEvent l in Events<LogLineEvent>(r.Events))
            {
                if (l.Text.Contains(text)) n++;
            }
            return n;
        }

        /// <summary>Rule events without log lines, in order.</summary>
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
            Assert.IsFalse(r.Accepted, c + " should be rejected");
            Assert.AreEqual(reason, r.Reject, c.ToString());
            Assert.AreEqual(before, s.Fingerprint(), "a rejection changes nothing");
            Assert.AreEqual(now, s.World.Now);
        }

        /// <summary>Move slots as an array (null = empty).</summary>
        internal static string[] Moves(Creature c)
        {
            var a = new string[c.MoveSlots.Count];
            for (int i = 0; i < a.Length; i++) a[i] = c.MoveSlots[i];
            return a;
        }

        /// <summary>
        /// The hero kills the wild on the cell in direction <paramref name="dir"/> with a basic attack: Roll(1, 100) = hit d100
        /// 1 (always ≤ the hit chance, min 20) and V 100. The wild must be at HP 1 (any damage ≥ 1 kills it).
        /// </summary>
        internal static StepResult KillWith(GameSession s, SpiritDepths.Core.Util.Dir dir)
        {
            s.Testing.Roll(1, 100);
            StepResult r = s.Submit(Command.Move(dir));
            Assert.IsTrue(r.Accepted, "the bump is accepted");
            Assert.AreEqual(1, Events<CreatureFaintedEvent>(r.Events).Count, "the wild fainted");
            return r;
        }
    }
}
