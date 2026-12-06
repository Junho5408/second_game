using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// F-011 AC-10 light tests (AD-22: not wrapped, not Explicit — they run in verify_core and in Unity EditMode; review 037
    /// W-6): the <see cref="SecretRoomEscapeCheck"/> checker itself on the hand floor (it passes the valid floor with a secret
    /// room and reports each broken escape condition) and the 1–3 seed companion of the [Sim]
    /// <c>SecretRoomEscapeSimTests</c> on generated floors.
    /// </summary>
    public class SecretRoomEscapeTests
    {
        private static List<string> Check(HandFloor h)
        {
            FloorState f = h.Build();
            return SecretRoomEscapeCheck.Escape(f, SecretRoomEscapeCheck.SecretRoom(f));
        }

        private static bool Has(List<string> problems, string text) => problems.Exists(s => s.Contains(text));

        [Test]
        public void TheValidHandFloorEscapes()
        {
            CollectionAssert.IsEmpty(Check(HandFloor.Valid().WithSecret()));
        }

        /// <summary>The valid hand floor with a secret room, broken one way. Secret room interior (2,20)–(5,23), ring x 1..6 /
        /// y 19..24, door (3,19), reached by the corridor x = 3, y 7..18 from the entrance room. Review 037 W-4 added
        /// <c>doorCutOff</c> (the corridor cell outside the door walled → condition ③), <c>doorInsideRoom</c> (the door moved
        /// into the room, off the ring → condition ①) and <c>splitWithSideOpening</c> (the room split by the row y = 22, its
        /// halves meeting only through the ring cell (1,22) opened outside the room → condition ②: the sealed-room walk stays
        /// on the room's own cells).</summary>
        private static HandFloor Broken(string what)
        {
            HandFloor h = HandFloor.Valid().WithSecret();
            switch (what)
            {
                case "corner":
                    h.Grid.SetTile(new Pos(3, 19), Tile.Wall);
                    h.Grid.SetTile(new Pos(1, 19), Tile.SecretDoor);
                    break;
                case "split":
                    for (int y = 20; y <= 23; y++) h.Grid.SetTile(new Pos(4, y), Tile.Wall);
                    break;
                case "doorBehindPillars":
                    for (int x = 2; x <= 4; x++) h.Grid.SetTile(new Pos(x, 20), Tile.Wall);
                    break;
                case "twoDoors":
                    h.Grid.SetTile(new Pos(1, 21), Tile.SecretDoor);
                    break;
                case "doorCutOff":
                    h.Grid.SetTile(new Pos(3, 18), Tile.Wall);
                    break;
                case "doorInsideRoom":
                    h.Grid.SetTile(new Pos(3, 19), Tile.Floor);
                    h.Grid.SetTile(new Pos(3, 20), Tile.SecretDoor);
                    break;
                case "splitWithSideOpening":
                    for (int x = 2; x <= 5; x++) h.Grid.SetTile(new Pos(x, 22), Tile.Wall);
                    h.Grid.SetTile(new Pos(1, 22), Tile.Floor);
                    break;
                default:
                    throw new System.ArgumentException("unknown case " + what, nameof(what));
            }
            return h;
        }

        [TestCase("corner", "corner")]
        [TestCase("split", "cut off")]
        [TestCase("doorBehindPillars", "distance 1")]
        [TestCase("twoDoors", "secret doors 2")]
        [TestCase("doorCutOff", "unreachable from the entrance")]
        [TestCase("doorInsideRoom", "not on the secret room's ring")]
        [TestCase("splitWithSideOpening", "cut off")]
        public void EachBrokenConditionIsReported(string what, string expected)
        {
            List<string> problems = Check(Broken(what));

            Assert.IsTrue(Has(problems, expected), string.Join(" | ", problems));
        }

        /// <summary>The W-4 cases break exactly the one condition they name: every reported problem is of that kind (the
        /// cut-off door leaves all 16 room cells unreachable; the inside door is the one ring problem; the side opening leaves
        /// the 4 cells of the lower half cut off).</summary>
        [TestCase("doorCutOff", "unreachable from the entrance", 16)]
        [TestCase("doorInsideRoom", "not on the secret room's ring", 1)]
        [TestCase("splitWithSideOpening", "cut off", 4)]
        public void TheNewBrokenCasesReportOnlyTheirCondition(string what, string expected, int count)
        {
            List<string> problems = Check(Broken(what));

            Assert.AreEqual(count, problems.Count, string.Join(" | ", problems));
            Assert.IsTrue(problems.TrueForAll(s => s.Contains(expected)), string.Join(" | ", problems));
        }

        /// <summary>F-011 AC-10, light companion of the [Sim] (AD-22): seeds 1–3 (starter = seed mod 3) × floors 1–4·6–9 — every
        /// generated secret room passes the three escape conditions, and the seeds do produce at least one secret room.</summary>
        [Test]
        public void F011_AC10_GeneratedSecretRoomsEscape_Seeds1To3()
        {
            int secret = 0;
            var problems = new List<string>();
            for (uint seed = 1; seed <= 3; seed++)
            {
                List<FloorTrace> trace = GenFixtures.Trace(seed, GenFixtures.StarterFor(seed), 9);
                foreach (int fl in GenFixtures.NormalFloors)
                {
                    FloorState f = trace[fl - 1].Floor;
                    RoomInfo room = SecretRoomEscapeCheck.SecretRoom(f);
                    if (room == null) continue;
                    secret++;
                    foreach (string v in SecretRoomEscapeCheck.Escape(f, room)) problems.Add("seed " + seed + " floor " + fl + ": " + v);
                }
            }

            Assert.Greater(secret, 0, "seeds 1–3 must generate a secret room");
            CollectionAssert.IsEmpty(problems, string.Join(" | ", problems));
        }
    }
}
