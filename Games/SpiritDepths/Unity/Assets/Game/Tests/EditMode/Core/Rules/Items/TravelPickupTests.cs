using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Items
{
    /// <summary>F-023 Travel arrival and the automatic PickUp with the default rules (PickUp handler installed): AC-05 and the
    /// pickup parts of AC-12 (029), plus review 030 W-1 — the condition-1 scenario of Qa029 repeated with the handler
    /// installed, so that "no automatic pickup" can actually fail.</summary>
    public class TravelPickupTests
    {
        private static ScenarioBuilder Corridor(bool frostcap, bool fullBag)
        {
            var b = Builder().RoomKnown(15, 3).Item(5, 2, "dew_heal");
            if (fullBag) b.FillBag("bond_ribbon");
            b.Hero("sparknut", 1, 1, 2);
            if (frostcap) b.Put("frostcap", 1, Side.Wild, 13, 2).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>F-023 AC-05: the destination is an item cell → arrival, then PickUp automatically (+1.0).</summary>
        [Test]
        public void F023_AC05_ArrivalOnAnItemCellPicksItUp()
        {
            var b = Builder().RoomKnown(9, 3).Item(4, 2, "glow_fruit");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(4, 2)));

            Assert.AreEqual(new Pos(4, 2), s.World.Hero.Pos);
            Assert.AreEqual(1, s.World.Bag.Count("glow_fruit"));
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now, "3 steps + 1.0 pickup");
            Assert.AreEqual(AutoStopReason.Arrived, Of<AutoStoppedEvent>(events).Single().Reason);
            Assert.AreEqual(1, Of<ItemPickedUpEvent>(events).Count);
        }

        /// <summary>
        /// Review 030 W-1 / F-023 AC-12 (condition 1 on the arrival step, PickUp handler installed): the frostcap is first seen
        /// from (5,2) → stop as NewWildSeen at time 4, no automatic pickup (the dew stays, the bag is unchanged). Then a manual
        /// PickUp → bag +1, time 5.
        /// </summary>
        [Test]
        public void F023_AC12_W1_Condition1BeatsArrivalAndNothingIsPickedUp()
        {
            GameSession s = Corridor(true, false).Build();
            Assert.IsTrue(s.World.Rules.CommandHandlers.ContainsKey(CommandKind.PickUp), "the handler is installed");

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(5, 2)));

            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now);
            Assert.AreEqual(AutoStopReason.NewWildSeen, Of<AutoStoppedEvent>(events).Single().Reason);
            Assert.AreEqual(AutoStopReason.NewWildSeen, s.LastResult.AutoStop);
            Assert.AreEqual(0, Of<ItemPickedUpEvent>(events).Count, "no automatic pickup");
            Assert.AreEqual("dew_heal", s.World.Floor.PileAt(new Pos(5, 2)).Top.ItemId);
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"));

            StepResult pick = s.Submit(Command.PickUp());
            Assert.IsTrue(pick.Accepted);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"));
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
        }

        /// <summary>F-023 AC-12: without the frostcap → "arrival" and the pickup (time 5).</summary>
        [Test]
        public void F023_AC12_WithoutTheWildArrivalAndPickupAtTimeFive()
        {
            GameSession s = Corridor(false, false).Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(5, 2)));

            Assert.AreEqual(AutoStopReason.Arrived, Of<AutoStoppedEvent>(events).Single().Reason);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"));
            Assert.IsNull(s.World.Floor.PileAt(new Pos(5, 2)));
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
        }

        /// <summary>F-023 AC-12: without the frostcap and with a full bag (no dew slot) → "arrival", the pickup is rejected
        /// (BagFull — only the reason remains), time 4.</summary>
        [Test]
        public void F023_AC12_FullBagArrivalLeavesOnlyTheRejection()
        {
            GameSession s = Corridor(false, true).Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(5, 2)));

            Assert.AreEqual(AutoStopReason.Arrived, Of<AutoStoppedEvent>(events).Single().Reason);
            CommandRejectedEvent rejected = Of<CommandRejectedEvent>(events).Single();
            Assert.AreEqual(RejectReason.BagFull, rejected.Reason);
            Assert.AreEqual(0, Of<ItemPickedUpEvent>(events).Count);
            Assert.AreEqual("dew_heal", s.World.Floor.PileAt(new Pos(5, 2)).Top.ItemId);
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now);
        }
    }
}
