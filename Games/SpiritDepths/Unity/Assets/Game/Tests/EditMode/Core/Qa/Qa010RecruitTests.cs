using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 010 — R-015 recruiting and releasing: the chance table over HP / status / level grids against the hand formula
    /// (review W-2: dazed and icebound bonus), the d100 boundary, success and failure state and event order, the wild-AI reset
    /// and party memory update (review W-6), W-5 (trait flee flag), reject codes and their order, party size, release.
    /// Real default rule set; <see cref="Qa010.NoAi"/> unless the AI is part of the test.
    /// </summary>
    public class Qa010RecruitTests
    {
        private const int Ribbon = 0;

        private static ScenarioBuilder Base(int heroLevel = 1, bool ai = false)
        {
            ScenarioBuilder b = ai ? Qa010.WithAi() : Qa010.NoAi();
            b.Room(5, 5).Bag("bond_ribbon", 2);
            b.Hero("sparknut", heroLevel, 1, 1);
            return b;
        }

        private static Command Give(int id) => Command.UseItem(Ribbon, TargetRef.Creature(id));

        // ---------------------------------------------------------------- chance grid (W-2)

        private static readonly string[][] StatusSets =
        {
            new string[0],
            new[] { "asleep" },
            new[] { "dazed" },
            new[] { "icebound" },
            new[] { "asleep", "dazed", "icebound" },
            new[] { "burn" },
            new[] { "soaked" },
            new[] { "scared" },
            new[] { "slowed" },
            new[] { "burn", "soaked", "slowed" },
        };

        private static bool SleepLike(string[] set)
        {
            foreach (string s in set)
            {
                if (s == "asleep" || s == "dazed" || s == "icebound") return true;
            }
            return false;
        }

        /// <summary>Every HP 1..max, hero Lv 1/2/4, wild clodpup Lv 1..8, 10 status sets × AI 자는 중 or not: Chance = the hand
        /// formula with the hand-computed wild max HP (R-005 × 75 %).</summary>
        [Test]
        public void R015_ChanceGrid_HpStatusLevel_MatchesTheHandFormula([Values(1, 2, 4)] int heroLevel, [Values(false, true)] bool sleepingAi)
        {
            int checkedCells = 0;
            for (int wl = 1; wl <= 8; wl++)
            {
                foreach (string[] set in StatusSets)
                {
                    ScenarioBuilder b = Base(heroLevel);
                    PutSpec wild = b.Put("clodpup", wl, Side.Wild, 2, 1);
                    foreach (string st in set) wild.Status(st, 3);
                    if (sleepingAi) wild.Ai(WildAiState.Sleeping);
                    GameSession s = b.Build();
                    Creature c = Qa010.C(s, wild);
                    int max = Qa007.HandMaxHp("clodpup", wl, true);
                    Assert.AreEqual(max, c.MaxHp, "wild max HP Lv " + wl);
                    bool bonus = sleepingAi || SleepLike(set);
                    for (int hp = 1; hp <= max; hp++)
                    {
                        s.Testing.SetHp(wild.Id, hp);
                        int expected = Qa010.Chance(hp, max, bonus, wl, heroLevel);
                        Assert.AreEqual(expected, RecruitRules.Chance(s.World, c),
                            "hero Lv" + heroLevel + " wild Lv" + wl + " hp " + hp + "/" + max + " [" + string.Join(",", set) + "] ai-sleep " + sleepingAi);
                        checkedCells++;
                    }
                }
            }
            Assert.Greater(checkedCells, 2000);
        }

        /// <summary>Review W-2 rows typed by hand: clodpup Lv1 full HP (16/16) → 20; + dazed / icebound / asleep / both → 35 (once).</summary>
        [TestCase("dazed", null, 35)]
        [TestCase("icebound", null, 35)]
        [TestCase("asleep", "dazed", 35)]
        [TestCase("dazed", "icebound", 35)]
        [TestCase("burn", null, 20)]
        [TestCase("scared", "slowed", 20)]
        public void R015_StatusBonusRows(string a, string b2, int expected)
        {
            ScenarioBuilder b = Base();
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Status(a, 2);
            if (b2 != null) wild.Status(b2, 2);
            GameSession s = b.Build();
            Assert.AreEqual(expected, RecruitRules.Chance(s.World, Qa010.C(s, wild)));
        }

        /// <summary>d100 ≤ chance succeeds, chance + 1 fails — at the clamps (5, 95) and inside, with the dazed / icebound bonus.</summary>
        [TestCase(1, 1, 0, null, 20)]          // full HP, same Lv
        [TestCase(1, 1, 4, "dazed", 80)]       // 25 % + dazed
        [TestCase(1, 1, 4, "icebound", 80)]    // 25 % + icebound
        [TestCase(1, 3, 6, null, 44)]          // AC-09: hp% 26, Lv +2
        [TestCase(1, 6, 0, null, 5)]           // Lv +5 → clamp 5
        [TestCase(1, 1, -1, "asleep", 95)]     // max HP 150, HP 1 → hp% 0 → 20 + 60 + 15 = 95
        public void R015_RollBoundary(int heroLevel, int wildLevel, int hp, string status, int chance)
        {
            foreach (bool success in new[] { true, false })
            {
                ScenarioBuilder b = Base(heroLevel);
                PutSpec wild = b.Put("clodpup", wildLevel, Side.Wild, 2, 1);
                if (hp == -1) wild.Stats(150, null, null, null).Hp(1);
                else if (hp > 0) wild.Hp(hp);
                if (status != null) wild.Status(status, 3);
                b.Roll(success ? chance : chance + 1);
                GameSession s = b.Build();
                Assert.AreEqual(chance, RecruitRules.Chance(s.World, Qa010.C(s, wild)), "premise");

                StepResult r = s.Submit(Give(wild.Id));

                Assert.IsTrue(r.Accepted);
                RecruitAttemptedEvent e = Qa010.Of<RecruitAttemptedEvent>(r.Events)[0];
                Assert.AreEqual(chance, e.ChancePct);
                Assert.AreEqual(success, e.Success, "roll " + (success ? chance : chance + 1));
                Assert.AreEqual(success ? Side.Ally : Side.Wild, Qa010.C(s, wild).Side);
                Assert.AreEqual(1, s.World.Bag.Count("bond_ribbon"), "the ribbon is used either way");
                Assert.AreEqual(GameTime.FromTurns(1), s.World.Hero.NextTime, "1.0 either way");
            }
        }

        // ---------------------------------------------------------------- success state (W-6)

        /// <summary>
        /// Success on a hunting, dazed, soaked wild with a cooldown and Next=2.5: party end, Lv min(3, hero 2) = 2, exp 0, HP
        /// ratio, statuses gone (daze immunity from now), cooldown and next time kept, every wild-AI field equal to a freshly
        /// created ally's (review W-6), moves kept. Event order: ItemUsed → RecruitAttempted → HpChanged → StatusRemoved × 2
        /// → VisionChanged.
        /// </summary>
        [Test]
        public void R015_Success_FullStateAndEventOrder()
        {
            ScenarioBuilder b = Base(2);
            b.Time(1);
            PutSpec old = b.Put("frostcap", 1, Side.Ally, 1, 2);
            PutSpec wild = b.Put("clodpup", 3, Side.Wild, 2, 1).Hp(12).Hunting(1, 1).Status("dazed", 2).Status("soaked", 3)
                .Cooldown("mud_toss", 7).Next(2.5);
            b.Roll(1);
            GameSession s = b.Build();
            Creature c = Qa010.C(s, wild);
            c.InvestigateWaits = 2; // internal (AD-21): fields a hunting wild may carry from an earlier 살핌 / 도망
            c.FleeUntil = GameTime.FromTurns(9);
            c.AiGoal = new Pos(3, 3);
            int hpPct = 12 * 100 / Qa007.HandMaxHp("clodpup", 3, true); // 12/23 → 52
            Creature fresh = Qa010.C(s, old);

            StepResult r = s.Submit(Give(wild.Id));

            Assert.AreEqual(Side.Ally, c.Side);
            CollectionAssert.AreEqual(new[] { old.Id, wild.Id }, s.World.Party.AllyIds, "recruit order: the end");
            Assert.AreEqual(2, c.Level, "min(3, hero 2)");
            Assert.AreEqual(0, c.Exp);
            int max = Qa007.HandMaxHp("clodpup", 2, false);
            Assert.AreEqual(max, c.MaxHp, "no wild correction");
            Assert.AreEqual(System.Math.Max(1, max * hpPct / 100), c.Hp);
            Assert.AreEqual(0, c.Statuses.Count);
            Assert.AreEqual(GameTime.FromTurns(1), c.DazeImmuneFrom, "R-009 daze immunity starts now");
            Assert.AreEqual(GameTime.FromTurns(7), c.CooldownReadyAt("mud_toss"), "cooldown kept");
            Assert.AreEqual(GameTime.FromDouble(2.5), c.NextTime, "next action time kept");
            CollectionAssert.AreEqual(new[] { "mud_toss", null, null }, Qa010.Moves(c));
            Assert.AreEqual(fresh.BrainId, c.BrainId);
            Assert.AreEqual(fresh.Ai, c.Ai, "AI state = a created ally's");
            Assert.AreEqual(fresh.AiGoal, c.AiGoal);
            Assert.AreEqual(fresh.LastSeen, c.LastSeen);
            Assert.AreEqual(fresh.InvestigateWaits, c.InvestigateWaits);
            Assert.AreEqual(fresh.FleeUntil, c.FleeUntil);
            CollectionAssert.AreEqual(new[]
            {
                EventKind.ItemUsed, EventKind.RecruitAttempted, EventKind.HpChanged, EventKind.StatusRemoved, EventKind.StatusRemoved,
                EventKind.VisionChanged,
            }, KindsUntilTurnEnd(r.Events));
            RecruitAttemptedEvent e = Qa010.Of<RecruitAttemptedEvent>(r.Events)[0];
            Assert.IsTrue(e.Success);
            Assert.AreEqual(2, e.NewLevel);
            foreach (StatusRemovedEvent sr in Qa010.Of<StatusRemovedEvent>(r.Events)) Assert.AreEqual(RemoveReason.Recruit, sr.Reason);
        }

        /// <summary>Review W-6 (UpdateMemory): Room(12,3), hero (1,1), wild (2,1). Cell (10,2) with an item is inside the
        /// wild's sight (8² + 1² = 65 ≤ 72) and outside the hero's (9² + 1² = 82). Success → remembered with its item at once;
        /// failure → not.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void R015_Success_TheNewAllysSightEntersPartyMemoryAtOnce(bool success)
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(12, 3).Bag("bond_ribbon", 1).Item(10, 2, "glow_fruit");
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1);
            b.Roll(success ? 20 : 21);
            GameSession s = b.Build();
            var cell = new Pos(10, 2);
            Assert.IsFalse(s.World.IsRemembered(cell), "premise");

            StepResult r = s.Submit(Give(wild.Id));

            Assert.AreEqual(success, s.World.IsRemembered(cell));
            int idx = s.World.Floor.Grid.Index(cell);
            Assert.AreEqual(success ? "glow_fruit" : null, s.World.Floor.RememberedTopItem[idx]);
            Assert.AreEqual(success, s.World.IsPartyVisible(cell));
            Assert.AreEqual(success ? 1 : 0, Qa010.Of<VisionChangedEvent>(r.Events).Count >= 1 ? 1 : 0);
        }

        // ---------------------------------------------------------------- failure

        /// <summary>Failure on an asleep, dazed, icebound wild in AI 자는 중: only asleep is removed, AI → 쫓음 (last seen = the
        /// hero's cell), dazed and icebound stay. Order ItemUsed → RecruitAttempted → StatusRemoved(asleep) → AiStateChanged.</summary>
        [Test]
        public void R015_Failure_WakesAndHunts_OtherStatusesStay()
        {
            ScenarioBuilder b = Base();
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Status("asleep", 4).Status("dazed", 2).Status("icebound", 3)
                .Ai(WildAiState.Sleeping);
            b.Roll(36); // chance 35
            GameSession s = b.Build();

            StepResult r = s.Submit(Give(wild.Id));

            Creature c = Qa010.C(s, wild);
            Assert.AreEqual(Side.Wild, c.Side);
            Assert.AreEqual(1, c.Level);
            Assert.IsFalse(c.HasStatus("asleep"));
            Assert.IsTrue(c.HasStatus("dazed"));
            Assert.IsTrue(c.HasStatus("icebound"));
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(1, 1), c.LastSeen);
            CollectionAssert.AreEqual(new[] { EventKind.ItemUsed, EventKind.RecruitAttempted, EventKind.StatusRemoved, EventKind.AiStateChanged },
                KindsUntilTurnEnd(r.Events));
            RecruitAttemptedEvent e = Qa010.Of<RecruitAttemptedEvent>(r.Events)[0];
            Assert.IsFalse(e.Success);
            Assert.AreEqual(35, e.ChancePct);
            Assert.AreEqual(0, s.World.Allies.Count);
        }

        /// <summary>R-015 literal "실패 → AI 쫓음" also for a wild in trait 도망 (observation: the flee ends early; FleeUntil
        /// is left behind but unused because TraitFleeUsed stays true).</summary>
        [Test]
        public void R015_Failure_OnATraitFleeingWild_Hunts()
        {
            ScenarioBuilder b = Base();
            PutSpec wild = b.Put("staticfluff", 1, Side.Wild, 2, 1);
            GameSession s = b.Build();
            s.Testing.SetHp(wild.Id, 9);
            s.Testing.Roll(1, 90); // 7 damage → 2/12 → trait flee
            Assert.IsTrue(s.Submit(Command.Move(Dir.E)).Accepted);
            Assert.AreEqual(WildAiState.Fleeing, Qa010.C(s, wild).Ai, "premise");
            s.Testing.Roll(100);

            StepResult r = s.Submit(Give(wild.Id));

            Assert.AreEqual(WildAiState.Hunting, Qa010.C(s, wild).Ai);
            Assert.AreEqual(1, Qa010.Of<AiStateChangedEvent>(r.Events).Count);
        }

        [Test]
        public void R015_Failure_OnAHuntingWild_NoStateEvents()
        {
            ScenarioBuilder b = Base();
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hunting(1, 1);
            b.Roll(21);
            GameSession s = b.Build();

            StepResult r = s.Submit(Give(wild.Id));

            CollectionAssert.AreEqual(new[] { EventKind.ItemUsed, EventKind.RecruitAttempted }, KindsUntilTurnEnd(r.Events));
            Assert.AreEqual(WildAiState.Hunting, Qa010.C(s, wild).Ai);
        }

        // ---------------------------------------------------------------- rejects, party size

        [Test]
        public void R015_RejectCodes_AndTheirOrder()
        {
            ScenarioBuilder b = Base();
            PutSpec a1 = b.Put("clodpup", 1, Side.Ally, 1, 2);
            PutSpec a2 = b.Put("frostcap", 1, Side.Ally, 1, 3);
            PutSpec boss = b.Put("moundmother", 5, Side.Wild, 2, 2);
            PutSpec summon = b.Put("clodpup", 1, Side.Wild, 2, 1).Summon();
            PutSpec farBoss = b.Put("bellcrab", 5, Side.Wild, 4, 4);
            PutSpec farWild = b.Put("clodpup", 1, Side.Wild, 3, 1);
            GameSession s = b.Build();

            Qa010.Rejected(s, Give(farWild.Id), RejectReason.NoTarget);
            Qa010.Rejected(s, Give(farBoss.Id), RejectReason.NoTarget);          // NoTarget before NotRecruitable
            Qa010.Rejected(s, Give(boss.Id), RejectReason.NotRecruitable);       // NotRecruitable before PartyFull
            Qa010.Rejected(s, Give(summon.Id), RejectReason.NotRecruitable);
            Qa010.Rejected(s, Command.UseItem(Ribbon, TargetRef.At(new Pos(2, 2))), RejectReason.NotRecruitable);
            Qa010.Rejected(s, Command.UseItem(Ribbon, TargetRef.At(new Pos(2, 3))), RejectReason.NoTarget); // empty cell
            Qa010.Rejected(s, Command.UseItem(Ribbon), RejectReason.NoTarget);
            Qa010.Rejected(s, Give(a1.Id), RejectReason.NoTarget);
            Qa010.Rejected(s, Give(s.World.Hero.Id), RejectReason.NoTarget);
            Qa010.Rejected(s, Give(4242), RejectReason.NoTarget);
            Assert.AreEqual(2, s.World.Bag.Count("bond_ribbon"));
            Assert.AreEqual(2, s.World.Allies.Count);

            // two allies + an adjacent plain wild → PartyFull; after a release the same ribbon works
            s.Testing.Remove(summon.Id);
            PutSpec wild = s.Testing.Spawn("clodpup", 1, Side.Wild, 2, 1);
            Qa010.Rejected(s, Give(wild.Id), RejectReason.PartyFull);
            Assert.IsTrue(s.Submit(Command.Release(a1.Id)).Accepted);
            s.Testing.Roll(1);
            Assert.IsTrue(s.Submit(Give(wild.Id)).Accepted);
            CollectionAssert.AreEqual(new[] { a2.Id, wild.Id }, s.World.Party.AllyIds);
            PutSpec third = s.Testing.Spawn("clodpup", 1, Side.Wild, 2, 3);
            s.Testing.Remove(boss.Id);
            s.World.TakeEvents();
            // (2,3) is not adjacent to (1,1); move the target next to the hero
            Qa010.Rejected(s, Give(third.Id), RejectReason.NoTarget);
        }

        [Test]
        public void R015_TheLastRibbonEmptiesItsSlot()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(5, 5).Bag("bond_ribbon", 1).Bag("dew_heal", 2);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1);
            b.Roll(100);
            GameSession s = b.Build();

            Assert.IsTrue(s.Submit(Give(wild.Id)).Accepted);

            Assert.IsNull(s.World.Bag[0]);
            Assert.AreEqual("dew_heal", s.World.Bag[1].ItemId);
            Qa010.Rejected(s, Give(wild.Id), RejectReason.InvalidItemTarget);
        }

        /// <summary>R-016 (with the AI installed): a focus on the recruited creature is released, and the new ally cannot be
        /// focused (not a wild).</summary>
        [Test]
        public void R016_FocusOnTheRecruitIsReleased()
        {
            ScenarioBuilder b = Base(ai: true);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(2).Ai(WildAiState.Sleeping).Status("asleep", 9);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted);
            Assert.AreEqual(wild.Id, s.World.Party.FocusId);
            s.Testing.Roll(1);

            StepResult r = s.Submit(Give(wild.Id));

            Assert.AreEqual(Side.Ally, Qa010.C(s, wild).Side);
            Assert.IsNull(s.World.Party.FocusId);
            List<FocusChangedEvent> f = Qa010.Of<FocusChangedEvent>(r.Events);
            Assert.AreEqual(1, f.Count);
            Assert.IsNull(f[0].TargetId);
            Qa010.Rejected(s, Command.Focus(wild.Id), RejectReason.NoTarget);
        }

        // ---------------------------------------------------------------- release

        [Test]
        public void R015_Release_KnotStacksIntoAFullBagSlotOfTheSameKind_OrFallsOnTheHeroCell()
        {
            foreach (int knots in new[] { 19, 20 })
            {
                ScenarioBuilder b = Qa010.NoAi();
                b.Room(5, 5).Bag("sturdy_knot", knots).FillBag();
                b.Hero("sparknut", 1, 1, 1);
                PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2).Knot("sturdy_knot");
                GameSession s = b.Build();
                Assert.AreEqual(0, s.World.Bag.FreeSlots);

                StepResult r = s.Submit(Command.Release(ally.Id));

                Assert.IsTrue(r.Accepted);
                Assert.AreEqual(GameTime.Zero, s.World.Now);
                if (knots == 19)
                {
                    Assert.AreEqual(20, s.World.Bag.Count("sturdy_knot"), "19 + 1 fits in the same slot");
                    Assert.IsNull(s.World.Floor.PileAt(new Pos(1, 1)));
                }
                else
                {
                    Assert.AreEqual(20, s.World.Bag.Count("sturdy_knot"));
                    Assert.AreEqual("sturdy_knot", s.World.Floor.PileAt(new Pos(1, 1)).Top.ItemId);
                    Assert.AreEqual(PlaceReason.BagOverflow, Qa010.Of<ItemPlacedEvent>(r.Events)[0].Reason);
                }
                Qa010.Rejected(s, Command.Release(ally.Id), RejectReason.NoTarget);
            }
        }

        [Test]
        public void R015_Release_WithoutAKnot_EventsAndNoItem()
        {
            ScenarioBuilder b = Base();
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2);
            GameSession s = b.Build();
            string bagBefore = BagText(s);

            StepResult r = s.Submit(Command.Release(ally.Id));

            CollectionAssert.AreEqual(new[] { EventKind.AllyReleased, EventKind.CreatureRemoved, EventKind.VisionChanged }, KindsUntilTurnEnd(r.Events));
            Assert.AreEqual(bagBefore, BagText(s));
            Assert.IsNull(s.World.Get(ally.Id));
            Assert.AreEqual(0, s.World.Allies.Count);
        }

        // ---------------------------------------------------------------- W-5: trait flee flag

        /// <summary>
        /// Review W-5. A staticfluff (도망 임계 25 %) is hit below 25 % → it trait-flees (flag set). It is then recruited. R-015 /
        /// the RecruitRules comment: a recruited ally equals one created as an ally, so TraitFleeUsed must be false like a
        /// created ally's. Behavioural part: the recruited ally hit below 25 % keeps its (ally) state — no wild flee.
        /// </summary>
        [Test]
        public void W5_RecruitedTraitFleer_HasNoWildFleeFlag()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(5, 5).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec created = b.Put("staticfluff", 1, Side.Ally, 1, 2);
            PutSpec wild = b.Put("staticfluff", 1, Side.Wild, 2, 1);
            GameSession s = b.Build();
            Creature c = Qa010.C(s, wild);
            s.Testing.SetHp(wild.Id, 9); // bump: floor(11 × 10 × 90 / 14 / 100) = 7 → 2/12 ≤ 25 %
            s.Testing.Roll(1, 90);
            Assert.IsTrue(s.Submit(Command.Move(Dir.E)).Accepted);
            Assume.That(c.Hp > 0, "the hit must not kill it");
            Assert.IsTrue(c.TraitFleeUsed, "premise: the trait flee happened");
            Assert.AreEqual(WildAiState.Fleeing, c.Ai);

            s.Testing.Roll(1);
            Assert.IsTrue(s.Submit(Give(wild.Id)).Accepted);
            Assert.AreEqual(Side.Ally, c.Side);
            Assert.IsNull(c.FleeUntil, "FleeUntil is reset");

            Assert.AreEqual(Qa010.C(s, created).TraitFleeUsed, c.TraitFleeUsed,
                "W-5: a recruited ally's wild-only TraitFleeUsed must equal a created ally's (false)");
        }

        // ----------------------------------------------------------------

        /// <summary>
        /// Rule event kinds (no log lines) of the hero's action: every event emitted at the time of the step's first event
        /// (the action itself). The list is cut at the first event of a later time — the time phases that run after the hero
        /// spent its 1.0 (e.g. IC-05 LightChanged at every whole time, P09) are not part of the action. The cut prefix is then
        /// compared exactly, so an extra recruit / release event still fails the test.
        /// </summary>
        private static List<EventKind> KindsUntilTurnEnd(IReadOnlyList<GameEvent> events)
        {
            var kinds = new List<EventKind>();
            GameTime? at = null;
            for (int i = 0; i < events.Count; i++)
            {
                GameEvent e = events[i];
                if (e.Kind == EventKind.LogLine) continue;
                if (!at.HasValue) at = e.Time;
                else if (e.Time != at.Value) break;
                kinds.Add(e.Kind);
            }
            return kinds;
        }

        private static string BagText(GameSession s)
        {
            var parts = new List<string>();
            for (int i = 0; i < Bag.Slots; i++) parts.Add(s.World.Bag[i] == null ? "-" : s.World.Bag[i].ItemId + "x" + s.World.Bag[i].Count);
            return string.Join(",", parts);
        }
    }
}
