using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Session
{
    /// <summary>Why <see cref="TurnEngine.Advance"/> stopped.</summary>
    internal enum AdvanceStop
    {
        HeroTurn,
        LearnChoice,
        ItemChoice,
        RunEnded,
    }

    /// <summary>
    /// The timetable loop (R-002, ARCHITECTURE §4.2). Runs until the hero needs a command:
    /// <list type="number">
    /// <item>Run ended → stop; a pending choice → stop (no time passes, R-013/R-022).</item>
    /// <item>Test hooks ApplyAt whose time is not after Now are applied at Now.</item>
    /// <item>tEvt = min(next whole turn after TimeEventsDoneAt, every TimePhase.NextTime(TimeEventsDoneAt), next ApplyAt time);
    /// tAct = min creature NextTime. If tEvt ≤ tAct: Now = tEvt, ApplyAt(tEvt), TimePhases in Order (stop as soon as the run
    /// ends), TimeEventsDoneAt = tEvt, Growth.ProcessLearnQueue.</item>
    /// <item>Otherwise Now = tAct and the actor is: hero ▸ allies (recruit order) ▸ wilds (Id = creation order) among those
    /// with NextTime == Now. The hero consumes a forced wait or stops for a command; others consume a forced wait or let their
    /// brain act (no brain registered → wait 1.0), then Growth.ProcessLearnQueue.</item>
    /// </list>
    /// The start time's events count as done (AD-19): sessions start with TimeEventsDoneAt = start time.
    /// </summary>
    internal static class TurnEngine
    {
        internal static AdvanceStop Advance(GameSession s)
        {
            World w = s.World;
            while (true)
            {
                if (w.Run.Ended) return AdvanceStop.RunEnded;
                if (w.Pending.CurrentLearn != null) return AdvanceStop.LearnChoice;
                if (w.Pending.Item != null) return AdvanceStop.ItemChoice;
                if (s.ApplyOverdueHooks()) continue;

                Creature hero = w.Hero ?? throw new InvalidOperationException("the world has no hero");
                GameTime tEvt = NextEventTime(w, s);
                Creature actor = NextActor(w, hero, out GameTime tAct);
                if (tEvt <= tAct)
                {
                    RunTimeEvents(w, s, tEvt);
                    if (!w.Run.Ended) w.Rules.Growth.ProcessLearnQueue(w); // R-027: nothing after the run ended
                    continue;
                }
                if (tAct < w.Now) throw new InvalidOperationException("creature #" + actor.Id + " acts at " + tAct + " before now " + w.Now);
                w.SetNow(tAct);
                if (actor == hero)
                {
                    if (!w.Rules.Status.ConsumeForcedWait(w, hero)) return AdvanceStop.HeroTurn;
                    // dazed / asleep: the wait is already paid (R-002, R-029 — no command meanwhile)
                    if (w.Get(hero.Id) == hero && hero.Hp > 0 && hero.NextTime <= tAct)
                        throw new InvalidOperationException("the hero's forced wait did not spend time");
                    continue;
                }
                GameTime before = actor.NextTime;
                if (!w.Rules.Status.ConsumeForcedWait(w, actor)) TakeTurn(w, actor);
                if (w.Get(actor.Id) == actor && actor.Hp > 0 && actor.NextTime <= before)
                    throw new InvalidOperationException("creature #" + actor.Id + " (" + actor.BrainId + ") did not spend time");
                if (!w.Run.Ended) w.Rules.Growth.ProcessLearnQueue(w); // e.g. a wild fainted by this action (AD-16)
            }
        }

        /// <summary>The brain registered for <see cref="Creature.BrainId"/>; none → wait 1.0 (no AI installed yet).</summary>
        private static void TakeTurn(World w, Creature actor)
        {
            if (w.Rules.Brains.TryGetValue(actor.BrainId, out IAiBrain brain)) brain.TakeTurn(w, actor);
            else ActionClock.Wait(w, actor);
        }

        private static GameTime NextEventTime(World w, GameSession s)
        {
            GameTime done = w.TimeEventsDoneAt;
            GameTime t = GameTime.FromTurns(done.FloorTurns + 1); // natural regen, light, respawn: whole turns (R-002)
            IList<ITimePhase> phases = w.Rules.TimePhases;
            for (int i = 0; i < phases.Count; i++)
            {
                GameTime? n = phases[i].NextTime(w, done);
                if (!n.HasValue) continue;
                if (n.Value <= done) throw new InvalidOperationException("time phase " + phases[i].GetType().Name + " returned " + n.Value + " <= " + done);
                if (n.Value < t) t = n.Value;
            }
            GameTime? hook = s.EarliestHook();
            if (hook.HasValue && hook.Value < t) t = hook.Value;
            return t;
        }

        /// <summary>Earliest NextTime; ties → hero, then allies in recruit order, then wilds in Id order (R-002 ②③④).</summary>
        private static Creature NextActor(World w, Creature hero, out GameTime tAct)
        {
            IReadOnlyList<Creature> all = w.Creatures;
            tAct = hero.NextTime;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].NextTime < tAct) tAct = all[i].NextTime;
            }
            if (hero.NextTime == tAct) return hero;
            IReadOnlyList<Creature> allies = w.Allies;
            for (int i = 0; i < allies.Count; i++)
            {
                if (allies[i].NextTime == tAct) return allies[i];
            }
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Side == Side.Wild && all[i].NextTime == tAct) return all[i];
            }
            throw new InvalidOperationException("no actor at " + tAct);
        }

        private static void RunTimeEvents(World w, GameSession s, GameTime t)
        {
            if (t < w.Now) throw new InvalidOperationException("time event at " + t + " before now " + w.Now);
            w.SetNow(t);
            s.ApplyHooksAt(t);
            IList<ITimePhase> phases = w.Rules.TimePhases;
            for (int i = 0; i < phases.Count; i++)
            {
                if (w.Run.Ended) break; // R-002: the hero fell during the time events — the rest is not processed
                phases[i].Run(w, t);
            }
            w.SetTimeEventsDoneAt(t);
        }
    }
}
