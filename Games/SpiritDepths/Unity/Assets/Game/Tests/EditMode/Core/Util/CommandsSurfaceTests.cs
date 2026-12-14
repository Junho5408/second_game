using System;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Util
{
    /// <summary>IC-04 surface: every command factory sets its kind and fields; ToString forms; enums in contract order.
    /// (Lives in GT/Util because P01's test scope has no GT/Commands folder.)</summary>
    public class CommandsSurfaceTests
    {
        [Test]
        public void IC04_CommandKindOrder()
        {
            CollectionAssert.AreEqual(new[]
            {
                "Move", "UseMove", "Wait", "Rest", "Search", "PickUp", "UseItem", "ChooseItemTarget", "Throw", "Drop",
                "Equip", "Unequip", "Descend", "Travel", "SetPartyMode", "Focus", "Release", "LearnChoice",
                "Approach", // SPIRITDEPTHS-059 (IC-19a): appended last, earlier values unchanged
            }, Enum.GetNames(typeof(CommandKind)));
            CollectionAssert.AreEqual(new[] { "Follow", "Fight", "Hold" }, Enum.GetNames(typeof(PartyMode)));
        }

        [Test]
        public void IC04_RejectReasonOrder()
        {
            CollectionAssert.AreEqual(new[]
            {
                "None", "Blocked", "Icebound", "NoTarget", "OnCooldown", "NoMove", "NotRecruitable", "PartyFull", "BagFull", "NothingHere",
                "NotOnStairs", "NoPath", "EnemyInSight", "LearnPending", "ItemChoicePending", "RunEnded", "InvalidItemTarget",
                "NoChoicePending", "InvalidChoice", "NotSupported",
            }, Enum.GetNames(typeof(RejectReason)));
            Assert.AreEqual(0, (int)RejectReason.None);
        }

        [Test]
        public void IC04_EveryFactorySetsItsKindAndFields()
        {
            Command c = Command.Move(Dir.SW);
            Assert.AreEqual(CommandKind.Move, c.Kind);
            Assert.AreEqual(Dir.SW, c.Dir);

            c = Command.UseMove(2, new Pos(4, 2));
            Assert.AreEqual(CommandKind.UseMove, c.Kind);
            Assert.AreEqual(2, c.Slot);
            Assert.AreEqual(new Pos(4, 2), c.Cell);
            Assert.IsNull(Command.UseMove(1).Cell);

            Assert.AreEqual(CommandKind.Wait, Command.Wait().Kind);
            Assert.AreEqual(CommandKind.Rest, Command.Rest().Kind);
            Assert.AreEqual(CommandKind.Search, Command.Search().Kind);
            Assert.AreEqual(CommandKind.PickUp, Command.PickUp().Kind);
            Assert.AreEqual(CommandKind.Descend, Command.Descend().Kind);

            c = Command.UseItem(3, TargetRef.Creature(5));
            Assert.AreEqual(CommandKind.UseItem, c.Kind);
            Assert.AreEqual(3, c.BagSlot);
            Assert.AreEqual(TargetKind.Creature, c.Target.Kind);
            Assert.AreEqual(5, c.Target.CreatureId);
            Assert.AreEqual(TargetKind.None, Command.UseItem(0).Target.Kind);
            Assert.AreEqual(new Pos(1, 1), Command.UseItem(0, TargetRef.At(new Pos(1, 1))).Target.Cell);

            c = Command.ChooseItemTarget(ChoiceRef.ItemKind("dew_heal"));
            Assert.AreEqual(CommandKind.ChooseItemTarget, c.Kind);
            Assert.AreEqual(ChoiceKind.ItemKind, c.Choice.Kind);
            Assert.AreEqual("dew_heal", c.Choice.ItemId);

            c = Command.Throw(4, new Pos(6, 1));
            Assert.AreEqual(CommandKind.Throw, c.Kind);
            Assert.AreEqual(4, c.BagSlot);
            Assert.AreEqual(new Pos(6, 1), c.Cell);

            c = Command.Drop(15);
            Assert.AreEqual(CommandKind.Drop, c.Kind);
            Assert.AreEqual(15, c.BagSlot);

            c = Command.Equip(2, 9);
            Assert.AreEqual(CommandKind.Equip, c.Kind);
            Assert.AreEqual(2, c.BagSlot);
            Assert.AreEqual(9, c.CreatureId);

            c = Command.Unequip(9);
            Assert.AreEqual(CommandKind.Unequip, c.Kind);
            Assert.AreEqual(9, c.CreatureId);

            c = Command.Travel(new Pos(7, 8));
            Assert.AreEqual(CommandKind.Travel, c.Kind);
            Assert.AreEqual(new Pos(7, 8), c.Cell);

            c = Command.SetPartyMode(PartyMode.Hold);
            Assert.AreEqual(CommandKind.SetPartyMode, c.Kind);
            Assert.AreEqual(PartyMode.Hold, c.Mode);

            c = Command.Focus(12);
            Assert.AreEqual(CommandKind.Focus, c.Kind);
            Assert.AreEqual(12, c.CreatureId);

            c = Command.Release(3);
            Assert.AreEqual(CommandKind.Release, c.Kind);
            Assert.AreEqual(3, c.CreatureId);

            c = Command.LearnChoice(1, Command.LearnSkip);
            Assert.AreEqual(CommandKind.LearnChoice, c.Kind);
            Assert.AreEqual(1, c.CreatureId);
            Assert.AreEqual(0, c.Slot);

            // Review L-04: a real slot is kept too.
            c = Command.LearnChoice(1, 2);
            Assert.AreEqual(2, c.Slot);
            Assert.AreEqual(1, c.CreatureId);
        }

        [Test]
        public void IC04_UnusedFieldsAreNeutral()
        {
            Command c = Command.Wait();
            Assert.AreEqual(-1, c.Slot);
            Assert.AreEqual(-1, c.BagSlot);
            Assert.AreEqual(-1, c.CreatureId);
            Assert.IsNull(c.Cell);
            Assert.AreEqual(TargetKind.None, c.Target.Kind);
        }

        [Test]
        public void IC04_CommandToString()
        {
            Assert.AreEqual("Move(E)", Command.Move(Dir.E).ToString());
            Assert.AreEqual("UseMove(1,(4,2))", Command.UseMove(1, new Pos(4, 2)).ToString());
            Assert.AreEqual("UseMove(3)", Command.UseMove(3).ToString());
            Assert.AreEqual("Wait()", Command.Wait().ToString());
            Assert.AreEqual("UseItem(3,#5)", Command.UseItem(3, TargetRef.Creature(5)).ToString());
            Assert.AreEqual("UseItem(0)", Command.UseItem(0).ToString());
            Assert.AreEqual("ChooseItemTarget(dew_heal)", Command.ChooseItemTarget(ChoiceRef.ItemKind("dew_heal")).ToString());
            Assert.AreEqual("ChooseItemTarget(#2)", Command.ChooseItemTarget(ChoiceRef.Creature(2)).ToString());
            Assert.AreEqual("Throw(3,(4,2))", Command.Throw(3, new Pos(4, 2)).ToString());
            Assert.AreEqual("Equip(3,#1)", Command.Equip(3, 1).ToString());
            Assert.AreEqual("Unequip(#1)", Command.Unequip(1).ToString());
            Assert.AreEqual("Travel((4,2))", Command.Travel(new Pos(4, 2)).ToString());
            Assert.AreEqual("SetPartyMode(Fight)", Command.SetPartyMode(PartyMode.Fight).ToString());
            Assert.AreEqual("LearnChoice(#1,0)", Command.LearnChoice(1, Command.LearnSkip).ToString());
            Assert.AreEqual("LearnChoice(#1,2)", Command.LearnChoice(1, 2).ToString());
        }

        [Test]
        public void IC04_TargetAndChoiceRefs()
        {
            Assert.AreEqual(TargetKind.None, TargetRef.None.Kind);
            Assert.AreEqual(TargetKind.None, default(TargetRef).Kind);
            Assert.AreEqual(TargetKind.Cell, TargetRef.At(new Pos(2, 3)).Kind);
            Assert.AreEqual(ChoiceRef.Creature(4), ChoiceRef.Creature(4));
            Assert.AreNotEqual(ChoiceRef.Creature(4), ChoiceRef.Creature(5));
            Assert.IsTrue(ChoiceRef.ItemKind("a") == ChoiceRef.ItemKind("a"));
            Assert.IsTrue(ChoiceRef.ItemKind("a") != ChoiceRef.Creature(0));
            Assert.AreEqual(ChoiceRef.ItemKind("a").GetHashCode(), ChoiceRef.ItemKind("a").GetHashCode());
            Assert.Throws<ArgumentNullException>(() => ChoiceRef.ItemKind(null));
        }
    }
}
