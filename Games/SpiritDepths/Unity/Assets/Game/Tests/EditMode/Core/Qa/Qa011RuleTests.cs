using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.Rules.Items;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Rules.Survival;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 011 — independent checks of the P09 rule areas through the session with the default rule set: light gauge and
    /// light-out, regen cadence at fractional times (AD-42), shrine, the four traps (hero / ally, hidden / revealed), manual
    /// discovery, Search, knots, every dew and charm drunk / read / thrown, drop decks, the revival lamp, no identity leak of
    /// unidentified kinds, determinism. Expected values come from GAME_RULES / FEATURE_SPECS / CONTENT_SPECS by hand.
    /// </summary>
    public sealed class Qa011RuleTests
    {
        private static List<GameEvent> Events(StepResult r) => new List<GameEvent>(r.Events);

        // ================================================================ light gauge (R-011)

        /// <summary>Light 3 at time 0, HP 24 (sparknut Lv1 since SPIRITDEPTHS-043): 2, 1, 0 at times 1..3 (only 1 → 0 crosses into
        /// Out), then nothing more; −1 HP at times 5, 10, 15, 20 (multiples of 5), no regen at 10 / 20 while the light is out → HP 20.</summary>
        [Test]
        public void Light_FromThreeToOut_DamageEveryFifthWholeTime_NoRegen()
        {
            var b = Builder().Room(5, 5).Light(3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            List<GameEvent> ev = Events(s.Testing.Repeat(Command.Wait(), 20));

            List<LightChangedEvent> lights = Of<LightChangedEvent>(ev);
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, lights.Select(e => e.Value).ToArray());
            CollectionAssert.AreEqual(new[] { LightBand.Dim, LightBand.Dim, LightBand.Out }, lights.Select(e => e.Band).ToArray());
            CollectionAssert.AreEqual(new[] { false, false, true }, lights.Select(e => e.Crossed).ToArray());
            List<HpChangedEvent> hp = Of<HpChangedEvent>(ev);
            CollectionAssert.AreEqual(new[] { 5, 10, 15, 20 }, hp.Select(e => (int)e.Time.FloorTurns).ToArray());
            Assert.IsTrue(hp.All(e => e.Cause == HpCause.Light && e.Delta == -1));
            Assert.AreEqual(20, s.World.Hero.Hp);
            Assert.AreEqual(0, s.World.Light);
        }

        /// <summary>Bands (IC-05): 0 Out, 1..150 Dim, 151..500 Normal (lightDim 150, SPIRITDEPTHS-043); AddLight cuts at 500 and
        /// at 0 and always reports.</summary>
        [Test]
        public void Light_BandsAndCrossingsThroughAddLight()
        {
            var b = Builder().Room(5, 5).Light(0);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;
            w.TakeEvents();
            var steps = new (int add, int value, LightBand band, bool crossed)[]
            {
                (50, 50, LightBand.Dim, true), (100, 150, LightBand.Dim, false), (1, 151, LightBand.Normal, true),
                (1000, 500, LightBand.Normal, false), (0, 500, LightBand.Normal, false), (-350, 150, LightBand.Dim, true),
                (-600, 0, LightBand.Out, true), (151, 151, LightBand.Normal, true),
            };
            foreach (var st in steps)
            {
                SurvivalRules.AddLight(w, st.add);
                LightChangedEvent e = Of<LightChangedEvent>(w.TakeEvents()).Single();
                Assert.AreEqual(st.value, w.Light, "add " + st.add);
                Assert.AreEqual(st.value, e.Value);
                Assert.AreEqual(st.band, e.Band, "add " + st.add);
                Assert.AreEqual(st.crossed, e.Crossed, "add " + st.add);
            }
        }

        /// <summary>A hasted hero (acts every 0.5) at light 0 and HP 3; a status applied at 0.5 makes the turn engine visit the
        /// fractional times 1.5, 2.5, … too (its ticks). −1 only at the whole times 5, 10, 15 → defeat at 15 with cause "빛이 꺼짐"
        /// (AD-42 + F-001 AC-09 through the session); exactly one RunEnded; Result Defeat.</summary>
        [Test]
        public void Light_HastedHeroAtLightZero_DiesAtFifteen_CauseLightOut()
        {
            var b = Builder().Room(5, 5).Light(0);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Hp(3).Status("hasted", 1000);
            b.ApplyAt(0.5, hero, "guarded", 100); // ticks at 1.5, 2.5, … → time events at fractional times
            GameSession s = b.Build();

            var ev = new List<GameEvent>();
            int waits = 0;
            while (s.State == SessionState.AwaitingCommand && waits < 100)
            {
                ev.AddRange(s.Submit(Command.Wait()).Events);
                waits++;
            }

            Assert.AreEqual(30, waits, "0, 0.5, …, 14.5");
            Assert.AreEqual(GameTime.FromTurns(15), s.World.Now);
            List<HpChangedEvent> hp = Of<HpChangedEvent>(ev);
            CollectionAssert.AreEqual(new[] { 5, 10, 15 }, hp.Select(e => (int)e.Time.FloorTurns).ToArray());
            Assert.IsTrue(hp.All(e => e.Cause == HpCause.Light));
            Assert.AreEqual(1, Of<RunEndedEvent>(ev).Count);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual("빛이 꺼짐", s.World.Run.DeathCause);
            Assert.AreEqual("빛이 꺼짐", Of<RunEndedEvent>(ev).Single().Cause);
            Assert.AreEqual(0, Of<LightChangedEvent>(ev).Count, "light 0 stays 0");
        }

        /// <summary>A slowed hero (Wait = 2.0) from time 1: the waits end at 3, 5, …, 21; every whole time in between still
        /// runs — light 500 → 480, regen at 10 and 20 → HP 10 → 12.</summary>
        [Test]
        public void Light_And_Regen_SlowedHeroSkippingWholeTimesStillCountsEveryOne()
        {
            var b = Builder().Room(5, 5).Time(1);
            b.Hero("sparknut", 1, 1, 1).Hp(10).Status("slowed", 1000);
            GameSession s = b.Build();

            List<GameEvent> ev = Events(s.Testing.Repeat(Command.Wait(), 10));

            Assert.AreEqual(GameTime.FromTurns(21), s.World.Now);
            Assert.AreEqual(480, s.World.Light);
            Assert.AreEqual(20, Of<LightChangedEvent>(ev).Count);
            List<HpChangedEvent> regen = Of<HpChangedEvent>(ev).FindAll(e => e.Cause == HpCause.NaturalRegen);
            CollectionAssert.AreEqual(new[] { 10, 20 }, regen.Select(e => (int)e.Time.FloorTurns).ToArray());
            Assert.AreEqual(12, s.World.Hero.Hp);
        }

        /// <summary>R-002 ① order (b) regen → (c) light: light 1 at time 9, HP 10/20 → at 10 the hero still regenerates (+1,
        /// light not yet out), then the light reaches 0 and, 10 being a multiple of 5, −1 → HP 10.</summary>
        [Test]
        public void Light_RegenRunsBeforeTheLightPhaseAtTheSameWholeTime()
        {
            var b = Builder().Room(5, 5).Light(1).Time(9);
            b.Hero("sparknut", 1, 1, 1).Hp(10);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            var kinds = new List<string>();
            foreach (GameEvent e in r.Events)
            {
                if (e is HpChangedEvent h) kinds.Add("Hp:" + h.Cause + ":" + h.Delta);
                else if (e is LightChangedEvent l) kinds.Add("Light:" + l.Value);
            }
            CollectionAssert.AreEqual(new[] { "Hp:NaturalRegen:1", "Light:0", "Hp:Light:-1" }, kinds);
            Assert.AreEqual(10, s.World.Hero.Hp);
        }

        // ================================================================ regen cadence (R-010, AD-42)

        /// <summary>Hasted hero HP 10/20 (+ a status applied at 0.5 so that the engine also visits 1.5, 2.5, …), 40 waits of 0.5
        /// → time 20: regen only at 10 and 20 (HP 12), light −20.</summary>
        [Test]
        public void Regen_HastedHero_OnlyAtWholeMultiplesOfTen()
        {
            var b = Builder().Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Hp(10).Status("hasted", 1000);
            b.ApplyAt(0.5, hero, "guarded", 100);
            GameSession s = b.Build();

            List<GameEvent> ev = Events(s.Testing.Repeat(Command.Wait(), 40));

            Assert.AreEqual(GameTime.FromTurns(20), s.World.Now);
            List<HpChangedEvent> regen = Of<HpChangedEvent>(ev);
            CollectionAssert.AreEqual(new[] { 10, 20 }, regen.Select(e => (int)e.Time.FloorTurns).ToArray());
            Assert.IsTrue(regen.All(e => e.Cause == HpCause.NaturalRegen && e.Delta == 1 && e.Time.IsWhole));
            Assert.AreEqual(12, s.World.Hero.Hp);
            Assert.AreEqual(480, s.World.Light);
        }

        /// <summary>Start at 0.5: waits end at 1.5, …, 10.5 → one regen (at 10), light 500 − 10.</summary>
        [Test]
        public void Regen_FromAFractionalStartTime()
        {
            var b = Builder().Room(5, 5).Time(0.5);
            b.Hero("sparknut", 1, 1, 1).Hp(10);
            GameSession s = b.Build();

            List<GameEvent> ev = Events(s.Testing.Repeat(Command.Wait(), 10));

            Assert.AreEqual(GameTime.FromDouble(10.5), s.World.Now);
            Assert.AreEqual(11, s.World.Hero.Hp);
            Assert.AreEqual(1, Of<HpChangedEvent>(ev).Count);
            Assert.AreEqual(490, s.World.Light);
        }

        // ================================================================ shrine (CONTENT §8)

        private static void Spring(GameSession s, int x, int y) => s.World.Floor.Grid.SetTile(new Pos(x, y), Tile.Spring);

        /// <summary>The spring dries on the hero's first entry even when nobody needs it; a later entry with a hurt ally does
        /// nothing (once only).</summary>
        [Test]
        public void Shrine_DriesOnTheFirstEntryEvenAtFullHealth_ThenNeverAgain()
        {
            var b = Builder().Room(9, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 8, 5).Next(1000);
            GameSession s = b.Build();
            Spring(s, 2, 1);
            World w = s.World;

            StepResult first = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(Tile.SpringDry, w.Floor.Grid[new Pos(2, 1)]);
            Assert.IsTrue(w.Floor.ShrineUsed);
            Assert.AreEqual(0, Of<HpChangedEvent>(first.Events).Count);
            Assert.AreEqual(1, Of<TileChangedEvent>(first.Events).Count(e => e.NewTile == Tile.SpringDry));

            s.Testing.SetHp(ally.Id, 2);
            s.Submit(Command.Move(Dir.W));
            StepResult again = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(new Pos(2, 1), w.Hero.Pos);
            Assert.AreEqual(2, w.Get(ally.Id).Hp);
            Assert.AreEqual(0, Of<HpChangedEvent>(again.Events).Count(e => e.Cause == HpCause.Shrine));
            Assert.AreEqual(0, Of<TileChangedEvent>(again.Events).Count);
        }

        /// <summary>The hero reaches the spring by swapping with an ally standing on it → the shrine runs (hero entered), both
        /// healed; the ally having stood on it before never triggered it.</summary>
        [Test]
        public void Shrine_HeroSwappingOntoTheSpringUsesIt()
        {
            var b = Builder().Room(9, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(4);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 2, 1).Hp(3).Next(1000);
            GameSession s = b.Build();
            Spring(s, 2, 1);
            World w = s.World;

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(2, 1), w.Hero.Pos);
            Assert.AreEqual(new Pos(1, 1), w.Get(ally.Id).Pos);
            Assert.AreEqual(Tile.SpringDry, w.Floor.Grid[new Pos(2, 1)]);
            Assert.AreEqual(w.Hero.MaxHp, w.Hero.Hp);
            Assert.AreEqual(w.Get(ally.Id).MaxHp, w.Get(ally.Id).Hp);
            Assert.AreEqual(2, Of<HpChangedEvent>(r.Events).Count(e => e.Cause == HpCause.Shrine));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);
        }

        /// <summary>Travel never steps over an unused spring that is not its destination (R-019 "샘터 피해 가기" — SPIRITDEPTHS-035
        /// changed this from "a Travel step over the spring uses it"): (1,1) → (4,1) goes (2,2) → (3,1) → (4,1) around the spring
        /// at (2,1), which stays unused (no Shrine HP change, HP 4). A Travel whose destination is the spring enters it and uses it
        /// (one Shrine heal to the max HP).</summary>
        [Test]
        public void Shrine_TravelGoesAroundTheSpringAndUsesItOnlyAsTheDestination()
        {
            var b = Builder().RoomKnown(9, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(4);
            GameSession s = b.Build();
            Spring(s, 2, 1);
            World w = s.World;

            List<GameEvent> ev = Auto(s, Command.Travel(new Pos(4, 1)));

            CollectionAssert.AreEqual(new[] { new Pos(2, 2), new Pos(3, 1), new Pos(4, 1) },
                Of<CreatureMovedEvent>(ev).Where(e => e.Id == w.Hero.Id).Select(e => e.To).ToArray());
            Assert.AreEqual(new Pos(4, 1), w.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(3), w.Now);
            Assert.AreEqual(Tile.Spring, w.Floor.Grid[new Pos(2, 1)]);
            Assert.AreEqual(0, Of<HpChangedEvent>(ev).Count(e => e.Cause == HpCause.Shrine));
            Assert.AreEqual(4, w.Hero.Hp);

            ev = Auto(s, Command.Travel(new Pos(2, 1)));

            Assert.AreEqual(new Pos(2, 1), w.Hero.Pos);
            Assert.AreEqual(Tile.SpringDry, w.Floor.Grid[new Pos(2, 1)]);
            Assert.AreEqual(1, Of<HpChangedEvent>(ev).Count(e => e.Cause == HpCause.Shrine));
            Assert.AreEqual(w.Hero.MaxHp, w.Hero.Hp);
        }

        // ================================================================ traps (R-025, CONTENT §5.4)

        /// <summary>The hero (puddlit, HP 10 / max 23 — not fire, not earth) steps on each trap, hidden or revealed: the trap is
        /// removed, TrapRevealed(Trigger) only when hidden and before TrapTriggered, then the effect — spike floor(23 × 15/100)
        /// = 3 (Trap), bog slowed 4 and the step costs 2.0, alarm AlarmRaised(trap cell) and the sleeping wild investigates the
        /// trap cell, warp teleports the hero to a free floor-like cell without trap.</summary>
        [TestCase("trap_spike", true)]
        [TestCase("trap_spike", false)]
        [TestCase("trap_bog", true)]
        [TestCase("trap_bog", false)]
        [TestCase("trap_alarm", true)]
        [TestCase("trap_alarm", false)]
        [TestCase("trap_warp", true)]
        [TestCase("trap_warp", false)]
        public void Traps_HeroTriggersEachKindHiddenOrRevealed(string trap, bool hidden)
        {
            var b = Builder().Room(9, 5).Trap(trap, 2, 1, hidden).Trap("trap_bog", 9, 5, false);
            b.Hero("puddlit", 1, 1, 1).Hp(10); // spike = 15 % of the max (23 → 3), not of the current HP
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 8, 4).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            int hero = w.Hero.Id;

            StepResult r = s.Submit(Command.Move(Dir.E));

            List<EventKind> kinds = RuleKinds(r.Events);
            TrapTriggeredEvent t = Of<TrapTriggeredEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(2, 1), t.Cell);
            Assert.AreEqual(trap, t.TrapId);
            Assert.AreEqual(hero, t.CreatureId);
            Assert.IsNull(w.Floor.TrapAt(new Pos(2, 1)), "single use");
            List<TrapRevealedEvent> rev = Of<TrapRevealedEvent>(r.Events);
            if (hidden)
            {
                Assert.AreEqual(RevealReason.Trigger, rev.Single().Reason);
                Assert.Less(kinds.IndexOf(EventKind.TrapRevealed), kinds.IndexOf(EventKind.TrapTriggered));
            }
            else Assert.AreEqual(0, rev.Count);
            Assert.IsNotNull(w.Floor.TrapAt(new Pos(9, 5)), "other traps stay");
            switch (trap)
            {
                case "trap_spike":
                    Assert.AreEqual(7, w.Hero.Hp);
                    HpChangedEvent hit = Of<HpChangedEvent>(r.Events).Single();
                    Assert.AreEqual(HpCause.Trap, hit.Cause);
                    Assert.AreEqual(-3, hit.Delta);
                    Assert.AreEqual(GameTime.FromTurns(1), w.Now);
                    break;
                case "trap_bog":
                    Assert.AreEqual(4, Of<StatusAppliedEvent>(r.Events).Single(e => e.StatusId == "slowed").Amount);
                    Assert.AreEqual(GameTime.FromTurns(2), w.Now, "R-002: the bog step already costs ×2");
                    break;
                case "trap_alarm":
                    Assert.AreEqual(new Pos(2, 1), Of<AlarmRaisedEvent>(r.Events).Single().Cell);
                    Assert.AreEqual(WildAiState.Investigating, w.Get(wild.Id).Ai);
                    Assert.AreEqual(new Pos(2, 1), w.Get(wild.Id).AiGoal);
                    break;
                default:
                    Pos at = w.Hero.Pos;
                    Assert.AreNotEqual(new Pos(2, 1), at);
                    Assert.IsTrue(Tiles.IsFloorLike(w.Floor.Grid[at]));
                    Assert.IsNull(w.Floor.TrapAt(at));
                    Assert.AreEqual(MoveKind.Teleport, Of<CreatureMovedEvent>(r.Events).Last(e => e.Id == hero).How);
                    break;
            }
        }

        /// <summary>The same for an ally (F-009 AC-12 second sentence): the ally walking toward the hero steps on the hidden trap
        /// on (2,1); its own effect: spike 3 (of max 23, ally at HP 10) on the ally, bog slowed 4 on the ally (and its step costs 2.0: next time 0.5 + 2.0),
        /// alarm raised at the trap cell, warp teleports the ally. The hero is untouched. (A revealed trap is walked around by
        /// the ally AI — F-009 AC-12 first sentence — so in this corridor it waits instead; see the next test.)</summary>
        [TestCase("trap_spike")]
        [TestCase("trap_bog")]
        [TestCase("trap_alarm")]
        [TestCase("trap_warp")]
        public void Traps_AllyTriggersEachKindHidden(string trap)
        {
            const bool hidden = true;
            var b = Builder().Room(5, 1).Trap(trap, 2, 1, hidden);
            b.Hero("sparknut", 1, 5, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 1, 1).Hp(10).Next(0.5);
            GameSession s = b.Build();
            World w = s.World;
            int heroHp = w.Hero.Hp;

            StepResult r = s.Submit(Command.Wait());

            Creature a = w.Get(ally.Id);
            TrapTriggeredEvent t = Of<TrapTriggeredEvent>(r.Events).Single();
            Assert.AreEqual(ally.Id, t.CreatureId);
            Assert.AreEqual(trap, t.TrapId);
            Assert.IsNull(w.Floor.TrapAt(new Pos(2, 1)));
            Assert.AreEqual(hidden ? 1 : 0, Of<TrapRevealedEvent>(r.Events).Count);
            Assert.AreEqual(heroHp, w.Hero.Hp);
            Assert.IsFalse(w.Hero.HasStatus("slowed"));
            switch (trap)
            {
                case "trap_spike":
                    Assert.AreEqual(7, a.Hp, "15 % of the max 23");
                    Assert.AreEqual(HpCause.Trap, Of<HpChangedEvent>(r.Events).Single().Cause);
                    break;
                case "trap_bog":
                    Assert.IsTrue(a.HasStatus("slowed"));
                    Assert.AreEqual(GameTime.FromDouble(2.5), a.NextTime, "R-002: the ally's bog step costs 1.0 × 2");
                    break;
                case "trap_alarm":
                    Assert.AreEqual(new Pos(2, 1), Of<AlarmRaisedEvent>(r.Events).Single().Cell);
                    break;
                default:
                    Assert.AreEqual(MoveKind.Teleport, Of<CreatureMovedEvent>(r.Events).Last(e => e.Id == ally.Id).How);
                    Assert.AreNotEqual(new Pos(2, 1), a.Pos);
                    Assert.IsTrue(a.Pos == new Pos(1, 1) || a.Pos == new Pos(3, 1) || a.Pos == new Pos(4, 1), a.Pos.ToString());
                    break;
            }
        }

        /// <summary>Warp candidates exclude every trap cell, hidden or revealed: corridor door (1,1), warp (2,1), hidden spike
        /// (3,1), revealed bog (4,1) → no candidate → the hero stays on (2,1), the other traps untouched.</summary>
        [Test]
        public void Traps_WarpNeverLandsOnATrapCell()
        {
            var b = Builder().Room(4, 1).Door((1, 1)).Trap("trap_warp", 2, 1, true).Trap("trap_spike", 3, 1, true).Trap("trap_bog", 4, 1, false);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(1, Of<TrapTriggeredEvent>(r.Events).Count);
            Assert.IsNotNull(s.World.Floor.TrapAt(new Pos(3, 1)));
            Assert.IsNotNull(s.World.Floor.TrapAt(new Pos(4, 1)));
            Assert.AreEqual(s.World.Hero.MaxHp, s.World.Hero.Hp);
        }

        /// <summary>A revealed trap blocking the only way: the ally does not step on it (it stays, nothing triggers).</summary>
        [Test]
        public void Traps_AllyDoesNotWalkIntoARevealedTrap()
        {
            var b = Builder().Room(5, 1).Trap("trap_spike", 2, 1, false);
            b.Hero("sparknut", 1, 5, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 1, 1).Next(0.5);
            GameSession s = b.Build();

            StepResult r = s.Testing.Repeat(Command.Wait(), 3);

            Assert.AreEqual(new Pos(1, 1), s.World.Get(ally.Id).Pos);
            Assert.IsNotNull(s.World.Floor.TrapAt(new Pos(2, 1)));
            Assert.AreEqual(0, Of<TrapTriggeredEvent>(r.Events).Count);
        }

        /// <summary>A spike trap that kills the hero (no lamp): defeat "가시 함정", and manual discovery does not roll any more
        /// (the run ended) — the forced roll stays unused.</summary>
        [Test]
        public void Traps_SpikeKillsTheHero_NoDiscoveryRollAfterTheRunEnded()
        {
            var b = Builder().Room(5, 5).Trap("trap_spike", 2, 1, true).Trap("trap_bog", 3, 2, true).Roll(1);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual("가시 함정", s.World.Run.DeathCause);
            Assert.AreEqual(1, Of<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no manual discovery roll after the defeat");
            Assert.IsTrue(s.World.Floor.TrapAt(new Pos(3, 2)).Hidden);
        }

        // ================================================================ manual discovery / Search (R-025)

        /// <summary>Hero (2,2) → (3,2). Around (3,2): secret door (2,1), revealed bog (3,1) (no roll), hidden spike (4,1), hidden
        /// alarm (2,3); hidden warp (5,2) is at distance 2 (no roll). (y, x) order = (2,1), (4,1), (2,3) — an (x, y) order would
        /// be (2,1), (2,3), (4,1). Roll(26, 25, 50) → only the spike (4,1) revealed (Manual); exactly three rolls.</summary>
        [Test]
        public void Discovery_RollsOncePerHiddenThingInYxOrder_RevealedTrapsAndFarCellsDoNotRoll()
        {
            var b = Builder().Room(6, 5).SecretDoor((2, 1)).Trap("trap_spike", 4, 1, true).Trap("trap_bog", 3, 1, false)
                .Trap("trap_alarm", 2, 3, true).Trap("trap_warp", 5, 2, true).Roll(26, 25, 50, 77);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(3, 2), w.Hero.Pos);
            Assert.AreEqual(1, w.Progress.ForcedRemaining, "exactly three d100");
            Assert.AreEqual(Tile.SecretDoor, w.Floor.Grid[new Pos(2, 1)], "26 → stays");
            Assert.IsFalse(w.Floor.TrapAt(new Pos(4, 1)).Hidden, "25 → revealed");
            Assert.IsTrue(w.Floor.TrapAt(new Pos(2, 3)).Hidden, "50 → stays");
            Assert.IsTrue(w.Floor.TrapAt(new Pos(5, 2)).Hidden);
            List<TrapRevealedEvent> rev = Of<TrapRevealedEvent>(r.Events);
            CollectionAssert.AreEqual(new[] { new Pos(4, 1) }, rev.Select(e => e.Cell).ToArray());
            Assert.IsTrue(rev.All(e => e.Reason == RevealReason.Manual));
        }

        /// <summary>Swapping with an ally is "entering a cell": discovery rolls at the hero's new cell.</summary>
        [Test]
        public void Discovery_AfterASwapRollsAroundTheNewCell()
        {
            var b = Builder().Room(5, 5).Trap("trap_spike", 3, 1, true).Roll(1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("puddlit", 1, Side.Ally, 2, 1).Next(1000);
            GameSession s = b.Build();

            s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
            Assert.IsFalse(s.World.Floor.TrapAt(new Pos(3, 1)).Hidden);
        }

        /// <summary>A blink-charm arrival is a 순간이동: discovery rolls around the arrival cell (9,1) (F-013 AC-24 fallback).</summary>
        [Test]
        public void Discovery_AfterABlinkRollsAroundTheArrivalCell()
        {
            var b = Builder().Room(9, 9).Bag("charm_blink", 1).Trap("trap_spike", 8, 2, true).Roll(1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.UseItem(0));

            Assert.AreEqual(new Pos(9, 1), s.World.Hero.Pos);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
            Assert.IsFalse(s.World.Floor.TrapAt(new Pos(8, 2)).Hidden);
        }

        /// <summary>Search costs 2.0 × the R-002 speed multiplier (hasted 1.0, slowed 4.0) and reveals in (y, x) order:
        /// secret door (3,1), trap (2,2), trap (4,5)... within distance 3 of (3,3); (7,3) at distance 4 stays hidden.</summary>
        [TestCase(null, 2.0)]
        [TestCase("hasted", 1.0)]
        [TestCase("slowed", 4.0)]
        public void Search_CostAndYxOrder(string status, double cost)
        {
            var b = Builder().Room(7, 6).SecretDoor((3, 1)).Trap("trap_spike", 4, 5, true).Trap("trap_bog", 2, 2, true)
                .Trap("trap_alarm", 7, 3, true).Trap("trap_warp", 6, 6, false);
            PutSpec hero = b.Hero("sparknut", 1, 3, 3);
            if (status != null) hero.Status(status, 100);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.Search());

            Assert.AreEqual(GameTime.FromDouble(cost), w.Now);
            var cells = new List<Pos>();
            foreach (GameEvent e in r.Events)
            {
                if (e is TrapRevealedEvent t) cells.Add(t.Cell);
                else if (e is SecretDoorRevealedEvent d) cells.Add(d.Cell);
            }
            CollectionAssert.AreEqual(new[] { new Pos(3, 1), new Pos(2, 2), new Pos(4, 5) }, cells);
            Assert.IsTrue(Of<TrapRevealedEvent>(r.Events).All(e => e.Reason == RevealReason.Search));
            Assert.IsTrue(w.Floor.TrapAt(new Pos(7, 3)).Hidden, "distance 4");
            Assert.AreEqual(0, Of<TrapRevealedEvent>(s.Submit(Command.Search()).Events).Count, "nothing left in range");
        }

        // ================================================================ knots (R-022, CONTENT §5.1)

        /// <summary>Sturdy on the ally: its DEF +3; swap to nimble: sturdy back in the bag, DEF back, AGI +3; Unequip: AGI back.
        /// The hero's stats never change; every Equip/Unequip costs the hero 1.0; knots are conserved (bag + worn = 2).</summary>
        [Test]
        public void Knots_OnAnAlly_StatsFollowTheWornKnot()
        {
            var b = Builder().Room(9, 9).Bag("sturdy_knot", 1).Bag("nimble_knot", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 6, 6).Next(1000);
            GameSession s = b.Build();
            World w = s.World;
            Creature a = w.Get(ally.Id);
            int def = StatCalculator.Get(w, a, StatKind.Def), agi = StatCalculator.Get(w, a, StatKind.Agi);
            int hDef = StatCalculator.Get(w, w.Hero, StatKind.Def), hAgi = StatCalculator.Get(w, w.Hero, StatKind.Agi);
            int Knots() => w.Bag.Count("sturdy_knot") + w.Bag.Count("nimble_knot") + (a.KnotId != null ? 1 : 0);

            Assert.IsTrue(s.Submit(Command.Equip(0, ally.Id)).Accepted, "any distance");
            Assert.AreEqual(def + 3, StatCalculator.Get(w, a, StatKind.Def));
            Assert.AreEqual(agi, StatCalculator.Get(w, a, StatKind.Agi));
            Assert.AreEqual(2, Knots());

            int nimbleSlot = w.Bag[0] != null && w.Bag[0].ItemId == "nimble_knot" ? 0 : 1;
            StepResult swap = s.Submit(Command.Equip(nimbleSlot, ally.Id));
            KnotChangedEvent k = Of<KnotChangedEvent>(swap.Events).Single();
            Assert.AreEqual("nimble_knot", k.NewKnotId);
            Assert.AreEqual("sturdy_knot", k.OldKnotId);
            Assert.AreEqual(def, StatCalculator.Get(w, a, StatKind.Def));
            Assert.AreEqual(agi + 3, StatCalculator.Get(w, a, StatKind.Agi));
            Assert.AreEqual(1, w.Bag.Count("sturdy_knot"));
            Assert.AreEqual(2, Knots());

            s.Submit(Command.Unequip(ally.Id));
            Assert.IsNull(a.KnotId);
            Assert.AreEqual(agi, StatCalculator.Get(w, a, StatKind.Agi));
            Assert.AreEqual(2, Knots());
            Assert.AreEqual(hDef, StatCalculator.Get(w, w.Hero, StatKind.Def));
            Assert.AreEqual(hAgi, StatCalculator.Get(w, w.Hero, StatKind.Agi));
            Assert.AreEqual(GameTime.FromTurns(3), w.Now);
        }

        /// <summary>Full bag: equipping the same kind as the worn knot from a stack of 3 is rejected (InvalidItemTarget, R-022
        /// "같은 종류 매듭" — SPIRITDEPTHS-035 changed this from "accepted, −1 +1 → 3": bag 3, knot, DEF and time unchanged); unequipping
        /// into a same-kind stack below 20 is fine (R-022 "가방에 자리가 없으면" — the stack has room), and the then knotless hero can
        /// equip from that stack again in the full bag (4 → 3).</summary>
        [Test]
        public void Knots_FullBag_SameKindEquipRejectedAndUnequipIntoAStackWithRoom()
        {
            var b = Builder().Room(9, 9).Bag("sturdy_knot", 3).FillBag();
            b.Hero("sparknut", 1, 1, 1).Knot("sturdy_knot");
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual(0, w.Bag.FreeSlots);
            int def = StatCalculator.Get(w, w.Hero, StatKind.Def);

            AssertRejected(s, Command.Equip(0, w.Hero.Id), RejectReason.InvalidItemTarget);
            Assert.AreEqual(3, w.Bag.Count("sturdy_knot"));
            Assert.AreEqual("sturdy_knot", w.Hero.KnotId);
            Assert.AreEqual(def, StatCalculator.Get(w, w.Hero, StatKind.Def));
            Assert.AreEqual(GameTime.Zero, w.Now);

            Assert.IsTrue(s.Submit(Command.Unequip(w.Hero.Id)).Accepted);
            Assert.AreEqual(4, w.Bag.Count("sturdy_knot"));
            Assert.IsNull(w.Hero.KnotId);

            Assert.IsTrue(s.Submit(Command.Equip(0, w.Hero.Id)).Accepted);
            Assert.AreEqual(3, w.Bag.Count("sturdy_knot"));
            Assert.AreEqual("sturdy_knot", w.Hero.KnotId);
        }

        // ================================================================ dews and charms

        /// <summary>R-002 example: drinking a haste dew → the drink itself costs 1.0 × 0.5 → next command at 0.5.</summary>
        [Test]
        public void Dew_HasteDrinkCostsHalf()
        {
            var b = Builder().Room(5, 5).Bag("dew_haste", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.AreEqual(10, Of<StatusAppliedEvent>(r.Events).Single(e => e.StatusId == "hasted").Amount);
            Assert.AreEqual(GameTime.FromDouble(0.5), s.World.Now);
        }

        /// <summary>A slumber dew drunk by the hero: asleep 6 → the six next hero turns (1..6) are spent waiting by the Core,
        /// the next command is asked at 7 and asleep is gone.</summary>
        [Test]
        public void Dew_SlumberDrunkByTheHeroSkipsSixTurns()
        {
            var b = Builder().Room(5, 5).Bag("dew_slumber", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.UseItem(0));

            Assert.AreEqual(GameTime.FromTurns(7), s.World.Now);
            Assert.IsFalse(s.World.Hero.HasStatus("asleep"));
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        /// <summary>A cinder dew drunk by a fire hero: burn resisted (immune), still consumed and identified.</summary>
        [Test]
        public void Dew_CinderOnAFireDrinkerIsResistedButConsumedAndIdentified()
        {
            var b = Builder().Room(5, 5).Bag("dew_cinder", 2);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.IsFalse(s.World.Hero.HasStatus("burn"));
            Assert.AreEqual(ResistReason.Immune, Of<StatusResistedEvent>(r.Events).Single().Reason);
            Assert.AreEqual(1, s.World.Bag.Count("dew_cinder"));
            Assert.IsTrue(s.World.Identify.IsIdentified("dew_cinder"));
        }

        /// <summary>Each dew drunk by the adjacent ally (puddlit Lv1, HP 10/23, hero Lv 3; burn 3 for heal / cleanse): heal +13
        /// (floor(23×60/100)) and burn removed; sturdy max +6 / HP +6; cleanse burn removed; haste hasted 10; insight Lv 2; cinder burn 5; slumber
        /// asleep 6. The dew is identified and consumed, the hero spends 1.0.</summary>
        [TestCase("dew_heal")]
        [TestCase("dew_sturdy")]
        [TestCase("dew_cleanse")]
        [TestCase("dew_haste")]
        [TestCase("dew_insight")]
        [TestCase("dew_cinder")]
        [TestCase("dew_slumber")]
        public void Dew_DrunkByTheAdjacentAlly(string dew)
        {
            var b = Builder().Room(5, 5).Bag(dew, 1);
            b.Hero("sparknut", 3, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 2, 1).Hp(10).Next(1000);
            if (dew == "dew_heal" || dew == "dew_cleanse") ally.Status("burn", 3); // others: a burn tick at 1 would blur the check
            GameSession s = b.Build();
            World w = s.World;
            Creature a = w.Get(ally.Id);
            Assert.AreEqual(23, a.MaxHp);

            StepResult r = s.Submit(Command.UseItem(0, TargetRef.Creature(ally.Id)));

            Assert.IsTrue(r.Accepted);
            Assert.IsTrue(w.Identify.IsIdentified(dew));
            Assert.AreEqual(0, w.Bag.Count(dew));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);
            Assert.AreEqual(ally.Id, Of<ItemUsedEvent>(r.Events).Single().TargetId);
            switch (dew)
            {
                case "dew_heal":
                    Assert.AreEqual(23, a.Hp);
                    Assert.IsFalse(a.HasStatus("burn"));
                    break;
                case "dew_sturdy":
                    Assert.AreEqual(29, a.MaxHp);
                    Assert.AreEqual(16, a.Hp);
                    break;
                case "dew_cleanse":
                    Assert.IsFalse(a.HasStatus("burn"));
                    break;
                case "dew_haste":
                    Assert.AreEqual(10, Of<StatusAppliedEvent>(r.Events).Single(e => e.Id == a.Id).Amount);
                    Assert.AreEqual(GameTime.FromTurns(1), w.Now, "another creature's status does not change the hero's cost");
                    break;
                case "dew_insight":
                    Assert.AreEqual(2, a.Level);
                    Assert.AreEqual(0, a.Exp);
                    break;
                case "dew_cinder":
                    Assert.AreEqual(5, Of<StatusAppliedEvent>(r.Events).Single(e => e.StatusId == "burn").Amount);
                    break;
                default:
                    Assert.AreEqual(6, Of<StatusAppliedEvent>(r.Events).Single(e => e.StatusId == "asleep").Amount);
                    break;
            }
        }

        /// <summary>Each dew thrown at a sleeping wild (4,1) with an ally on (4,2): only cinder (burn 4) and slumber (asleep 4)
        /// affect both; every dew shatters (no floor item), is identified and leaves the bag.</summary>
        [TestCase("dew_heal")]
        [TestCase("dew_sturdy")]
        [TestCase("dew_cleanse")]
        [TestCase("dew_haste")]
        [TestCase("dew_insight")]
        [TestCase("dew_cinder")]
        [TestCase("dew_slumber")]
        public void Dew_ThrownAtAWildAndAnAlly(string dew)
        {
            var b = Builder().Room(9, 5).Bag(dew, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 4, 1).Ai(WildAiState.Hunting).Next(100);
            PutSpec ally = b.Put("frostbun", 1, Side.Ally, 4, 2).Hp(5).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            int wildHp = w.Get(wild.Id).Hp, maxAlly = w.Get(ally.Id).MaxHp;

            StepResult r = s.Submit(Command.Throw(0, new Pos(4, 1)));

            Assert.IsTrue(w.Identify.IsIdentified(dew));
            Assert.AreEqual(0, w.Bag.Count(dew));
            Assert.IsNull(w.Floor.PileAt(new Pos(4, 1)));
            ItemShatteredEvent sh = Of<ItemShatteredEvent>(r.Events).Single();
            bool status = dew == "dew_cinder" || dew == "dew_slumber";
            if (status)
            {
                CollectionAssert.AreEqual(new[] { wild.Id, ally.Id }, sh.AffectedIds);
                string id = dew == "dew_cinder" ? "burn" : "asleep";
                List<StatusAppliedEvent> applied = Of<StatusAppliedEvent>(r.Events).FindAll(e => e.StatusId == id);
                CollectionAssert.AreEqual(new[] { wild.Id, ally.Id }, applied.Select(e => e.Id).ToArray());
                Assert.IsTrue(applied.All(e => e.Amount == 4));
            }
            else
            {
                CollectionAssert.IsEmpty(sh.AffectedIds);
                Assert.AreEqual(0, Of<StatusAppliedEvent>(r.Events).Count);
                Assert.AreEqual(5, w.Get(ally.Id).Hp, "no heal");
                Assert.AreEqual(maxAlly, w.Get(ally.Id).MaxHp, "no sturdy");
                Assert.AreEqual(wildHp, w.Get(wild.Id).Hp);
            }
        }

        /// <summary>A visible wall cell next to the hero is a valid Throw target (in vision, distance 1); the line is blocked at
        /// once, so a cinder dew shatters on the hero's own cell and burns the (non-fire) hero.</summary>
        [Test]
        public void Throw_AtAnAdjacentVisibleWallShattersOnTheThrower()
        {
            var b = Builder().Room(5, 5).Bag("dew_cinder", 1);
            b.Hero("puddlit", 1, 1, 1);
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(0, 1)));

            StepResult r = s.Submit(Command.Throw(0, new Pos(0, 1)));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(1, 1), Of<ItemThrownEvent>(r.Events).Single().Landing);
            Assert.IsTrue(s.World.Hero.HasStatus("burn"));
        }

        /// <summary>A charm is not a dew: thrown, it lands as an item (ItemPlaced Thrown), stays unidentified and has no effect.</summary>
        [TestCase("charm_map")]
        [TestCase("charm_dread")]
        [TestCase("charm_blink")]
        public void Charm_ThrownLandsUnreadAndUnidentified(string charm)
        {
            var b = Builder().Room(9, 5).Bag(charm, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 7, 4).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.Throw(0, new Pos(4, 1)));

            Assert.IsFalse(w.Identify.IsIdentified(charm));
            Assert.AreEqual(charm, w.Floor.PileAt(new Pos(4, 1)).Top.ItemId);
            Assert.AreEqual(PlaceReason.Thrown, Of<ItemPlacedEvent>(r.Events).Single().Reason);
            Assert.AreEqual(0, Of<ItemShatteredEvent>(r.Events).Count);
            Assert.AreEqual(0, Of<MapRevealedEvent>(r.Events).Count);
            Assert.IsFalse(w.Get(wild.Id).HasStatus("scared"));
            Assert.AreEqual(new Pos(1, 1), w.Hero.Pos);
            Assert.AreEqual(0, Of<ItemIdentifiedEvent>(r.Events).Count);
        }

        /// <summary>Lure: a hunting wild out of sight keeps hunting; a sleeping wild far away (out of sight) investigates the
        /// hero's cell (부름 = the whole floor, not only the visible part).</summary>
        [Test]
        public void Charm_LureReachesWildsOutOfSight()
        {
            var b = Builder().Room(40, 5).Bag("charm_lure", 1).Identified("charm_lure");
            b.Hero("sparknut", 1, 1, 1);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 39, 5).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(39, 5)));

            s.Submit(Command.UseItem(0));

            Assert.AreEqual(WildAiState.Investigating, s.World.Get(far.Id).Ai);
            Assert.AreEqual(new Pos(1, 1), s.World.Get(far.Id).AiGoal);
        }

        // ================================================================ drops (R-024, CONTENT §9)

        /// <summary>280 successful drop rolls (forced d100 1) on one wild: exactly one d100 each, every item lands on the wild's
        /// cell (ItemPlaced Loot ×280, floor total 280). The drop decks refill when empty: category counts are exact after 20
        /// full cycles of the 14-card deck (fruit weight 1 since SPIRITDEPTHS-043: dew 120, charm 100, fruit 20, ribbon 20,
        /// knot 20); each kind count is within one cycle of its weight share (fruit: 5 full cycles → small 15, glow 5); never
        /// dew_sturdy / charm_temper / revival_lamp. A roll of 11 drops nothing and draws nothing.</summary>
        [Test]
        public void Drops_DeckCompositionOverManyDropsAndOneRollEach()
        {
            var b = Builder().Room(3, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wildSpec = b.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Sleeping).Next(1000);
            GameSession s = b.Build();
            World w = s.World;
            Creature wild = w.Get(wildSpec.Id);
            w.TakeEvents();
            const int n = 280;
            int placed = 0;
            for (int i = 0; i < n; i++)
            {
                w.Progress.Force(1);
                ItemRules.RollDrop(w, wild);
                Assert.AreEqual(0, w.Progress.ForcedRemaining);
                foreach (ItemPlacedEvent e in Of<ItemPlacedEvent>(w.TakeEvents()))
                {
                    Assert.AreEqual(PlaceReason.Loot, e.Reason);
                    Assert.AreEqual(new Pos(3, 1), e.Cell);
                    Assert.AreEqual(1, e.Count);
                    placed++;
                }
            }
            Assert.AreEqual(n, placed);
            var counts = new Dictionary<string, int>();
            foreach (ItemStack st in w.Floor.PileAt(new Pos(3, 1)).Stacks)
            {
                counts.TryGetValue(st.ItemId, out int c);
                counts[st.ItemId] = c + st.Count;
            }
            Assert.AreEqual(n, counts.Values.Sum());
            int Cat(ItemCategory cat) => counts.Where(kv => Db.Item(kv.Key).Category == cat).Sum(kv => kv.Value);
            Assert.AreEqual(120, Cat(ItemCategory.Dew));
            Assert.AreEqual(100, Cat(ItemCategory.Charm));
            Assert.AreEqual(20, Cat(ItemCategory.Fruit));
            Assert.AreEqual(20, Cat(ItemCategory.Ribbon));
            Assert.AreEqual(20, Cat(ItemCategory.Knot));
            void Within(string id, int draws, int deckSize, int weight)
            {
                counts.TryGetValue(id, out int c);
                int full = draws / deckSize;
                Assert.That(c, Is.InRange(full * weight, (full + 1) * weight), id);
            }
            foreach (var kv in new[] { ("dew_heal", 4), ("dew_cleanse", 2), ("dew_haste", 2), ("dew_insight", 1), ("dew_cinder", 2), ("dew_slumber", 2) })
                Within(kv.Item1, 120, 13, kv.Item2);
            foreach (var kv in new[] { ("charm_map", 3), ("charm_identify", 3), ("charm_blink", 2), ("charm_dread", 2), ("charm_lure", 2) })
                Within(kv.Item1, 100, 12, kv.Item2);
            Assert.AreEqual(15, counts["small_glow_fruit"]);
            Assert.AreEqual(5, counts["glow_fruit"]);
            Assert.AreEqual(20, counts["bond_ribbon"]);
            foreach (string k in new[] { "sturdy_knot", "nimble_knot", "resonance_knot" }) Within(k, 20, 3, 1);
            Assert.IsFalse(counts.ContainsKey("dew_sturdy"));
            Assert.IsFalse(counts.ContainsKey("charm_temper"));
            Assert.IsFalse(counts.ContainsKey("revival_lamp"));

            int remaining = w.DropDecks.Category.Remaining;
            ulong state = w.Progress.Core.State;
            w.Progress.Force(11);
            ItemRules.RollDrop(w, wild);
            Assert.AreEqual(0, Of<ItemPlacedEvent>(w.TakeEvents()).Count);
            Assert.AreEqual(remaining, w.DropDecks.Category.Remaining);
            Assert.AreEqual(state, w.Progress.Core.State, "no deck draw after a failed roll");
        }

        // ================================================================ revival lamp (R-010, AD-29)

        /// <summary>Light-out with two lamps (sparknut max 24 since SPIRITDEPTHS-043): faint at 5 → lamp 1, HP 12; faint at 65 →
        /// lamp 2, HP 12; faint at 125 → defeat "빛이 꺼짐". The first bag slot holding lamps is used; no RunEnded before the last
        /// faint.</summary>
        [Test]
        public void Lamp_TwoLampsTwoRevivalsThenDefeat()
        {
            var b = Builder().Room(5, 5).Light(0).Time(4).Bag("dew_heal", 1).Bag("revival_lamp", 2).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();
            World w = s.World;

            var ev = new List<GameEvent>(s.Submit(Command.Wait()).Events);
            Assert.AreEqual(12, w.Hero.Hp);
            Assert.AreEqual(1, w.Bag[1].Count, "slot 1 holds the lamps");
            Assert.AreEqual(RunResult.None, w.Run.Result);

            ev.AddRange(s.Testing.WaitUntil(65).Events);
            Assert.AreEqual(GameTime.FromTurns(65), w.Now);
            Assert.AreEqual(12, w.Hero.Hp);
            Assert.AreEqual(0, w.Bag.Count("revival_lamp"));
            Assert.AreEqual(0, Of<RunEndedEvent>(ev).Count);
            Assert.AreEqual(2, Of<CreatureRevivedEvent>(ev).Count);

            ev.AddRange(s.Testing.WaitUntil(200).Events);
            Assert.AreEqual(GameTime.FromTurns(125), w.Now);
            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.AreEqual("빛이 꺼짐", w.Run.DeathCause);
            Assert.AreEqual(1, Of<RunEndedEvent>(ev).Count);
            Assert.AreEqual("bond_ribbon", w.Bag[2].ItemId, "other slots untouched");
            Assert.AreEqual(1, w.Bag.Count("dew_heal"));
        }

        /// <summary>21 lamps fill slot 0 (20) and slot 1 (1): a faint uses the first slot holding one (R-010 "등잔 1개 소비").</summary>
        [Test]
        public void Lamp_UsesTheFirstSlotHoldingALamp()
        {
            var b = Builder().Room(5, 5).Bag("revival_lamp", 21).Trap("trap_spike", 2, 1, false);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();

            s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(19, s.World.Bag[0].Count);
            Assert.AreEqual(1, s.World.Bag[1].Count);
            Assert.AreEqual(12, s.World.Hero.Hp, "floor(24 × 50 / 100)");
        }

        /// <summary>Puddlit (max 23, HP 1) with burn, slowed and hasted steps on a spike: revived at floor(23 × 50 / 100) = 11;
        /// HpChanged(Revive) → CreatureRevived → StatusRemoved(Revive) for the bad statuses only; hasted stays, so the step costs
        /// 1.0 × 0.5 = 0.5 (R-002: multiplier after the processing).</summary>
        [Test]
        public void Lamp_RevivesAtHalfOfAnOddMax_RemovesOnlyBadStatuses()
        {
            var b = Builder().Room(5, 5).Bag("revival_lamp", 1).Trap("trap_spike", 2, 1, false);
            b.Hero("puddlit", 1, 1, 1).Hp(1).Status("burn", 10).Status("slowed", 10).Status("hasted", 10);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(11, w.Hero.Hp);
            Assert.AreEqual(RunResult.None, w.Run.Result);
            Assert.IsFalse(w.Hero.HasStatus("burn"));
            Assert.IsFalse(w.Hero.HasStatus("slowed"));
            Assert.IsTrue(w.Hero.HasStatus("hasted"));
            List<EventKind> k = RuleKinds(r.Events);
            int revHp = Of<HpChangedEvent>(r.Events).FindIndex(e => e.Cause == HpCause.Revive);
            Assert.IsTrue(revHp >= 0, "HpChanged(Revive)");
            HpChangedEvent revive = Of<HpChangedEvent>(r.Events)[revHp];
            Assert.AreEqual(11, revive.HpAfter);
            Assert.AreEqual(11, revive.Delta);
            Assert.Less(k.LastIndexOf(EventKind.HpChanged), k.IndexOf(EventKind.CreatureRevived) + 1);
            Assert.Less(k.IndexOf(EventKind.CreatureRevived), k.IndexOf(EventKind.StatusRemoved));
            Assert.IsTrue(Of<StatusRemovedEvent>(r.Events).All(e => e.Reason == RemoveReason.Revive));
            Assert.AreEqual(2, Of<StatusRemovedEvent>(r.Events).Count);
            Assert.AreEqual(0, Of<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(GameTime.FromDouble(0.5), w.Now);
        }

        // ================================================================ unidentified names (R-023)

        /// <summary>The R-022 target rules of an unidentified kind depend only on its category: for every dew the same targets
        /// are accepted / rejected, for every charm too — a rejection can not tell which kind it is.</summary>
        [Test]
        public void Unidentified_TargetRulesDependOnlyOnTheCategory()
        {
            var byCategory = new Dictionary<ItemCategory, string>();
            foreach (ItemDef d in Db.ItemList.Where(i => i.Unidentified))
            {
                var b = Builder().Room(9, 9).Bag(d.Id, 1);
                b.Hero("sparknut", 3, 3, 3);
                PutSpec near = b.Put("puddlit", 1, Side.Ally, 4, 3).Next(1000);
                PutSpec far = b.Put("frostbun", 1, Side.Ally, 6, 6).Next(1000);
                PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 4).Ai(WildAiState.Sleeping).Next(1000);
                GameSession s = b.Build();
                World w = s.World;
                var targets = new[]
                {
                    TargetRef.None, TargetRef.Creature(w.Hero.Id), TargetRef.Creature(near.Id), TargetRef.Creature(far.Id),
                    TargetRef.Creature(wild.Id), TargetRef.Creature(999), TargetRef.At(new Pos(3, 3)), TargetRef.At(new Pos(4, 3)),
                    TargetRef.At(new Pos(6, 6)), TargetRef.At(new Pos(2, 2)),
                };
                string sig = string.Join(",", targets.Select(t => InventoryRules.ValidateUse(w, 0, t).ToString()));
                sig += "|" + string.Join(",", new[] { new Pos(3, 3), new Pos(4, 3), new Pos(8, 3), new Pos(9, 3), new Pos(3, 4) }
                    .Select(p => ItemRules.ValidateThrow(w, 0, p).ToString()));
                if (byCategory.TryGetValue(d.Category, out string first)) Assert.AreEqual(first, sig, d.Id);
                else byCategory[d.Category] = sig;
            }
            Assert.AreEqual(2, byCategory.Count);
        }

        /// <summary>A thrown unidentified charm: the log lines of the step show only its glyph name, never the real name.</summary>
        [Test]
        public void Unidentified_ThrownCharmLogShowsOnlyTheGlyphName()
        {
            var b = Builder().Room(9, 5).Bag("charm_dread", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            string shown = Identification.DisplayName(s.World, "charm_dread");
            string real = Db.Item("charm_dread").Name;
            Assert.AreNotEqual(real, shown);

            StepResult r = s.Submit(Command.Throw(0, new Pos(4, 1)));

            List<LogLineEvent> lines = Of<LogLineEvent>(r.Events);
            Assert.IsTrue(lines.Any(l => l.Text.Contains(shown)), string.Join(" / ", lines.Select(l => l.Text)));
            Assert.IsFalse(lines.Any(l => l.Text.Contains(real)), string.Join(" / ", lines.Select(l => l.Text)));
        }

        // ================================================================ determinism (R-001)

        /// <summary>The same seed and the same item-heavy command list on a real floor 1 → the same per-step events and final
        /// fingerprint (throws, blink, dread, map, identify choice, drinks, Search, Equip/Unequip, waits until light changes).</summary>
        [TestCase(2u)]
        [TestCase(11u)]
        [TestCase(29u)]
        public void Determinism_ItemPlayReplaysExactly(uint seed)
        {
            Assert.AreEqual(Scripted(seed), Scripted(seed));
        }

        private static string Scripted(uint seed)
        {
            ScenarioBuilder b = ScenarioBuilder.FromNewRun(Db, seed, "puddlit", 1);
            b.Bag("dew_cinder", 2).Bag("charm_blink", 2).Bag("charm_dread", 1).Bag("charm_map", 1).Bag("charm_identify", 1)
                .Bag("dew_heal", 2).Bag("sturdy_knot", 1).Bag("dew_haste", 1).Light(120);
            GameSession s = b.Build();
            World w = s.World;
            var sb = new System.Text.StringBuilder();
            void Do(Command c)
            {
                StepResult r = s.Submit(c);
                if (s.State == SessionState.AutoActive) r = StepResult.Combine(new List<StepResult> { r, s.RunAuto(300) });
                sb.Append(c.Kind).Append(r.Accepted ? "+" : "-" + r.Reject).Append(':');
                foreach (GameEvent e in r.Events) sb.Append(e.Kind).Append(',');
                sb.Append('\n');
                while (s.State == SessionState.AwaitingItemChoice) Do(Command.ChooseItemTarget(w.Pending.Item.Candidates[0]));
            }
            int Slot(string id)
            {
                for (int i = 0; i < Bag.Slots; i++)
                {
                    if (w.Bag[i] != null && w.Bag[i].ItemId == id) return i;
                }
                return 0;
            }
            Do(Command.Throw(Slot("dew_cinder"), w.Hero.Pos.Step(Dir.E).Step(Dir.E)));
            Do(Command.UseItem(Slot("charm_map")));
            Do(Command.UseItem(Slot("charm_blink")));
            Do(Command.Search());
            Do(Command.UseItem(Slot("charm_identify")));
            Do(Command.UseItem(Slot("charm_dread")));
            Do(Command.Equip(Slot("sturdy_knot"), w.Hero.Id));
            Do(Command.UseItem(Slot("charm_blink")));
            for (int i = 0; i < 25 && s.State == SessionState.AwaitingCommand; i++) Do(Command.Move((Dir)(i % 8)));
            Do(Command.UseItem(Slot("dew_haste")));
            Do(Command.Unequip(w.Hero.Id));
            Do(Command.Throw(Slot("dew_cinder"), w.Hero.Pos.Step(Dir.S)));
            Do(Command.Rest());
            return sb + "\n" + s.Fingerprint();
        }
    }
}
