using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 010 determinism and fuzz. Real generated floors, the real default rule set (AI included), a random driver that mixes
    /// growth / recruit / bag commands with ordinary play: Wait, Move, UseMove, PickUp, Drop (also bad slots), the ribbon on
    /// adjacent wilds (and bad targets), Release, LearnChoice (valid, invalid, and other commands while a choice waits),
    /// ChooseItemTarget without a choice, party orders, Travel to the stairs + Descend. Out-of-command stimuli: Exp(파티원, n),
    /// identification, new adjacent wilds (weak / asleep — recruitable), items under the hero.
    /// Invariants after every step: no exception; party ≤ 3 (allies ≤ 2), sides consistent; ally Lv ≤ hero Lv; Lv 1..20,
    /// exp 0..need−1 (0 at Lv 20); creatures 1 ≤ HP ≤ max (unless the run ended); bag stacks 1..20; state ⇔ pending learn;
    /// learn queue = party members; no duplicate moves; successful recruits are allies at ≤ hero Lv; a rejection changes
    /// nothing (sampled fingerprint). Each seed is replayed: same per-step signatures and same final fingerprint (R-001).
    /// The 200-seed run is [Explicit, Category("Sim")]: <c>dotnet test --filter "TestCategory=Sim&amp;FullyQualifiedName~Qa010"</c>.
    /// </summary>
    public sealed class Qa010FuzzTests
    {
        private static readonly string[] Plain =
        {
            "sparknut", "hearthtail", "puddlit", "wellfawn", "frostbun", "iciclehare", "clodpup", "cairnhound",
            "staticfluff", "stormjelly", "frostcap", "diverbug", "foxfire", "flickfinch",
        };

        private static readonly string[] Items =
        {
            "bond_ribbon", "glow_fruit", "small_glow_fruit", "sturdy_knot", "nimble_knot", "revival_lamp", "dew_heal", "dew_sturdy",
            "dew_insight", "charm_map", "charm_identify", "charm_temper",
        };

        private static readonly string[] Unidentified =
        {
            "dew_heal", "dew_sturdy", "dew_cleanse", "dew_haste", "dew_insight", "dew_cinder", "dew_slumber",
            "charm_temper", "charm_map", "charm_identify", "charm_blink", "charm_dread", "charm_lure",
        };

        // ---------------------------------------------------------------- determinism (scripted)

        /// <summary>R-001: the same seed and the same command list (recruits on the seed's progress flow, kills, learn choices,
        /// pick-ups, drops, release) give the same final fingerprint and the same event sequence.</summary>
        [Test]
        public void R001_SameSeedSameCommands_SameFingerprintAndEvents([Values(3u, 17u, 41u)] uint seed)
        {
            (string fp1, string ev1) = Scripted(seed);
            (string fp2, string ev2) = Scripted(seed);
            Assert.AreEqual(fp1, fp2);
            Assert.AreEqual(ev1, ev2);
        }

        private static (string, string) Scripted(uint seed)
        {
            ScenarioBuilder b = ScenarioBuilder.FromNewRun(Qa008.Db, seed, "sparknut", 1, Qa008.DefaultWith(r => r.Brains.Clear()));
            b.Bag("bond_ribbon", 6).Bag("sturdy_knot", 1).Bag("dew_heal", 3);
            GameSession s = b.Build();
            World w = s.World;
            var events = new StringBuilder();
            void Do(Command c)
            {
                StepResult r = s.Submit(c);
                events.Append(c.Kind).Append(r.Accepted ? "+" : "-" + r.Reject).Append(':');
                foreach (EventKind k in Qa010.Kinds(r.Events)) events.Append(k).Append(',');
                events.Append('\n');
            }
            s.Testing.GiveExp(w.Hero.Id, 140); // Lv 7 → evolution, maybe a choice
            while (s.State == SessionState.AwaitingLearnChoice) Do(Command.LearnChoice(w.Pending.CurrentLearn.MemberId, 2));
            for (int i = 0; i < 6; i++)
            {
                Pos? p = FreeNeighbour(w, w.Hero.Pos, i);
                if (!p.HasValue) break;
                PutSpec wild = s.Testing.Spawn(Plain[(int)((seed + (uint)i) % (uint)Plain.Length)], 3 + i, Side.Wild, p.Value.X, p.Value.Y);
                if (i % 2 == 0) wild.Status("asleep", 5);
                s.Testing.SetHp(wild.Id, 1 + i);
                Do(Command.UseItem(0, TargetRef.Creature(wild.Id)));
                while (s.State == SessionState.AwaitingLearnChoice) Do(Command.LearnChoice(w.Pending.CurrentLearn.MemberId, Command.LearnSkip));
                if (w.Get(wild.Id) != null && w.Get(wild.Id).Side == Side.Wild)
                {
                    Do(Command.Move(Toward(w.Hero.Pos, w.Get(wild.Id).Pos)));
                    while (s.State == SessionState.AwaitingLearnChoice) Do(Command.LearnChoice(w.Pending.CurrentLearn.MemberId, 1));
                }
                Do(Command.Drop(1));
                Do(Command.PickUp());
                Do(Command.Wait());
            }
            if (w.Allies.Count > 0) Do(Command.Release(w.Allies[0].Id));
            Do(Command.PickUp());
            return (s.Fingerprint(), events.ToString());
        }

        // ---------------------------------------------------------------- fuzz

        [Test]
        public void Fuzz_Smoke_TenSeeds_150Steps_WithReplay()
        {
            var stats = new Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 10; seed++) RunSeed(seed, 150, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(30, fails.Count))));
            Assert.Greater(stats.Recruits, 0, "the driver recruits");
            Assert.Greater(stats.LearnChoices, 0, "the driver answers learn choices");
        }

        [Test, Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
        public void Fuzz_Sim_200Seeds_400Steps_WithReplay()
        {
            var stats = new Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 200; seed++) RunSeed(seed, 400, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(40, fails.Count))));
        }

        internal sealed class Stats
        {
            internal int Seeds, Steps, Accepted, Rejected, Recruits, RecruitFails, Releases, LearnChoices, LearnPendingRejects,
                InvalidChoiceRejects, PickUps, Drops, Descends, LevelUps, Evolutions, Kills, Identified, RunsEnded, MaxHeroLevel;
            internal readonly Dictionary<RejectReason, int> Rejects = new Dictionary<RejectReason, int>();

            internal string Report()
            {
                var sb = new StringBuilder();
                sb.Append("seeds ").Append(Seeds).Append(", steps ").Append(Steps).Append(" (accepted ").Append(Accepted)
                  .Append(", rejected ").Append(Rejected).Append("), recruits ").Append(Recruits).Append(" / failed ").Append(RecruitFails)
                  .Append(", releases ").Append(Releases).Append(", learn choices ").Append(LearnChoices)
                  .Append(", LearnPending rejects ").Append(LearnPendingRejects).Append(", InvalidChoice rejects ").Append(InvalidChoiceRejects)
                  .Append(", pick-ups ").Append(PickUps).Append(", drops ").Append(Drops).Append(", descends ").Append(Descends)
                  .Append(", level-ups ").Append(LevelUps).Append(", evolutions ").Append(Evolutions).Append(", kills ").Append(Kills)
                  .Append(", identified ").Append(Identified).Append(", runs ended ").Append(RunsEnded)
                  .Append(", max hero Lv ").Append(MaxHeroLevel).Append("\nrejects:");
                foreach (KeyValuePair<RejectReason, int> kv in Rejects) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
                return sb.ToString();
            }
        }

        private static void RunSeed(uint seed, int steps, List<string> fails, Stats stats)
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
            Pcg32 rng = Pcg32.Seed(seed, 0x0A10);
            int floor = 1 + (int)((seed - 1) % 9);
            string starter = Qa008.Db.Starters[(int)(seed % (uint)Qa008.Db.Starters.Count)].Id;
            GameSession s;
            try
            {
                ScenarioBuilder b = ScenarioBuilder.FromNewRun(Qa008.Db, seed, starter, floor, Qa008.DefaultWith(null));
                b.Bag("bond_ribbon", 5 + rng.NextBelow(30));
                int kinds = rng.NextBelow(8);
                for (int i = 0; i < kinds; i++) b.Bag(Items[rng.NextBelow(Items.Length)], 1 + rng.NextBelow(25));
                if (rng.NextBelow(6) == 0) b.FillBag("small_glow_fruit");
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
                    if (s.State == SessionState.AwaitingCommand) Stimulus(s, rng, stats);
                }
                catch (Exception e)
                {
                    fails.Add(tag + " stimulus: " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
                    return null;
                }
                if (w.Run.Ended) break;
                SessionState stateBefore = s.State;
                LearnRequest learn = w.Pending.CurrentLearn;
                Command cmd = Pick(s, rng, out RejectReason? mustReject);
                bool sample = rng.NextBelow(4) == 0;
                string fp = sample ? s.Fingerprint() : null;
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
                MaxLevelSeen = w.Hero.Level;
                Count(stats, cmd, r, learn);
                Check(s, r, tag + " " + cmd, fails);
                sig.Add(Signature(s, r));
            }
            if (stats != null)
            {
                stats.Seeds++;
                if (w.Run.Ended) stats.RunsEnded++;
            }
            fingerprint = s.Fingerprint();
            return sig;
        }

        /// <summary>Hero level 1..~12 (choices answered at random), sometimes very tough; 0–2 allies at ≤ hero Lv next to the
        /// hero; 1–3 wilds next to the hero (weak, some asleep); a few items under and around the hero.</summary>
        private static void Setup(GameSession s, Pcg32 rng)
        {
            World w = s.World;
            if (rng.NextBelow(3) != 0) new PutSpec(w.Hero.Id, w).Stats(3000, null, null, null);
            s.Testing.GiveExp(w.Hero.Id, rng.NextBelow(350));
            AnswerLearns(s, rng);
            int allies = rng.NextBelow(3);
            for (int i = 0; i < 8 && allies > 0; i++)
            {
                Pos? p = FreeNeighbour(w, w.Hero.Pos, rng.NextBelow(8));
                if (!p.HasValue) continue;
                PutSpec a = s.Testing.Spawn(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(w.Hero.Level), Side.Ally, p.Value.X, p.Value.Y);
                if (rng.NextBelow(2) == 0) a.Stats(500, null, null, null);
                if (rng.NextBelow(3) == 0) a.Knot(rng.NextBelow(2) == 0 ? "sturdy_knot" : "nimble_knot");
                allies--;
            }
            int wilds = 1 + rng.NextBelow(3);
            for (int i = 0; i < wilds; i++) SpawnWeakWild(s, rng);
            for (int i = 0; i < 3; i++) w.Floor.PutItem(w.Hero.Pos, Items[rng.NextBelow(Items.Length)], 1 + rng.NextBelow(30));
        }

        private static void SpawnWeakWild(GameSession s, Pcg32 rng)
        {
            World w = s.World;
            Pos? p = FreeNeighbour(w, w.Hero.Pos, rng.NextBelow(8));
            if (!p.HasValue) return;
            PutSpec wild = s.Testing.Spawn(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(w.Hero.Level + 6), Side.Wild, p.Value.X, p.Value.Y);
            Creature c = w.Get(wild.Id);
            s.Testing.SetHp(wild.Id, 1 + rng.NextBelow(c.MaxHp));
            if (rng.NextBelow(3) == 0)
            {
                wild.Ai(WildAiState.Sleeping);
                wild.Status("asleep", 1 + rng.NextBelow(6));
            }
        }

        private static void AnswerLearns(GameSession s, Pcg32 rng)
        {
            int guard = 0;
            while (s.State == SessionState.AwaitingLearnChoice && guard++ < 50)
                s.Submit(Command.LearnChoice(s.World.Pending.CurrentLearn.MemberId, rng.NextBelow(4)));
        }

        private static void Stimulus(GameSession s, Pcg32 rng, Stats stats)
        {
            World w = s.World;
            int k = rng.NextBelow(100);
            if (k < 5)
            {
                var party = new List<Creature>(w.PartyOrder);
                Creature m = party[rng.NextBelow(party.Count)];
                s.Testing.GiveExp(m.Id, rng.NextBelow(90));
            }
            else if (k < 8)
            {
                string id = Unidentified[rng.NextBelow(Unidentified.Length)];
                if (!w.Identify.IsIdentified(id) && stats != null) stats.Identified++;
                Identification.Identify(w, id);
                w.TakeEvents(); // outside any step: not part of the next step's result
            }
            else if (k < 14)
            {
                SpawnWeakWild(s, rng);
            }
            else if (k < 17)
            {
                w.Floor.PutItem(w.Hero.Pos, Items[rng.NextBelow(Items.Length)], 1 + rng.NextBelow(25));
            }
            else if (k < 20 && w.Floor.StairsDown.HasValue && w.CreatureAt(w.Floor.StairsDown.Value) == null)
            {
                w.Hero.Pos = w.Floor.StairsDown.Value; // internal (AD-21): a shortcut to the stairs so the driver descends
                w.UpdateMemory();
            }
        }

        private static Command Pick(GameSession s, Pcg32 rng, out RejectReason? mustReject)
        {
            World w = s.World;
            mustReject = null;
            Creature hero = w.Hero;
            if (s.State == SessionState.AwaitingLearnChoice)
            {
                int member = w.Pending.CurrentLearn.MemberId;
                int k = rng.NextBelow(100);
                if (k < 70) return Command.LearnChoice(member, rng.NextBelow(4));
                if (k < 85)
                {
                    mustReject = RejectReason.InvalidChoice;
                    return rng.NextBelow(2) == 0 ? Command.LearnChoice(member, rng.NextBelow(2) == 0 ? 4 : -1) : Command.LearnChoice(member + 1000, 1);
                }
                mustReject = RejectReason.LearnPending;
                return AnyCommand(w, rng);
            }
            if (s.State == SessionState.AwaitingItemChoice)
                return Command.ChooseItemTarget(w.Pending.Item.Candidates[0]);
            int r = rng.NextBelow(100);
            if (r < 10) return Command.Wait();
            if (r < 28) return Command.Move((Dir)rng.NextBelow(8));
            if (r < 36)
            {
                Creature t = AdjacentWild(w, rng);
                int slot = 1 + rng.NextBelow(3);
                return t != null ? Command.UseMove(slot, t.Pos) : Command.UseMove(slot);
            }
            if (r < 46) return Command.PickUp();
            if (r < 54) return Command.Drop(rng.NextBelow(18) - 1);
            if (r < 70)
            {
                int slot = RibbonSlot(w);
                Creature t = AdjacentWild(w, rng);
                if (slot < 0 || rng.NextBelow(10) == 0) return Command.UseItem(rng.NextBelow(17), TargetRef.Creature(t?.Id ?? hero.Id));
                if (t == null || rng.NextBelow(8) == 0) return Command.UseItem(slot, TargetRef.Creature(RandomCreature(w, rng).Id));
                return rng.NextBelow(2) == 0 ? Command.UseItem(slot, TargetRef.Creature(t.Id)) : Command.UseItem(slot, TargetRef.At(t.Pos));
            }
            if (r < 74)
            {
                if (w.Allies.Count > 0 && rng.NextBelow(4) != 0) return Command.Release(w.Allies[rng.NextBelow(w.Allies.Count)].Id);
                return Command.Release(RandomCreature(w, rng).Id);
            }
            if (r < 77)
            {
                mustReject = RejectReason.NoChoicePending;
                return rng.NextBelow(2) == 0 ? Command.LearnChoice(hero.Id, 1) : Command.ChooseItemTarget(ChoiceRef.Creature(hero.Id));
            }
            if (r < 81) return Command.SetPartyMode((PartyMode)rng.NextBelow(3));
            if (r < 84)
            {
                Creature t = AdjacentWild(w, rng);
                if (t != null) return Command.Focus(t.Id);
                return Command.Wait();
            }
            if (w.Floor.StairsDown.HasValue && hero.Pos == w.Floor.StairsDown.Value && rng.NextBelow(2) == 0) return Command.Descend();
            if (r < 88 && w.Floor.StairsDown.HasValue) return Command.Travel(w.Floor.StairsDown.Value);
            if (r < 90) return Command.Descend();
            return Command.Wait();
        }

        private static Command AnyCommand(World w, Pcg32 rng)
        {
            Creature hero = w.Hero;
            switch (rng.NextBelow(10))
            {
                case 0: return Command.Wait();
                case 1: return Command.Move((Dir)rng.NextBelow(8));
                case 2: return Command.PickUp();
                case 3: return Command.Drop(0);
                case 4: return Command.UseItem(0, TargetRef.Creature(hero.Id));
                case 5: return Command.Release(hero.Id);
                case 6: return Command.ChooseItemTarget(ChoiceRef.Creature(hero.Id));
                case 7: return Command.Descend();
                case 8: return Command.SetPartyMode(PartyMode.Fight);
                default: return Command.UseMove(1);
            }
        }

        // ---------------------------------------------------------------- checks

        private static void Check(GameSession s, StepResult r, string tag, List<string> fails)
        {
            World w = s.World;
            Creature hero = w.Hero;
            if (hero == null)
            {
                fails.Add(tag + ": no hero");
                return;
            }
            if (w.Allies.Count > 2) fails.Add(tag + ": " + w.Allies.Count + " allies");
            int party = 0;
            foreach (Creature m in w.PartyOrder)
            {
                party++;
                if (m.Side == Side.Wild) fails.Add(tag + ": wild #" + m.Id + " in the party order");
                if (m.Side == Side.Ally && m.Level > hero.Level) fails.Add(tag + ": ally #" + m.Id + " Lv " + m.Level + " > hero Lv " + hero.Level);
                if (m.Level < 1 || m.Level > 20) fails.Add(tag + ": #" + m.Id + " Lv " + m.Level);
                if (m.Level < 20 && (m.Exp < 0 || m.Exp >= Qa010.Need(m.Level))) fails.Add(tag + ": #" + m.Id + " Lv " + m.Level + " exp " + m.Exp);
                if (m.Level == 20 && m.Exp != 0) fails.Add(tag + ": #" + m.Id + " Lv 20 exp " + m.Exp);
            }
            if (party > 3) fails.Add(tag + ": party " + party);
            foreach (Creature c in w.Creatures)
            {
                if (c.Side == Side.Ally && !Contains(w.Party.AllyIds, c.Id)) fails.Add(tag + ": ally #" + c.Id + " not in the ally list");
                if (!w.Run.Ended && (c.Hp < 1 || c.Hp > c.MaxHp)) fails.Add(tag + ": #" + c.Id + " HP " + c.Hp + "/" + c.MaxHp);
                var seen = new HashSet<string>();
                foreach (string mv in c.MoveSlots)
                {
                    if (mv != null && !seen.Add(mv)) fails.Add(tag + ": #" + c.Id + " knows " + mv + " twice");
                }
            }
            for (int i = 0; i < Bag.Slots; i++)
            {
                ItemStack st = w.Bag[i];
                if (st != null && (st.Count < 1 || st.Count > 20)) fails.Add(tag + ": bag slot " + i + " " + st.ItemId + " x" + st.Count);
            }
            if (!w.Run.Ended)
            {
                bool learn = w.Pending.CurrentLearn != null;
                if (learn != (s.State == SessionState.AwaitingLearnChoice)) fails.Add(tag + ": state " + s.State + " but pending learn " + learn);
                if (s.State == SessionState.AwaitingCommand && w.Pending.LearnQueue.Count > 0) fails.Add(tag + ": queue left while awaiting a command");
            }
            foreach (LearnRequest q in w.Pending.LearnQueue)
            {
                Creature m = w.Get(q.MemberId);
                if (m == null || m.Side == Side.Wild) fails.Add(tag + ": learn request for #" + q.MemberId + " (not a party member)");
            }
            foreach (RecruitAttemptedEvent e in Qa010.Of<RecruitAttemptedEvent>(r.Events))
            {
                Creature c = w.Get(e.TargetId);
                if (e.Success)
                {
                    if (c != null && c.Side != Side.Ally && c.Hp > 0) fails.Add(tag + ": recruited #" + e.TargetId + " is " + c.Side);
                    if (e.NewLevel > hero.Level) fails.Add(tag + ": recruited at Lv " + e.NewLevel + " > hero " + hero.Level);
                }
                else if (c != null && c.Side != Side.Wild) fails.Add(tag + ": failed recruit #" + e.TargetId + " is " + c.Side);
                if (e.ChancePct < 5 || e.ChancePct > 95) fails.Add(tag + ": chance " + e.ChancePct);
            }
            foreach (ExpGainedEvent e in Qa010.Of<ExpGainedEvent>(r.Events))
            {
                Creature c = w.Get(e.Id);
                if (c != null && c.Side == Side.Wild) fails.Add(tag + ": a wild gained exp");
            }
        }

        [ThreadStatic] private static int MaxLevelSeen;

        private static void Count(Stats st, Command c, StepResult r, LearnRequest learn)
        {
            if (st == null) return;
            st.Steps++;
            if (r.Accepted) st.Accepted++;
            else
            {
                st.Rejected++;
                st.Rejects.TryGetValue(r.Reject, out int n);
                st.Rejects[r.Reject] = n + 1;
                if (r.Reject == RejectReason.LearnPending) st.LearnPendingRejects++;
                if (r.Reject == RejectReason.InvalidChoice) st.InvalidChoiceRejects++;
            }
            if (r.Accepted && c.Kind == CommandKind.LearnChoice && learn != null) st.LearnChoices++;
            if (r.Accepted && c.Kind == CommandKind.PickUp) st.PickUps++;
            if (r.Accepted && c.Kind == CommandKind.Drop) st.Drops++;
            if (r.Accepted && c.Kind == CommandKind.Release) st.Releases++;
            foreach (RecruitAttemptedEvent e in Qa010.Of<RecruitAttemptedEvent>(r.Events))
            {
                if (e.Success) st.Recruits++;
                else st.RecruitFails++;
            }
            st.Descends += Qa010.Of<FloorEnteredEvent>(r.Events).Count;
            st.LevelUps += Qa010.Of<LeveledUpEvent>(r.Events).Count;
            st.Evolutions += Qa010.Of<EvolvedEvent>(r.Events).Count;
            st.Kills += Qa010.Of<CreatureFaintedEvent>(r.Events).Count;
            if (st.MaxHeroLevel < MaxLevelSeen) st.MaxHeroLevel = MaxLevelSeen;
        }

        private static string Signature(GameSession s, StepResult r)
        {
            World w = s.World;
            var sb = new StringBuilder();
            sb.Append(r.Accepted ? "+" : "-" + r.Reject).Append('|').Append(s.State).Append('|').Append(w.Now).Append('|')
              .Append(w.Floor.Number).Append('|').Append(r.Events.Count);
            foreach (Creature c in w.PartyOrder)
                sb.Append('|').Append(c.Id).Append(':').Append(c.SpeciesId).Append(':').Append(c.Level).Append(':').Append(c.Exp).Append(':').Append(c.Hp);
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] != null) sb.Append('|').Append(i).Append(w.Bag[i].ItemId).Append(w.Bag[i].Count.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- helpers

        private static Dir Toward(Pos from, Pos to)
        {
            for (int i = 0; i < 8; i++)
            {
                if (from.Step(Dirs.All[i]) == to) return Dirs.All[i];
            }
            throw new InvalidOperationException(to + " is not next to " + from);
        }

        private static bool Contains(IReadOnlyList<int> ids, int id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id) return true;
            }
            return false;
        }

        private static int RibbonSlot(World w)
        {
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] != null && w.Bag[i].ItemId == "bond_ribbon") return i;
            }
            return -1;
        }

        private static Creature AdjacentWild(World w, Pcg32 rng)
        {
            var list = new List<Creature>();
            foreach (Creature c in w.Creatures)
            {
                if (c.Side == Side.Wild && Pos.Chebyshev(c.Pos, w.Hero.Pos) == 1) list.Add(c);
            }
            return list.Count == 0 ? null : list[rng.NextBelow(list.Count)];
        }

        private static Creature RandomCreature(World w, Pcg32 rng) => w.Creatures[rng.NextBelow(w.Creatures.Count)];

        private static Pos? FreeNeighbour(World w, Pos from, int startDir)
        {
            for (int i = 0; i < 8; i++)
            {
                Pos p = from.Step(Dirs.All[(startDir + i) % 8]);
                if (!w.Floor.Grid.InBounds(p) || !Tiles.Passable(w.Floor.Grid[p]) || w.CreatureAt(p) != null) continue;
                if (w.Floor.TrapAt(p) != null) continue;
                return p;
            }
            return null;
        }
    }
}
