using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 010 (P08 growth, recruit, bag commands, identification) helpers, independent of the developer's GrowthFixtures.
    /// Rules = the real default rule set (<see cref="RuleSetFactory.CreateDefault"/>, copied by <see cref="Qa008.DefaultWith"/>).
    /// <see cref="NoAi"/> removes only the brains, so wilds and allies wait 1.0 and forced rolls are consumed by the hero alone.
    /// The R-012 / R-015 reference formulas below are written from GAME_RULES and CONTENT §11, not from the code.
    /// </summary>
    internal static class Qa010
    {
        internal static ScenarioBuilder NoAi() => new ScenarioBuilder(Qa008.Db, Qa008.DefaultWith(r => r.Brains.Clear()));

        internal static ScenarioBuilder WithAi() => Qa008.Builder();

        // ---- CONTENT §11 / R-012 by hand ----

        /// <summary>need(L) = 5 × (L + 1).</summary>
        internal static int Need(int level) => 5 * (level + 1);

        /// <summary>Cumulative experience to reach <paramref name="level"/> from Lv 1 (CONTENT §11 table, typed by hand).</summary>
        internal static readonly int[] Cumulative =
        {
            0, 0, 10, 25, 45, 70, 100, 135, 175, 220, 270, 325, 385, 450, 520, 595, 675, 760, 850, 945, 1045,
        };

        /// <summary>R-012: floor((2 + wild Lv) × decay / 100); decay by (receiver Lv − wild Lv): ≤ 2 → 100, 3–4 → 50, ≥ 5 → 0.</summary>
        internal static int KillExp(int receiver, int wild)
        {
            int d = receiver - wild;
            int pct = d <= 2 ? 100 : d <= 4 ? 50 : 0;
            return (2 + wild) * pct / 100;
        }

        /// <summary>R-012 reference model of one member: returns (level, exp) after the gain.</summary>
        internal static (int level, int exp) Gain(int level, int exp, int amount, bool ally, int heroLevel)
        {
            if (amount == 0) return (level, exp);
            if (level >= 20) return (20, 0);
            exp += amount;
            while (level < 20 && exp >= Need(level))
            {
                if (ally && level >= heroLevel) return (level, Need(level) - 1);
                exp -= Need(level);
                level++;
            }
            if (level >= 20) exp = 0;
            return (level, exp);
        }

        /// <summary>R-015 chance by hand: clamp(20 + floor((100 − hp%) × 6 / 10) + bonus − 10 × max(0, Δlv), 5, 95).</summary>
        internal static int Chance(int hp, int maxHp, bool sleepLike, int wildLevel, int heroLevel)
        {
            int hpPct = hp * 100 / maxHp;
            int raw = 20 + (100 - hpPct) * 6 / 10 + (sleepLike ? 15 : 0) - 10 * Math.Max(0, wildLevel - heroLevel);
            return Math.Min(95, Math.Max(5, raw));
        }

        // ---- session helpers ----

        internal static List<T> Of<T>(IReadOnlyList<GameEvent> events) where T : GameEvent => Qa008.Of<T>(events);

        internal static List<EventKind> Kinds(IReadOnlyList<GameEvent> events) => QaFixtures.RuleKinds(events);

        internal static Creature C(GameSession s, PutSpec p) => s.World.Get(p.Id);

        internal static string[] Moves(Creature c)
        {
            var a = new string[c.MoveSlots.Count];
            for (int i = 0; i < a.Length; i++) a[i] = c.MoveSlots[i];
            return a;
        }

        /// <summary>R-029: rejected with <paramref name="reason"/>, fingerprint, time and state unchanged.</summary>
        internal static void Rejected(GameSession s, Command c, RejectReason reason)
        {
            string fp = s.Fingerprint();
            GameTime now = s.World.Now;
            SessionState state = s.State;
            StepResult r = s.Submit(c);
            Assert.IsFalse(r.Accepted, c + " must be rejected");
            Assert.AreEqual(reason, r.Reject, c.ToString());
            Assert.AreEqual(fp, s.Fingerprint(), c + ": a rejection changes nothing");
            Assert.AreEqual(now, s.World.Now, c + ": no time");
            Assert.AreEqual(state, s.State, c + ": same state");
        }

        /// <summary>Spawns a wild at HP 1 east of the hero and kills it with a bump (Roll(1, 100): hit d100 1, V 100).</summary>
        internal static StepResult SpawnAndKill(GameSession s, string species, int level)
        {
            Creature hero = s.World.Hero;
            Pos p = hero.Pos.Step(Dir.E);
            PutSpec wild = s.Testing.Spawn(species, level, Side.Wild, p.X, p.Y);
            s.Testing.SetHp(wild.Id, 1);
            s.Testing.Roll(1, 100);
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.IsTrue(r.Accepted, "bump accepted");
            Assert.IsNull(s.World.Get(wild.Id), "the Lv " + level + " " + species + " fainted");
            return r;
        }

        /// <summary>Answers every pending learn choice with skip (in queue order); returns how many were answered.</summary>
        internal static int SkipAllLearns(GameSession s, List<int> order = null)
        {
            int n = 0;
            while (s.State == SessionState.AwaitingLearnChoice)
            {
                int id = s.World.Pending.CurrentLearn.MemberId;
                order?.Add(id);
                StepResult r = s.Submit(Command.LearnChoice(id, Command.LearnSkip));
                Assert.IsTrue(r.Accepted, "skip accepted");
                n++;
                if (n > 100) throw new InvalidOperationException("learn loop");
            }
            return n;
        }
    }
}
