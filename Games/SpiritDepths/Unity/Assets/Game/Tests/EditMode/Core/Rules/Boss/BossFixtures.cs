using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Rules.Boss
{
    /// <summary>P10 boss tests use the full default rule set (every module up to P10 is installed — the boss rules call combat,
    /// status, AI, gen and growth). One frozen RuleSet is shared (stateless behaviour objects, ARCHITECTURE §3.2).</summary>
    internal static class BossFixtures
    {
        private static readonly System.Lazy<RuleSet> LazyRules = new System.Lazy<RuleSet>(RuleSetFactory.CreateDefault);

        internal static ContentDb Db => TestContent.Db;

        internal static RuleSet DefaultRules => LazyRules.Value;

        internal static ScenarioBuilder Builder() => new ScenarioBuilder(Db, DefaultRules);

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

        /// <summary>Living summons (any side), Id order.</summary>
        internal static List<Creature> Summons(World w)
        {
            var list = new List<Creature>();
            foreach (Creature c in w.Creatures)
            {
                if (c.IsSummon) list.Add(c);
            }
            return list;
        }

        internal static int CountLines(IReadOnlyList<GameEvent> events, string text)
        {
            int n = 0;
            foreach (LogLineEvent l in Of<LogLineEvent>(events))
            {
                if (l.Text.Contains(text)) n++;
            }
            return n;
        }

        /// <summary>Rejection check (CODING_CONVENTION §2): reason + same fingerprint + same time.</summary>
        internal static void AssertRejected(GameSession s, Command c, RejectReason reason)
        {
            string before = s.Fingerprint();
            GameTime now = s.World.Now;
            StepResult r = s.Submit(c);
            Assert.IsFalse(r.Accepted, c + " should be rejected");
            Assert.AreEqual(reason, r.Reject);
            Assert.AreEqual(before, s.Fingerprint(), "a rejection changes nothing");
            Assert.AreEqual(now, s.World.Now);
        }

        internal static string[] MoveIds(Creature c)
        {
            var a = new string[c.MoveSlots.Count];
            for (int i = 0; i < a.Length; i++) a[i] = c.MoveSlots[i];
            return a;
        }

        /// <summary>The bosses.json map symbol as a tile (DS-12: '#'/'P' wall, '.'/'B'/'x' floor, '&lt;' stairs up, 'w' water).</summary>
        internal static Tile MapTile(char c)
        {
            switch (c)
            {
                case '.':
                case 'B':
                case 'x':
                    return Tile.Floor;
                case '<':
                    return Tile.StairsUp;
                case 'w':
                    return Tile.Water;
                default:
                    return Tile.Wall;
            }
        }
    }
}
