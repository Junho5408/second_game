using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 008 (P06 AI) helpers, independent of the developer's AiFixtures. Rules = the real default rule set
    /// (<see cref="RuleSetFactory.CreateDefault"/>); <see cref="DefaultWith"/> copies every slot, list and registry of a fresh
    /// default rule set into a bare one so a test can replace one piece (boss slot, brain wrappers). Nothing here asserts an
    /// install result (IC-08).
    /// </summary>
    internal static class Qa008
    {
        internal static ContentDb Db => TestContent.Db;

        internal static ScenarioBuilder Builder() => new ScenarioBuilder(Db, RuleSetFactory.CreateDefault());

        internal static ScenarioBuilder Builder(Action<RuleSet> overrides) => new ScenarioBuilder(Db, DefaultWith(overrides));

        /// <summary>A copy of the default rule set (same objects, same order) with <paramref name="overrides"/> applied, frozen.</summary>
        internal static RuleSet DefaultWith(Action<RuleSet> overrides)
        {
            RuleSet d = RuleSetFactory.CreateDefault();
            RuleSet r = RuleSet.CreateBare();
            foreach (string m in d.InstalledModules) r.MarkInstalled(m);
            r.Combat = d.Combat;
            r.Status = d.Status;
            r.Floors = d.Floors;
            r.Growth = d.Growth;
            r.Reviver = d.Reviver;
            r.Boss = d.Boss;
            foreach (ITimePhase p in d.TimePhases) r.TimePhases.Add(p);
            foreach (IStatModifierSource p in d.StatSources) r.StatSources.Add(p);
            foreach (IMovementListener p in d.MovementListeners) r.MovementListeners.Add(p);
            foreach (IDamageListener p in d.DamageListeners) r.DamageListeners.Add(p);
            foreach (IKillReward p in d.KillRewards) r.KillRewards.Add(p);
            foreach (IBehaviourCatalog p in d.SubCatalogs) r.SubCatalogs.Add(p);
            foreach (KeyValuePair<CommandKind, ICommandHandler> kv in d.CommandHandlers) r.CommandHandlers[kv.Key] = kv.Value;
            foreach (KeyValuePair<string, IAiBrain> kv in d.Brains) r.Brains[kv.Key] = kv.Value;
            foreach (KeyValuePair<string, IMoveEffect> kv in d.MoveEffects) r.MoveEffects[kv.Key] = kv.Value;
            foreach (KeyValuePair<string, IItemEffect> kv in d.ItemEffects) r.ItemEffects[kv.Key] = kv.Value;
            overrides?.Invoke(r);
            r.Freeze();
            return r;
        }

        internal static Creature C(GameSession s, PutSpec p) => s.World.Get(p.Id);

        internal static GameTime T(double t) => GameTime.FromDouble(t);

        internal static List<T> Of<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T t) list.Add(t);
            }
            return list;
        }

        internal static StepResult Waits(GameSession s, int n)
        {
            StepResult last = null;
            for (int i = 0; i < n; i++)
            {
                last = s.Submit(Command.Wait());
                if (!last.Accepted) throw new InvalidOperationException("wait #" + (i + 1) + " rejected: " + last.Reject);
            }
            return last;
        }

        /// <summary>The events emitted outside a step (direct rule calls) — taken so the next step's result does not mix them.</summary>
        internal static List<GameEvent> Drain(GameSession s) => s.World.TakeEvents();

        /// <summary>The cells <paramref name="id"/> stepped into during <paramref name="r"/>.</summary>
        internal static List<Pos> StepsOf(StepResult r, int id)
        {
            var list = new List<Pos>();
            foreach (CreatureMovedEvent e in Of<CreatureMovedEvent>(r.Events))
            {
                if (e.Id == id && e.How == MoveKind.Step) list.Add(e.To);
            }
            return list;
        }
    }

    /// <summary>Boss slot fake: counts TryScriptedAction calls; when <see cref="Act"/> is true it spends a 1.0 wait itself and
    /// returns true (the scripted action). OnDefeated does nothing.</summary>
    internal sealed class Qa008BossScript : IBossRules
    {
        internal bool Act;
        internal readonly List<string> Calls = new List<string>();

        public bool TryScriptedAction(World w, Creature boss)
        {
            Calls.Add(boss.Id + "@" + w.Now + ":" + boss.Ai);
            if (!Act) return false;
            ActionClock.Wait(w, boss);
            return true;
        }

        public void OnDefeated(World w, Creature boss, Creature killer)
        {
        }
    }
}
