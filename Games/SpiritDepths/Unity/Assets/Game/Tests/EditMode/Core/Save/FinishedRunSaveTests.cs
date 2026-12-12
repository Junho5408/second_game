using System.Text.RegularExpressions;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Save
{
    /// <summary>
    /// F-019 AC-11 [Core] (R-028 "포기", AD-57, review 048 W-2, review 047 W-3) on the real persistence (P10 codec installed by
    /// <see cref="GameHost"/>'s HostWiring) over a <see cref="MemorySaveStore"/> and real content (<see cref="TestContent.Db"/>).
    /// Moved here from the PlayMode MenuTests by SPIRITDEPTHS-053 so verify_core.sh runs it; the assertions are unchanged.
    /// </summary>
    public class FinishedRunSaveTests
    {
        /// <summary>
        /// F-019 AC-11 [Core] — the full assertion set. A run saved on floor 3 whose result is edited to victory (a finished
        /// run): continue fails, the records (total runs, wins, recent runs) are unchanged and the save stays; "new run" from
        /// the same save → records unchanged (a finished run is no abandon), the save replaced, the new run on floor 1.
        /// </summary>
        [Test]
        public void F019_AC11_AFloorThreeRunEditedToVictoryIsNeitherResumedNorRecorded()
        {
            ContentDb db = TestContent.Db;
            var store = new MemorySaveStore();
            var first = new GameHost(db, store);
            first.NewRun(11, "sparknut");
            first.NewRun(12, "puddlit");   // the first run becomes an abandon record: the records are not empty
            Profile p0 = first.Profile;
            Assert.AreEqual(1, p0.TotalRuns, "premise: one record");
            int wins = p0.Wins, recent = p0.Recent.Count;
            RunResult recent0 = p0.Recent[0].Result;

            GameSession floor3 = ScenarioBuilder.FromNewRun(db, 21, "frostbun", 3).Build();
            Assert.AreEqual(3, floor3.World.Floor.Number, "premise: floor 3");
            string json = first.Persistence.EncodeRun(floor3.World);
            var result = new Regex("\"result\"\\s*:\\s*\"none\"");
            Assert.AreEqual(1, result.Matches(json).Count, "premise: one run result in the save");
            string edited = result.Replace(json, "\"result\": \"victory\"");
            first.CloseRun();
            store.WriteRun(edited);

            // Continue → fails; nothing recorded; the save stays.
            var host = new GameHost(db, store);
            string profileBefore = store.ReadProfile();
            LoadResult r = host.ContinueRun();
            Assert.IsFalse(r.Ok, "a finished run is not resumed");
            Assert.IsNull(host.Session);
            Assert.AreEqual(1, host.Profile.TotalRuns, "total runs unchanged");
            Assert.AreEqual(wins, host.Profile.Wins, "wins unchanged (no victory record)");
            Assert.AreEqual(recent, host.Profile.Recent.Count, "recent runs unchanged");
            Assert.AreEqual(recent0, host.Profile.Recent[0].Result);
            Assert.AreEqual(profileBefore, store.ReadProfile(), "the profile file is not rewritten");
            Assert.IsTrue(store.HasRun, "the save stays");
            Assert.AreEqual(edited, store.ReadRun());

            // New run from the same save → no record, the save replaced by the new run on floor 1.
            host.NewRun(31, "sparknut");
            Assert.AreEqual(1, host.Profile.TotalRuns, "a finished run is not recorded as an abandon");
            Assert.AreEqual(wins, host.Profile.Wins);
            Assert.AreEqual(recent, host.Profile.Recent.Count);
            Assert.AreEqual(recent0, host.Profile.Recent[0].Result);
            Assert.AreEqual(1, host.Session.World.Floor.Number, "the new run starts on floor 1");
            Assert.AreEqual("sparknut", host.Session.World.Run.StarterId);
            Assert.IsTrue(store.HasRun);
            Assert.AreNotEqual(edited, store.ReadRun(), "the save was replaced");
            LoadResult saved = host.Persistence.DecodeRun(store.ReadRun(), db, host.Rules);
            Assert.IsTrue(saved.Ok, saved.Message);
            Assert.AreEqual(1, saved.World.Floor.Number, "the new save is the floor-1 run");
        }
    }
}
