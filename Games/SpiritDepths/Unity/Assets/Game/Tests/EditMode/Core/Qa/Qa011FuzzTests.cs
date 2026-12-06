using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 011 fuzz: real generated floors (FromNewRun, floors 1..9), the real default rule set (<see cref="RuleSetFactory.CreateDefault"/>,
    /// AI included) and a random driver mixing P09 commands with ordinary play — Throw (valid and invalid cells / slots), UseItem
    /// of every dew / charm / fruit with random targets, ChooseItemTarget (candidates, non-candidates, other commands while a
    /// choice waits), Equip / Unequip, Search, PickUp, Drop, Move, Wait, Rest, Travel, Descend. Stimuli: hidden / revealed traps
    /// of every kind around the hero (also under wilds), springs, low light, weak wilds, lamps and items under the hero.
    /// Invariants after every step: no exception; every creature 0 ≤ HP ≤ max (hero 0 only once the run ended); light in
    /// 0..lightMax and every LightChanged consistent with its band / crossing; bag ≤ 16 slots, stacks 1..20; items conserved
    /// (bag + floor piles + worn knots changes only by ItemUsed, ItemShattered, lamp revivals and Loot / Reward drops; a floor
    /// change resets the count); every triggered trap is gone and was triggered by a party member; ItemThrown paths follow the
    /// line from the hero, ≤ 5 cells, landing = last path cell (or the hero's cell); shattered 3×3 only; a pending item choice
    /// ⇔ AwaitingItemChoice; a rejection changes nothing (sampled fingerprint). Each seed is replayed: same per-step signatures
    /// and same final fingerprint (R-001).
    /// The 200-seed × 400-step run is <c>Qa011FuzzSimTests</c> ([Sim], dotnet only):
    /// <c>dotnet test --filter "TestCategory=Sim&amp;FullyQualifiedName~Qa011"</c>.
    /// </summary>
    public sealed class Qa011FuzzTests
    {
        private static readonly string[] Plain =
        {
            "sparknut", "puddlit", "frostbun", "clodpup", "staticfluff", "frostcap", "diverbug", "foxfire", "flickfinch",
        };

        private static readonly string[] Items =
        {
            "dew_heal", "dew_sturdy", "dew_cleanse", "dew_haste", "dew_insight", "dew_cinder", "dew_slumber", "charm_temper",
            "charm_map", "charm_identify", "charm_blink", "charm_dread", "charm_lure", "glow_fruit", "small_glow_fruit",
            "bond_ribbon", "sturdy_knot", "nimble_knot", "resonance_knot", "revival_lamp",
        };

        private static readonly string[] TrapIds = { "trap_spike", "trap_bog", "trap_alarm", "trap_warp" };

        [Test]
        public void Fuzz_Smoke_TwelveSeeds_160Steps_WithReplay()
        {
            var stats = new Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 12; seed++) RunSeed(seed, 160, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(30, fails.Count))));
            Assert.Greater(stats.Throws, 0, "the driver throws");
            Assert.Greater(stats.Uses, 0, "the driver uses items");
            Assert.Greater(stats.Traps, 0, "traps are triggered");
        }

        internal sealed class Stats
        {
            internal int Seeds, Steps, Accepted, Rejected, Throws, Shatters, Uses, Choices, Equips, Unequips, Searches, Traps,
                Warps, Reveals, Revivals, Drops, Kills, Shrines, LightOutHits, Descends, RunsEnded;
            internal readonly Dictionary<RejectReason, int> Rejects = new Dictionary<RejectReason, int>();
            internal readonly Dictionary<string, int> Ends = new Dictionary<string, int>();

            internal string Report()
            {
                var sb = new StringBuilder();
                sb.Append("seeds ").Append(Seeds).Append(", steps ").Append(Steps).Append(" (accepted ").Append(Accepted)
                  .Append(", rejected ").Append(Rejected).Append("), throws ").Append(Throws).Append(" (shattered ").Append(Shatters)
                  .Append("), uses ").Append(Uses).Append(", item choices ").Append(Choices).Append(", equips ").Append(Equips)
                  .Append(", unequips ").Append(Unequips).Append(", searches ").Append(Searches).Append(", traps ").Append(Traps)
                  .Append(" (warps ").Append(Warps).Append("), reveals ").Append(Reveals).Append(", revivals ").Append(Revivals)
                  .Append(", loot drops ").Append(Drops).Append(", kills ").Append(Kills).Append(", shrines ").Append(Shrines)
                  .Append(", light-out hits ").Append(LightOutHits).Append(", descends ").Append(Descends)
                  .Append(", runs ended ").Append(RunsEnded).Append("\nrejects:");
                foreach (KeyValuePair<RejectReason, int> kv in Rejects) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
                sb.Append("\nends:");
                foreach (KeyValuePair<string, int> kv in Ends) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
                return sb.ToString();
            }
        }

        internal static void RunSeed(uint seed, int steps, List<string> fails, Stats stats)
        {
            List<string> a = Play(seed, steps, fails, stats, out string fpA);
            if (a == null) return;
            List<string> b = Play(seed, steps, fails, null, out string fpB);
            if (b == null) return;
            if (a.Count != b.Count)
            {
                fails.Add("seed " + seed + ": replay step count " + a.Count + " vs " + b.Count);
                return;
            }
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i] == b[i]) continue;
                fails.Add("seed " + seed + ": replay differs at step " + i + ": " + a[i] + " vs " + b[i]);
                return;
            }
            if (fpA != fpB) fails.Add("seed " + seed + ": replay final fingerprint differs");
        }

        private static List<string> Play(uint seed, int steps, List<string> fails, Stats stats, out string fingerprint)
        {
            fingerprint = null;
            var sig = new List<string>();
            Pcg32 rng = Pcg32.Seed(seed, 0x0A11);
            int floor = 1 + (int)((seed - 1) % 9);
            string starter = Qa008.Db.Starters[(int)(seed % (uint)Qa008.Db.Starters.Count)].Id;
            GameSession s;
            try
            {
                ScenarioBuilder b = ScenarioBuilder.FromNewRun(Qa008.Db, seed, starter, floor);
                int kinds = 3 + rng.NextBelow(9);
                // SPIRITDEPTHS-045: the start bag has 4 slots since SPIRITDEPTHS-043 (was 2), so random stacks can overflow the 16
                // slots (seed 27: Bag(charm_lure, 23) did not fit). A mirror of the bag (start bag + earlier stacks, same
                // Bag.Add) caps each stack at what fits; seeds whose stacks all fit get exactly the same bag as before.
                var fit = new Bag();
                foreach (ItemCount ic in Qa008.Db.ItemDecks.StartBag) fit.Add(ic.ItemId, ic.Count, Qa008.Db.Item(ic.ItemId).StackMax);
                for (int i = 0; i < kinds; i++)
                {
                    string id = Items[rng.NextBelow(Items.Length)];
                    int put = fit.Add(id, 1 + rng.NextBelow(25), Qa008.Db.Item(id).StackMax);
                    if (put > 0) b.Bag(id, put);
                }
                if (rng.NextBelow(5) == 0) b.FillBag(Items[rng.NextBelow(Items.Length)]);
                if (rng.NextBelow(3) == 0) b.Light(rng.NextBelow(12));
                s = b.Build();
                Setup(s, rng);
            }
            catch (Exception e)
            {
                fails.Add("seed " + seed + " setup: " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
                return null;
            }
            World w = s.World;
            for (int step = 0; step < steps; step++)
            {
                if (w.Run.Ended) break;
                string tag = "seed " + seed + " floor " + w.Floor.Number + " step " + step;
                try
                {
                    if (s.State == SessionState.AwaitingCommand) Stimulus(s, rng);
                }
                catch (Exception e)
                {
                    fails.Add(tag + " stimulus: " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
                    return null;
                }
                SessionState stateBefore = s.State;
                Command cmd = Pick(s, rng, out RejectReason? mustReject);
                bool sample = rng.NextBelow(4) == 0;
                string fp = sample ? s.Fingerprint() : null;
                int itemsBefore = ItemTotal(w);
                int floorBefore = w.Floor.Number;
                int lightBefore = w.Light;
                var partyBefore = new HashSet<int>();
                foreach (Creature m in w.PartyOrder) partyBefore.Add(m.Id);
                Pos heroBefore = w.Hero.Pos;
                StepResult r;
                try
                {
                    r = s.Submit(cmd);
                    if (s.State == SessionState.AutoActive) r = StepResult.Combine(new List<StepResult> { r, s.RunAuto(300) });
                }
                catch (Exception e)
                {
                    fails.Add(tag + " " + cmd + ": " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
                    return null;
                }
                if (mustReject.HasValue && (r.Accepted || r.Reject != mustReject.Value))
                    fails.Add(tag + " " + cmd + " in " + stateBefore + ": expected " + mustReject.Value + ", got " + (r.Accepted ? "accepted" : r.Reject.ToString()));
                if (!r.Accepted && fp != null && fp != s.Fingerprint()) fails.Add(tag + " " + cmd + ": rejected " + r.Reject + " changed the state");
                Count(stats, cmd, r);
                Check(s, r, tag + " " + cmd, fails, itemsBefore, floorBefore, lightBefore, partyBefore, heroBefore);
                sig.Add(Signature(s, r));
            }
            if (stats != null)
            {
                stats.Seeds++;
                if (w.Run.Ended)
                {
                    stats.RunsEnded++;
                    string k = w.Run.Result + ":" + w.Run.DeathCause;
                    stats.Ends.TryGetValue(k, out int n);
                    stats.Ends[k] = n + 1;
                }
            }
            fingerprint = s.Fingerprint();
            return sig;
        }

        /// <summary>Hero sometimes tough; 0–2 allies (some with knots); 1–3 weak wilds; traps of every kind (hidden or not) on free
        /// cells around the hero; sometimes a spring next to the hero; items under the hero.</summary>
        private static void Setup(GameSession s, Pcg32 rng)
        {
            World w = s.World;
            if (rng.NextBelow(3) != 0)
            {
                new PutSpec(w.Hero.Id, w).Stats(300, 25, 150, null); // survives deep floors at Lv 1
                s.Testing.SetHp(w.Hero.Id, 100 + rng.NextBelow(200));
            }
            int allies = rng.NextBelow(3);
            for (int i = 0; i < 8 && allies > 0; i++)
            {
                Pos? p = FreeCell(w, w.Hero.Pos, 1, rng);
                if (!p.HasValue) continue;
                PutSpec a = s.Testing.Spawn(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(w.Hero.Level), Side.Ally, p.Value.X, p.Value.Y);
                if (rng.NextBelow(3) == 0) a.Knot(rng.NextBelow(2) == 0 ? "sturdy_knot" : "nimble_knot");
                allies--;
            }
            int wilds = 1 + rng.NextBelow(3);
            for (int i = 0; i < wilds; i++) SpawnWeakWild(s, rng);
            int traps = 2 + rng.NextBelow(5);
            for (int i = 0; i < traps; i++) AddTrap(w, rng);
            if (rng.NextBelow(3) == 0)
            {
                Pos? p = FreeCell(w, w.Hero.Pos, 1, rng);
                if (p.HasValue && w.Floor.Grid[p.Value] == Tile.Floor) w.Floor.Grid.SetTile(p.Value, Tile.Spring);
            }
            for (int i = 0; i < 2; i++) w.Floor.PutItem(w.Hero.Pos, Items[rng.NextBelow(Items.Length)], 1 + rng.NextBelow(5));
            w.TakeEvents();
        }

        private static void AddTrap(World w, Pcg32 rng)
        {
            Pos? p = FreeCell(w, w.Hero.Pos, 1 + rng.NextBelow(3), rng);
            if (!p.HasValue || w.Floor.TrapAt(p.Value) != null || w.Floor.PileAt(p.Value) != null) return;
            if (!Tiles.IsFloorLike(w.Floor.Grid[p.Value]) || w.Floor.Grid[p.Value] == Tile.Spring) return;
            w.Floor.AddTrap(p.Value, TrapIds[rng.NextBelow(TrapIds.Length)], rng.NextBelow(10) < 6);
        }

        private static void SpawnWeakWild(GameSession s, Pcg32 rng)
        {
            World w = s.World;
            Pos? p = FreeCell(w, w.Hero.Pos, 1 + rng.NextBelow(3), rng);
            if (!p.HasValue) return;
            PutSpec wild = s.Testing.Spawn(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(w.Hero.Level + 4), Side.Wild, p.Value.X, p.Value.Y);
            Creature c = w.Get(wild.Id);
            s.Testing.SetHp(wild.Id, 1 + rng.NextBelow(c.MaxHp));
            if (rng.NextBelow(3) == 0) wild.Ai(WildAiState.Sleeping);
        }

        private static void Stimulus(GameSession s, Pcg32 rng)
        {
            World w = s.World;
            int k = rng.NextBelow(100);
            if (k < 6) SpawnWeakWild(s, rng);
            else if (k < 14) AddTrap(w, rng);
            else if (k < 17) w.Floor.PutItem(w.Hero.Pos, Items[rng.NextBelow(Items.Length)], 1 + rng.NextBelow(6));
            else if (k < 19) w.SetLight(rng.NextBelow(8)); // internal (AD-21): push the gauge near 0
            else if (k < 21 && w.Floor.StairsDown.HasValue && w.CreatureAt(w.Floor.StairsDown.Value) == null)
            {
                w.Hero.Pos = w.Floor.StairsDown.Value; // internal (AD-21): a shortcut so the driver descends sometimes
                w.UpdateMemory();
            }
            w.TakeEvents(); // outside any step
        }

        private static Command Pick(GameSession s, Pcg32 rng, out RejectReason? mustReject)
        {
            World w = s.World;
            mustReject = null;
            Creature hero = w.Hero;
            if (s.State == SessionState.AwaitingLearnChoice)
                return Command.LearnChoice(w.Pending.CurrentLearn.MemberId, rng.NextBelow(4));
            if (s.State == SessionState.AwaitingItemChoice)
            {
                IReadOnlyList<ChoiceRef> cands = w.Pending.Item.Candidates;
                int k = rng.NextBelow(10);
                if (k < 7) return Command.ChooseItemTarget(cands[rng.NextBelow(cands.Count)]);
                if (k < 9)
                {
                    mustReject = RejectReason.InvalidItemTarget;
                    return Command.ChooseItemTarget(cands[0].Kind == ChoiceKind.Creature ? ChoiceRef.Creature(99999) : ChoiceRef.ItemKind("glow_fruit"));
                }
                mustReject = RejectReason.ItemChoicePending;
                return rng.NextBelow(2) == 0 ? Command.Wait() : Command.Throw(0, hero.Pos.Step(Dir.E));
            }
            int r = rng.NextBelow(100);
            if (r < 10) return Command.Wait();
            if (r < 28) return Command.Move((Dir)rng.NextBelow(8));
            if (r < 40)
            {
                int slot = rng.NextBelow(10) == 0 ? rng.NextBelow(18) - 1 : AnySlot(w, rng);
                var cell = new Pos(hero.Pos.X + rng.NextBelow(13) - 6, hero.Pos.Y + rng.NextBelow(13) - 6);
                if (rng.NextBelow(2) == 0)
                {
                    // mostly valid: a party-visible cell at distance 1..5
                    for (int i = 0; i < 20; i++)
                    {
                        var c = new Pos(hero.Pos.X + rng.NextBelow(11) - 5, hero.Pos.Y + rng.NextBelow(11) - 5);
                        if (c != hero.Pos && w.IsPartyVisible(c))
                        {
                            cell = c;
                            break;
                        }
                    }
                }
                return Command.Throw(slot, cell);
            }
            if (r < 58)
            {
                int slot = rng.NextBelow(12) == 0 ? rng.NextBelow(18) - 1 : AnySlot(w, rng);
                return Command.UseItem(slot, RandomTarget(w, rng));
            }
            if (r < 63)
            {
                Creature m = RandomPartyMember(w, rng);
                return Command.Equip(rng.NextBelow(10) == 0 ? rng.NextBelow(18) - 1 : AnySlot(w, rng), rng.NextBelow(8) == 0 ? RandomCreature(w, rng).Id : m.Id);
            }
            if (r < 67) return Command.Unequip(rng.NextBelow(8) == 0 ? RandomCreature(w, rng).Id : RandomPartyMember(w, rng).Id);
            if (r < 72) return Command.Search();
            if (r < 78) return Command.PickUp();
            if (r < 81) return Command.Drop(rng.NextBelow(17) - 0);
            if (r < 83)
            {
                mustReject = RejectReason.NoChoicePending;
                return Command.ChooseItemTarget(ChoiceRef.Creature(hero.Id));
            }
            if (r < 86) return Command.Rest();
            if (r < 91)
            {
                var cell = new Pos(hero.Pos.X + rng.NextBelow(17) - 8, hero.Pos.Y + rng.NextBelow(17) - 8);
                return Command.Travel(cell);
            }
            if (w.Floor.StairsDown.HasValue && hero.Pos == w.Floor.StairsDown.Value) return Command.Descend();
            if (r < 95 && w.Floor.StairsDown.HasValue) return Command.Travel(w.Floor.StairsDown.Value);
            return Command.Wait();
        }

        private static int AnySlot(World w, Pcg32 rng)
        {
            var used = new List<int>();
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] != null) used.Add(i);
            }
            return used.Count == 0 ? 0 : used[rng.NextBelow(used.Count)];
        }

        private static TargetRef RandomTarget(World w, Pcg32 rng)
        {
            switch (rng.NextBelow(6))
            {
                case 0:
                case 1: return TargetRef.None;
                case 2: return TargetRef.Creature(RandomPartyMember(w, rng).Id);
                case 3: return TargetRef.Creature(RandomCreature(w, rng).Id);
                case 4: return TargetRef.At(RandomPartyMember(w, rng).Pos);
                default: return TargetRef.At(new Pos(w.Hero.Pos.X + rng.NextBelow(5) - 2, w.Hero.Pos.Y + rng.NextBelow(5) - 2));
            }
        }

        // ---------------------------------------------------------------- checks

        /// <summary>Bag + every floor pile + every worn knot.</summary>
        private static int ItemTotal(World w)
        {
            int n = 0;
            for (int i = 0; i < Bag.Slots; i++) n += w.Bag[i]?.Count ?? 0;
            foreach (ItemPile p in w.Floor.Piles)
            {
                foreach (ItemStack st in p.Stacks) n += st.Count;
            }
            foreach (Creature c in w.Creatures)
            {
                if (c.KnotId != null) n++;
            }
            return n;
        }

        private static void Check(GameSession s, StepResult r, string tag, List<string> fails, int itemsBefore, int floorBefore,
            int lightBefore, HashSet<int> partyBefore, Pos heroBefore)
        {
            World w = s.World;
            Creature hero = w.Hero;
            if (hero == null)
            {
                fails.Add(tag + ": no hero");
                return;
            }
            ContentDb db = w.Content;
            int lightMax = db.Balance.Get("lightMax"), lightDim = db.Balance.Get("lightDim");

            // HP
            foreach (Creature c in w.Creatures)
            {
                if (c.Hp < 0 || c.Hp > c.MaxHp) fails.Add(tag + ": #" + c.Id + " HP " + c.Hp + "/" + c.MaxHp);
                if (c.Hp == 0 && !w.Run.Ended) fails.Add(tag + ": #" + c.Id + " (" + c.Side + ") HP 0 while the run goes on");
            }
            if (hero.Hp == 0 && !w.Run.Ended) fails.Add(tag + ": hero HP 0, run not ended");
            if (w.Run.Ended && w.Run.Result == RunResult.Defeat && string.IsNullOrEmpty(w.Run.DeathCause)) fails.Add(tag + ": defeat without a cause");

            // light
            if (w.Light < 0 || w.Light > lightMax) fails.Add(tag + ": light " + w.Light);
            int prev = lightBefore;
            foreach (LightChangedEvent e in Qa010.Of<LightChangedEvent>(r.Events))
            {
                LightBand expected = e.Value <= 0 ? LightBand.Out : e.Value <= lightDim ? LightBand.Dim : LightBand.Normal;
                LightBand before = prev <= 0 ? LightBand.Out : prev <= lightDim ? LightBand.Dim : LightBand.Normal;
                if (e.Value < 0 || e.Value > lightMax || e.Band != expected || e.Crossed != (before != expected))
                    fails.Add(tag + ": LightChanged " + e.Value + " " + e.Band + " crossed " + e.Crossed + " after " + prev);
                prev = e.Value;
            }
            if (floorBefore == w.Floor.Number && prev != w.Light) fails.Add(tag + ": last LightChanged " + prev + " but light " + w.Light);

            // bag
            int used = 0;
            for (int i = 0; i < Bag.Slots; i++)
            {
                ItemStack st = w.Bag[i];
                if (st == null) continue;
                used++;
                if (st.Count < 1 || st.Count > 20) fails.Add(tag + ": bag slot " + i + " " + st.ItemId + " x" + st.Count);
            }
            if (used > 16) fails.Add(tag + ": " + used + " bag slots");

            // items conserved
            bool floorChanged = Qa010.Of<FloorEnteredEvent>(r.Events).Count > 0 || floorBefore != w.Floor.Number;
            if (!floorChanged)
            {
                int delta = 0;
                delta -= Qa010.Of<ItemUsedEvent>(r.Events).Count;
                delta -= Qa010.Of<ItemShatteredEvent>(r.Events).Count;
                delta -= Qa010.Of<CreatureRevivedEvent>(r.Events).Count;
                foreach (ItemPlacedEvent e in Qa010.Of<ItemPlacedEvent>(r.Events))
                {
                    if (e.Reason == PlaceReason.Loot || e.Reason == PlaceReason.Reward) delta += e.Count;
                }
                int now = ItemTotal(w);
                if (now != itemsBefore + delta) fails.Add(tag + ": items " + itemsBefore + " → " + now + " (expected Δ " + delta + ")");
            }

            // traps
            foreach (TrapTriggeredEvent e in Qa010.Of<TrapTriggeredEvent>(r.Events))
            {
                if (!floorChanged && w.Floor.TrapAt(e.Cell) != null) fails.Add(tag + ": trap at " + e.Cell + " still there after triggering");
                Creature c = w.Get(e.CreatureId);
                if (!partyBefore.Contains(e.CreatureId) && (c == null || c.Side == Side.Wild))
                    fails.Add(tag + ": trap triggered by non-party #" + e.CreatureId);
            }

            // throws
            foreach (ItemThrownEvent e in Qa010.Of<ItemThrownEvent>(r.Events))
            {
                if (e.From != heroBefore) fails.Add(tag + ": thrown from " + e.From + " not the hero's cell " + heroBefore);
                if (e.Path.Count > 5) fails.Add(tag + ": throw path " + e.Path.Count);
                for (int i = 0; i < e.Path.Count; i++)
                {
                    if (Pos.Chebyshev(e.From, e.Path[i]) != i + 1) fails.Add(tag + ": throw path cell " + i + " " + e.Path[i]);
                }
                Pos expectedLanding = e.Path.Count == 0 ? e.From : e.Path[e.Path.Count - 1];
                if (e.Landing != expectedLanding) fails.Add(tag + ": landing " + e.Landing + " path end " + expectedLanding);
            }
            foreach (ItemShatteredEvent e in Qa010.Of<ItemShatteredEvent>(r.Events))
            {
                foreach (int id in e.AffectedIds)
                {
                    Creature c = w.Get(id);
                    if (c != null && Pos.Chebyshev(c.Pos, e.Center) > 1 && Qa010.Of<CreatureMovedEvent>(r.Events).Count == 0)
                        fails.Add(tag + ": shatter at " + e.Center + " affected #" + id + " at " + c.Pos);
                }
            }

            // lamp
            foreach (CreatureRevivedEvent e in Qa010.Of<CreatureRevivedEvent>(r.Events))
            {
                if (e.Id != hero.Id) fails.Add(tag + ": revived #" + e.Id + " is not the hero");
            }
            if (Qa010.Of<RunEndedEvent>(r.Events).Count > 1) fails.Add(tag + ": more than one RunEnded");

            // pending
            if (!w.Run.Ended && (w.Pending.Item != null) != (s.State == SessionState.AwaitingItemChoice))
                fails.Add(tag + ": state " + s.State + " but pending item " + (w.Pending.Item != null));
        }

        private static void Count(Stats st, Command c, StepResult r)
        {
            if (st == null) return;
            st.Steps++;
            if (r.Accepted) st.Accepted++;
            else
            {
                st.Rejected++;
                st.Rejects.TryGetValue(r.Reject, out int n);
                st.Rejects[r.Reject] = n + 1;
            }
            if (r.Accepted && c.Kind == CommandKind.Throw) st.Throws++;
            if (r.Accepted && c.Kind == CommandKind.UseItem) st.Uses++;
            if (r.Accepted && c.Kind == CommandKind.ChooseItemTarget) st.Choices++;
            if (r.Accepted && c.Kind == CommandKind.Equip) st.Equips++;
            if (r.Accepted && c.Kind == CommandKind.Unequip) st.Unequips++;
            if (r.Accepted && c.Kind == CommandKind.Search) st.Searches++;
            st.Shatters += Qa010.Of<ItemShatteredEvent>(r.Events).Count;
            foreach (TrapTriggeredEvent e in Qa010.Of<TrapTriggeredEvent>(r.Events))
            {
                st.Traps++;
                if (e.TrapId == "trap_warp") st.Warps++;
            }
            st.Reveals += Qa010.Of<TrapRevealedEvent>(r.Events).Count + Qa010.Of<SecretDoorRevealedEvent>(r.Events).Count;
            st.Revivals += Qa010.Of<CreatureRevivedEvent>(r.Events).Count;
            foreach (ItemPlacedEvent e in Qa010.Of<ItemPlacedEvent>(r.Events))
            {
                if (e.Reason == PlaceReason.Loot) st.Drops++;
            }
            st.Kills += Qa010.Of<CreatureFaintedEvent>(r.Events).Count;
            foreach (HpChangedEvent e in Qa010.Of<HpChangedEvent>(r.Events))
            {
                if (e.Cause == HpCause.Shrine) st.Shrines++;
                if (e.Cause == HpCause.Light) st.LightOutHits++;
            }
            st.Descends += Qa010.Of<FloorEnteredEvent>(r.Events).Count;
        }

        private static string Signature(GameSession s, StepResult r)
        {
            World w = s.World;
            var sb = new StringBuilder();
            sb.Append(r.Accepted ? "+" : "-" + r.Reject).Append('|').Append(s.State).Append('|').Append(w.Now).Append('|')
              .Append(w.Floor.Number).Append('|').Append(w.Light).Append('|').Append(r.Events.Count);
            foreach (Creature c in w.Creatures)
                sb.Append('|').Append(c.Id).Append(':').Append(c.Pos).Append(':').Append(c.Hp).Append(':').Append(c.KnotId);
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] != null) sb.Append('|').Append(i).Append(w.Bag[i].ItemId).Append(w.Bag[i].Count.ToString(CultureInfo.InvariantCulture));
            }
            foreach (TrapState t in w.Floor.Traps) sb.Append("|T").Append(t.Cell).Append(t.Hidden ? 'h' : 'v');
            return sb.ToString();
        }

        // ---------------------------------------------------------------- helpers

        private static Creature RandomPartyMember(World w, Pcg32 rng) => w.PartyOrder[rng.NextBelow(w.PartyOrder.Count)];

        private static Creature RandomCreature(World w, Pcg32 rng) => w.Creatures[rng.NextBelow(w.Creatures.Count)];

        /// <summary>A passable floor-like cell without creature at distance <paramref name="dist"/> from <paramref name="from"/>.</summary>
        private static Pos? FreeCell(World w, Pos from, int dist, Pcg32 rng)
        {
            var list = new List<Pos>();
            for (int dy = -dist; dy <= dist; dy++)
            {
                for (int dx = -dist; dx <= dist; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != dist) continue;
                    var p = new Pos(from.X + dx, from.Y + dy);
                    if (!w.Floor.Grid.InBounds(p) || !Tiles.IsFloorLike(w.Floor.Grid[p]) || w.CreatureAt(p) != null) continue;
                    if (w.Floor.TrapAt(p) != null) continue;
                    list.Add(p);
                }
            }
            return list.Count == 0 ? (Pos?)null : list[rng.NextBelow(list.Count)];
        }
    }
}
