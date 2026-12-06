using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>F-023 ACs that need a real wild brain acting during Travel (M1).</summary>
    public sealed class TravelWithAiTests
    {
        [Test]
        public void F023_AC03_SleepingFrostcapSeenAtTheStart_NoConditionOneStop_StopsWhenAdjacent()
        {
            var b = AiFixtures.Builder();
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec cap = b.Put("frostcap", 1, Side.Wild, 9, 1).Ai(WildAiState.Sleeping);
            b.Roll(100, 100, 100, 100, 100, 100, 100); // its seven wake rolls fail
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(9, 1)), "already seen at the start");

            s.Submit(Command.Travel(new Pos(15, 2)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(AutoStopReason.WildAdjacent, r.AutoStop);
            Assert.AreEqual(new Pos(8, 2), s.World.Hero.Pos);
            Assert.AreEqual(AiFixtures.T(7), s.World.Now);
            Assert.AreEqual(WildAiState.Sleeping, AiFixtures.C(s, cap).Ai);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining, "one wake roll per wild turn while it saw the hero (t0..t6)");
        }

        [Test]
        public void F023_AC10_AWildSeenAtTheStartLeavesAndReentersPartyVision_TravelDoesNotStop()
        {
            var b = AiFixtures.Builder();
            b.RoomKnown(15, 3);
            b.Wall((6, 2)); // hides (7,1) from the hero at (4,3) and (5,3) only
            b.Hero("sparknut", 1, 1, 3);
            PutSpec cap = b.Put("frostcap", 1, Side.Wild, 7, 1).Ai(WildAiState.Sleeping);
            b.Roll(100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100); // wake rolls fail
            GameSession s = b.Build();
            Pos wild = new Pos(7, 1);
            Assert.IsTrue(s.World.IsPartyVisible(wild), "seen at the start");

            bool left = false;
            bool back = false;
            StepResult r = s.Submit(Command.Travel(new Pos(14, 3)));
            while (r.State == SessionState.AutoActive)
            {
                bool seen = s.World.IsPartyVisible(wild);
                if (!seen) left = true;
                else if (left) back = true;
                r = s.Continue();
            }

            Assert.IsTrue(left, "it left party vision during the Travel");
            Assert.IsTrue(back, "and came back into it");
            Assert.AreEqual(AutoStopReason.Arrived, r.AutoStop);
            Assert.AreEqual(new Pos(14, 3), s.World.Hero.Pos);
            Assert.AreEqual(AiFixtures.T(13), s.World.Now);
            Assert.AreEqual(WildAiState.Sleeping, AiFixtures.C(s, cap).Ai);
        }
    }
}
