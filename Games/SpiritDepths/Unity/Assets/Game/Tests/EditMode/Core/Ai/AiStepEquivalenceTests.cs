using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>
    /// SPIRITDEPTHS-033 equivalence guard (AD-44: the AI step performance work must be byte-identical). Golden checksums were
    /// recorded with the code BEFORE the optimisation (commit c59a1cd): for each fixed seed and configuration the whole event
    /// stream (every event, every public property, reflection — <see cref="Describe"/>), the acceptance of every command, a
    /// per-step state signature (positions, HP, AI state/goal/last seen/count, next time, progress-stream state) and the final
    /// fingerprint (<see cref="GameSession.Fingerprint"/> = the whole world incl. every RNG stream) must stay the same.
    /// <para><b>Independent of later rule modules (P09+)</b>: the world is a test room (<see cref="ScenarioBuilder.Room"/>, no
    /// floor generation) carved by a test-local PCG into rooms, 1-wide corridors, doors, a secret door, grass and water, and
    /// the rule set is <see cref="AiFixtures.Rules"/> (session + P05 combat/status/moves + P06 AI only — no items, light,
    /// traps, growth, recruit or boss modules). A later module merge therefore does not change these values. Re-baseline
    /// only on a deliberate change of: AiFixtures.Rules, the P05/P06 rules themselves, TestContent species clodpup/sparknut
    /// (stats, moves), balance keys the AI reads, the ScenarioBuilder room base, or the fingerprint format (WorldJson).</para>
    /// <para>Configurations: <c>awake</c> = 10 wanderers + 2 allies, the hero only waits (the §11 benchmark shape — heavy
    /// AD-08 re-pick thrash in corridors); <c>mixed</c> = 4 asleep, 3 wandering, 2 hunting, 1 investigating, the hero
    /// random-walks (waits / steps) so wilds see, hunt, attack, investigate and lose it.</para>
    /// </summary>
    public sealed class AiStepEquivalenceTests
    {
        private const int Width = 40;
        private const int Height = 30;

        // ---- golden values (recorded before SPIRITDEPTHS-033 changed AiActions/WildBrain/DistanceField) ----

        // Quick guard (verify_core): seeds 1..4, 300 steps, both configurations. { events+signatures, fingerprint }
        private static ulong[,] QuickAwake => new ulong[,]
        {
            { 0xE70BF13D5D51C68FUL, 0x64AB9889AACB8BD7UL }, // seed 1
            { 0x3174C3D0F5414171UL, 0x469117BE198FB577UL }, // seed 2
            { 0xE5CC40AB4AC0FB02UL, 0xBD2BE68AB236CE37UL }, // seed 3
            { 0x946E933E328BC932UL, 0xF7ABA1D96AEFC16BUL }, // seed 4
        };

        private static ulong[,] QuickMixed => new ulong[,]
        {
            { 0x899C445C534B5748UL, 0x286A85B9B6BEF429UL }, // seed 1
            { 0x618B04ED40BC415EUL, 0x3DB7C17687518CF6UL }, // seed 2
            { 0x0B1A4C0CFE7A0AFDUL, 0x8EB24BA2EF3F6CEBUL }, // seed 3
            { 0xD5AEB83F15D0F550UL, 0x37F2F7BA6BB19300UL }, // seed 4
        };

#if !UNITY_5_3_OR_NEWER
        // Sim guard (dotnet only, AD-13): seeds 1..20, 2000 steps, both configurations.
        private static ulong[,] SimAwake => new ulong[,]
        {
            { 0xF770BF9AD19357E0UL, 0x782DBB859C2FFA37UL }, // seed 1
            { 0xC1132A988CF81F83UL, 0x23EFF6F143A2C360UL }, // seed 2
            { 0x5112083E5FBEB0EFUL, 0x62951E48914C1D51UL }, // seed 3
            { 0x5ABCBE480F5B9126UL, 0xEA8DAF2B9CA3AA03UL }, // seed 4
            { 0xB520FF548E145998UL, 0x5CC63CC872343989UL }, // seed 5
            { 0xD9A78BBCAD8CC6B4UL, 0x4DD7A12FC53BCD75UL }, // seed 6
            { 0x18BB30F48380AF10UL, 0xBA175769C65D1E86UL }, // seed 7
            { 0x31B211CBB79E5362UL, 0xA71E2E0754B175ABUL }, // seed 8
            { 0xDDAC77F45343121BUL, 0x1617021F7FF113ECUL }, // seed 9
            { 0x36DFD7CA495D6913UL, 0x902B20A58030425FUL }, // seed 10
            { 0x88A4A64A5764EBBAUL, 0x8BA66C90982764BFUL }, // seed 11
            { 0x1E25EF79F4BE9232UL, 0xDA28DA0079EC24D6UL }, // seed 12
            { 0xBBBC744871B55F6DUL, 0x2A7CCC9EAE38FB4DUL }, // seed 13
            { 0x2727E68D56BE3488UL, 0xDB1FF587E271BB2AUL }, // seed 14
            { 0x2C03D783FC8DBEB5UL, 0xEBFE4EC3264A2985UL }, // seed 15
            { 0xFB7150EFB2FE796AUL, 0x0D7CFB2AB10F1B70UL }, // seed 16
            { 0xA18B8B1F71E8A416UL, 0x47BB9217BF7E540FUL }, // seed 17
            { 0xD0C13020756CF730UL, 0x660A87546964B151UL }, // seed 18
            { 0xC34228F5D0C66E5EUL, 0x3525E500998B871EUL }, // seed 19
            { 0x8E07DD799FC71B80UL, 0x9F15EE8F4705AD82UL }, // seed 20
        };

        private static ulong[,] SimMixed => new ulong[,]
        {
            { 0xC9BD742814C140F8UL, 0x04A291D95C079E7EUL }, // seed 1
            { 0x534A71E45B54C01AUL, 0x1405DB38BAA35D86UL }, // seed 2
            { 0xE4CD74D3FC47CAC8UL, 0xD8255AAB0182072DUL }, // seed 3
            { 0x9479A0F46D1E05E2UL, 0x2C0B812CF037A659UL }, // seed 4
            { 0xBB1F837FF452FAEAUL, 0x6DE9A07B36568B68UL }, // seed 5
            { 0xEB967E1516F54D7BUL, 0x2E5E0485F9EAD043UL }, // seed 6
            { 0xA285A84FA38D7420UL, 0xB1112121F8E7C15FUL }, // seed 7
            { 0xA9483C035C3E3ADDUL, 0x1922BE6EBDC313BEUL }, // seed 8
            { 0x10F7813FD2EE70ACUL, 0xA0A8E3743FF1CA7CUL }, // seed 9
            { 0x80524F487A35C400UL, 0xE6D2631F31A38B88UL }, // seed 10
            { 0x682F54DA57A11970UL, 0xF5686919B846A8FFUL }, // seed 11
            { 0x6A4F05423A801C84UL, 0xE16E3A4117E002A1UL }, // seed 12
            { 0x44173624CC132C3BUL, 0x4A1AF26E77E9A9F8UL }, // seed 13
            { 0xB3D6D304A9623CC5UL, 0x3FF72CADE578DAA3UL }, // seed 14
            { 0x594E8136162A4051UL, 0xFE00CC656A1BE892UL }, // seed 15
            { 0x653490C8A0A41B32UL, 0x53B477AABECAA307UL }, // seed 16
            { 0x1F091DC69082D2B8UL, 0xADD11F0F8B0771F5UL }, // seed 17
            { 0x5BA5D6F6C597A2A8UL, 0x1C03DABA4B1B2F1BUL }, // seed 18
            { 0xB7EAEA7C7EAC3512UL, 0xCED64DADFF0BA94DUL }, // seed 19
            { 0x556120A54DAA0BF5UL, 0x0A1D37D528B68023UL }, // seed 20
        };
#endif

        [Test]
        public void Quick_FourSeeds_300Steps_AwakeAndMixed_MatchPreOptimisationChecksums()
        {
            var fails = new List<string>();
            Check(QuickAwake, false, 300, fails);
            Check(QuickMixed, true, 300, fails);
            Assert.IsEmpty(fails, string.Join("\n", fails));
        }

#if !UNITY_5_3_OR_NEWER
        [Test, Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
        public void Sim_TwentySeeds_2000Steps_AwakeAndMixed_MatchPreOptimisationChecksums()
        {
            var fails = new List<string>();
            Check(SimAwake, false, 2000, fails);
            Check(SimMixed, true, 2000, fails);
            Assert.IsEmpty(fails, string.Join("\n", fails));
        }
#endif

        /// <summary>The guard really sees AI work: in the awake runs wilds step, re-pick goals and thrash (AD-08 drops); in the
        /// mixed runs wilds also hunt and attack. Guards against a fixture that silently stops exercising the hot path.</summary>
        [Test]
        public void Fixture_ExercisesWanderThrashAndHunting()
        {
            RunStats awake = new RunStats();
            RunStats mixed = new RunStats();
            for (uint seed = 1; seed <= 4; seed++)
            {
                Play(seed, false, 300, awake);
                Play(seed, true, 300, mixed);
            }
            TestContext.WriteLine("awake: wild steps " + awake.WildSteps + ", goal drops " + awake.GoalDrops + ", hunting turns "
                                  + awake.HuntingTurns + ", wild attacks " + awake.WildAttacks);
            TestContext.WriteLine("mixed: wild steps " + mixed.WildSteps + ", goal drops " + mixed.GoalDrops + ", hunting turns "
                                  + mixed.HuntingTurns + ", wild attacks " + mixed.WildAttacks);
            Assert.Greater(awake.WildSteps, 1000, "awake wild steps");
            Assert.Greater(awake.GoalDrops, 50, "awake AD-08 goal drops (wild waits that clear the goal)");
            Assert.Greater(mixed.WildSteps, 300, "mixed wild steps");
            Assert.Greater(mixed.HuntingTurns, 0, "mixed: some wild hunts");
            Assert.Greater(mixed.WildAttacks, 0, "mixed: some wild attacks");
        }

        // =====================================================================================

        private static void Check(ulong[,] golden, bool mixed, int steps, List<string> fails)
        {
            int seeds = golden.GetLength(0);
            var report = new System.Text.StringBuilder();
            for (int i = 0; i < seeds; i++)
            {
                uint seed = (uint)(i + 1);
                (ulong ev, ulong fp) = Play(seed, mixed, steps, null);
                report.Append("{ 0x").Append(ev.ToString("X16", CultureInfo.InvariantCulture)).Append("UL, 0x")
                      .Append(fp.ToString("X16", CultureInfo.InvariantCulture)).Append("UL }, // seed ").Append(seed).Append('\n');
                if (ev != golden[i, 0]) fails.Add((mixed ? "mixed" : "awake") + " seed " + seed + ": event/signature checksum differs");
                if (fp != golden[i, 1]) fails.Add((mixed ? "mixed" : "awake") + " seed " + seed + ": final fingerprint differs");
            }
            TestContext.WriteLine((mixed ? "mixed" : "awake") + " " + steps + " steps:\n" + report);
        }

        internal sealed class RunStats
        {
            internal int WildSteps, GoalDrops, HuntingTurns, WildAttacks;
        }

        /// <summary>One run: (checksum of events + acceptance + per-step signatures, checksum of the final fingerprint).</summary>
        internal static (ulong events, ulong fingerprint) Play(uint seed, bool mixed, int steps, RunStats stats)
        {
            GameSession s = Build(seed, mixed);
            World w = s.World;
            var driver = Pcg32.Seed(seed, 0x0330);
            var h = new Fnv();
            var props = new Dictionary<Type, PropertyInfo[]>();
            h.Add(s.LastResult != null ? Describe(s.LastResult.Events, props) : "");
            var goals = new Dictionary<int, bool>();
            for (int step = 0; step < steps && s.State == SessionState.AwaitingCommand; step++)
            {
                if (stats != null) Snapshot(w, goals);
                Command c = mixed ? HeroCommand(w, driver) : Command.Wait();
                StepResult r = s.Submit(c);
                if (!r.Accepted)
                {
                    h.Add("rejected " + r.Reject);
                    r = s.Submit(Command.Wait());
                }
                h.Add(r.Accepted ? "A" : "R");
                h.Add(Describe(r.Events, props));
                h.Add(Signature(w));
                if (stats != null) Count(w, r, goals, stats);
            }
            var fp = new Fnv();
            fp.Add(s.Fingerprint());
            return (h.Value, fp.Value);
        }

        private static Command HeroCommand(World w, Pcg32 driver)
        {
            int roll = driver.NextBelow(10);
            if (roll < 5) return Command.Wait();
            return Command.Move(Dirs.All[driver.NextBelow(Dirs.All.Count)]);
        }

        // ---- world ----

        private static GameSession Build(uint seed, bool mixed)
        {
            var rng = Pcg32.Seed(seed, 0x0033);
            var open = new bool[Width, Height];
            var inRoom = new bool[Width, Height];
            var rooms = new List<(int x, int y, int w, int h)>();
            for (int tries = 0; tries < 60 && rooms.Count < 8; tries++)
            {
                int rw = 4 + rng.NextBelow(7);
                int rh = 3 + rng.NextBelow(5);
                int rx = 1 + rng.NextBelow(Width - 2 - rw);
                int ry = 1 + rng.NextBelow(Height - 2 - rh);
                bool overlaps = false;
                foreach (var o in rooms)
                {
                    if (rx <= o.x + o.w && o.x <= rx + rw && ry <= o.y + o.h && o.y <= ry + rh) overlaps = true;
                }
                if (overlaps) continue;
                rooms.Add((rx, ry, rw, rh));
                for (int y = ry; y < ry + rh; y++)
                {
                    for (int x = rx; x < rx + rw; x++)
                    {
                        open[x, y] = true;
                        inRoom[x, y] = true;
                    }
                }
            }
            var corridor = new List<(int x, int y)>();
            for (int i = 1; i <= rooms.Count; i++)
            {
                var a = rooms[i - 1];
                var b = rooms[i % rooms.Count]; // last → first closes a loop
                Carve(open, inRoom, corridor, a.x + a.w / 2, a.y + a.h / 2, b.x + b.w / 2, b.y + b.h / 2, rng.NextBelow(2) == 0);
            }

            var hero = (x: rooms[0].x + rooms[0].w / 2, y: rooms[0].y + rooms[0].h / 2);
            ScenarioBuilder b2 = AiFixtures.Builder();
            b2.Room(Width - 2, Height - 2).Seed(seed);
            var walls = new List<(int x, int y)>();
            var doors = new List<(int x, int y)>();
            var secret = new List<(int x, int y)>();
            var grass = new List<(int x, int y)>();
            var water = new List<(int x, int y)>();
            for (int y = 1; y < Height - 1; y++)
            {
                for (int x = 1; x < Width - 1; x++)
                {
                    if (!open[x, y]) walls.Add((x, y));
                }
            }
            foreach (var c in corridor)
            {
                if (inRoom[c.x, c.y]) continue;
                bool touchesRoom = inRoom[c.x + 1, c.y] || inRoom[c.x - 1, c.y] || inRoom[c.x, c.y + 1] || inRoom[c.x, c.y - 1];
                if (touchesRoom && rng.NextBelow(2) == 0) doors.Add(c);
                else if (!touchesRoom && secret.Count == 0 && rng.NextBelow(25) == 0) secret.Add(c);
            }
            for (int y = 1; y < Height - 1; y++)
            {
                for (int x = 1; x < Width - 1; x++)
                {
                    if (!inRoom[x, y] || (x == hero.x && y == hero.y)) continue;
                    int r = rng.NextBelow(100);
                    if (r < 4) grass.Add((x, y));
                    else if (r < 6) water.Add((x, y));
                }
            }
            b2.Wall(walls.ToArray());
            b2.Door(doors.ToArray());
            b2.SecretDoor(secret.ToArray());
            b2.Grass(grass.ToArray());
            b2.Water(water.ToArray());

            var blocked = new bool[Width, Height];
            foreach (var c in doors) blocked[c.x, c.y] = true;
            foreach (var c in secret) blocked[c.x, c.y] = true;
            var taken = new HashSet<int>();
            b2.Hero("sparknut", 1, hero.x, hero.y).Stats(30000, 1, 999, null);
            taken.Add(hero.y * Width + hero.x);
            int allies = 0;
            for (int i = 0; i < Dirs.All.Count && allies < 2; i++)
            {
                Pos p = new Pos(hero.x, hero.y).Step(Dirs.All[i]);
                if (!inRoom[p.X, p.Y] || blocked[p.X, p.Y]) continue;
                b2.Put("clodpup", 5, Side.Ally, p.X, p.Y).Stats(30000, null, 999, null);
                taken.Add(p.Y * Width + p.X);
                allies++;
            }
            var cells = new List<Pos>();
            for (int y = 1; y < Height - 1; y++)
            {
                for (int x = 1; x < Width - 1; x++)
                {
                    if (!open[x, y] || blocked[x, y] || taken.Contains(y * Width + x)) continue;
                    if (Pos.Chebyshev(new Pos(x, y), new Pos(hero.x, hero.y)) >= 10) cells.Add(new Pos(x, y));
                }
            }
            for (int i = 0; i < 10; i++)
            {
                Pos p = cells[i * cells.Count / 10];
                PutSpec wild = b2.Put("clodpup", 2, Side.Wild, p.X, p.Y).Stats(30000, null, 999, null);
                if (!mixed) wild.Ai(WildAiState.Wandering);
                else if (i < 4) wild.Ai(WildAiState.Sleeping);
                else if (i < 7) wild.Ai(WildAiState.Wandering);
                else if (i < 9) wild.Hunting(hero.x, hero.y);
                else wild.Investigating(hero.x, hero.y);
            }
            return b2.Build();
        }

        private static void Carve(bool[,] open, bool[,] inRoom, List<(int x, int y)> corridor, int x0, int y0, int x1, int y1, bool horizontalFirst)
        {
            int x = x0, y = y0;
            void Open(int cx, int cy)
            {
                if (open[cx, cy]) return;
                open[cx, cy] = true;
                corridor.Add((cx, cy));
            }
            if (horizontalFirst)
            {
                while (x != x1) { x += Math.Sign(x1 - x); Open(x, y); }
                while (y != y1) { y += Math.Sign(y1 - y); Open(x, y); }
            }
            else
            {
                while (y != y1) { y += Math.Sign(y1 - y); Open(x, y); }
                while (x != x1) { x += Math.Sign(x1 - x); Open(x, y); }
            }
        }

        // ---- checksums ----

        private sealed class Fnv
        {
            private ulong _h = 14695981039346656037UL;

            internal ulong Value => _h;

            internal void Add(string s)
            {
                for (int i = 0; i < s.Length; i++)
                {
                    _h ^= s[i];
                    _h *= 1099511628211UL;
                }
                _h ^= 0xFF;
                _h *= 1099511628211UL;
            }
        }

        private static string Signature(World w)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(w.Now.Quarters).Append(';').Append(w.Progress.Core.State);
            foreach (Creature c in w.Creatures)
            {
                sb.Append('|').Append(c.Id).Append(',').Append(c.Pos).Append(',').Append(c.Hp).Append(',').Append(c.Ai).Append(',')
                  .Append(c.NextTime.Quarters).Append(',').Append(c.AiGoal.HasValue ? c.AiGoal.Value.ToString() : "-").Append(',')
                  .Append(c.LastSeen.HasValue ? c.LastSeen.Value.ToString() : "-").Append(',').Append(c.InvestigateWaits)
                  .Append(',').Append(c.Statuses.Count);
            }
            return sb.ToString();
        }

        /// <summary>Every event, every public instance property (ordinal name order), lists expanded.</summary>
        private static string Describe(IReadOnlyList<GameEvent> events, Dictionary<Type, PropertyInfo[]> propsCache)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < events.Count; i++)
            {
                GameEvent e = events[i];
                Type t = e.GetType();
                if (!propsCache.TryGetValue(t, out PropertyInfo[] props))
                {
                    props = t.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                    Array.Sort(props, (a, b) => string.CompareOrdinal(a.Name, b.Name));
                    propsCache[t] = props;
                }
                sb.Append(t.Name);
                foreach (PropertyInfo p in props)
                {
                    sb.Append('|').Append(p.Name).Append('=');
                    Format(sb, p.GetValue(e));
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        private static void Format(System.Text.StringBuilder sb, object v)
        {
            if (v == null) sb.Append("null");
            else if (v is string s) sb.Append(s);
            else if (v is IEnumerable en)
            {
                sb.Append('[');
                foreach (object o in en)
                {
                    Format(sb, o);
                    sb.Append(',');
                }
                sb.Append(']');
            }
            else if (v is IFormattable f) sb.Append(f.ToString(null, CultureInfo.InvariantCulture));
            else sb.Append(v);
        }

        // ---- fixture statistics ----

        private static void Snapshot(World w, Dictionary<int, bool> goals)
        {
            goals.Clear();
            foreach (Creature c in w.Creatures)
            {
                if (c.Side == Side.Wild) goals[c.Id] = c.AiGoal.HasValue;
            }
        }

        private static void Count(World w, StepResult r, Dictionary<int, bool> goals, RunStats stats)
        {
            var stepped = new HashSet<int>();
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is CreatureMovedEvent m && m.How == MoveKind.Step && w.Get(m.Id) is Creature mc && mc.Side == Side.Wild)
                {
                    stats.WildSteps++;
                    stepped.Add(m.Id);
                }
                if (r.Events[i] is AttackResolvedEvent a && w.Get(a.UserId) is Creature ac && ac.Side == Side.Wild) stats.WildAttacks++;
            }
            foreach (Creature c in w.Creatures)
            {
                if (c.Side != Side.Wild) continue;
                if (c.Ai == WildAiState.Hunting) stats.HuntingTurns++;
                if (c.Ai == WildAiState.Wandering && !c.AiGoal.HasValue && !stepped.Contains(c.Id)) stats.GoalDrops++;
            }
        }
    }
}
