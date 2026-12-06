using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Gen;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Items
{
    /// <summary>
    /// F-011 AC-02 (full, with P09 installed): (seed 7, puddlit, floor 3) generated twice is the same, and floors 1–2 played
    /// differently — kills, drops, item use and elapsed time all differ — still lead to the same floor 3 (tiles, traps,
    /// items, wilds), equal to <see cref="GenPreview"/>. Kills use the default rule set (experience 100 → drop 200 rolls on
    /// the Progress stream); the floor generator has its own stream. The hero is put on the down stairs through the internal
    /// Creature.Pos setter (AD-21), as in the P07 _Part test.
    /// </summary>
    public class FloorDeterminismTests
    {
        private const uint Seed = 7;
        private const string Starter = "puddlit";

        private sealed class Play
        {
            internal GameSession Session;
            internal int Kills;
            internal int Drops;
            internal int ItemsUsed;
        }

        [Test]
        public void F011_AC02_KillsDropsAndItemUseOnFloorsOneAndTwoDoNotChangeFloorThree()
        {
            Play a = Run(kill: true, waits: 2);
            Play b = Run(kill: false, waits: 9);
            IReadOnlyList<PreviewFloor> preview = GenPreview.Generate(Db, GenFixtures.GenRules(), Seed, Starter, 3);
            IReadOnlyList<PreviewFloor> again = GenPreview.Generate(Db, RuleSetFactory.CreateDefault(), Seed, Starter, 3);

            Assert.AreEqual(3, a.Session.World.Floor.Number);
            Assert.AreEqual(3, b.Session.World.Floor.Number);
            Assert.AreEqual(2, a.Kills);
            Assert.AreEqual(0, b.Kills);
            Assert.AreEqual(1, a.Drops, "floor 1 kill dropped, floor 2 kill did not");
            Assert.AreEqual(0, b.Drops);
            Assert.AreNotEqual(a.ItemsUsed, b.ItemsUsed);
            Assert.AreNotEqual(a.Session.World.Now, b.Session.World.Now);

            string sa = GenFixtures.Signature(a.Session.World.Floor, GenFixtures.WildsOf(a.Session.World));
            string sb = GenFixtures.Signature(b.Session.World.Floor, GenFixtures.WildsOf(b.Session.World));
            Assert.AreEqual(sa, sb);
            Assert.AreEqual(GenFixtures.Signature(preview[2].Floor, preview[2].Wilds), sa);
            Assert.AreEqual(GenFixtures.Signature(preview[2].Floor, preview[2].Wilds), GenFixtures.Signature(again[2].Floor, again[2].Wilds),
                "generated twice → the same floor");
        }

        private static Play Run(bool kill, int waits)
        {
            var p = new Play { Session = GameSession.NewRun(Db, Seed, Starter, RuleSetFactory.CreateDefault()) };
            GameSession s = p.Session;
            for (int floor = 1; floor <= 2; floor++)
            {
                World w = s.World;
                if (kill)
                {
                    Dir d = FreeDirection(w, w.Hero.Pos);
                    Pos cell = w.Hero.Pos.Step(d);
                    s.Testing.Spawn("clodpup", 1, Side.Wild, cell.X, cell.Y).Hp(1).Ai(WildAiState.Hunting);
                    s.Testing.Roll(1, 100, floor == 1 ? 1 : 100); // hit, variance, drop roll (floor 1: ≤ 10)
                    StepResult r = s.Submit(Command.Move(d));
                    Assert.IsTrue(r.Accepted, "bump on floor " + floor);
                    p.Kills += Of<CreatureFaintedEvent>(r.Events).Count;
                    p.Drops += Of<ItemPlacedEvent>(r.Events).FindAll(e => e.Reason == PlaceReason.Loot).Count;
                    if (floor == 1)
                    {
                        int slot = SlotOf(w, "small_glow_fruit");
                        Assert.IsTrue(s.Submit(Command.UseItem(slot)).Accepted, "eat the start fruit");
                        p.ItemsUsed++;
                    }
                }
                if (s.State == SessionState.AwaitingCommand) s.Testing.Repeat(Command.Wait(), waits);
                Assert.AreEqual(SessionState.AwaitingCommand, s.State, "floor " + floor + " still playable");
                w.Hero.Pos = w.Floor.StairsDown.Value;
                Assert.IsTrue(s.Submit(Command.Descend()).Accepted, "descend from floor " + floor);
            }
            return p;
        }

        private static int SlotOf(World w, string itemId)
        {
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] != null && w.Bag[i].ItemId == itemId) return i;
            }
            Assert.Fail(itemId + " not in the bag");
            return -1;
        }

        private static Dir FreeDirection(World w, Pos p)
        {
            foreach (Dir d in new[] { Dir.N, Dir.E, Dir.S, Dir.W, Dir.NE, Dir.SE, Dir.SW, Dir.NW })
            {
                Pos q = p.Step(d);
                if (w.Floor.Grid.InBounds(q) && Tiles.IsFloorLike(w.Floor.Grid[q]) && w.CreatureAt(q) == null && w.Floor.TrapAt(q) == null)
                    return d;
            }
            Assert.Fail("no free cell next to " + p);
            return Dir.N;
        }
    }
}
