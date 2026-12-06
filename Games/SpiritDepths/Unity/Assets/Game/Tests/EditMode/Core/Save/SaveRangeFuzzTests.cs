using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Save.SaveFixtures;

namespace SpiritDepths.Tests.Save
{
    /// <summary>
    /// DS-20 값 범위 principle 1 (a legal state must load), checked by play instead of by reading code (review 012 R-6/R-7):
    /// real generated floors with AI wilds, allies, statuses, traps and items are driven at random, and after every step
    /// <c>SaveCodec.Decode(SaveCodec.Encode(w))</c> must be Ok and re-encode to the same world JSON. Two drivers:
    /// <see cref="SaveRangeFuzz.Driver.Ai"/> is the QA 008 AI fuzz driver (same setup, stimuli and hero commands, same
    /// random streams — seed 8 floor 4 reaches 살핌 count 4 within 60 steps with the SPIRITDEPTHS-044 data; it was seed 8 floor 8
    /// before, review 012 R-7), <see cref="SaveRangeFuzz.Driver.Items"/>
    /// adds a bag of every item kind, item/throw/equip/descend/rest commands and answers the choices. The large run is
    /// <c>SaveRangeFuzzSimTests</c> (AD-22).
    /// </summary>
    public sealed class SaveRangeFuzzTests
    {
        [Test]
        public void R7_AiFuzzSeed8Floor4_EveryStepRoundTrips()
        {
            var fails = new List<string>();
            var stats = new SaveRangeFuzz.Stats();
            SaveRangeFuzz.Play(8, 4, 60, SaveRangeFuzz.Driver.Ai, fails, stats);
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(20, fails.Count))));
            Assert.Greater(stats.MaxInvestigateWaits, Db.Balance.Get("investigateWaits"),
                "premise: the run reaches a 살핌 count above balance.investigateWaits (R-7)");
        }

        [TestCase(1u, 3)]
        [TestCase(2u, 7)]
        public void ItemsFuzz_EveryStepRoundTrips(uint seed, int floor)
        {
            var fails = new List<string>();
            var stats = new SaveRangeFuzz.Stats();
            SaveRangeFuzz.Play(seed, floor, 150, SaveRangeFuzz.Driver.Items, fails, stats);
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(20, fails.Count))));
            Assert.Greater(stats.RoundTrips, 100);
        }

        /// <summary>R-7 regression, by hand: a burning wild standing at its 살핌 goal gains a wait per sourceless hit past the
        /// cap (Perception.BecomeHunting keeps goal and count, F-010 AC-16) — the save of that world loads.</summary>
        [Test]
        public void R7_BurningInvestigatorPastTheCap_SavesAndLoads()
        {
            // The Qa008 R017_UnseenSourcelessHitWhileInvestigatingAtTheGoal room: the wild is out of the hero's sight.
            ScenarioBuilder b = Builder().Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Stats(500, null, null, null).Investigating(16, 1).Status("burn", 8);
            GameSession s = b.Build();
            Creature c = s.World.Get(wild.Id);
            int cap = Db.Balance.Get("investigateWaits");
            int max = 0;
            for (int i = 0; i < 40 && !s.World.Run.Ended && s.World.Get(wild.Id) == c; i++)
            {
                Assert.IsTrue(s.Submit(Command.Wait()).Accepted);
                max = Math.Max(max, c.InvestigateWaits);
                LoadResult r = SaveCodec.Decode(SaveCodec.Encode(s.World), Db, DefaultRules);
                Assert.IsTrue(r.Ok, "step " + i + " (살핌 count " + c.InvestigateWaits + "): " + r.Message);
                Assert.AreEqual(s.Fingerprint(), WorldJson.Encode(r.World), "step " + i);
            }
            Assert.Greater(max, cap, "premise: the burn ticks push the 살핌 count past balance.investigateWaits");
        }
    }

    /// <summary>The random driver of <see cref="SaveRangeFuzzTests"/> and <c>SaveRangeFuzzSimTests</c>.</summary>
    internal static class SaveRangeFuzz
    {
        internal enum Driver { Ai, Items }

        internal sealed class Stats
        {
            internal int Runs, Steps, RoundTrips, Choices, Descents, MaxInvestigateWaits, RunsEnded, MaxResumeDelayQuarters, MaxForcedWaits;

            internal string Report() =>
                "runs " + Runs + ", steps " + Steps + ", round trips " + RoundTrips + ", choices " + Choices + ", descents " + Descents +
                ", runs ended " + RunsEnded + ", max 살핌 count " + MaxInvestigateWaits + ", max hero delay at a save " +
                MaxResumeDelayQuarters + " q, max hero forced waits at a save " + MaxForcedWaits;
        }

        private static readonly string[] Plain =
        {
            "sparknut", "hearthtail", "puddlit", "wellfawn", "frostbun", "iciclehare", "clodpup", "cairnhound",
            "staticfluff", "stormjelly", "frostcap", "diverbug", "foxfire", "flickfinch",
        };

        private static readonly string[] Statuses = { "burn", "icebound", "soaked", "dazed", "slowed", "asleep", "empowered", "guarded", "hasted", "regrowth", "scared" };

        private static readonly string[] BagItems =
        {
            "dew_heal", "dew_haste", "dew_cinder", "dew_slumber", "dew_sturdy", "dew_insight", "dew_cleanse", "charm_temper",
            "charm_dread", "charm_blink", "charm_identify", "charm_lure", "glow_fruit", "sturdy_knot", "nimble_knot", "bond_ribbon",
        };

        /// <summary>One run on real floor <paramref name="floor"/>: setup, then up to <paramref name="steps"/> steps, each
        /// followed by the save round trip.</summary>
        internal static void Play(uint seed, int floor, int steps, Driver driver, List<string> fails, Stats stats)
        {
            Pcg32 rng = Pcg32.Seed(seed, 0xA108); // the QA 008 driver stream: the Ai driver replays its floors exactly
            string starter = Db.Starters[(int)(seed % (uint)Db.Starters.Count)].Id;
            string tag = driver + " seed " + seed + " floor " + floor;
            GameSession s;
            try
            {
                s = ScenarioBuilder.FromNewRun(Db, seed, starter, floor, DefaultRules).Build();
                Setup(s, rng);
                if (driver == Driver.Items) FillBag(s.World, rng);
            }
            catch (Exception e)
            {
                fails.Add(tag + " setup: " + e.GetType().Name + " " + e.Message);
                return;
            }
            stats.Runs++;
            RoundTrip(s, tag + " start", fails, stats);
            for (int step = 0; step < steps; step++)
            {
                if (s.World.Run.Ended) break;
                if (driver == Driver.Ai && s.State != SessionState.AwaitingCommand) break;
                string at = tag + " step " + step;
                StepResult r;
                try
                {
                    if (driver == Driver.Ai)
                    {
                        Stimulus(s.World, rng);
                        r = s.Submit(AiCommand(s.World, rng));
                    }
                    else
                    {
                        if (rng.NextBelow(100) < 5) Stimulus(s.World, rng);
                        Command c = ItemsCommand(s, rng, stats);
                        int before = s.World.Floor.Number;
                        r = c == null ? s.Continue() : s.Submit(c);
                        if (s.World.Floor != null && s.World.Floor.Number != before) stats.Descents++;
                    }
                }
                catch (Exception e)
                {
                    fails.Add(at + ": " + e.GetType().Name + " " + e.Message);
                    return;
                }
                stats.Steps++;
                foreach (Creature c in s.World.Creatures)
                {
                    if (c.Side == Side.Wild && c.InvestigateWaits > stats.MaxInvestigateWaits) stats.MaxInvestigateWaits = c.InvestigateWaits;
                }
                if (!RoundTrip(s, at, fails, stats)) return;
            }
            if (s.World.Run.Ended) stats.RunsEnded++;
        }

        /// <summary>Decode(Encode(w)) is Ok and encodes back to the same world, and GameHost would resume it (SPIRITDEPTHS-040:
        /// the host's resume rules — W-6 delay / forced waits — never refuse a played state). A finished run is never saved
        /// (R-028): skipped.</summary>
        private static bool RoundTrip(GameSession s, string at, List<string> fails, Stats stats)
        {
            if (s.World.Run.Ended) return true;
            string world = WorldJson.Encode(s.World);
            LoadResult r = SaveCodec.Decode(SaveCodec.Encode(s.World), Db, DefaultRules);
            stats.RoundTrips++;
            if (!r.Ok)
            {
                fails.Add(at + " (" + s.State + "): load " + r.Error + " " + r.Message);
                return false;
            }
            if (WorldJson.Encode(r.World) != world)
            {
                fails.Add(at + ": the loaded world encodes differently");
                return false;
            }
            string refused = GameHost.ResumeProblem(r.World);
            if (refused != null)
            {
                fails.Add(at + " (" + s.State + "): the host would not resume it: " + refused);
                return false;
            }
            Creature hero = r.World.Hero;
            if (hero != null)
            {
                stats.MaxResumeDelayQuarters = Math.Max(stats.MaxResumeDelayQuarters, hero.NextTime.Quarters - r.World.Now.Quarters);
                foreach (StatusInstance st in hero.Statuses) stats.MaxForcedWaits = Math.Max(stats.MaxForcedWaits, st.ActionsLeft);
            }
            return true;
        }

        // ---- QA 008 AI fuzz driver (copied: Qa008AiFuzzTests.Setup / Stimulus / HeroCommand) ----

        private static void Setup(GameSession s, Pcg32 rng)
        {
            World w = s.World;
            if (rng.NextBelow(3) != 0) new PutSpec(w.Hero.Id, w).Stats(3000, null, null, null);
            int allies = rng.NextBelow(3);
            for (int i = 0; i < Dirs.All.Count && allies > 0; i++)
            {
                Pos p = w.Hero.Pos.Step(Dirs.All[i]);
                if (!Free(w, p)) continue;
                PutSpec a = s.Testing.Spawn(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(12), Side.Ally, p.X, p.Y);
                if (rng.NextBelow(2) == 0) a.Stats(400, null, null, null);
                allies--;
            }
            int extra = rng.NextBelow(4);
            var cells = new List<Pos>();
            TileGrid g = w.Floor.Grid;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    int d = Pos.Chebyshev(p, w.Hero.Pos);
                    if (d >= 2 && d <= 10 && Free(w, p)) cells.Add(p);
                }
            }
            WildAiState[] states = { WildAiState.Sleeping, WildAiState.Wandering, WildAiState.Hunting, WildAiState.Investigating, WildAiState.Fleeing };
            for (int i = 0; i < extra && cells.Count > 0; i++)
            {
                int k = rng.NextBelow(cells.Count);
                Pos p = cells[k];
                cells.RemoveAt(k);
                PutSpec wsp = s.Testing.Spawn(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(12), Side.Wild, p.X, p.Y);
                WildAiState st = states[rng.NextBelow(states.Length)];
                if (st == WildAiState.Investigating) wsp.Investigating(p.X, p.Y);
                else wsp.Ai(st);
            }
            if (rng.NextBelow(5) == 0 && cells.Count > 0)
            {
                Pos p = cells[rng.NextBelow(cells.Count)];
                PutSpec boss = s.Testing.Spawn(rng.NextBelow(2) == 0 ? "moundmother" : "bellcrab", 8, Side.Wild, p.X, p.Y);
                boss.Ai(rng.NextBelow(2) == 0 ? WildAiState.Sleeping : WildAiState.Hunting);
            }
        }

        private static void Stimulus(World w, Pcg32 rng)
        {
            int k = rng.NextBelow(100);
            if (k < 2)
            {
                Pos cell = RandomFloorCell(w, rng);
                AlarmRules.Raise(w, cell, cell);
            }
            else if (k < 4)
            {
                Creature c = RandomCreature(w, rng, true);
                if (c != null) AlarmRules.Scare(w, c, 1 + rng.NextBelow(8));
            }
            else if (k < 9)
            {
                Creature c = RandomCreature(w, rng, false);
                if (c != null) w.Rules.Status.Apply(w, c, Statuses[rng.NextBelow(Statuses.Length)], 1 + rng.NextBelow(4), null);
            }
        }

        private static Command AiCommand(World w, Pcg32 rng)
        {
            Creature hero = w.Hero;
            Creature near = NearestVisibleWild(w);
            int k = rng.NextBelow(100);
            if (k < 25) return Command.Wait();
            if (k < 50) return Command.Move((Dir)rng.NextBelow(8));
            if (k < 65 && near != null) return Command.Move(Toward(hero.Pos, near.Pos));
            if (k < 85)
            {
                int slot = 1 + rng.NextBelow(Math.Max(1, hero.MoveSlots.Count));
                return near != null && rng.NextBelow(4) != 0 ? Command.UseMove(slot, near.Pos) : Command.UseMove(slot);
            }
            if (k < 92) return Command.SetPartyMode((PartyMode)rng.NextBelow(3));
            if (near != null) return Command.Focus(near.Id);
            return Command.Wait();
        }

        // ---- items driver ----

        private static void FillBag(World w, Pcg32 rng)
        {
            for (int i = 0; i < BagItems.Length; i++)
            {
                string id = BagItems[i];
                int stackMax = Db.Item(id).StackMax;
                w.Bag.Add(id, 1 + rng.NextBelow(Math.Min(3, stackMax)), stackMax);
            }
        }

        /// <summary>A command for the current state; null = Continue (Travel/Rest running).</summary>
        private static Command ItemsCommand(GameSession s, Pcg32 rng, Stats stats)
        {
            World w = s.World;
            switch (s.State)
            {
                case SessionState.AutoActive:
                    return null;
                case SessionState.AwaitingLearnChoice:
                {
                    stats.Choices++;
                    LearnRequest lr = w.Pending.CurrentLearn;
                    return lr == null ? Command.Wait() : Command.LearnChoice(lr.MemberId, rng.NextBelow(4));
                }
                case SessionState.AwaitingItemChoice:
                {
                    stats.Choices++;
                    ItemChoice ic = w.Pending.Item;
                    if (ic == null || ic.Candidates.Count == 0) return Command.Wait();
                    return Command.ChooseItemTarget(ic.Candidates[rng.NextBelow(ic.Candidates.Count)]);
                }
            }
            Creature hero = w.Hero;
            Creature near = NearestVisibleWild(w);
            FloorState f = w.Floor;
            int k = rng.NextBelow(100);
            if (f.StairsDown.HasValue && hero.Pos == f.StairsDown.Value && k < 30) return Command.Descend();
            if (k < 20) return Command.Wait();
            if (k < 40) return near != null && k < 32 ? Command.Move(Toward(hero.Pos, near.Pos)) : Command.Move((Dir)rng.NextBelow(8));
            if (k < 55)
            {
                int slot = 1 + rng.NextBelow(Math.Max(1, hero.MoveSlots.Count));
                return near != null ? Command.UseMove(slot, near.Pos) : Command.UseMove(slot);
            }
            if (k < 70)
            {
                int bag = rng.NextBelow(Bag.Slots);
                if (near != null && rng.NextBelow(2) == 0) return Command.UseItem(bag, TargetRef.Creature(near.Id));
                if (w.Allies.Count > 0 && rng.NextBelow(2) == 0) return Command.UseItem(bag, TargetRef.Creature(w.Allies[rng.NextBelow(w.Allies.Count)].Id));
                return Command.UseItem(bag);
            }
            if (k < 76) return Command.Throw(rng.NextBelow(Bag.Slots), near != null ? near.Pos : hero.Pos.Step((Dir)rng.NextBelow(8)));
            if (k < 80 && w.Allies.Count > 0) return Command.Equip(rng.NextBelow(Bag.Slots), w.Allies[rng.NextBelow(w.Allies.Count)].Id);
            if (k < 82 && w.Allies.Count > 0) return Command.Unequip(w.Allies[rng.NextBelow(w.Allies.Count)].Id);
            if (k < 86 && f.StairsDown.HasValue) return Command.Travel(f.StairsDown.Value);
            if (k < 89) return Command.Rest();
            if (k < 92) return Command.PickUp();
            if (k < 94) return Command.Search();
            if (k < 96 && near != null) return Command.Focus(near.Id);
            if (k < 98) return Command.SetPartyMode((PartyMode)rng.NextBelow(3));
            if (k < 99 && w.Allies.Count > 1) return Command.Release(w.Allies[rng.NextBelow(w.Allies.Count)].Id);
            return Command.Wait();
        }

        // ---- helpers ----

        private static Creature NearestVisibleWild(World w)
        {
            Creature hero = w.Hero;
            Creature near = null;
            int best = int.MaxValue;
            foreach (Creature c in w.Creatures)
            {
                if (c.Side != Side.Wild || !w.IsPartyVisible(c.Pos)) continue;
                int d = Pos.Chebyshev(hero.Pos, c.Pos);
                if (d < best)
                {
                    best = d;
                    near = c;
                }
            }
            return near;
        }

        private static Dir Toward(Pos from, Pos to)
        {
            int dx = Math.Sign(to.X - from.X), dy = Math.Sign(to.Y - from.Y);
            for (int i = 0; i < Dirs.All.Count; i++)
            {
                Pos n = from.Step(Dirs.All[i]);
                if (n.X - from.X == dx && n.Y - from.Y == dy) return Dirs.All[i];
            }
            return Dir.N;
        }

        private static Pos RandomFloorCell(World w, Pcg32 rng)
        {
            TileGrid g = w.Floor.Grid;
            for (int tries = 0; tries < 200; tries++)
            {
                var p = new Pos(rng.NextBelow(g.Width), rng.NextBelow(g.Height));
                if (Tiles.IsFloorLike(g[p])) return p;
            }
            return w.Hero.Pos;
        }

        private static Creature RandomCreature(World w, Pcg32 rng, bool wildOnly)
        {
            var list = new List<Creature>();
            foreach (Creature c in w.Creatures)
            {
                if (!wildOnly || c.Side == Side.Wild) list.Add(c);
            }
            return list.Count == 0 ? null : list[rng.NextBelow(list.Count)];
        }

        private static bool Free(World w, Pos p) =>
            w.Floor.Grid.InBounds(p) && Tiles.IsFloorLike(w.Floor.Grid[p]) && w.CreatureAt(p) == null && w.Floor.TrapAt(p) == null;
    }
}
