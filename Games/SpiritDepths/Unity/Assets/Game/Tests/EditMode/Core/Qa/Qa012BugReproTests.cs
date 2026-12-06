using System;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Tests.Support;
using static SpiritDepths.Tests.Qa.Qa012;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 012 reproductions (Reports/qa/SPIRITDEPTHS-012.md). Each test loads the base save (a real floor-5 boss fight, see
    /// <see cref="Qa012CorruptSaveTests.BaseSave"/>) with one value the game can never write, through <see cref="GameHost"/>.
    /// Expected: Failure(Corrupt), no session, save kept (F-019 AC-07 "이어할 수 없는 저장"). These fail until the decoder
    /// range-checks the values.
    /// </summary>
    public sealed class Qa012BugReproTests
    {
        private static string Edited(string path, string raw) => JsonEdit.Set(Qa012CorruptSaveTests.BaseSave(), "world." + path, raw);

        private static void AssertCorrupt(string text, string tag)
        {
            Qa012CorruptSaveTests.Outcome o = Qa012CorruptSaveTests.LoadThroughHost(text, out string detail);
            Assert.AreEqual(Qa012CorruptSaveTests.Outcome.Corrupt, o, tag + (detail != null ? " — " + detail : " — loaded as a resumable run"));
        }

        /// <summary>Index of the first creature with the given flag in the base save's "creatures" array.</summary>
        private static int CreatureIndex(Func<JsonValue, bool> match)
        {
            JsonValue creatures = JsonReader.Parse(Qa012CorruptSaveTests.BaseSave())["world"]["creatures"];
            for (int i = 0; i < creatures.Items.Count; i++)
            {
                if (match(creatures.Items[i])) return i;
            }
            throw new InvalidOperationException("no such creature");
        }

        // ------------------------------------------------------------------ BUG-SPIRITDEPTHS-012-1

        /// <summary>
        /// BUG-SPIRITDEPTHS-012-1: a creature level above progression.maxLevel (20) loads as Ok; at int.MaxValue the first
        /// step that computes the creature's stats throws OverflowException out of <see cref="GameHost.Submit"/>.
        /// </summary>
        [TestCase("2147483647")]
        [TestCase("21")]
        public void Bug1_CreatureLevelAboveMaxLevel_IsCorrupt(string level)
        {
            int summon = CreatureIndex(c => c["summon"].AsBool);
            AssertCorrupt(Edited("creatures[" + summon + "].level", level), "summon level " + level);
        }

        /// <summary>Evidence for BUG-1: the loaded run crashes on the first Wait (the summon attacks).</summary>
        [Test]
        public void Bug1_Evidence_LoadedRunThrowsOnTheFirstSteps()
        {
            int summon = CreatureIndex(c => c["summon"].AsBool);
            var store = new MemorySaveStore();
            store.WriteRun(Edited("creatures[" + summon + "].level", "2147483647"));
            var h = new GameHost(Db, store, DefaultRules);
            LoadResult r = h.ContinueRun();
            if (!r.Ok) return; // rejected at load: BUG-1 fixed
            Assert.DoesNotThrow(() =>
            {
                for (int i = 0; i < 10 && !h.Session.World.Run.Ended; i++) h.Submit(Command.Wait());
            }, "a loaded run must not throw");
        }

        // ------------------------------------------------------------------ BUG-SPIRITDEPTHS-012-2

        /// <summary>
        /// BUG-SPIRITDEPTHS-012-2: nextCreatureId = int.MaxValue loads as Ok; the boss's burrow_call then hands out
        /// 2147483647 and -2147483648 (the counter wraps), and the next save of that run is rejected as Corrupt ("creature ids
        /// must be ascending and &gt;= 1") — the run is lost at the next load.
        /// </summary>
        [Test]
        public void Bug2_CreatureIdCounterThatWouldWrap_IsCorrupt()
        {
            AssertCorrupt(Edited("nextCreatureId", "2147483647"), "nextCreatureId int.MaxValue");
        }

        [Test]
        public void Bug2_Evidence_WrappedIdMakesTheNextSaveUnloadable()
        {
            var store = new MemorySaveStore();
            store.WriteRun(Edited("nextCreatureId", "2147483647"));
            var h = new GameHost(Db, store, DefaultRules);
            if (!h.ContinueRun().Ok) return; // rejected at load: BUG-2 fixed
            for (int i = 0; i < 40 && !h.Session.World.Run.Ended && !h.Session.World.Creatures.Any(c => c.Id < 1); i++)
                h.Submit(Command.Wait());
            Assert.IsFalse(h.Session.World.Creatures.Any(c => c.Id < 1),
                "ids handed out: " + string.Join(",", h.Session.World.Creatures.Select(c => c.Id)));
        }

        // ------------------------------------------------------------------ BUG-SPIRITDEPTHS-012-3

        /// <summary>
        /// BUG-SPIRITDEPTHS-012-3: values outside the ranges the rules keep load as Ok — negative times (time starts at 0,
        /// R-002), light outside 0..lightMax (R-011), negative permanent boosts (only added, R-014), a stack above stackMax
        /// (R-023), a boss phase other than 1/2 (R-026), maxFloor above the last floor.
        /// </summary>
        [TestCase("now", "-1")]
        [TestCase("timeEventsDoneAt", "-1")]
        [TestCase("light", "-1")]
        [TestCase("light", "501")]
        [TestCase("floor.arrivalTime", "-4")]
        [TestCase("log[0].t", "-1")]
        [TestCase("creatures[0].perm[0]", "-1")]
        [TestCase("creatures[0].dazeImmuneFrom", "-1")]
        [TestCase("creatures[0].fleeUntil", "-1")]
        [TestCase("bag[0].count", "99")]
        [TestCase("run.maxFloor", "11")]
        public void Bug3_ValueOutsideItsRuleRange_IsCorrupt(string path, string raw)
        {
            AssertCorrupt(Edited(path, raw), path + " = " + raw);
        }

        [TestCase("3")]
        [TestCase("0")]
        public void Bug3_BossPhaseOutsideOneAndTwo_IsCorrupt(string raw)
        {
            int boss = CreatureIndex(c => c["boss"].AsBool);
            AssertCorrupt(Edited("creatures[" + boss + "].bossPhase", raw), "boss bossPhase " + raw);
        }
    }
}
