using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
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
    /// QA 008 AI fuzz: real generated floors (default rule set: generation + combat + statuses + moves + AI), 0–2 allies and
    /// 0–3 extra wilds in random AI states, a random hero driver (wait / move / approach / moves / party orders / focus) and
    /// random out-of-turn stimuli between steps (alarm, scare, R-009 status applications). Every brain is wrapped by
    /// <see cref="Qa008CheckingBrain"/> (time spent, one cell at most, boss states, 살핌 goal, ally avoids revealed traps).
    /// After every step: no exception, one creature per cell, creatures on passable cells only, index consistency, HP range,
    /// no wild/ally using a move outside its slots (snapshot before the step; a boss's set is replaced by its species.json phase-2
    /// set at its BossPhaseChanged event, R-026; summons are checked from their CreatureSpawned event on), wilds never attack
    /// wilds, nobody's next time in the past. Each floor is
    /// replayed and must give the same per-step state signatures and the same final fingerprint (R-001).
    /// The 300-floor run is [Explicit, Category("Sim")]: <c>dotnet test --filter "TestCategory=Sim&amp;FullyQualifiedName~Qa008"</c>.
    /// </summary>
    public sealed class Qa008AiFuzzTests
    {
        private static readonly string[] Plain =
        {
            "sparknut", "hearthtail", "puddlit", "wellfawn", "frostbun", "iciclehare", "clodpup", "cairnhound",
            "staticfluff", "stormjelly", "frostcap", "diverbug", "foxfire", "flickfinch",
        };

        private static readonly string[] Statuses = { "burn", "icebound", "soaked", "dazed", "slowed", "asleep", "empowered", "guarded", "hasted", "regrowth", "scared" };

        [Test]
        public void AiFuzz_Smoke_TenRealFloors_120Steps_WithReplay()
        {
            var stats = new FuzzStats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 10; seed++) RunFloor(seed, 120, true, fails, stats);
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(30, fails.Count))));
            Assert.Greater(stats.WildTurns, 0);
            Assert.Greater(stats.AllyTurns, 0);
        }

        [Test, Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
        public void AiFuzz_Sim_300RealFloors_300Steps_WithReplay()
        {
            var stats = new FuzzStats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 300; seed++) RunFloor(seed, 300, true, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(40, fails.Count))));
        }

        // =====================================================================================

        internal sealed class FuzzStats
        {
            internal int WildTurns, AllyTurns, BossTurns;
            internal int Floors, Steps, Accepted, BrainTurns, WildMoves, AllyMoves, WildAttacks, Alarms, Scares, Applies, RunsEnded;
            internal int PhaseChanges, Spawned;
            internal int MaxInvestigateWaits;
            internal double SubmitMs, MaxStepMs;
            internal readonly Dictionary<WildAiState, int> EndStates = new Dictionary<WildAiState, int>();
            internal readonly Dictionary<string, int> Transitions = new Dictionary<string, int>();
            internal readonly Dictionary<int, double> MsByFloor = new Dictionary<int, double>();
            internal readonly Dictionary<int, int> StepsByFloor = new Dictionary<int, int>();

            internal string Report()
            {
                var sb = new System.Text.StringBuilder();
                sb.Append("floors ").Append(Floors).Append(", steps ").Append(Steps).Append(" (accepted ").Append(Accepted)
                  .Append("), brain turns ").Append(BrainTurns).Append(" (wild ").Append(WildTurns).Append(", ally ").Append(AllyTurns)
                  .Append(", boss ").Append(BossTurns).Append(')').Append(", wild moves ").Append(WildMoves).Append(", ally moves ").Append(AllyMoves)
                  .Append(", wild attacks ").Append(WildAttacks).Append(", alarms ").Append(Alarms).Append(", scares ").Append(Scares)
                  .Append(", status applies ").Append(Applies).Append(", runs ended ").Append(RunsEnded)
                  .Append(", boss phase changes ").Append(PhaseChanges).Append(", spawned in step ").Append(Spawned)
                  .Append(", max 살핌 count ").Append(MaxInvestigateWaits).Append('\n');
                sb.Append("submit avg ").Append((SubmitMs / Math.Max(1, Steps)).ToString("0.000", CultureInfo.InvariantCulture))
                  .Append(" ms/step, max ").Append(MaxStepMs.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ms\n");
                foreach (KeyValuePair<int, double> kv in MsByFloor)
                    sb.Append("  floor ").Append(kv.Key).Append(": ").Append((kv.Value / Math.Max(1, StepsByFloor[kv.Key])).ToString("0.000", CultureInfo.InvariantCulture)).Append(" ms/step\n");
                sb.Append("end states:");
                foreach (KeyValuePair<WildAiState, int> kv in EndStates) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
                sb.Append("\ntransitions:");
                foreach (KeyValuePair<string, int> kv in Transitions) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
                return sb.ToString();
            }
        }

        private sealed class Run
        {
            internal GameSession Session;
            internal Pcg32 Rng;
            internal Qa008CheckContext Ctx;
            internal readonly List<ulong> Signatures = new List<ulong>();
        }

        private static void RunFloor(uint seed, int steps, bool replay, List<string> fails, FuzzStats stats)
        {
            int floor = 1 + (int)((seed - 1) % 10);
            Run a = Play(seed, floor, steps, fails, stats);
            if (!replay || a == null) return;
            Run b = Play(seed, floor, steps, fails, null);
            if (b == null) return;
            if (a.Signatures.Count != b.Signatures.Count)
            {
                fails.Add("seed " + seed + ": replay step count " + a.Signatures.Count + " vs " + b.Signatures.Count);
                return;
            }
            for (int i = 0; i < a.Signatures.Count; i++)
            {
                if (a.Signatures[i] == b.Signatures[i]) continue;
                fails.Add("seed " + seed + ": replay differs at step " + i);
                return;
            }
            if (a.Session.Fingerprint() != b.Session.Fingerprint()) fails.Add("seed " + seed + ": replay final fingerprint differs");
        }

        private static Run Play(uint seed, int floor, int steps, List<string> fails, FuzzStats stats)
        {
            var run = new Run { Ctx = new Qa008CheckContext(fails), Rng = Pcg32.Seed(seed, 0xA108) };
            Qa008CheckContext ctx = run.Ctx;
            RuleSet rules = Qa008.DefaultWith(r =>
            {
                var keys = new List<string>(r.Brains.Keys);
                foreach (string k in keys) r.Brains[k] = new Qa008CheckingBrain(r.Brains[k], ctx);
            });
            string starter = Qa008.Db.Starters[(int)(seed % (uint)Qa008.Db.Starters.Count)].Id;
            try
            {
                run.Session = ScenarioBuilder.FromNewRun(Qa008.Db, seed, starter, floor, rules).Build();
                Setup(run);
            }
            catch (Exception e)
            {
                fails.Add("seed " + seed + " floor " + floor + " setup: " + e.GetType().Name + " " + e.Message);
                return null;
            }
            GameSession s = run.Session;
            World w = s.World;
            Pcg32 rng = run.Rng;
            var sw = new Stopwatch();
            int done = 0;
            for (int step = 0; step < steps; step++)
            {
                if (s.State != SessionState.AwaitingCommand) break;
                ctx.Tag = "seed " + seed + " floor " + floor + " step " + step;
                try
                {
                    Stimulus(w, rng, stats);
                }
                catch (Exception e)
                {
                    fails.Add(ctx.Tag + " stimulus: " + e.GetType().Name + " " + e.Message);
                    return null;
                }
                var slots = new Dictionary<int, HashSet<string>>();
                var sides = new Dictionary<int, Side>();
                var speciesIds = new Dictionary<int, string>();
                foreach (Creature c in w.Creatures)
                {
                    slots[c.Id] = new HashSet<string>(Known(c));
                    sides[c.Id] = c.Side;
                    speciesIds[c.Id] = c.SpeciesId;
                }
                Command cmd = HeroCommand(w, rng);
                StepResult r;
                sw.Restart();
                try
                {
                    r = s.Submit(cmd);
                }
                catch (Exception e)
                {
                    fails.Add(ctx.Tag + " " + cmd.Kind + ": " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
                    return null;
                }
                sw.Stop();
                done++;
                if (stats != null)
                {
                    double ms = sw.Elapsed.TotalMilliseconds;
                    stats.Steps++;
                    stats.SubmitMs += ms;
                    if (ms > stats.MaxStepMs) stats.MaxStepMs = ms;
                    stats.MsByFloor.TryGetValue(floor, out double f);
                    stats.MsByFloor[floor] = f + ms;
                    stats.StepsByFloor.TryGetValue(floor, out int n);
                    stats.StepsByFloor[floor] = n + 1;
                    if (r.Accepted) stats.Accepted++;
                }
                Check(w, s, r, slots, sides, speciesIds, ctx.Tag, fails, stats);
                run.Signatures.Add(Signature(w, r));
            }
            if (stats != null)
            {
                stats.Floors++;
                stats.BrainTurns += ctx.Turns;
                stats.WildTurns += ctx.WildTurns;
                stats.AllyTurns += ctx.AllyTurns;
                stats.BossTurns += ctx.BossTurns;
                if (w.Run.Ended) stats.RunsEnded++;
                foreach (Creature c in w.Creatures)
                {
                    if (c.Side != Side.Wild) continue;
                    stats.EndStates.TryGetValue(c.Ai, out int n);
                    stats.EndStates[c.Ai] = n + 1;
                }
            }
            return run;
        }

        /// <summary>Allies next to the hero, extra wilds, a tough hero for most seeds.</summary>
        private static void Setup(Run run)
        {
            GameSession s = run.Session;
            World w = s.World;
            Pcg32 rng = run.Rng;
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
            if (rng.NextBelow(5) == 0 && cells.Count > 0) // a boss near the party (asleep or hunting) for the boss brain
            {
                Pos p = cells[rng.NextBelow(cells.Count)];
                PutSpec boss = s.Testing.Spawn(rng.NextBelow(2) == 0 ? "moundmother" : "bellcrab", 8, Side.Wild, p.X, p.Y);
                boss.Ai(rng.NextBelow(2) == 0 ? WildAiState.Sleeping : WildAiState.Hunting);
                if (!w.Get(boss.Id).IsBoss) throw new InvalidOperationException("premise: a boss species spawns as a boss");
            }
        }

        /// <summary>Out-of-turn events between steps (what traps, charms and items will do in P09).</summary>
        private static void Stimulus(World w, Pcg32 rng, FuzzStats stats)
        {
            int k = rng.NextBelow(100);
            if (k < 2)
            {
                Pos cell = RandomFloorCell(w, rng);
                AlarmRules.Raise(w, cell, cell);
                if (stats != null) stats.Alarms++;
            }
            else if (k < 4)
            {
                Creature c = RandomCreature(w, rng, true);
                if (c != null)
                {
                    AlarmRules.Scare(w, c, 1 + rng.NextBelow(8));
                    if (stats != null) stats.Scares++;
                }
            }
            else if (k < 9)
            {
                Creature c = RandomCreature(w, rng, false);
                if (c != null)
                {
                    string st = Statuses[rng.NextBelow(Statuses.Length)];
                    w.Rules.Status.Apply(w, c, st, 1 + rng.NextBelow(4), null);
                    if (stats != null) stats.Applies++;
                }
            }
        }

        private static Command HeroCommand(World w, Pcg32 rng)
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

        private static void Check(World w, GameSession s, StepResult r, Dictionary<int, HashSet<string>> slots, Dictionary<int, Side> sides,
                                  Dictionary<int, string> speciesIds, string tag, List<string> fails, FuzzStats stats)
        {
            var cells = new Dictionary<Pos, int>();
            TileGrid g = w.Floor.Grid;
            foreach (Creature c in w.Creatures)
            {
                if (cells.TryGetValue(c.Pos, out int other)) fails.Add(tag + ": #" + c.Id + " and #" + other + " share " + c.Pos);
                else cells[c.Pos] = c.Id;
                if (!g.InBounds(c.Pos) || !Tiles.Passable(g[c.Pos])) fails.Add(tag + ": #" + c.Id + " on " + c.Pos + " " + (g.InBounds(c.Pos) ? g[c.Pos].ToString() : "outside"));
                if (w.CreatureAt(c.Pos) != c) fails.Add(tag + ": CreatureAt(" + c.Pos + ") is not #" + c.Id);
                if (c.Hp < 0 || c.Hp > c.MaxHp) fails.Add(tag + ": #" + c.Id + " HP " + c.Hp + "/" + c.MaxHp);
                if (c.Hp == 0 && !w.Run.Ended) fails.Add(tag + ": #" + c.Id + " at 0 HP in the world");
                if (!w.Run.Ended && c.NextTime < w.Now) fails.Add(tag + ": #" + c.Id + " next " + c.NextTime + " < now " + w.Now);
                if (c.Side == Side.Wild && c.IsBoss && c.Ai != WildAiState.Sleeping && c.Ai != WildAiState.Hunting)
                    fails.Add(tag + ": boss #" + c.Id + " in " + c.Ai);
                if (c.Side == Side.Wild && c.Ai == WildAiState.Investigating && !c.AiGoal.HasValue) fails.Add(tag + ": 살핌 #" + c.Id + " without a goal");
                if (stats != null && c.Side == Side.Wild && c.InvestigateWaits > stats.MaxInvestigateWaits) stats.MaxInvestigateWaits = c.InvestigateWaits;
            }
            // One ordered pass over the step's events: a boss entering phase 2 (R-026, BossPhaseChanged) gets its phase-2 set
            // from species.json from that event on, so it may use burrow_call / molten_rain later in the same step but never
            // before; a creature spawned during the step (burrow_call summons) is checked from its CreatureSpawned event on.
            for (int i = 0; i < r.Events.Count; i++)
            {
                switch (r.Events[i])
                {
                    case BossPhaseChangedEvent p:
                    {
                        if (!slots.ContainsKey(p.BossId)) break; // spawned during the step: not a boss
                        Creature b = w.Get(p.BossId);
                        SpeciesDef def = b != null ? b.Species : null;
                        if (def == null && speciesIds.TryGetValue(p.BossId, out string sid)) def = Qa008.Db.Species(sid);
                        if (def == null || p.Phase < 1 || p.Phase > def.BossPhases.Count)
                        {
                            fails.Add(tag + ": #" + p.BossId + " BossPhaseChanged to phase " + p.Phase + " without such a phase");
                            break;
                        }
                        slots[p.BossId] = new HashSet<string>(Known(def.BossPhases[p.Phase - 1].Moves));
                        if (stats != null) stats.PhaseChanges++;
                        break;
                    }
                    case CreatureSpawnedEvent sp:
                    {
                        if (sides.ContainsKey(sp.Id)) break;
                        sides[sp.Id] = sp.Side;
                        Creature c = w.Get(sp.Id); // wilds never learn moves: the slots at the step's end are those it spawned with
                        if (c != null) slots[sp.Id] = new HashSet<string>(Known(c.MoveSlots));
                        if (stats != null) stats.Spawned++;
                        break;
                    }
                    case MoveUsedEvent e:
                    {
                        if (!sides.TryGetValue(e.UserId, out Side side)) break; // not in the world before the step, no spawn event
                        if (slots.TryGetValue(e.UserId, out HashSet<string> known) && !known.Contains(e.MoveId))
                            fails.Add(tag + ": " + side + " #" + e.UserId + " used " + e.MoveId + " outside its slots");
                        if (stats != null && side == Side.Wild) stats.WildMoves++;
                        if (stats != null && side == Side.Ally) stats.AllyMoves++;
                        break;
                    }
                    case AttackResolvedEvent e:
                    {
                        if (!sides.TryGetValue(e.UserId, out Side us) || !sides.TryGetValue(e.TargetId, out Side ts)) break;
                        if (e.MoveId != MoveDef.BumpId && slots.TryGetValue(e.UserId, out HashSet<string> known) && !known.Contains(e.MoveId))
                            fails.Add(tag + ": #" + e.UserId + " attacked with unknown " + e.MoveId);
                        if ((us == Side.Wild) == (ts == Side.Wild)) fails.Add(tag + ": " + us + " #" + e.UserId + " attacked " + ts + " #" + e.TargetId + " with " + e.MoveId);
                        if (stats != null && us == Side.Wild) stats.WildAttacks++;
                        break;
                    }
                }
            }
            if (stats != null)
            {
                foreach (AiStateChangedEvent e in Qa008.Of<AiStateChangedEvent>(r.Events))
                {
                    string key = e.From + ">" + e.To;
                    stats.Transitions.TryGetValue(key, out int n);
                    stats.Transitions[key] = n + 1;
                }
            }
        }

        /// <summary>The moves a creature may use: its slots and the basic attack.</summary>
        private static IEnumerable<string> Known(Creature c) => Known(c.MoveSlots);

        /// <summary>The moves of a slot list (or a species.json boss phase set) and the basic attack.</summary>
        private static IEnumerable<string> Known(IReadOnlyList<string> moves)
        {
            yield return MoveDef.BumpId;
            foreach (string id in moves)
            {
                if (id != null) yield return id;
            }
        }

        private static ulong Signature(World w, StepResult r)
        {
            ulong h = 1469598103934665603UL;
            void Mix(long v)
            {
                h ^= (ulong)v;
                h *= 1099511628211UL;
            }
            Mix(w.Now.Quarters);
            Mix(r.Accepted ? 1 : 0);
            Mix(r.Events.Count);
            for (int i = 0; i < r.Events.Count; i++) Mix((int)r.Events[i].Kind);
            foreach (Creature c in w.Creatures)
            {
                Mix(c.Id);
                Mix(c.Pos.X);
                Mix(c.Pos.Y);
                Mix(c.Hp);
                Mix((int)c.Ai);
                Mix(c.NextTime.Quarters);
                Mix(c.AiGoal.HasValue ? c.AiGoal.Value.X * 1000 + c.AiGoal.Value.Y : -1);
                Mix(c.LastSeen.HasValue ? c.LastSeen.Value.X * 1000 + c.LastSeen.Value.Y : -1);
                Mix(c.InvestigateWaits);
                Mix(c.Statuses.Count);
            }
            Mix((long)w.Progress.Core.State);
            return h;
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

    /// <summary>Shared failure list and the tag of the current step for <see cref="Qa008CheckingBrain"/>.</summary>
    internal sealed class Qa008CheckContext
    {
        internal readonly List<string> Fails;
        internal string Tag = "";
        internal int Turns, WildTurns, AllyTurns, BossTurns;

        internal Qa008CheckContext(List<string> fails)
        {
            Fails = fails;
        }
    }

    /// <summary>Wraps a real brain and checks one turn: it spends time (next action time later than before), moves at most
    /// one cell, a boss stays 자는 중/쫓음, a 살핌 wild has a goal, a non-boss 도망 wild is scared or trait-fleeing, an ally does
    /// not step onto a revealed trap.</summary>
    internal sealed class Qa008CheckingBrain : IAiBrain
    {
        private readonly IAiBrain _inner;
        private readonly Qa008CheckContext _ctx;

        internal Qa008CheckingBrain(IAiBrain inner, Qa008CheckContext ctx)
        {
            _inner = inner;
            _ctx = ctx;
        }

        public void TakeTurn(World w, Creature self)
        {
            Pos before = self.Pos;
            GameTime next = self.NextTime;
            _inner.TakeTurn(w, self);
            _ctx.Turns++;
            if (self.Side == Side.Ally) _ctx.AllyTurns++;
            else if (self.IsBoss) _ctx.BossTurns++;
            else _ctx.WildTurns++;
            if (w.Run.Ended || w.Get(self.Id) != self) return;
            string who = _ctx.Tag + " turn of " + self.Side + (self.IsBoss ? " boss" : "") + " #" + self.Id + " (" + self.SpeciesId + ")";
            if (self.NextTime <= next) _ctx.Fails.Add(who + ": no time spent (" + next + " → " + self.NextTime + ")");
            if (Pos.Chebyshev(before, self.Pos) > 1) _ctx.Fails.Add(who + ": moved " + before + " → " + self.Pos);
            if (self.Side == Side.Wild)
            {
                if (self.IsBoss && self.Ai != WildAiState.Sleeping && self.Ai != WildAiState.Hunting) _ctx.Fails.Add(who + ": boss in " + self.Ai);
                if (self.Ai == WildAiState.Investigating && !self.AiGoal.HasValue) _ctx.Fails.Add(who + ": 살핌 without a goal");
                if (!self.IsBoss && self.Ai == WildAiState.Fleeing && !self.HasStatus("scared") && !self.FleeUntil.HasValue)
                    _ctx.Fails.Add(who + ": 도망 with neither scared nor a trait flee time");
            }
            else if (self.Side == Side.Ally && self.Pos != before)
            {
                TrapState t = w.Floor.TrapAt(self.Pos);
                if (t != null && !t.Hidden) _ctx.Fails.Add(who + ": stepped onto the revealed trap at " + self.Pos);
            }
        }
    }
}
