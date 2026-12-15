using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Testing
{
    /// <summary>
    /// <c>session.Testing</c> (IC-13): thin test window onto a running session. The data it fills lives outside Testing
    /// (forced rolls in the progress <see cref="RngStream"/>, ApplyAt in the session — neither is saved nor part of the
    /// fingerprint). Created only by <see cref="GameSession.Testing"/> (W3-07: that constructor call is part of the
    /// Session → Testing exception).
    /// </summary>
    public sealed class SessionTestHooks
    {
        private readonly GameSession _s;

        internal SessionTestHooks(GameSession session)
        {
            _s = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>
        /// A free-standing <see cref="StepResult"/> for presentation tests (review 064 R2-W1, AD-21: PlayMode tests have no
        /// internal access): <c>Accepted</c> = true, <c>Reject</c> = None, <c>AutoStop</c> = null, <c>State</c> =
        /// <paramref name="state"/>, <c>Events</c> = a copy of <paramref name="events"/> in the given order. No session is involved
        /// and nothing is checked against rules — the caller builds whatever events the test needs.
        /// Null array → <see cref="ArgumentNullException"/>; a null event → <see cref="ArgumentException"/>; a state outside
        /// <see cref="SessionState"/> → <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public static StepResult StepOf(SessionState state, params GameEvent[] events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            if (!Enum.IsDefined(typeof(SessionState), state)) throw new ArgumentOutOfRangeException(nameof(state));
            for (int i = 0; i < events.Length; i++)
            {
                if (events[i] == null) throw new ArgumentException("event " + i + " is null", nameof(events));
            }
            return new StepResult(true, RejectReason.None, events, state, null);
        }

        /// <summary>
        /// Exp(파티원, n): <c>Rules.Growth.GiveExp</c>(that member only) → <c>Rules.Growth.ProcessLearnQueue</c> → log. No time
        /// passes. Result = the events in between (+ log lines) and the state (a pending learn → AwaitingLearnChoice).
        /// R-012 itself is the growth slot's (AD-31); not installed → <see cref="InvalidOperationException"/>.
        /// Not a party member → <see cref="ArgumentException"/>.
        /// </summary>
        public StepResult GiveExp(int memberId, int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Creature c = _s.World.Get(memberId);
            if (c == null || c.Side == Side.Wild) throw new ArgumentException("#" + memberId + " is not a party member", nameof(memberId));
            return _s.RunOutsideCommand(w =>
            {
                w.Rules.Growth.GiveExp(w, c, amount);
                w.Rules.Growth.ProcessLearnQueue(w);
            });
        }

        /// <summary>Roll(a, b, …) during play: more forced progress d100/V values (AD-17).</summary>
        public void Roll(params int[] values) => _s.World.Progress.Force(values);

        /// <summary>C-06 "시각 t에 상태 n": R-009 apply (through Rules.Status) right before the time events of t; t at or before
        /// now → at once (its events join the next step). Unknown status → KeyNotFoundException.</summary>
        public void ApplyAt(double t, int creatureId, string statusId, int amount) =>
            _s.AddApplyAt(GameTime.FromDouble(t), creatureId, statusId, amount);

        /// <summary>The hero waits until its turn comes at a time ≥ <paramref name="t"/>. Stops early on a rejection, a pending
        /// choice or the end of the run. Combined result of all waits (none needed → <see cref="GameSession.LastResult"/>).</summary>
        public StepResult WaitUntil(double t)
        {
            GameTime until = GameTime.FromDouble(t);
            var parts = new List<StepResult>();
            while (_s.State == SessionState.AwaitingCommand && _s.World.Now < until)
            {
                StepResult r = _s.Submit(Command.Wait());
                parts.Add(r);
                if (!r.Accepted) break;
            }
            return parts.Count == 0 ? _s.LastResult : StepResult.Combine(parts);
        }

        /// <summary>Submits <paramref name="c"/> up to <paramref name="times"/> times; stops after a rejection or when the
        /// session no longer awaits a command. Combined result.</summary>
        public StepResult Repeat(Command c, int times)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (times < 1) throw new ArgumentOutOfRangeException(nameof(times));
            var parts = new List<StepResult>();
            for (int i = 0; i < times; i++)
            {
                StepResult r = _s.Submit(c);
                parts.Add(r);
                if (!r.Accepted || r.State != SessionState.AwaitingCommand) break;
            }
            return StepResult.Combine(parts);
        }

        /// <summary>
        /// Adds a creature now (silently — no event), next time = now + 1.0 (R-002 "생긴 시각 + 1") unless <c>.Next</c>.
        /// The returned spec applies every further call at once. The cell must be inside, passable and free; a second hero or
        /// a world whose creature Id counter is at <see cref="World.MaxNextCreatureId"/> → <see cref="InvalidOperationException"/>.
        /// </summary>
        public PutSpec Spawn(string speciesId, int level, Side side, int x, int y)
        {
            World w = _s.World;
            var p = new Pos(x, y);
            if (w.Floor == null || !w.Floor.Grid.InBounds(p) || !Tiles.Passable(w.Floor.Grid[p]) || w.CreatureAt(p) != null)
                throw new InvalidOperationException("Spawn: " + p + " is not a free passable cell");
            Creature c = w.AddCreature(new CreatureInit(speciesId, level, side, p, w.Now + GameTime.FromTurns(1)))
                         ?? throw new InvalidOperationException("Spawn: creature Id limit reached (" + World.MaxNextCreatureId + ")");
            if (side != Side.Wild) w.UpdateMemory();
            return new PutSpec(c.Id, w);
        }

        /// <summary>HP = <paramref name="hp"/> (1..max HP, otherwise <see cref="ArgumentOutOfRangeException"/>). No event, listener or faint.</summary>
        public void SetHp(int creatureId, int hp)
        {
            Creature c = _s.World.Get(creatureId) ?? throw new ArgumentException("no creature #" + creatureId, nameof(creatureId));
            if (hp < 1 || hp > c.MaxHp) throw new ArgumentOutOfRangeException(nameof(hp), "HP must be 1.." + c.MaxHp);
            c.Hp = hp;
        }

        /// <summary>
        /// Removes a creature silently ("야생 하나가 이미 쓰러져 없음", review 002 M-06): no event, experience, drop or knot drop.
        /// A focus on it is cleared. The hero → <see cref="InvalidOperationException"/>.
        /// </summary>
        public void Remove(int creatureId)
        {
            World w = _s.World;
            Creature c = w.Get(creatureId) ?? throw new ArgumentException("no creature #" + creatureId, nameof(creatureId));
            if (c.Side == Side.Hero) throw new InvalidOperationException("the hero cannot be removed");
            w.RemoveCreature(c, RemovalReason.Fainted);
            if (w.Party.FocusId == creatureId) w.Party.FocusId = null;
        }
    }
}
