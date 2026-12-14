using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Commands
{
    /// <summary>IC-19a 058 surface (AD-81): <c>Command.Pickup</c>, <c>Move(Dir, bool)</c> and its <c>ToString</c>; old forms unchanged.</summary>
    public class CommandPickupTests
    {
        [Test]
        public void IC19a_MoveWithPickupHasItsOwnToString()
        {
            Command c = Command.Move(Dir.E, true);
            Assert.AreEqual(CommandKind.Move, c.Kind);
            Assert.AreEqual(Dir.E, c.Dir);
            Assert.IsTrue(c.Pickup);
            Assert.AreEqual("Move(E,pickup)", c.ToString());
            Assert.AreEqual("Move(NW,pickup)", Command.Move(Dir.NW, true).ToString());
        }

        [Test]
        public void IC19a_PlainMoveKeepsItsMeaningAndText()
        {
            Assert.IsFalse(Command.Move(Dir.E).Pickup, "Move(d) = Move(d, false)");
            Assert.AreEqual("Move(E)", Command.Move(Dir.E).ToString());
            Command f = Command.Move(Dir.S, false);
            Assert.IsFalse(f.Pickup);
            Assert.AreEqual("Move(S)", f.ToString());
        }

        [Test]
        public void IC19a_OtherKindsNeverPickUp()
        {
            Assert.IsFalse(Command.Wait().Pickup);
            Assert.IsFalse(Command.PickUp().Pickup);
            Assert.IsFalse(Command.Travel(new Pos(4, 2)).Pickup);
            Assert.IsFalse(Command.UseMove(1).Pickup);
            Assert.AreEqual("Travel((4,2))", Command.Travel(new Pos(4, 2)).ToString(), "existing formats unchanged");
            Assert.AreEqual("Wait()", Command.Wait().ToString());
            Assert.AreEqual("UseMove(1)", Command.UseMove(1).ToString());
        }
    }
}
