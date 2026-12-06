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

        /// <summary>Secret room interior (2,20)–(5,23), ring x 1..6 / y 19..24, door (3,19).</summary>
        [TestCase("corner", "corner")]
        [TestCase("split", "cut off")]
        [TestCase("doorBehindPillars", "distance 1")]
        [TestCase("twoDoors", "secret doors 2")]
        public void EachBrokenConditionIsReported(string what, string expected)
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
            }

            List<string> problems = Check(h);

            Assert.IsTrue(Has(problems, expected), string.Join(" | ", problems));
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
