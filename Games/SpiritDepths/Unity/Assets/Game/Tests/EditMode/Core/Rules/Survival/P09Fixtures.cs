using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Rules.Survival
{
    /// <summary>
    /// P09 test helpers shared by the Items, Survival and Traps test folders. Scenarios use the default rule set (all modules
    /// installed): P09 behaviour is only meaningful together with the turn engine, combat, status, AI and the P08 bag rules.
    /// </summary>
    internal static class P09Fixtures
    {
        internal static ContentDb Db => TestContent.Db;

        internal static ScenarioBuilder Builder() => new ScenarioBuilder(Db, RuleSetFactory.CreateDefault());

        internal static List<T> Of<T>(IEnumerable<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            foreach (GameEvent e in events)
            {
                if (e is T t) list.Add(t);
            }
            return list;
        }

        /// <summary>Rule events without log lines, in order.</summary>
        internal static List<EventKind> RuleKinds(IEnumerable<GameEvent> events)
        {
            var list = new List<EventKind>();
            foreach (GameEvent e in events)
            {
                if (e.Kind != EventKind.LogLine) list.Add(e.Kind);
            }
            return list;
        }

        internal static int CountLines(IEnumerable<GameEvent> events, string text)
        {
            int n = 0;
            foreach (LogLineEvent l in Of<LogLineEvent>(events))
            {
                if (l.Text.Contains(text)) n++;
            }
            return n;
        }

        /// <summary>Submits <paramref name="c"/> and, when it started an automatic action (Travel, Rest), runs it to the end.
        /// All events of the command and the automatic steps, in order.</summary>
        internal static List<GameEvent> Auto(GameSession s, Command c)
        {
            var events = new List<GameEvent>(s.Submit(c).Events);
            if (s.State == SessionState.AutoActive) events.AddRange(s.RunAuto().Events);
            return events;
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
    }
}
