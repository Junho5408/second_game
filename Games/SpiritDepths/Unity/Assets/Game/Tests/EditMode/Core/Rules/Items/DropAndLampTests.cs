using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Items;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Gen;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Items
{
    /// <summary>R-024 wild drops (DropReward 200 → ItemRules.RollDrop) and the R-010 revival lamp (LampReviver, AD-29, AD-35).</summary>
    public class DropAndLampTests
    {
        // ---------------------------------------------------------------- install

        [Test]
        public void IC10g_TheLampIsTheReviverAndTheDropRunsAfterExperience()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            Assert.IsTrue(r.Reviver is LampReviver);
            IKillReward drop = r.KillRewards.Single(k => k is DropReward);
            Assert.AreEqual(RuleOrder.Drop, drop.Order);
            Assert.AreEqual(200, drop.Order);
            Assert.Greater(r.KillRewards.IndexOf(drop), r.KillRewards.IndexOf(r.KillRewards.Single(k => k.Order == RuleOrder.Exp)),
                "experience (100) before the drop (200)");
        }

        // ---------------------------------------------------------------- revival lamp

        /// <summary>F-001 AC-06: F-001 AC-05 with a revival lamp and the hero slowed 4 → after the same attack the run goes on,
        /// HP 12 (= floor(24 × 50 / 100)), no slow, no lamp.</summary>
        [Test]
        public void F001_AC06_TheLampRevivesTheHeroAtHalfHpWithoutBadStatuses()
        {
            var b = Builder().Room(5, 5).Bag("revival_lamp", 1).Roll(1, 100);
            b.Hero("sparknut", 1, 1, 1).Hp(1).Status("slowed", 4);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Moves();
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            World w = s.World;
            Assert.IsFalse(w.Run.Ended);
            Assert.AreEqual(RunResult.None, w.Run.Result);
            Assert.IsNull(w.Run.DeathCause);
            Assert.AreEqual(0, Of<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(0, w.Bag.Count("revival_lamp"));
            Assert.IsFalse(w.Hero.HasStatus("slowed"));
            CreatureRevivedEvent revived = Of<CreatureRevivedEvent>(r.Events).Single();
            Assert.AreEqual(12, revived.HpAfter);
            HpChangedEvent hp = Of<HpChangedEvent>(r.Events).Single(e => e.Cause == HpCause.Revive);
            Assert.AreEqual(12, hp.HpAfter);
            Assert.AreEqual(12, hp.Delta);
            List<EventKind> kinds = RuleKinds(r.Events);
            int revive = kinds.IndexOf(EventKind.CreatureRevived);
            Assert.AreEqual(EventKind.HpChanged, kinds[revive - 1], "HpChanged(Revive) → CreatureRevived");
            Assert.IsTrue(Of<StatusRemovedEvent>(r.Events).Any(e => e.StatusId == "slowed" && e.Reason == RemoveReason.Revive));
            Assert.AreEqual(0, Of<CreatureFaintedEvent>(r.Events).Count(e => e.Id == w.Hero.Id), "no faint event for a revived hero");
            Assert.AreNotEqual(SessionState.RunEnded, s.State);
        }

        [Test]
        public void ALightOutFaintWithALampRevivesAndTheRunGoesOn()
        {
            var b = Builder().Room(5, 5).Light(0).Time(4).Bag("revival_lamp", 1);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(RunResult.None, s.World.Run.Result);
            Assert.IsNull(s.World.Run.DeathCause);
            Assert.AreEqual(12, s.World.Hero.Hp, "floor(24 × 50 / 100)");
            Assert.AreEqual(0, Of<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [Test]
        public void ASpikeTrapFaintWithALampRevives_NoRunEnd()
        {
            var b = Builder().Room(5, 5).Trap("trap_spike", 2, 1, true).Bag("revival_lamp", 2);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(RunResult.None, s.World.Run.Result);
            Assert.AreEqual(12, s.World.Hero.Hp, "floor(24 × 50 / 100)");
            Assert.AreEqual(1, s.World.Bag.Count("revival_lamp"), "one lamp per faint");
            Assert.AreEqual(0, Of<RunEndedEvent>(r.Events).Count);
        }

        /// <summary>AD-29: the HP share comes from items.json revival_lamp.params.hpPct (here 30 instead of 50).</summary>
        [Test]
        public void AD29_TheLampReadsHpPctFromTheItemData()
        {
            ContentDb db = GenFixtures.DbWith("items", "items[3].params.hpPct", "30");
            Assert.AreEqual("revival_lamp", db.ItemList[3].Id);
            var b = new ScenarioBuilder(db, RuleSetFactory.CreateDefault()).Room(5, 5).Bag("revival_lamp", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.World.Hero.Hp = 0; // as Combat leaves it before asking the reviver

            Assert.IsTrue(new LampReviver().TryRevive(s.World, s.World.Hero));
            Assert.AreEqual(7, s.World.Hero.Hp, "floor(24 × 30 / 100)");
        }

        [Test]
        public void WithoutALampTryReviveIsFalseAndChangesNothing()
        {
            var b = Builder().Room(5, 5).Bag("dew_heal", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            string before = s.Fingerprint();

            Assert.IsFalse(new LampReviver().TryRevive(s.World, s.World.Hero));
            Assert.AreEqual(before, s.Fingerprint());
        }

        // ---------------------------------------------------------------- drops

        /// <summary>F-005 AC-15 (a): cinder_nip on an adjacent clodpup with HP 1, Roll(1, 100, 5) → it faints, no effect roll; the
        /// third value 5 is the drop roll (≤ 10) → one drop on its cell.</summary>
        [Test]
        public void F005_AC15a_TheThirdRollIsTheDropRoll()
        {
            var b = Builder().Room(5, 5).Roll(1, 100, 5);
            b.Hero("sparknut", 5, 1, 1).Moves("cinder_nip");
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(1).Ai(WildAiState.Hunting);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1)));

            Assert.AreEqual(1, Of<CreatureFaintedEvent>(r.Events).Count);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining, "hit, variance, drop — no effect roll");
            Assert.IsFalse(Of<StatusAppliedEvent>(r.Events).Any(e => e.StatusId == "burn"));
            ItemPlacedEvent loot = Of<ItemPlacedEvent>(r.Events).Single();
            Assert.AreEqual(PlaceReason.Loot, loot.Reason);
            Assert.AreEqual(new Pos(2, 1), loot.Cell);
            Assert.AreEqual(1, loot.Count);
            Assert.AreEqual(loot.ItemId, s.World.Floor.PileAt(new Pos(2, 1)).Top.ItemId);
            List<EventKind> kinds = RuleKinds(r.Events);
            Assert.Less(kinds.IndexOf(EventKind.ExpGained), kinds.IndexOf(EventKind.ItemPlaced), "experience before the drop");
        }

        [Test]
        public void ADropRollAboveTenDropsNothing()
        {
            var b = Builder().Room(5, 5).Roll(1, 100, 11);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(1).Ai(WildAiState.Hunting);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(1, Of<CreatureFaintedEvent>(r.Events).Count);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
            Assert.AreEqual(0, Of<ItemPlacedEvent>(r.Events).Count);
            Assert.IsNull(s.World.Floor.PileAt(new Pos(2, 1)));
        }

        [Test]
        public void SummonsAndBossesNeverRollForADrop()
        {
            var b = Builder().Room(9, 9).Roll(1, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec summon = b.Put("clodpup", 5, Side.Wild, 5, 5).Summon().Ai(WildAiState.Sleeping).Next(100);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 7, 7).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            ItemRules.RollDrop(w, w.Get(summon.Id));
            ItemRules.RollDrop(w, w.Get(boss.Id));

            Assert.AreEqual(2, w.Progress.ForcedRemaining, "no roll");
            Assert.AreEqual(0, w.Floor.Piles.Count);
        }

        /// <summary>F-015 AC-07 (light, the full 5,000 kills are DropSimTests): 2,000 drop rolls on a fixed seed land in 8~12 %.</summary>
        [Test]
        public void F015_AC07_Light_DropRateIsAboutTenPercent()
        {
            var b = Builder().Room(9, 9).Seed(7);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = w.Get(wild.Id);
            w.TakeEvents();

            const int Rolls = 2000;
            for (int i = 0; i < Rolls; i++) ItemRules.RollDrop(w, c);

            int drops = Of<ItemPlacedEvent>(w.TakeEvents()).Count;
            Assert.That(drops, Is.InRange(Rolls * 8 / 100, Rolls * 12 / 100), drops + " drops");
        }

        /// <summary>F-015 AC-09: the drop decks are separate from the generation decks — 15 drops of a new run give the
        /// categories dew 6, charm 5, fruit 2, ribbon 1, knot 1; and however many drops floor 1 had, floor 2's generated items
        /// (kind and cell) are the same.</summary>
        [Test]
        public void F015_AC09_DropDecksAreSeparateFromGenerationDecks()
        {
            GameSession s = GameSession.NewRun(Db, 5, "puddlit", RuleSetFactory.CreateDefault());
            World w = s.World;
            Pos cell = FreeCellNear(w, w.Hero.Pos);
            PutSpec spawned = s.Testing.Spawn("clodpup", 1, Side.Wild, cell.X, cell.Y);
            Creature c = w.Get(spawned.Id);
            w.TakeEvents();
            int[] ones = Enumerable.Repeat(1, 15).ToArray();
            w.Progress.Force(ones);

            for (int i = 0; i < 15; i++) ItemRules.RollDrop(w, c);

            var categories = new Dictionary<ItemCategory, int>();
            foreach (ItemPlacedEvent e in Of<ItemPlacedEvent>(w.TakeEvents()))
            {
                ItemCategory k = Db.Item(e.ItemId).Category;
                categories[k] = categories.TryGetValue(k, out int n) ? n + 1 : 1;
            }
            Assert.AreEqual(6, categories[ItemCategory.Dew]);
            Assert.AreEqual(5, categories[ItemCategory.Charm]);
            Assert.AreEqual(2, categories[ItemCategory.Fruit]);
            Assert.AreEqual(1, categories[ItemCategory.Ribbon]);
            Assert.AreEqual(1, categories[ItemCategory.Knot]);

            // Floor 2 is the same with or without those drops.
            w.Hero.Pos = w.Floor.StairsDown.Value;
            Assert.IsTrue(s.Submit(Command.Descend()).Accepted);
            GameSession plain = GameSession.NewRun(Db, 5, "puddlit", RuleSetFactory.CreateDefault());
            plain.World.Hero.Pos = plain.World.Floor.StairsDown.Value;
            Assert.IsTrue(plain.Submit(Command.Descend()).Accepted);
            Assert.AreEqual(GenFixtures.Signature(plain.World.Floor, GenFixtures.WildsOf(plain.World)),
                GenFixtures.Signature(w.Floor, GenFixtures.WildsOf(w)));
        }

        [Test]
        public void ADropRollWithoutDropDecksRollsButPlacesNothing()
        {
            var b = Builder().Room(5, 5).Roll(1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 4).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            w.DropDecks = new ItemDeckState();

            ItemRules.RollDrop(w, w.Get(wild.Id));

            Assert.AreEqual(0, w.Progress.ForcedRemaining, "the roll is made");
            Assert.AreEqual(0, w.Floor.Piles.Count);
        }

        /// <summary>A free floor cell next to <paramref name="p"/> (fixed direction order).</summary>
        internal static Pos FreeCellNear(World w, Pos p)
        {
            foreach (Dir d in new[] { Dir.N, Dir.E, Dir.S, Dir.W, Dir.NE, Dir.SE, Dir.SW, Dir.NW })
            {
                Pos q = p.Step(d);
                if (w.Floor.Grid.InBounds(q) && Tiles.IsFloorLike(w.Floor.Grid[q]) && w.CreatureAt(q) == null && w.Floor.TrapAt(q) == null)
                    return q;
            }
            Assert.Fail("no free cell next to " + p);
            return p;
        }
    }
}
