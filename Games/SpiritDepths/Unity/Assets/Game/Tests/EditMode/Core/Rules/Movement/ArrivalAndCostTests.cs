using System;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Movement
{
    /// <summary>R-019 arrival placement, ActionClock (R-002 costs), move policies (AD-09), hero Move checks (R-003).</summary>
    public class ArrivalAndCostTests
    {
        [Test]
        public void R019_AlliesByWalkDistanceThenD2ThenYThenX_SkippingTrapsAndCreatures()
        {
            // Entrance (1,1); walls (1,2),(2,2); hidden trap on (2,1) — the only walk-1 cell.
            // Walk 2: (3,1) d²4, (3,2) d²5. (1,3) has d²4 but walk 4 → never before walk-2 cells.
            var b = MovementFixtures.SessionOnly();
            b.Room(5, 5).Wall((1, 2), (2, 2)).Trap("trap_spike", 2, 1, hidden: true);
            b.Hero("sparknut", 1, 5, 5);
            PutSpec first = b.Put("clodpup", 1, Side.Ally, 4, 5).Next(50);
            PutSpec second = b.Put("frostcap", 1, Side.Ally, 3, 5).Next(50);
            GameSession s = b.BuildWithoutStart();
            World w = s.World;
            w.Floor.Arrival = new Pos(1, 1); // internal API: the entrance of a built room is the hero's cell (AD-21)

            MovementRules.PlaceArrivals(w);

            Assert.AreEqual(new Pos(1, 1), w.Hero.Pos);
            Assert.AreEqual(new Pos(3, 1), w.Get(first.Id).Pos);
            Assert.AreEqual(new Pos(3, 2), w.Get(second.Id).Pos);
            var moved = MovementFixtures.Events<CreatureMovedEvent>(w.TakeEvents());
            Assert.AreEqual(3, moved.Count);
            Assert.AreEqual(MoveKind.Place, moved[0].How);
            Assert.AreEqual(1, moved[0].Id, "hero first, then allies in recruit order");
            Assert.AreEqual(first.Id, moved[1].Id);
            Assert.AreEqual(second.Id, moved[2].Id);
        }

        [Test]
        public void R019_TiesOnWalkAndD2GoToTheSmallerYThenX()
        {
            var b = MovementFixtures.SessionOnly();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec a1 = b.Put("clodpup", 1, Side.Ally, 5, 5).Next(50);
            PutSpec a2 = b.Put("frostcap", 1, Side.Ally, 5, 4).Next(50);
            GameSession s = b.BuildWithoutStart();
            World w = s.World;
            w.Floor.Arrival = new Pos(3, 3);

            MovementRules.PlaceArrivals(w);

            Assert.AreEqual(new Pos(3, 3), w.Hero.Pos);
            Assert.AreEqual(new Pos(3, 2), w.Get(a1.Id).Pos, "walk 1, d² 1, smallest y");
            Assert.AreEqual(new Pos(2, 3), w.Get(a2.Id).Pos, "walk 1, d² 1, then y 3 / x 2");
        }

        [Test]
        public void R002_FastSpeciesHalvesMoveOnly()
        {
            var b = MovementFixtures.SessionOnly();
            b.Room(4, 1);
            b.Hero("staticfluff", 1, 1, 1);
            GameSession s = b.Build();
            Creature hero = s.World.Hero;

            ActionClock.Spend(s.World, hero, RuleCosts.Move, ActionKind.Move);
            Assert.AreEqual(GameTime.FromDouble(0.5), hero.NextTime);
            ActionClock.Spend(s.World, hero, RuleCosts.Attack, ActionKind.Attack);
            Assert.AreEqual(GameTime.FromDouble(1.5), hero.NextTime);
            ActionClock.Wait(s.World, hero);
            Assert.AreEqual(GameTime.FromDouble(2.5), hero.NextTime);
        }

        [Test]
        public void R002_StatusCostPercentMultipliesAndMustStayOnQuarters()
        {
            var status = new FakeStatusRules();
            var b = MovementFixtures.SessionOnly(r => r.Status = status);
            b.Room(4, 1);
            b.Hero("staticfluff", 1, 1, 1);
            GameSession s = b.Build();
            Creature hero = s.World.Hero;

            status.CostPct[hero.Id] = 50; // hasted: fast Move 4 × 50 % × 50 % = 1 quarter
            ActionClock.Spend(s.World, hero, RuleCosts.Move, ActionKind.Move);
            Assert.AreEqual(GameTime.FromDouble(0.25), hero.NextTime);

            status.CostPct[hero.Id] = 200; // slowed: wait 4 × 200 % = 8 quarters
            ActionClock.Wait(s.World, hero);
            Assert.AreEqual(GameTime.FromDouble(2.25), hero.NextTime);

            status.CostPct[hero.Id] = 30; // 4 × 50 % × 30 % = 0.6 quarters → bug signal
            Assert.Throws<InvalidOperationException>(() => ActionClock.Spend(s.World, hero, RuleCosts.Move, ActionKind.Move));
        }

        [Test]
        public void R003_IceboundHeroCannotMoveOrSwapButMayBump()
        {
            var b = MovementFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 2, 2).Status("icebound", 3);
            b.Put("clodpup", 1, Side.Ally, 3, 2).Next(50);
            b.Put("clodpup", 1, Side.Wild, 1, 2).Next(50);
            GameSession s = b.Build();
            World w = s.World;

            Assert.AreEqual(RejectReason.Icebound, MovementRules.ValidateHeroMove(w, Dir.N), "empty cell");
            Assert.AreEqual(RejectReason.Icebound, MovementRules.ValidateHeroMove(w, Dir.E), "ally cell");
            Assert.AreEqual(RejectReason.None, MovementRules.ValidateHeroMove(w, Dir.W), "wild cell = basic attack");
        }

        [Test]
        public void R003_SwapWithAnIceboundAllyIsBlocked()
        {
            var b = MovementFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Ally, 3, 2).Next(50).Status("icebound", 3);
            b.Put("frostcap", 1, Side.Ally, 1, 2).Next(50).Status("asleep", 2);
            GameSession s = b.Build();

            Assert.AreEqual(RejectReason.Blocked, MovementRules.ValidateHeroMove(s.World, Dir.E));
            Assert.AreEqual(RejectReason.None, MovementRules.ValidateHeroMove(s.World, Dir.W), "an asleep ally can be swapped");
        }

        [Test]
        public void R003_BumpWithoutCombatInstalledThrows()
        {
            // Session-only rules have the Null combat slot: the hero's Move into a wild goes to Combat.Bump (P05).
            var b = MovementFixtures.SessionOnly();
            b.Room(3, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Next(50);
            GameSession s = b.Build();

            Assert.Throws<InvalidOperationException>(() => s.Submit(Command.Move(Dir.E)));
        }

        [Test]
        public void AD09_PoliciesCountCreaturesAndTrapsDifferently()
        {
            // Wall column x=3 except (3,3); hidden wild behind it at (5,1); revealed trap at (2,3).
            var b = MovementFixtures.SessionOnly();
            b.Room(5, 3).Wall((3, 1), (3, 2)).Trap("trap_bog", 2, 3, hidden: false);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 1).Next(50);
            GameSession s = b.Build();
            World w = s.World;
            Creature hero = w.Hero;
            Creature x = w.Get(wild.Id);
            var wildCell = new Pos(5, 1);
            var heroCell = new Pos(1, 1);
            var trap = new Pos(2, 3);
            Assert.IsFalse(w.IsPartyVisible(wildCell), "precondition: the wild is out of sight");

            Func<Pos, bool> forWild = MovePolicy.ForWild(w, x);
            Func<Pos, bool> forParty = MovePolicy.ForPartyMember(w, hero);
            Func<Pos, bool> forTravel = MovePolicy.ForTravel(w, new Pos(5, 3));

            Assert.IsTrue(forWild(heroCell), "wild: every creature blocks");
            Assert.IsFalse(forWild(trap), "wild: traps do not block");
            Assert.IsFalse(forParty(wildCell), "party: an unseen creature does not block");
            Assert.IsTrue(forParty(trap), "party: a revealed trap blocks");
            Assert.IsTrue(forTravel(wildCell), "travel: an unremembered, unseen cell blocks");
            Assert.IsTrue(forTravel(trap));
            Assert.IsTrue(forWild(new Pos(3, 1)) && forParty(new Pos(3, 1)) && forTravel(new Pos(3, 1)), "walls block everyone");
        }

        [Test]
        public void IC09b_ApproachUsesThePolicyAndStepPlanner()
        {
            var b = MovementFixtures.SessionOnly();
            b.RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Ally, 2, 2).Next(50);
            GameSession s = b.Build();
            World w = s.World;

            StepDecision travel = MovementRules.Approach(w, w.Hero, new Pos(5, 2), MovePolicy.ForTravel(w, new Pos(5, 2)));
            StepDecision party = MovementRules.Approach(w, w.Hero, new Pos(5, 2), MovePolicy.ForPartyMember(w, w.Hero));

            Assert.AreEqual(StepKind.Step, travel.Kind);
            Assert.AreEqual(Dir.E, travel.Dir, "travel passes through the ally (swap)");
            Assert.AreEqual(StepKind.Step, party.Kind);
            Assert.AreNotEqual(Dir.E, party.Dir, "a visible ally blocks a party member's path");
        }

        /// <summary>R-019 "샘터 피해 가기" (SPIRITDEPTHS-035): the Travel policy blocks an unused spring unless it is the
        /// destination; a dried spring never blocks. Wild and party policies ignore springs.</summary>
        [Test]
        public void R019_TravelPolicyBlocksAnUnusedSpringExceptTheDestination()
        {
            var b = MovementFixtures.SessionOnly();
            b.RoomKnown(5, 3);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();
            World w = s.World;
            var spring = new Pos(3, 2);
            var dry = new Pos(4, 1);
            w.Floor.Grid.SetTile(spring, Tile.Spring);
            w.Floor.Grid.SetTile(dry, Tile.SpringDry);

            Assert.IsTrue(MovePolicy.ForTravel(w, new Pos(5, 2))(spring), "an unused spring on the way blocks");
            Assert.IsFalse(MovePolicy.ForTravel(w, spring)(spring), "the destination spring does not block");
            Assert.IsFalse(MovePolicy.ForTravel(w, new Pos(5, 2))(dry), "a dried spring is floor");
            Assert.IsFalse(MovePolicy.ForPartyMember(w, w.Hero)(spring));
            Assert.IsFalse(MovePolicy.ForWild(w, w.Hero)(spring));

            StepDecision around = MovementRules.Approach(w, w.Hero, new Pos(5, 2), MovePolicy.ForTravel(w, new Pos(5, 2)));
            StepDecision into = MovementRules.Approach(w, w.Hero, spring, MovePolicy.ForTravel(w, spring));
            Assert.AreEqual(StepKind.Step, around.Kind);
            Assert.AreEqual(new Pos(3, 1), around.To, "around the spring: (3,1) and (3,3) tie on d² 5 → NE before SE");
            Assert.AreEqual(StepKind.Step, into.Kind);
            Assert.AreEqual(spring, into.To, "straight into the destination spring");
        }
    }
}
