using System;
using System.Collections.Generic;
using System.Text;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Guides;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 helpers (P11 Query · Guides · reference bot), independent of the developer's Bot/Query tests.
    /// <para><see cref="Play"/> drives a real bot run with the same loop as <c>BotRunner.Run</c> (so its end state can be compared
    /// with the runner's) and, around every hero decision, (a) measures the §13.1 Recorder inputs from the world itself — light
    /// read after every step, floor numbers instead of FloorEntered events — and (b) checks the decision against an independent
    /// reading of the CONTENT §13.2 rule order (+ DECISIONS 2026-12-06: knot order, rule 9 fallback; + SPIRITDEPTHS-043/045
    /// "희미할 때 쉬지 않음": rules 2 and 6 do not rest when no spring Travel is possible, light ≤ lightDim and the bag holds no
    /// fruit), and (c) tracks stalls
    /// (Wait / Search streaks, steps without time passing, floors far past the 500-turn rule).</para>
    /// </summary>
    internal static class Qa013
    {
        internal static ContentDb Db => TestContent.Db;

        internal static readonly string[] Starters = { "sparknut", "puddlit", "frostbun" };

        internal const int BossFloor1 = 5;
        internal const int BossFloor2 = 10;

        private const string HealDew = "dew_heal";
        private const string SturdyDew = "dew_sturdy";
        private const string TemperCharm = "charm_temper";
        private const string SmallFruit = "small_glow_fruit";
        private const string Fruit = "glow_fruit";
        private const string Ribbon = "bond_ribbon";

        /// <summary>DECISIONS 2026-12-06 knot preference (sturdy → nimble → resonance), written out, not read from the bot.</summary>
        private static readonly string[] KnotOrder = { "sturdy_knot", "nimble_knot", "resonance_knot" };

        /// <summary>One bot run as QA measured it.</summary>
        internal sealed class Trace
        {
            internal uint Seed;
            internal string Starter;
            internal RunResult Result;
            internal int FloorReached;
            internal GameTime EndTime;
            internal int Commands;
            internal int Rejected;
            internal string FinalFingerprint;

            // §13.1 inputs, measured independently of BotRunner's Recorder.
            internal bool LightHitZero;
            internal bool DimWithoutFruit;
            internal int? Boss1Level, Boss2Level, Boss2Light;
            internal int Boss1Allies, Boss2Allies;
            internal bool ReachedBoss1, Boss1Won;
            internal readonly List<GameTime> FloorDurations = new List<GameTime>();
            internal int? DeathFloor;

            // Bot policy and stalls.
            internal int Decisions;
            internal readonly List<string> Violations = new List<string>();
            internal readonly Dictionary<string, int> ActualRuleCounts = new Dictionary<string, int>();
            internal int MaxWaitStreak, MaxSearchStreak, MaxNoTimeStreak, MaxFallbackStreak;
            internal string MaxWaitStreakAt = string.Empty, MaxSearchStreakAt = string.Empty, MaxFallbackStreakAt = string.Empty;
            internal int FallbackMoves, Searches, Waits, FallbackRevisits;
            internal int MaxFloorTurns;
            internal int MaxFloorTurnsFloor;
            internal int LateFloorDecisionsNotHeadingDown;
            internal string FirstLateExample = string.Empty;

            // F-025 AC-08 (CONTENT §13.2 9번 봉인 탐색, SPIRITDEPTHS-049): normal floors only (1–4, 6–9), streaks and segments
            // never cross a floor. (a) Search streak ≤ 5 (≤ 10 if the hero was hasted during it; none while icebound), (b) a
            // segment of sealed-search commands ≤ 52 turns from its first decision to the first decision after it (or the run
            // end; none if the hero was slowed / icebound / asleep / dazed during it; a teleport of the hero cuts it), (c) no
            // cell stepped on twice by consecutive sealed-search Moves to the same goal spot (reset on a goal change or a teleport).
            // SPIRITDEPTHS-054 (+ Orchestrator ruling, 051 review R-1): (a) is not applied to a streak holding a rule-9 Search (target
            // or sealed search) issued because the swap with a frozen (꽁꽁) ally would be rejected (IceboundAllySwapSearch); (b) is not
            // applied to a segment holding such a sealed Search (segments are sealed-only).
            internal readonly List<string> Ac08Violations = new List<string>();
            internal int SealedDecisions, SealedSegments, MaxSealedSegmentTurns, MaxNormalSearchStreak, MaxSealedSpots, MaxSealedPeriod;
            internal int SealedBossFloorDecisions;
            // QA 045 (review 045 W-2/W-3/W-4): how much the rule-9 and AC-08 checks really saw (premises of the Sim).
            internal int Rule9TargetDecisions, Rule9TieBreaks, SealedTieBreaks, SealedGoalNotFirst, RevisitCheckedMoves, SealedSegmentsChecked;
            // SPIRITDEPTHS-054: rule-9 Searches issued because the swap with a frozen ally would be rejected (AC-08 exemption):
            // sealed search ((a) and (b)) / rule 9 with a frontier or stairs target ((a) only).
            internal int IceboundAllySwapSearches, IceboundAllySwapTargetSearches;

            internal string Summary() =>
                Starter + "#" + Seed + " " + Result + " floor " + FloorReached + " t " + EndTime + " cmds " + Commands
                + " lightZero " + LightHitZero + " dimNoFruit " + DimWithoutFruit + " b1 " + Boss1Level + "/" + Boss1Allies
                + " b2 " + Boss2Level + "/" + Boss2Allies + " b2light " + Boss2Light + " waits " + Waits + " (max " + MaxWaitStreak
                + " " + MaxWaitStreakAt + ") search " + Searches + " (max " + MaxSearchStreak + ") fallback " + FallbackMoves
                + " (max " + MaxFallbackStreak + " " + MaxFallbackStreakAt + ") maxFloorTurns " + MaxFloorTurns + "@" + MaxFloorTurnsFloor
                + " noTime " + MaxNoTimeStreak + " revisits " + FallbackRevisits + " violations " + Violations.Count
                + " sealed " + SealedDecisions + "/" + SealedSegments + " seg (max " + MaxSealedSegmentTurns + " t, k " + MaxSealedSpots
                + ", P " + MaxSealedPeriod + ", boss-floor " + SealedBossFloorDecisions + ") normal search max " + MaxNormalSearchStreak
                + " ac08 " + Ac08Violations.Count;
        }

        /// <summary>
        /// Plays the reference bot on a new run exactly as <c>BotRunner.Run</c> does (rejected command → Wait; Travel/Rest
        /// continued step by step) and records a <see cref="Trace"/>. <paramref name="probe"/> (optional) is called at every
        /// hero decision with the session and the decision index, before the decision (it must not change the session).
        /// </summary>
        internal static Trace Play(uint seed, string starter, int maxTime = 15000, int maxCommands = 60000,
            Action<GameSession, int> probe = null, bool checkPolicy = true, Action<string> log = null) =>
            PlaySession(GameSession.NewRun(Db, seed, starter, RuleSetFactory.CreateDefault()), seed, starter, maxTime, maxCommands,
                probe, checkPolicy, log, null);

        /// <summary><see cref="Play"/> on a given session (QA 045: scenario rooms). <paramref name="decide"/> replaces the reference
        /// bot (null = <see cref="ReferenceBot"/>) — used only by the checker self-tests, which feed crafted wrong decisions through the
        /// same loop to prove the oracle and the F-025 AC-08 checker can report them.</summary>
        internal static Trace PlaySession(GameSession s, uint seed, string starter, int maxTime, int maxCommands,
            Action<GameSession, int> probe, bool checkPolicy, Action<string> log, Func<GameSession, Command> decide)
        {
            World w = s.World;
            var t = new Trace { Seed = seed, Starter = starter };
            var bot = new ReferenceBot();
            GameTime limit = GameTime.FromTurns(maxTime);
            int dim = Db.Balance.Get("lightDim");
            int lastFloor = w.Floor != null ? w.Floor.Number : 0;
            GameTime lastArrival = w.Now;
            int waitStreak = 0, searchStreak = 0, noTimeStreak = 0, fallbackStreak = 0;
            var fallbackCells = new HashSet<(int, Pos)>();
            var ac = new Ac08State();
            ObserveLight(w, t);

            while (!w.Run.Ended && w.Now < limit && t.Commands < maxCommands)
            {
                HeroTurn(w, t, dim);
                probe?.Invoke(s, t.Decisions);
                string expected = checkPolicy ? Expected(w) : null;
                GameTime before = w.Now;
                int floorBefore = w.Floor.Number;
                Pos heroBefore = w.Hero.Pos;
                bool late = w.Now - w.Floor.ArrivalTime >= GameTime.FromTurns(500);
                Command c = decide != null ? decide(s) : bot.Decide(s);
                t.Decisions++;
                string actual = checkPolicy ? Actual(w, c) : null;
                SealedPlan plan = null;
                if (checkPolicy && (actual == "R9" || actual == "Wait-no-enemy")) plan = PlanRule9(w);
                bool sealedCmd = plan != null && plan.Sealed;
                if (checkPolicy)
                {
                    Count(t.ActualRuleCounts, actual);
                    if (sealedCmd) Count(t.ActualRuleCounts, "R9seal");
                    if (plan != null && actual == "R9") NoteRule9(w, t, plan);
                    string why = Mismatch(w, c, expected, actual) ?? (plan != null && actual == "R9" ? Rule9Mismatch(w, c, plan) : null);
                    if (why != null && t.Violations.Count < 50)
                        t.Violations.Add(Where(w) + " expected " + expected + " got " + actual + " (" + c + "): " + why);
                    if (late && expected == "R7-9" && LateButExploring(w, c) && t.LateFloorDecisionsNotHeadingDown++ == 0)
                        t.FirstLateExample = Where(w) + " " + c;
                }

                log?.Invoke(Where(w) + " late " + late + " exp " + expected + " act " + actual + " " + c);
                if (checkPolicy) Ac08Decide(w, t, ac, c, sealedCmd, plan, before, floorBefore);
                int heroId = w.Hero.Id;
                StepResult r = s.Submit(c);
                t.Commands++;
                AfterStep(w, t, r, ref lastFloor, ref lastArrival);
                Ac08Observe(ac, r, heroId);
                if (!r.Accepted)
                {
                    t.Rejected++;
                    StepResult rw = s.Submit(Command.Wait());
                    t.Commands++;
                    AfterStep(w, t, rw, ref lastFloor, ref lastArrival);
                    Ac08Observe(ac, rw, heroId);
                }
                while (s.State == SessionState.AutoActive && !w.Run.Ended && w.Now < limit)
                {
                    HeroTurn(w, t, dim);
                    StepResult rc = s.Continue();
                    AfterStep(w, t, rc, ref lastFloor, ref lastArrival);
                    Ac08Observe(ac, rc, heroId);
                }
                if (checkPolicy) Ac08AfterStep(w, t, ac, c, sealedCmd, plan, heroBefore, floorBefore);

                // streaks
                // rule 9 Moves toward a frontier / the stairs (no wild in sight); sealed-search Moves are checked by AC-08 (c)
                bool fallbackMove = checkPolicy && c.Kind == CommandKind.Move && actual == "R9" && !sealedCmd;
                if (c.Kind == CommandKind.Wait) { t.Waits++; waitStreak++; } else waitStreak = 0;
                if (c.Kind == CommandKind.Search) { t.Searches++; searchStreak++; } else searchStreak = 0;
                if (fallbackMove)
                {
                    t.FallbackMoves++;
                    fallbackStreak++;
                    if (!fallbackCells.Add((floorBefore, heroBefore))) t.FallbackRevisits++; // rule 9 came back to a cell: a loop
                }
                else
                {
                    fallbackStreak = 0;
                    fallbackCells.Clear();
                }
                if (w.Now == before && !w.Run.Ended) noTimeStreak++; else noTimeStreak = 0;
                if (waitStreak > t.MaxWaitStreak) { t.MaxWaitStreak = waitStreak; t.MaxWaitStreakAt = Where(w); }
                if (searchStreak > t.MaxSearchStreak) { t.MaxSearchStreak = searchStreak; t.MaxSearchStreakAt = Where(w); }
                if (fallbackStreak > t.MaxFallbackStreak) { t.MaxFallbackStreak = fallbackStreak; t.MaxFallbackStreakAt = Where(w); }
                if (noTimeStreak > t.MaxNoTimeStreak) t.MaxNoTimeStreak = noTimeStreak;
            }

            if (checkPolicy) Ac08End(w, t, ac);
            t.Result = w.Run.Result;
            t.FloorReached = w.Run.MaxFloorReached;
            t.EndTime = w.Now;
            t.FinalFingerprint = s.Fingerprint();
            if (t.Result == RunResult.Defeat && w.Floor != null) t.DeathFloor = w.Floor.Number;
            if (w.Floor != null) TrackFloorTurns(t, w.Floor.Number, w.Now - lastArrival);
            return t;
        }

        // ---- independent §13.1 measurement ----

        private static void HeroTurn(World w, Trace t, int dim)
        {
            Creature hero = w.Hero;
            if (hero == null || hero.Hp <= 0) return;
            if (w.Light <= dim && w.Bag.Count(Fruit) + w.Bag.Count(SmallFruit) == 0) t.DimWithoutFruit = true;
        }

        private static void ObserveLight(World w, Trace t)
        {
            if (w.Light == 0) t.LightHitZero = true;
        }

        private static void AfterStep(World w, Trace t, StepResult r, ref int lastFloor, ref GameTime lastArrival)
        {
            ObserveLight(w, t);
            for (int i = 0; i < r.Events.Count; i++)
            {
                // A boss defeat while standing on the first boss floor.
                if (r.Events[i].Kind == EventKind.BossDefeated && w.Floor != null && w.Floor.Number == BossFloor1) t.Boss1Won = true;
            }
            if (w.Floor == null || w.Floor.Number == lastFloor) return;
            // A new floor: the world after the step is the arrival state.
            GameTime arrival = w.Floor.ArrivalTime;
            if (lastFloor != BossFloor1 && lastFloor != BossFloor2) t.FloorDurations.Add(arrival - lastArrival);
            TrackFloorTurns(t, lastFloor, arrival - lastArrival);
            lastFloor = w.Floor.Number;
            lastArrival = arrival;
            if (lastFloor == BossFloor1)
            {
                t.ReachedBoss1 = true;
                t.Boss1Level = w.Hero.Level;
                t.Boss1Allies = w.Allies.Count;
            }
            else if (lastFloor == BossFloor2)
            {
                t.Boss2Level = w.Hero.Level;
                t.Boss2Allies = w.Allies.Count;
                t.Boss2Light = w.Light;
            }
        }

        private static void TrackFloorTurns(Trace t, int floor, GameTime span)
        {
            int turns = span.Quarters / GameTime.QuartersPerTurn;
            if (turns > t.MaxFloorTurns)
            {
                t.MaxFloorTurns = turns;
                t.MaxFloorTurnsFloor = floor;
            }
        }

        // ---- independent §13.2 oracle ----

        internal static int HpPct(Creature c) => c.MaxHp <= 0 ? 0 : c.Hp * 100 / c.MaxHp;

        internal static List<Creature> VisibleWilds(World w)
        {
            var list = new List<Creature>();
            if (w.Floor == null) return list;
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && c.Hp > 0 && w.IsPartyVisible(c.Pos)) list.Add(c);
            }
            return list;
        }

        private static int Slot(World w, string itemId)
        {
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] != null && w.Bag[i].ItemId == itemId) return i;
            }
            return -1;
        }

        private static bool Has(World w, string itemId) => w.Bag.Count(itemId) > 0;

        private static int FirstUnidentifiedSlot(World w)
        {
            for (int i = 0; i < Bag.Slots; i++)
            {
                ItemStack st = w.Bag[i];
                if (st == null) continue;
                ItemDef d = Db.Item(st.ItemId);
                if (d.Unidentified && !w.Identify.IsIdentified(d.Id) && (d.Category == ItemCategory.Dew || d.Category == ItemCategory.Charm)) return i;
            }
            return -1;
        }

        private static int KnotRank(string id)
        {
            int i = Array.IndexOf(KnotOrder, id);
            return i < 0 ? int.MaxValue : i;
        }

        private static bool BetterKnotInBag(World w)
        {
            int worn = w.Hero.KnotId == null ? int.MaxValue : KnotRank(w.Hero.KnotId);
            for (int i = 0; i < KnotOrder.Length; i++)
            {
                if (Has(w, KnotOrder[i]) && i < worn) return true;
            }
            return false;
        }

        private static bool RibbonCase(World w)
        {
            if (!Has(w, Ribbon) || w.Allies.Count >= 2) return false;
            List<Creature> wilds = VisibleWilds(w);
            for (int i = 0; i < wilds.Count; i++)
            {
                Creature c = wilds[i];
                if (Pos.Chebyshev(w.Hero.Pos, c.Pos) == 1 && RecruitRules.IsRecruitable(c) && HpPct(c) <= 40) return true;
            }
            return false;
        }

        /// <summary>The first §13.2 rule whose condition holds (before command validity), as a label.</summary>
        internal static string Expected(World w)
        {
            if (w.Pending.Item != null && w.Pending.Item.Candidates.Count > 0) return "R0";
            if (w.Pending.CurrentLearn != null) return "R1";
            if (w.Allies.Count > 0 && w.Party.Mode != PartyMode.Fight) return "MODE";
            Creature hero = w.Hero;
            int hp = HpPct(hero);
            bool enemy = VisibleWilds(w).Count > 0;
            if (hp <= 35 && w.Identify.IsIdentified(HealDew) && Has(w, HealDew)) return "R2heal";
            bool restAllowed = RestAllowed(w);
            if (hp <= 35 && !enemy && restAllowed) return "REST";
            if (w.Light <= Db.Balance.Get("lightDim") && (Has(w, SmallFruit) || Has(w, Fruit))) return "R3";
            if (w.Identify.IsIdentified(SturdyDew) && Has(w, SturdyDew)) return "R4";
            if (w.Identify.IsIdentified(TemperCharm) && Has(w, TemperCharm)) return "R4";
            if (BetterKnotInBag(w)) return "KNOT";
            if (enemy) return RibbonCase(w) ? "R5ribbon" : "R5";
            if (hp > 60 && FirstUnidentifiedSlot(w) >= 0) return "R6use";
            if (hp < 70 && restAllowed) return "REST";
            return "R7-9";
        }

        /// <summary>§13.2 "희미할 때 쉬지 않음" (SPIRITDEPTHS-043): a rest (or its spring Travel) is expected unless the light is
        /// ≤ lightDim, the bag holds neither fruit, and no remembered unused spring of this floor accepts a Travel ("쉬기 대신 샘"
        /// comes first).</summary>
        internal static bool RestAllowed(World w)
        {
            if (w.Light > Db.Balance.Get("lightDim") || Has(w, SmallFruit) || Has(w, Fruit)) return true;
            if (w.Floor == null) return false;
            TileGrid g = w.Floor.Grid;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (g[p] != Tile.Spring || !w.IsRemembered(p)) continue;
                    if (w.Rules.CommandHandlers.TryGetValue(CommandKind.Travel, out ICommandHandler h)
                        && h.Validate(w, Command.Travel(p)) == RejectReason.None) return true;
                }
            }
            return false;
        }

        /// <summary>The §13.2 rule a command belongs to, as a label.</summary>
        internal static string Actual(World w, Command c)
        {
            bool enemy = VisibleWilds(w).Count > 0;
            switch (c.Kind)
            {
                case CommandKind.ChooseItemTarget: return "R0";
                case CommandKind.LearnChoice: return "R1";
                case CommandKind.SetPartyMode: return "MODE";
                case CommandKind.Equip: return "KNOT";
                case CommandKind.Rest: return "REST";
                case CommandKind.UseItem:
                {
                    ItemStack st = w.Bag[c.BagSlot];
                    if (st == null) return "UseItem(empty)";
                    ItemDef d = Db.Item(st.ItemId);
                    if (d.Id == HealDew && w.Identify.IsIdentified(d.Id)) return "R2heal";
                    if (d.Id == SmallFruit || d.Id == Fruit) return "R3";
                    if ((d.Id == SturdyDew || d.Id == TemperCharm) && w.Identify.IsIdentified(d.Id)) return "R4";
                    if (d.Id == Ribbon) return "R5ribbon";
                    if (d.Unidentified && !w.Identify.IsIdentified(d.Id)) return "R6use";
                    return "UseItem(" + d.Id + ")";
                }
                case CommandKind.Travel:
                    if (c.Cell.HasValue && w.Floor.Grid[c.Cell.Value] == Tile.Spring) return "REST";
                    return enemy ? "Travel-with-enemy" : "R7-9";
                case CommandKind.PickUp:
                case CommandKind.Descend:
                    return enemy ? c.Kind + "-with-enemy" : "R7-9";
                case CommandKind.Move:
                case CommandKind.UseMove:
                case CommandKind.Wait:
                    if (enemy) return "R5";
                    return c.Kind == CommandKind.Move ? "R9" : c.Kind == CommandKind.Wait ? "Wait-no-enemy" : "UseMove-no-enemy";
                case CommandKind.Search:
                    return enemy ? "Search-with-enemy" : "R9";
                default:
                    return c.Kind.ToString();
            }
        }

        private static readonly string[] Order = { "R0", "R1", "MODE", "R2heal", "REST", "R3", "R4", "KNOT", "R5ribbon", "R5", "R6use", "R7-9", "R9" };

        /// <summary>Null when the command fits the expected rule; else why not. A later rule than expected is allowed only when
        /// the expected rule's command would be rejected (the bot skips invalid commands) — reported so QA can look.</summary>
        internal static string Mismatch(World w, Command c, string expected, string actual)
        {
            if (expected == actual)
            {
                return Detail(w, c, expected);
            }
            if (expected == "R7-9" && actual == "R9") return null; // rule 9 = nothing in 7–8 reachable (checked by streaks)
            if (expected == "R5ribbon" && actual == "R5") return "ribbon case but no ribbon used";
            int ei = Array.IndexOf(Order, expected), ai = Array.IndexOf(Order, actual);
            if (ei >= 0 && ai > ei) return "a later rule fired (expected rule's command invalid?)";
            return "rule order";
        }

        private static string Detail(World w, Command c, string rule)
        {
            switch (rule)
            {
                case "R0":
                    return w.Pending.Item.Candidates[0].Equals(c.Choice) ? null : "not the first candidate";
                case "R1":
                {
                    LearnRequest lr = w.Pending.CurrentLearn;
                    Creature m = w.Get(lr.MemberId);
                    int worstSlot = 0, worst = int.MaxValue;
                    for (int i = 0; i < m.MoveSlots.Count; i++)
                    {
                        int sc = m.MoveSlots[i] == null ? -1 : BotScore(m, m.MoveSlots[i]);
                        if (sc < worst) { worst = sc; worstSlot = i + 1; }
                    }
                    int want = BotScore(m, lr.MoveId) > worst ? worstSlot : Command.LearnSkip;
                    return c.CreatureId == m.Id && c.Slot == want ? null : "learn slot " + c.Slot + " expected " + want;
                }
                case "R3":
                    if (Has(w, SmallFruit) && w.Bag[c.BagSlot].ItemId != SmallFruit) return "glow fruit before small glow fruit";
                    return null;
                case "R6use":
                    return c.BagSlot == FirstUnidentifiedSlot(w) ? null : "not the first unidentified slot";
                case "KNOT":
                {
                    string id = w.Bag[c.BagSlot].ItemId;
                    for (int i = 0; i < KnotOrder.Length; i++)
                    {
                        if (Has(w, KnotOrder[i])) return KnotOrder[i] == id ? null : "not the most preferred knot (" + id + ")";
                    }
                    return "no knot";
                }
                case "R5":
                {
                    // The acted-on wild is the nearest visible one (distance → hp% → id): a bump into it, a move whose targets
                    // include it, or a step that does not take the hero farther from it.
                    Creature hero = w.Hero;
                    List<Creature> order = VisibleWilds(w);
                    order.Sort((a, b) =>
                    {
                        int k = Pos.Chebyshev(hero.Pos, a.Pos).CompareTo(Pos.Chebyshev(hero.Pos, b.Pos));
                        if (k != 0) return k;
                        k = HpPct(a).CompareTo(HpPct(b));
                        return k != 0 ? k : a.Id.CompareTo(b.Id);
                    });
                    Creature near = order[0];
                    if (c.Kind == CommandKind.Move)
                    {
                        Pos to = hero.Pos.Step(c.Dir);
                        Creature there = w.CreatureAt(to);
                        if (there != null && there.Side == Side.Wild) return there == near ? null : "bumped #" + there.Id + " not the nearest #" + near.Id;
                        int[] dist = KnownWalk(w, near.Pos);
                        TileGrid g = w.Floor.Grid;
                        int before = dist[g.Index(hero.Pos)], after = dist[g.Index(to)];
                        return after < before ? null : "step does not shorten the known walking distance to the nearest wild (" + before + " → " + after + ")";
                    }
                    if (c.Kind == CommandKind.UseMove)
                    {
                        MoveDef m = Db.Move(hero.MoveSlots[c.Slot - 1]);
                        IReadOnlyList<Creature> hit = MoveUse.Targets(w, hero, m, c.Cell);
                        for (int i = 0; i < hit.Count; i++)
                        {
                            if (hit[i] == near) return null;
                        }
                        if (m.Shape == MoveShape.Self || m.Shape == MoveShape.Ally) return null; // R-018 may pick a self/ally move
                        return "move " + m.Id + " at " + c.Cell + " does not hit the nearest wild #" + near.Id;
                    }
                    return null;
                }
                default:
                    return null;
            }
        }

        /// <summary>Walking distance (8 directions) to <paramref name="goal"/> over known passable cells that Travel may use (no
        /// revealed trap, no unused spring other than the goal, no visible wild other than the goal — §13.2 "Travel 거리"; allies
        /// and unseen creatures ignored). Unreachable = int.MaxValue. SPIRITDEPTHS-045: the visible-wild rule was missing; with
        /// the 043 data a visible wild in the only short corridor made the bot's (correct) detour look like a step away
        /// (puddlit#208, floor 7, t 996).</summary>
        internal static int[] KnownWalk(World w, Pos goal)
        {
            TileGrid g = w.Floor.Grid;
            var d = new int[g.Width * g.Height];
            for (int i = 0; i < d.Length; i++) d[i] = int.MaxValue;
            var q = new Queue<Pos>();
            d[g.Index(goal)] = 0;
            q.Enqueue(goal);
            while (q.Count > 0)
            {
                Pos p = q.Dequeue();
                for (int k = 0; k < Dirs.All.Count; k++)
                {
                    Pos n = p.Step(Dirs.All[k]);
                    if (!g.InBounds(n) || d[g.Index(n)] != int.MaxValue) continue;
                    Tile t = g[n];
                    if (!Tiles.Passable(t) || t == Tile.Spring) continue;
                    if (!w.IsPartyVisible(n) && !w.IsRemembered(n)) continue;
                    TrapState tr = w.Floor.TrapAt(n);
                    if (tr != null && !tr.Hidden) continue;
                    Creature there = w.CreatureAt(n);
                    if (there != null && there.Side == Side.Wild && w.IsPartyVisible(n)) continue;
                    d[g.Index(n)] = d[g.Index(p)] + 1;
                    q.Enqueue(n);
                }
            }
            return d;
        }

        /// <summary>§13.2 rule 1 "봇 점수" × 100 as the spec writes it: power × 100 × S / 100 (S 125 same element, else 100);
        /// status (no power), self and ally moves 8.</summary>
        internal static int BotScore(Creature learner, string moveId)
        {
            MoveDef m = Db.Move(moveId);
            if (m.Power <= 0 || m.Shape == MoveShape.Self || m.Shape == MoveShape.Ally) return 800;
            return m.Power * (m.ElementId == learner.ElementId ? 125 : 100);
        }

        /// <summary>§13.2 rule 8 after 500 turns: a Travel that is neither to the stairs nor to a visible item pile (rule 7) while
        /// the remembered stairs are a valid Travel target (or the hero stands on them and Descend is valid).</summary>
        internal static bool LateButExploring(World w, Command c)
        {
            FloorState f = w.Floor;
            if (!f.StairsDown.HasValue) return false;
            Pos stairs = f.StairsDown.Value;
            if (c.Kind == CommandKind.Descend) return false;
            if (c.Kind == CommandKind.Travel && c.Cell == stairs) return false;
            if (c.Kind == CommandKind.PickUp) return false;
            if (c.Kind == CommandKind.Travel && c.Cell.HasValue)
            {
                ItemPile pile = f.PileAt(c.Cell.Value);
                if (pile != null && pile.Top != null && w.IsPartyVisible(c.Cell.Value)) return false;
            }
            if (c.Kind != CommandKind.Travel && c.Kind != CommandKind.Move && c.Kind != CommandKind.Search) return false;
            Command down = w.Hero.Pos == stairs ? Command.Descend() : w.IsRemembered(stairs) ? Command.Travel(stairs) : null;
            return down != null && ValidNow(w, down);
        }

        // ---- §13.2 9번 봉인 탐색 (SPIRITDEPTHS-049) — QA's own reading, and the F-025 AC-08 bounds ----

        /// <summary>Rule 9 as QA reads it at one decision: whether rule 9 has a target (frontier / stairs by the rule-9 walk) or
        /// is sealed, and for a sealed area its A, B, spots, D, P and goal spot. QA 045 (review 045 W-2): with a target,
        /// <see cref="Goal"/> is that target (the rule-9-walk-nearest frontier cell, (y, x) ties, else the stairs) and
        /// <see cref="DistToGoal"/> its rule-9 walk field, so the non-sealed rule-9 Move is checked too.</summary>
        internal sealed class SealedPlan
        {
            internal bool Sealed;
            internal bool HasTarget, TargetIsStairs;
            internal int AreaCells, WallCells, D, P;
            internal readonly List<Pos> Spots = new List<Pos>();
            internal Pos Goal;
            internal int[] DistToGoal; // rule-9 walk from the goal (inside A for a sealed area)
        }

        /// <summary>GAME_RULES 좌표·방향: 방향 고정 순서 = 북, 북동, 동, 남동, 남, 남서, 서, 북서 — written out, not read from Core.</summary>
        private static readonly Dir[] FixedDirOrder = { Dir.N, Dir.NE, Dir.E, Dir.SE, Dir.S, Dir.SW, Dir.W, Dir.NW };

        /// <summary>§13.2 "9번 걸음 거리" from <paramref name="from"/>: passable terrain, remembered or visible, no visible wild
        /// (revealed traps, unused springs, allies and unseen creatures do not block). Unreachable = int.MaxValue.</summary>
        internal static int[] RuleNineWalk(World w, Pos from, Func<Pos, bool> extra = null)
        {
            TileGrid g = w.Floor.Grid;
            var d = new int[g.Width * g.Height];
            for (int i = 0; i < d.Length; i++) d[i] = int.MaxValue;
            var q = new Queue<Pos>();
            d[g.Index(from)] = 0;
            q.Enqueue(from);
            while (q.Count > 0)
            {
                Pos p = q.Dequeue();
                for (int k = 0; k < Dirs.All.Count; k++)
                {
                    Pos n = p.Step(Dirs.All[k]);
                    if (!g.InBounds(n) || d[g.Index(n)] != int.MaxValue) continue;
                    if (!Tiles.Passable(g[n])) continue;
                    bool vis = w.IsPartyVisible(n);
                    if (!vis && !w.IsRemembered(n)) continue;
                    Creature there = w.CreatureAt(n);
                    if (there != null && there.Side == Side.Wild && vis) continue;
                    if (extra != null && !extra(n)) continue;
                    d[g.Index(n)] = d[g.Index(p)] + 1;
                    q.Enqueue(n);
                }
            }
            return d;
        }

        /// <summary>§13.2 9번: target = the rule-9-walk-nearest frontier cell (remembered, next to an unremembered cell), else the
        /// remembered down stairs reached by the rule-9 walk. No target → sealed: the 봉인 탐색 steps 1–5 computed here.</summary>
        internal static SealedPlan PlanRule9(World w)
        {
            var plan = new SealedPlan();
            if (w.Floor == null || w.Hero == null) return plan;
            TileGrid g = w.Floor.Grid;
            Pos hero = w.Hero.Pos;
            int[] walk = RuleNineWalk(w, hero);
            var inA = new bool[walk.Length];
            var area = new List<Pos>();
            Pos? target = null;
            int nearest = int.MaxValue;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    int d = walk[g.Index(p)];
                    if (d == int.MaxValue) continue;
                    inA[g.Index(p)] = true;
                    area.Add(p);
                    // (y, x) scan + strict "<": the first frontier cell among the walk-nearest ones (§13.2 9번 "동률 (y, x)")
                    if (d > 0 && d < nearest && w.IsRemembered(p) && NextToUnremembered(w, g, p))
                    {
                        target = p;
                        nearest = d;
                    }
                }
            }
            Pos? stairs = w.Floor.StairsDown;
            if (!target.HasValue && stairs.HasValue && stairs.Value != hero && w.IsRemembered(stairs.Value) && walk[g.Index(stairs.Value)] != int.MaxValue)
            {
                target = stairs.Value;
                plan.TargetIsStairs = true;
            }
            if (target.HasValue)
            {
                plan.HasTarget = true;
                plan.Goal = target.Value;
                plan.DistToGoal = RuleNineWalk(w, target.Value);
                return plan;
            }
            plan.Sealed = true;
            plan.AreaCells = area.Count;
            // B: outside A, 8-neighbour of A, remembered or visible, looks like a wall (wall or hidden secret door).
            var walls = new List<Pos>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (inA[g.Index(p)]) continue;
                    Tile tile = g[p];
                    if (tile != Tile.Wall && tile != Tile.SecretDoor) continue;
                    if (!w.IsRemembered(p) && !w.IsPartyVisible(p)) continue;
                    bool touches = false;
                    for (int k = 0; k < Dirs.All.Count && !touches; k++)
                    {
                        Pos n = p.Step(Dirs.All[k]);
                        touches = g.InBounds(n) && inA[g.Index(n)];
                    }
                    if (touches) walls.Add(p);
                }
            }
            plan.WallCells = walls.Count;
            int radius = Db.Balance.Get("searchRadius");
            var done = new bool[walls.Count];
            int open = walls.Count;
            while (open > 0)
            {
                Pos pick = hero;
                int most = 0;
                foreach (Pos a in area) // (y, x) order: the first cell keeps a tie
                {
                    int n = 0;
                    for (int j = 0; j < walls.Count; j++)
                    {
                        if (!done[j] && Math.Max(Math.Abs(a.X - walls[j].X), Math.Abs(a.Y - walls[j].Y)) <= radius) n++;
                    }
                    if (n > most) { most = n; pick = a; }
                }
                if (most == 0) throw new InvalidOperationException("QA oracle: a wall cell of B no spot covers");
                plan.Spots.Add(pick);
                for (int j = 0; j < walls.Count; j++)
                {
                    if (!done[j] && Math.Max(Math.Abs(pick.X - walls[j].X), Math.Abs(pick.Y - walls[j].Y)) <= radius)
                    {
                        done[j] = true;
                        open--;
                    }
                }
            }
            plan.Spots.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            if (plan.Spots.Count == 0) return plan;
            int dMax = 0;
            foreach (Pos spot in plan.Spots)
            {
                int[] fromSpot = RuleNineWalk(w, spot, n => inA[g.Index(n)]);
                foreach (Pos a in area) dMax = Math.Max(dMax, fromSpot[g.Index(a)]);
            }
            plan.D = dMax;
            plan.P = dMax + 3;
            int tau = (w.Now - w.Floor.ArrivalTime).Quarters / GameTime.QuartersPerTurn;
            plan.Goal = plan.Spots[(tau / plan.P) % plan.Spots.Count];
            plan.DistToGoal = RuleNineWalk(w, plan.Goal, n => inA[g.Index(n)]);
            return plan;
        }

        private static bool NextToUnremembered(World w, TileGrid g, Pos p)
        {
            for (int k = 0; k < Dirs.All.Count; k++)
            {
                Pos n = p.Step(Dirs.All[k]);
                if (g.InBounds(n) && !w.IsRemembered(n)) return true;
            }
            return false;
        }

        /// <summary>The one command §13.2 9번 allows at this decision, as QA reads it (review 045 W-2/W-3). Sealed and on the goal
        /// spot (or k = 0) → <c>Search</c>. Otherwise the first step of "한 칸 다가가기" (GAME_RULES) toward the goal (the rule-9
        /// target, or the sealed goal spot) with the 9번 blocked cells: the neighbours exactly one rule-9 step closer, then the
        /// smallest d² to the goal, then the fixed direction order; that Move if it would be accepted. No first step, or the Move
        /// would be rejected → <c>Search</c>; <c>Search</c> rejected → <c>Wait</c> (봉인 탐색 6 and the 9번 text).
        /// <paramref name="candidates"/> = the number of one-step-closer neighbours (≥ 2: the tie-break decided).</summary>
        internal static Command ExpectedRule9(World w, SealedPlan plan, out int candidates)
        {
            candidates = 0;
            Creature hero = w.Hero;
            Command search = ValidNow(w, Command.Search()) ? Command.Search() : Command.Wait();
            if (plan.Sealed && (plan.Spots.Count == 0 || hero.Pos == plan.Goal)) return search;
            Dir? best = FirstStep(w, plan, out candidates);
            if (!best.HasValue) return search;
            Command move = Command.Move(best.Value);
            return ValidNow(w, move) ? move : search;
        }

        /// <summary>The "한 칸 다가가기" first step of <see cref="ExpectedRule9"/> toward <paramref name="plan"/>'s goal (null: the hero
        /// is on the goal, cannot reach it, or has no one-step-closer neighbour), before the "would it be accepted" check.</summary>
        private static Dir? FirstStep(World w, SealedPlan plan, out int candidates)
        {
            candidates = 0;
            Creature hero = w.Hero;
            TileGrid g = w.Floor.Grid;
            int here = plan.DistToGoal[g.Index(hero.Pos)];
            if (here == int.MaxValue || here == 0) return null;
            Dir? best = null;
            int bestD2 = int.MaxValue;
            foreach (Dir dir in FixedDirOrder)
            {
                Pos n = hero.Pos.Step(dir);
                // a finite field value = a rule-9 walkable cell (the field only spreads over those)
                if (!g.InBounds(n) || plan.DistToGoal[g.Index(n)] != here - 1) continue;
                candidates++;
                int dx = n.X - plan.Goal.X, dy = n.Y - plan.Goal.Y;
                int d2 = dx * dx + dy * dy;
                if (d2 < bestD2) // strict: the earlier direction keeps a tie
                {
                    bestD2 = d2;
                    best = dir;
                }
            }
            return best;
        }

        /// <summary>
        /// SPIRITDEPTHS-054 (F-025 AC-08 (a)(b), CONTENT §13.2 9번 6 / 수치 한계) with the Orchestrator ruling on the 051 review R-1
        /// (AC-08 (a) "9번이"): a rule-9 decision — toward a frontier / stairs target or in sealed search — where rule 9 issued
        /// <c>Search</c> instead of <c>Move</c> because the swap with a frozen (꽁꽁) ally would be rejected, and nothing wider. All
        /// of: the decision is <c>Search</c> and rule 9 issued it (no wild in sight — <see cref="Actual"/> "R9"); the plan has a
        /// target, or is sealed with k ≥ 1 and the hero not on the goal spot (there Search is the goal action, not a blocked Move);
        /// the "한 칸 다가가기" first step exists; the cell it enters holds an ally (not a wild, not the hero) that is icebound; the
        /// hero itself is not icebound (then R-003 rejects the Move because of the hero — the hero's own exemption); and that Move
        /// would really be rejected now. A Search with a wild in sight, on the goal spot, with k = 0, with no first step, toward an
        /// empty cell, toward a non-frozen ally or a wild, or by an icebound hero is not this case. (b) uses only the sealed ones.
        /// </summary>
        internal static bool IceboundAllySwapSearch(World w, SealedPlan plan, Command c)
        {
            if (plan == null || c.Kind != CommandKind.Search) return false;
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null || plan.DistToGoal == null) return false;
            if (plan.Sealed ? plan.Spots.Count == 0 || hero.Pos == plan.Goal : !plan.HasTarget) return false;
            if (VisibleWilds(w).Count > 0) return false; // a Search with a wild in sight is not rule 9's
            Dir? step = FirstStep(w, plan, out _);
            if (!step.HasValue) return false;
            Creature there = w.CreatureAt(hero.Pos.Step(step.Value));
            if (there == null || there == hero || there.Side != Side.Ally || !there.HasStatus("icebound")) return false;
            if (hero.HasStatus("icebound")) return false;
            return !ValidNow(w, Command.Move(step.Value));
        }

        /// <summary>Null when <paramref name="c"/> is exactly <see cref="ExpectedRule9"/> (kind and direction); else why not.</summary>
        internal static string Rule9Mismatch(World w, Command c, SealedPlan plan)
        {
            Command want = ExpectedRule9(w, plan, out int candidates);
            if (c.Kind == want.Kind && (c.Kind != CommandKind.Move || c.Dir == want.Dir)) return null;
            string what = plan.Sealed
                ? "sealed search toward the goal spot " + plan.Goal + " (k " + plan.Spots.Count + ", P " + plan.P + ")"
                : "rule 9 toward the " + (plan.TargetIsStairs ? "stairs " : "frontier ") + plan.Goal;
            return what + ": expected " + want + " got " + c + " (" + candidates + " one-step-closer neighbours)";
        }

        /// <summary>The sealed-search reading of <see cref="Rule9Mismatch"/> (kept for the oracle tests).</summary>
        internal static string SealedMismatch(World w, Command c, SealedPlan plan) => Rule9Mismatch(w, c, plan);

        private static void NoteRule9(World w, Trace t, SealedPlan plan)
        {
            ExpectedRule9(w, plan, out int candidates);
            if (plan.HasTarget) t.Rule9TargetDecisions++;
            if (candidates >= 2)
            {
                if (plan.Sealed) t.SealedTieBreaks++;
                else t.Rule9TieBreaks++;
            }
            if (plan.Sealed && plan.Spots.Count > 0 && plan.Goal != plan.Spots[0]) t.SealedGoalNotFirst++;
        }

        /// <summary>F-025 AC-08 (b) / CONTENT §13.2 9번 수치 한계: (k + 1) × P + 2 with k ≤ 4, P ≤ 10.</summary>
        internal const int SealedSegmentLimitTurns = 52;

        private static readonly string[] SegmentExemptStatuses = { "slowed", "icebound", "asleep", "dazed" };

        /// <summary>Running F-025 AC-08 state of one run.</summary>
        internal sealed class Ac08State
        {
            // (a)
            internal int SearchStreak, SearchFloor;
            internal GameTime SearchStart;
            internal bool SearchHasted, SearchIcebound, SearchAllySwap;
            // (b)
            internal bool SegOpen, SegExempt;
            internal int SegFloor;
            internal GameTime SegStart;
            // (c)
            internal Pos? RevisitGoal;
            internal readonly HashSet<Pos> RevisitCells = new HashSet<Pos>();
            // step observations
            internal bool StepTeleport;
            internal readonly HashSet<string> StepStatuses = new HashSet<string>();
        }

        private static bool NormalFloor(int floor) => floor != BossFloor1 && floor != BossFloor2;

        private static void NoteHeroStatuses(World w, HashSet<string> into)
        {
            if (w.Hero == null) return;
            for (int i = 0; i < w.Hero.Statuses.Count; i++) into.Add(w.Hero.Statuses[i].StatusId);
        }

        /// <summary>Statuses applied to the hero and hero teleports during a step (and its auto-continues).</summary>
        internal static void Ac08Observe(Ac08State ac, StepResult r, int heroId)
        {
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is StatusAppliedEvent sa && sa.Id == heroId) ac.StepStatuses.Add(sa.StatusId);
                if (r.Events[i] is CreatureMovedEvent m && m.Id == heroId && m.How == MoveKind.Teleport) ac.StepTeleport = true;
            }
        }

        private static void CloseSearchStreak(Trace t, Ac08State ac, string where)
        {
            if (ac.SearchStreak > t.MaxNormalSearchStreak) t.MaxNormalSearchStreak = ac.SearchStreak;
            int bound = ac.SearchHasted ? 10 : 5;
            if (!ac.SearchIcebound && !ac.SearchAllySwap && ac.SearchStreak > bound)
                t.Ac08Violations.Add("(a) " + ac.SearchStreak + " Searches in a row from t " + ac.SearchStart + " on floor " + ac.SearchFloor
                                     + " > " + bound + " — " + where);
            ac.SearchStreak = 0;
            ac.SearchHasted = ac.SearchIcebound = ac.SearchAllySwap = false;
        }

        private static void CloseSegment(Trace t, Ac08State ac, GameTime end, string where)
        {
            GameTime span = end - ac.SegStart;
            int turns = span.Quarters / GameTime.QuartersPerTurn;
            if (turns > t.MaxSealedSegmentTurns) t.MaxSealedSegmentTurns = turns;
            if (!ac.SegExempt) t.SealedSegmentsChecked++;
            if (!ac.SegExempt && span > GameTime.FromTurns(SealedSegmentLimitTurns))
                t.Ac08Violations.Add("(b) sealed-search segment " + ac.SegStart + " → " + end + " on floor " + ac.SegFloor + " > 52 turns — " + where);
            ac.SegOpen = false;
            ac.SegExempt = false;
        }

        /// <summary>Before the step of decision <paramref name="c"/> (made at <paramref name="now"/> on <paramref name="floor"/>).</summary>
        internal static void Ac08Decide(World w, Trace t, Ac08State ac, Command c, bool sealedCmd, SealedPlan plan, GameTime now, int floor)
        {
            bool normal = NormalFloor(floor);
            if (sealedCmd)
            {
                t.SealedDecisions++;
                if (!normal) t.SealedBossFloorDecisions++;
                t.MaxSealedSpots = Math.Max(t.MaxSealedSpots, plan.Spots.Count);
                t.MaxSealedPeriod = Math.Max(t.MaxSealedPeriod, plan.P);
            }
            var now0 = new HashSet<string>();
            NoteHeroStatuses(w, now0);
            // SPIRITDEPTHS-054 (+ ruling on 051 R-1): a rule-9 Search issued because the swap with a frozen ally would be rejected
            // exempts the (a) streak it is in; a sealed one also exempts the (b) segment it is in (normal floors; boss floors are not
            // checked at all). The plan is non-null only for rule-9 / Wait-no-enemy decisions.
            bool allySwap = normal && IceboundAllySwapSearch(w, plan, c);
            if (allySwap)
            {
                if (sealedCmd) t.IceboundAllySwapSearches++;
                else t.IceboundAllySwapTargetSearches++;
            }
            // (a) Search streaks, normal floors only, not across floors.
            if (ac.SearchStreak > 0 && (c.Kind != CommandKind.Search || floor != ac.SearchFloor || !normal)) CloseSearchStreak(t, ac, Where(w));
            if (c.Kind == CommandKind.Search && normal)
            {
                if (ac.SearchStreak == 0)
                {
                    ac.SearchFloor = floor;
                    ac.SearchStart = now;
                }
                ac.SearchStreak++;
                ac.SearchHasted |= now0.Contains("hasted");
                ac.SearchIcebound |= now0.Contains("icebound");
                ac.SearchAllySwap |= allySwap;
            }
            // (b) segments: the first decision after a segment ends it.
            if (ac.SegOpen && (!sealedCmd || floor != ac.SegFloor || !normal)) CloseSegment(t, ac, now, Where(w));
            if (sealedCmd && normal && !ac.SegOpen)
            {
                ac.SegOpen = true;
                ac.SegFloor = floor;
                ac.SegStart = now;
                ac.SegExempt = false;
                t.SealedSegments++;
            }
            if (ac.SegOpen)
            {
                foreach (string st in SegmentExemptStatuses) ac.SegExempt |= now0.Contains(st);
                ac.SegExempt |= allySwap && sealedCmd;
            }
            // (c) the revisit check runs over consecutive sealed Moves to one goal spot.
            if (!sealedCmd || !normal || (c.Kind == CommandKind.Move && ac.RevisitGoal != plan.Goal))
            {
                ac.RevisitGoal = null;
                ac.RevisitCells.Clear();
            }
            if (sealedCmd && normal && c.Kind == CommandKind.Move && ac.RevisitGoal == null)
            {
                ac.RevisitGoal = plan.Goal;
                ac.RevisitCells.Add(w.Hero.Pos);
            }
            ac.StepTeleport = false;
            ac.StepStatuses.Clear();
        }

        /// <summary>After the step of decision <paramref name="c"/> and its auto-continues.</summary>
        internal static void Ac08AfterStep(World w, Trace t, Ac08State ac, Command c, bool sealedCmd, SealedPlan plan, Pos heroBefore, int floor)
        {
            NoteHeroStatuses(w, ac.StepStatuses);
            if (ac.SearchStreak > 0)
            {
                ac.SearchHasted |= ac.StepStatuses.Contains("hasted");
                ac.SearchIcebound |= ac.StepStatuses.Contains("icebound");
            }
            if (ac.SegOpen)
            {
                foreach (string st in SegmentExemptStatuses) ac.SegExempt |= ac.StepStatuses.Contains(st);
            }
            bool sameFloor = w.Floor != null && w.Floor.Number == floor;
            if (ac.StepTeleport && sameFloor)
            {
                // A teleport of the hero cuts the segment and restarts the revisit check (AC-08 (b)(c)).
                if (ac.SegOpen) CloseSegment(t, ac, w.Now, Where(w) + " (cut by a teleport)");
                ac.RevisitGoal = null;
                ac.RevisitCells.Clear();
                return;
            }
            if (sealedCmd && c.Kind == CommandKind.Move && ac.RevisitGoal.HasValue && sameFloor && w.Hero != null && w.Hero.Pos != heroBefore)
            {
                t.RevisitCheckedMoves++;
                if (!ac.RevisitCells.Add(w.Hero.Pos))
                    t.Ac08Violations.Add("(c) a sealed-search Move toward " + ac.RevisitGoal + " stepped on " + w.Hero.Pos + " again — " + Where(w));
            }
        }

        internal static void Ac08End(World w, Trace t, Ac08State ac)
        {
            if (ac.SearchStreak > 0) CloseSearchStreak(t, ac, "run end");
            if (ac.SegOpen) CloseSegment(t, ac, w.Now, "run end");
        }

        internal static bool ValidNow(World w, Command c) =>
            w.Rules.CommandHandlers.TryGetValue(c.Kind, out ICommandHandler h) && h.Validate(w, c) == RejectReason.None;

        private static string Where(World w) =>
            "f" + (w.Floor != null ? w.Floor.Number : 0) + " t" + w.Now + " hero " + (w.Hero != null ? w.Hero.Pos.ToString() : "-")
            + " hp% " + (w.Hero != null ? HpPct(w.Hero) : 0) + " light " + w.Light + " wilds " + VisibleWilds(w).Count;

        private static void Count(Dictionary<string, int> d, string k)
        {
            d.TryGetValue(k, out int n);
            d[k] = n + 1;
        }

        // ---- party-view signatures (R-004 / R-023 leak fuzz) ----

        /// <summary>The parts of the party view that QA compares, each as one string.</summary>
        internal sealed class View
        {
            internal string Inspect, Moves, Throw, Ribbon, ThrowPaths, Guides, Vision;
            internal int Unidentified, HiddenTrapsInView;
            internal readonly List<string> ItemProblems = new List<string>();
        }

        private static string Cand(TargetList t)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < t.Ordered.Count; i++)
            {
                TargetCandidate c = t.Ordered[i];
                sb.Append('#').Append(c.CreatureId).Append(c.Cell).Append('d').Append(c.Distance).Append('h').Append(c.HpPct).Append(' ');
            }
            return sb.Append("fb ").Append(t.Fallback).Append(" area ").Append(t.AreaOnly).ToString();
        }

        private static void Describe(StringBuilder sb, CreatureInfo c)
        {
            sb.Append(" C#").Append(c.Id).Append(c.SpeciesId).Append('/').Append(c.Name).Append('/').Append(c.ElementId).Append(" L").Append(c.Level)
                .Append(' ').Append(c.Hp).Append('/').Append(c.MaxHp).Append(c.IsBoss ? " boss" : "").Append(" dl").Append(c.DisplayLevel)
                .Append(" ai ").Append(c.Ai).Append(" knot ").Append(c.KnotId).Append(" rc ").Append(c.RecruitChance).Append(c.CanRecruit).Append(" ev ").Append(c.EvolveLevel);
            for (int i = 0; i < c.Statuses.Count; i++) sb.Append(" s:").Append(c.Statuses[i].StatusId).Append(c.Statuses[i].Remaining);
            for (int i = 0; i < c.Moves.Count; i++) sb.Append(" m:").Append(c.Moves[i].MoveId).Append(c.Moves[i].Ready).Append(c.Moves[i].CooldownTurnsLeft);
            for (int i = 0; i < c.HeroMoveMatchups.Count; i++) sb.Append(" x:").Append(c.HeroMoveMatchups[i]);
        }

        /// <summary>
        /// Everything Query/Guides tell the player about <paramref name="w"/>: Inspect of every cell, the move/throw/ribbon
        /// cursors, the throw preview toward every cell within throw range + 1, and the world-state guide conditions (with
        /// <paramref name="events"/> as the step's events). Unidentified items seen in any ItemInfo are checked on the way
        /// (R-023: no real name or description) and problems listed in <see cref="View.ItemProblems"/>.
        /// </summary>
        internal static View PartyView(World w, StepResult events)
        {
            var v = new View();
            TileGrid g = w.Floor.Grid;
            var sb = new StringBuilder();
            var vis = new StringBuilder();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    vis.Append(w.IsPartyVisible(p) ? 'v' : w.IsRemembered(p) ? 'r' : '.');
                    if (w.IsPartyVisible(p))
                    {
                        TrapState trap = w.Floor.TrapAt(p);
                        if (trap != null && trap.Hidden) v.HiddenTrapsInView++;
                    }
                    CellInfo ci = InfoQuery.Inspect(w, p);
                    sb.Append(p).Append(ci.Visibility).Append(ci.Tile).Append(ci.TerrainName).Append('|').Append(ci.TerrainEffect);
                    if (ci.Creature != null) Describe(sb, ci.Creature);
                    for (int i = 0; i < ci.Items.Count; i++)
                    {
                        ItemInfo it = ci.Items[i];
                        sb.Append(" i:").Append(it.DisplayName).Append('|').Append(it.Description).Append('|').Append(it.Count).Append(it.Identified);
                        if (CheckItem(w, it, p, v.ItemProblems)) v.Unidentified++;
                    }
                    if (ci.Trap != null) sb.Append(" trap ").Append(ci.Trap.TrapId).Append(ci.Trap.Name);
                    sb.Append('\n');
                }
            }
            v.Inspect = sb.ToString();
            v.Vision = vis.ToString();
            Creature hero = w.Hero;
            var moves = new StringBuilder();
            for (int slot = 1; slot <= hero.MoveSlots.Count; slot++) moves.Append(slot).Append(": ").Append(Cand(Targeting.ForMove(w, slot))).Append('\n');
            v.Moves = moves.ToString();
            v.Throw = Cand(Targeting.ForThrow(w));
            v.Ribbon = Cand(Targeting.ForRibbon(w));
            var paths = new StringBuilder();
            int range = Db.Balance.Get("throwRange") + 1;
            for (int dy = -range; dy <= range; dy++)
            {
                for (int dx = -range; dx <= range; dx++)
                {
                    var p = new Pos(hero.Pos.X + dx, hero.Pos.Y + dy);
                    IReadOnlyList<Pos> path = Targeting.ThrowPath(w, p, out Pos landing);
                    paths.Append(p).Append("->");
                    for (int i = 0; i < path.Count; i++) paths.Append(path[i]);
                    paths.Append(" L").Append(landing).Append('\n');
                }
            }
            v.ThrowPaths = paths.ToString();
            v.Guides = string.Join(",", GuideConditions.Evaluate(null, GameSession.FromWorld(w), events));
            return v;
        }

        /// <summary>True when <paramref name="it"/> is an unidentified kind (then checked for R-023 leaks).</summary>
        private static bool CheckItem(World w, ItemInfo it, Pos cell, List<string> problems)
        {
            if (!Db.TryGetItem(it.ItemId, out ItemDef def)) return false;
            bool hidden = def.Unidentified && !w.Identify.IsIdentified(def.Id);
            if (it.Identified == hidden) problems.Add(cell + " " + def.Id + ": Identified flag " + it.Identified);
            if (!hidden) return false;
            if (it.DisplayName.Contains(def.Name)) problems.Add(cell + " " + def.Id + ": name shows the real kind: " + it.DisplayName);
            if (it.Description != InfoQuery.UnidentifiedDescription) problems.Add(cell + " " + def.Id + ": description " + it.Description);
            if (!string.IsNullOrEmpty(def.Description) && it.Description.Contains(def.Description)) problems.Add(cell + " " + def.Id + ": real description shown");
            // No other kind's real name either (a colour name is never a kind name).
            for (int i = 0; i < Db.ItemList.Count; i++)
            {
                ItemDef o = Db.ItemList[i];
                if (o.Unidentified && it.DisplayName.Contains(o.Name)) problems.Add(cell + " " + def.Id + ": name contains kind name " + o.Name);
            }
            return true;
        }

        /// <summary>A save-codec copy of <paramref name="w"/> (no Start: nothing runs).</summary>
        internal static World Copy(World w) => Decode(SaveCodec.Encode(w), w);

        /// <summary>A world decoded from <paramref name="saved"/> = <c>SaveCodec.Encode(w)</c>, with <paramref name="w"/>'s rules
        /// (what <see cref="Copy"/> returns; lets one sample encode once and decode several copies).</summary>
        private static World Decode(string saved, World w)
        {
            LoadResult r = SaveCodec.Decode(saved, Db, w.Rules);
            if (!r.Ok) throw new InvalidOperationException("copy failed: " + r.Error + " " + r.Message);
            return r.World;
        }

        /// <summary>
        /// The <c>world</c> member of <paramref name="saved"/> = <c>SaveCodec.Encode(w)</c>, parsed once (SPIRITDEPTHS-051).
        /// <c>SaveCodec.Decode</c> of a save it wrote parses the text, checks the header and returns
        /// <c>WorldDecoder.Decode(root["world"], db, rules)</c>; the parsed tree is immutable (<see cref="JsonValue"/> has only
        /// read-only fields), so <see cref="Decode(JsonValue, World)"/> on it gives the same world as a decode of the text.
        /// </summary>
        private static JsonValue SavedWorld(string saved)
        {
            JsonValue world = JsonReader.Parse(saved)["world"]; // the header is SaveCodec.Encode's own
            if (world == null || world.Kind != JsonKind.Object) throw new InvalidOperationException("copy failed: world missing");
            return world;
        }

        /// <summary>A world decoded from a parsed save (<see cref="SavedWorld"/>), with <paramref name="w"/>'s rules.</summary>
        private static World Decode(JsonValue savedWorld, World w) => WorldDecoder.Decode(savedWorld, Db, w.Rules);

        /// <summary>Strips everything the party cannot know: unseen wilds, hidden traps, hidden secret doors (→ wall).</summary>
        internal static void StripHidden(World w)
        {
            var gone = new List<Creature>();
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && !w.IsPartyVisible(c.Pos)) gone.Add(c);
            }
            for (int i = 0; i < gone.Count; i++) w.RemoveCreature(gone[i], RemovalReason.Fainted);
            FloorState f = w.Floor;
            var traps = new List<Pos>();
            for (int i = 0; i < f.Traps.Count; i++)
            {
                if (f.Traps[i].Hidden) traps.Add(f.Traps[i].Cell);
            }
            for (int i = 0; i < traps.Count; i++) f.RemoveTrap(traps[i]);
            TileGrid g = f.Grid;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (g[p] == Tile.SecretDoor) g.SetTile(p, Tile.Wall);
                }
            }
        }

        /// <summary>
        /// Adds hidden things the party cannot know: a sleeping wild on every unseen free passable non-door cell within
        /// Chebyshev 9 of the hero, a hidden trap on every trap-free passable cell without a creature that is not stairs/spring,
        /// and a hidden secret door in every wall cell that touches a passable cell (shown as wall).
        /// Returns the number of wilds added.
        /// </summary>
        internal static int AddHidden(World w, string wildSpecies)
        {
            FloorState f = w.Floor;
            TileGrid g = f.Grid;
            Pos h = w.Hero.Pos;
            int added = 0;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    Tile t = g[p];
                    if (Pos.Chebyshev(h, p) <= 9 && Tiles.Passable(t) && t != Tile.Door && !w.IsPartyVisible(p) && w.CreatureAt(p) == null)
                    {
                        Creature c = w.AddCreature(new CreatureInit(wildSpecies, 1, Side.Wild, p, w.Now + GameTime.FromTurns(1)));
                        c.Ai = WildAiState.Sleeping;
                        added++;
                    }
                }
            }
            // SPIRITDEPTHS-051: the cells that held a trap before this loop, as a set (each cell is visited once, so a trap added
            // here is never asked about again — the same test as f.TrapAt(p) == null without a scan of the trap list per cell).
            var trapCells = new HashSet<Pos>();
            for (int i = 0; i < f.Traps.Count; i++) trapCells.Add(f.Traps[i].Cell);
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    Tile t = g[p];
                    if (Tiles.Passable(t) && t != Tile.StairsDown && t != Tile.StairsUp && t != Tile.Spring && t != Tile.Door
                        && !trapCells.Contains(p) && w.CreatureAt(p) == null)
                        f.AddTrap(p, "trap_spike", true);
                }
            }
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (g[p] != Tile.Wall) continue;
                    bool touches = false;
                    for (int k = 0; k < Dirs.All.Count && !touches; k++)
                    {
                        Pos n = p.Step(Dirs.All[k]);
                        touches = g.InBounds(n) && Tiles.Passable(g[n]);
                    }
                    if (touches) g.SetTile(p, Tile.SecretDoor);
                }
            }
            return added;
        }

        internal static StepResult NoEvents() =>
            new StepResult(true, RejectReason.None, new GameEvent[0], SessionState.AwaitingCommand, null);

        /// <summary>Differences found by <see cref="LeakFuzz"/>, per part of the party view (first few examples each).</summary>
        internal sealed class LeakReport
        {
            internal int Samples, WildsAdded, VisionChanged, UnidentifiedSeen, HiddenTrapsInView;
            internal int AimLinesThroughUnseen, AimWildsOnDoors, AimCandidates;
            internal string FinalFingerprint;
            internal readonly Dictionary<string, List<string>> Diffs = new Dictionary<string, List<string>>();
            internal readonly List<string> ItemProblems = new List<string>();

            internal void Add(string part, string example)
            {
                if (!Diffs.TryGetValue(part, out List<string> l)) Diffs[part] = l = new List<string>();
                if (l.Count < 5) l.Add(example);
                else if (l.Count == 5) l.Add("…");
            }

            internal int Count(string part) => Diffs.TryGetValue(part, out List<string> l) ? l.Count : 0;

            internal string Examples(string part) => Diffs.TryGetValue(part, out List<string> l) ? string.Join("\n", l) : string.Empty;
        }

        /// <summary>
        /// Plays the bot on (seed, starter) and, every <paramref name="every"/>-th decision (up to <paramref name="maxSamples"/>),
        /// compares the party view of the real world with the party view of two copies: hidden state stripped
        /// (<see cref="StripHidden"/>) and hidden state added (<see cref="AddHidden"/>). Any difference means the view depends
        /// on something the party cannot know (R-004 / R-023). Samples whose party vision differs between the copies are
        /// counted in <see cref="LeakReport.VisionChanged"/> and not compared.
        /// </summary>
        internal static LeakReport LeakFuzz(uint seed, string starter, int every, int maxSamples)
        {
            var rep = new LeakReport();
            Trace t = Play(seed, starter, checkPolicy: false, probe: LeakProbe(rep, every, maxSamples));
            rep.FinalFingerprint = t.FinalFingerprint;
            return rep;
        }

        /// <summary>
        /// The sampling of <see cref="LeakFuzz"/> as a <see cref="Play"/> probe, so the Sim can run it inside the policy run of the
        /// same seed (SPIRITDEPTHS-051, <c>Qa013SimRuns</c>): every <paramref name="every"/>-th decision (up to
        /// <paramref name="maxSamples"/>) the real party view is compared with the stripped and the padded copy, then
        /// <see cref="AimFuzz"/> runs. The session's world is only read: it is encoded and parsed once per sample and every copy of
        /// that sample is decoded from the same parsed text (the same worlds <see cref="Copy"/> made one by one before
        /// SPIRITDEPTHS-051 — nothing in between changes the session's world).
        /// </summary>
        internal static Action<GameSession, int> LeakProbe(LeakReport rep, int every, int maxSamples) => (s, i) =>
        {
            if (i % every != 0 || rep.Samples >= maxSamples) return;
            World w = s.World;
            if (w.Floor == null || w.Hero == null) return;
            rep.Samples++;
            StepResult ev = s.LastResult ?? NoEvents();
            View real = PartyView(w, ev);
            rep.ItemProblems.AddRange(real.ItemProblems);
            rep.UnidentifiedSeen += real.Unidentified;
            rep.HiddenTrapsInView += real.HiddenTrapsInView;
            JsonValue saved = SavedWorld(SaveCodec.Encode(w));
            World stripped = Decode(saved, w);
            StripHidden(stripped);
            Compare(rep, Where(w) + " stripped", real, PartyView(stripped, ev));
            World padded = Decode(saved, w);
            rep.WildsAdded += AddHidden(padded, "clodpup");
            Compare(rep, Where(w) + " padded", real, PartyView(padded, ev));
            AimFuzz(rep, w, saved);
        };

        /// <summary>Bolt and beam probe moves for <see cref="AimFuzz"/> (all ranges of the content: bolt 4 / 5, beam 5 / 6 / 7).</summary>
        internal static readonly string[] AimMoves = { "spark_flick", "zap_shot", "bonfire_lance", "bolt_line", "molten_rain" };

        /// <summary>
        /// QA 013 re-test (BUG-1 fix): <c>ForMove</c> of every probe move in <see cref="AimMoves"/> (set into the hero's slot 1 of
        /// save-codec copies — the session's world is never touched) must be the same in four worlds that differ only in
        /// creatures the party cannot see: a plain copy; the unseen wilds removed; an unseen wild added on every unseen free
        /// cell within 9 of the hero (bolt lines); an unseen wild added on every unseen door cell (doors held open, beam lines).
        /// Terrain is never changed (review 013 W-7, accepted). Samples whose party vision differs are skipped (VisionChanged).
        /// </summary>
        internal static void AimFuzz(LeakReport rep, World w) => AimFuzz(rep, w, SavedWorld(SaveCodec.Encode(w)));

        /// <summary><see cref="AimFuzz(LeakReport, World)"/> with the copies decoded from <paramref name="saved"/> =
        /// the parsed <c>SaveCodec.Encode(w)</c> (SPIRITDEPTHS-051: one encode and one parse per leak sample).</summary>
        private static void AimFuzz(LeakReport rep, World w, JsonValue saved)
        {
            World plain = Decode(saved, w), stripped = Decode(saved, w), lines = Decode(saved, w), doors = Decode(saved, w);
            var gone = new List<Creature>();
            for (int i = 0; i < stripped.Creatures.Count; i++)
            {
                Creature c = stripped.Creatures[i];
                if (c.Side == Side.Wild && !stripped.IsPartyVisible(c.Pos)) gone.Add(c);
            }
            for (int i = 0; i < gone.Count; i++) stripped.RemoveCreature(gone[i], RemovalReason.Fainted);
            TileGrid g = w.Floor.Grid;
            Pos h = w.Hero.Pos;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    Tile t = g[p];
                    if (!Tiles.Passable(t) || w.IsPartyVisible(p) || w.CreatureAt(p) != null) continue;
                    if (t == Tile.Door)
                    {
                        AddSleeping(doors, p);
                        rep.AimWildsOnDoors++;
                    }
                    else if (Pos.Chebyshev(h, p) <= 9)
                    {
                        AddSleeping(lines, p);
                    }
                }
            }
            string a = Aim(plain, w, rep, true), vis = VisionOf(plain);
            Check(rep, "stripped", w, a, vis, stripped);
            Check(rep, "lines", w, a, vis, lines);
            Check(rep, "doors", w, a, vis, doors);
        }

        private static void AddSleeping(World w, Pos p)
        {
            Creature c = w.AddCreature(new CreatureInit("clodpup", 1, Side.Wild, p, w.Now + GameTime.FromTurns(1)));
            c.Ai = WildAiState.Sleeping;
        }

        private static void Check(LeakReport rep, string variant, World real, string aim, string vis, World other)
        {
            if (VisionOf(other) != vis)
            {
                rep.VisionChanged++;
                return;
            }
            string b = Aim(other, real, null, false);
            if (b != aim) rep.Add("Aim", Where(real) + " " + variant + ": " + FirstLineDiff(aim, b));
        }

        private static string VisionOf(World w)
        {
            TileGrid g = w.Floor.Grid;
            var sb = new StringBuilder(g.Width * g.Height);
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++) sb.Append(w.IsPartyVisible(new Pos(x, y)) ? 'v' : '.');
            }
            return sb.ToString();
        }

        /// <summary>ForMove of every probe move in <paramref name="w"/>'s hero slot 1. With <paramref name="count"/>, also counts
        /// (in <paramref name="rep"/>) the candidates and the in-range visible wilds whose straight line crosses a cell outside
        /// party vision (the BUG-1 geometry).</summary>
        private static string Aim(World w, World real, LeakReport rep, bool count)
        {
            Creature hero = w.Hero;
            var sb = new StringBuilder();
            for (int m = 0; m < AimMoves.Length; m++)
            {
                hero.SetMoveSlot(0, AimMoves[m]);
                TargetList t = Targeting.ForMove(w, 1);
                sb.Append(AimMoves[m]).Append(": ").Append(Cand(t)).Append('\n');
                if (!count) continue;
                rep.AimCandidates += t.Ordered.Count;
                MoveDef move = Db.Move(AimMoves[m]);
                List<Creature> wilds = VisibleWilds(w);
                for (int i = 0; i < wilds.Count; i++)
                {
                    int d = Pos.Chebyshev(hero.Pos, wilds[i].Pos);
                    if (d < 2 || d > move.Range) continue;
                    IReadOnlyList<Pos> line = StraightLine.Cells(hero.Pos, wilds[i].Pos, d);
                    for (int k = 0; k < line.Count - 1; k++)
                    {
                        if (w.Floor.Grid.InBounds(line[k]) && !w.IsPartyVisible(line[k]))
                        {
                            rep.AimLinesThroughUnseen++;
                            break;
                        }
                    }
                }
            }
            return sb.ToString();
        }

        private static void Compare(LeakReport rep, string where, View a, View b)
        {
            if (a.Vision != b.Vision)
            {
                rep.VisionChanged++;
                int k = 0;
                while (k < a.Vision.Length && a.Vision[k] == b.Vision[k]) k++;
                rep.Add("Vision", where + ": first differing cell index " + k + " " + a.Vision[k] + "→" + b.Vision[k]);
                return;
            }
            if (a.Inspect != b.Inspect) rep.Add("Inspect", where + ": " + FirstLineDiff(a.Inspect, b.Inspect));
            if (a.Moves != b.Moves) rep.Add("ForMove", where + ": " + FirstLineDiff(a.Moves, b.Moves));
            if (a.Throw != b.Throw) rep.Add("ForThrow", where + ": " + a.Throw + " / " + b.Throw);
            if (a.Ribbon != b.Ribbon) rep.Add("ForRibbon", where + ": " + a.Ribbon + " / " + b.Ribbon);
            if (a.ThrowPaths != b.ThrowPaths) rep.Add("ThrowPath", where + ": " + FirstLineDiff(a.ThrowPaths, b.ThrowPaths));
            if (a.Guides != b.Guides) rep.Add("Guides", where + ": [" + a.Guides + "] / [" + b.Guides + "]");
        }

        private static string FirstLineDiff(string a, string b)
        {
            string[] x = a.Split('\n'), y = b.Split('\n');
            for (int i = 0; i < Math.Min(x.Length, y.Length); i++)
            {
                if (x[i] != y[i]) return x[i] + "  ≠  " + y[i];
            }
            return "length " + x.Length + " vs " + y.Length;
        }

        internal static string Counts(Dictionary<string, int> d)
        {
            var keys = new List<string>(d.Keys);
            keys.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder();
            for (int i = 0; i < keys.Count; i++) sb.Append(keys[i]).Append('=').Append(d[keys[i]]).Append(' ');
            return sb.ToString();
        }
    }
}
