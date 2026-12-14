using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Commands
{
    /// <summary>IC-19a 059 surface (AD-72): <c>Command.Travel(Pos, bool)</c> with <c>ThenDescend</c>, <c>Command.Approach(int)</c>
    /// and their <c>ToString</c>; the old forms keep their fields and texts.</summary>
    public class CommandTravelApproachTests
    {
        [Test]
        public void IC19a_TravelThenDescend()
        {
            Command c = Command.Travel(new Pos(4, 2), true);
            Assert.AreEqual(CommandKind.Travel, c.Kind);
            Assert.AreEqual(new Pos(4, 2), c.Cell);
            Assert.IsTrue(c.ThenDescend);
            Assert.IsFalse(c.Pickup);
            Assert.AreEqual("Travel((4,2),descend)", c.ToString());
        }

        [Test]
        public void IC19a_PlainTravelDoesNotDescend()
        {
            Assert.IsFalse(Command.Travel(new Pos(4, 2)).ThenDescend, "Travel(cell) = Travel(cell, false)");
            Command f = Command.Travel(new Pos(4, 2), false);
            Assert.IsFalse(f.ThenDescend);
            Assert.AreEqual("Travel((4,2))", f.ToString());
            Assert.AreEqual("Travel((4,2))", Command.Travel(new Pos(4, 2)).ToString());
        }

        [Test]
        public void IC19a_Approach()
        {
            Command c = Command.Approach(7);
            Assert.AreEqual(CommandKind.Approach, c.Kind);
            Assert.AreEqual(7, c.CreatureId);
            Assert.IsFalse(c.ThenDescend);
            Assert.IsFalse(c.Pickup);
            Assert.AreEqual("Approach(#7)", c.ToString());
        }

        [Test]
        public void IC19a_OtherKindsNeverDescend()
        {
            Assert.IsFalse(Command.Move(Dir.E).ThenDescend);
            Assert.IsFalse(Command.Move(Dir.E, true).ThenDescend);
            Assert.IsFalse(Command.Wait().ThenDescend);
            Assert.IsFalse(Command.Rest().ThenDescend);
            Assert.IsFalse(Command.Descend().ThenDescend);
            Assert.AreEqual("Rest()", Command.Rest().ToString(), "existing formats unchanged");
            Assert.AreEqual("Descend()", Command.Descend().ToString());
        }
    }
}
