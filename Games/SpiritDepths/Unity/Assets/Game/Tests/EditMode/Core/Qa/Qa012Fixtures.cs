using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 012 (P10 bosses · save · records) helpers, independent of the developer's SaveFixtures / BossFixtures. Real content,
    /// the full default rule set (one frozen instance), and a random command driver for the save fuzz. No forced rolls are
    /// used once a session is compared with its reloaded copy (forced rolls are test hooks and are not saved, DS-20).
    /// </summary>
    internal static class Qa012
    {
        private static readonly Lazy<RuleSet> LazyRules = new Lazy<RuleSet>(RuleSetFactory.CreateDefault);

        internal static ContentDb Db => TestContent.Db;

        internal static RuleSet DefaultRules => LazyRules.Value;

        internal static ScenarioBuilder Builder() => new ScenarioBuilder(Db, DefaultRules);

        internal static ScenarioBuilder FromNewRun(uint seed, string starter, int floor) =>
            ScenarioBuilder.FromNewRun(Db, seed, starter, floor, DefaultRules);

        internal static GameTime T(double t) => GameTime.FromDouble(t);

        internal static List<T> Of<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T t) list.Add(t);
            }
            return list;
        }

        internal static Creature Boss(World w)
        {
            foreach (Creature c in w.Creatures)
            {
                if (c.IsBoss) return c;
            }
            return null;
        }

        internal static List<Creature> Summons(World w)
        {
            var list = new List<Creature>();
            foreach (Creature c in w.Creatures)
            {
                if (c.IsSummon) list.Add(c);
            }
            return list;
        }

        /// <summary>
        /// Save round trip of one world: Encode → Decode must be Ok (version 1) and the decoded world must encode to the same
        /// text (fingerprint and save text). Returns null when fine, else the failure text.
        /// </summary>
        internal static string RoundTripProblem(World w)
        {
            string save = SaveCodec.Encode(w);
            LoadResult r;
            try
            {
                r = SaveCodec.Decode(save, Db, w.Rules);
            }
            catch (Exception e)
            {
                return "Decode threw " + e.GetType().Name + ": " + e.Message;
            }
            if (r == null || !r.Ok) return "Decode not Ok: " + (r == null ? "null" : r.Error + " " + r.Message);
            if (r.FoundVersion != SaveCodec.Version) return "found version " + r.FoundVersion;
            string fpA = WorldJson.Encode(w);
            string fpB = WorldJson.Encode(r.World);
            if (fpA != fpB) return "fingerprint differs after round trip: " + FirstDiff(fpA, fpB);
            if (SaveCodec.Encode(r.World) != save) return "save text differs after round trip";
            return null;
        }

        /// <summary>A loaded copy of <paramref name="s"/> (Encode → Decode → FromWorld → Start, as GameHost.ContinueRun).</summary>
        internal static GameSession Reload(GameSession s)
        {
            LoadResult r = SaveCodec.Decode(SaveCodec.Encode(s.World), Db, s.World.Rules);
            Assert.IsTrue(r.Ok, "reload: " + r.Error + " " + r.Message);
            GameSession loaded = GameSession.FromWorld(r.World);
            loaded.Start();
            return loaded;
        }

        internal static string FirstDiff(string a, string b)
        {
            int n = Math.Min(a.Length, b.Length);
            int i = 0;
            while (i < n && a[i] == b[i]) i++;
            int from = Math.Max(0, i - 60);
            return "at " + i + ": …" + a.Substring(from, Math.Min(140, a.Length - from)) + "… vs …" +
                   b.Substring(from, Math.Min(140, b.Length - from)) + "…";
        }

        /// <summary>Hero on the down stairs, then Descend through the host.</summary>
        internal static StepResult DescendNow(GameHost h)
        {
            World w = h.Session.World;
            Assert.IsTrue(w.Floor.StairsDown.HasValue, "floor " + w.Floor.Number + " has stairs down");
            w.Hero.Pos = w.Floor.StairsDown.Value;
            StepResult r = h.Submit(Command.Descend());
            Assert.IsTrue(r.Accepted, "descend from floor " + w.Floor.Number + ": " + r.Reject);
            return r;
        }

        // ------------------------------------------------------------------ random driver

        /// <summary>
        /// Picks a command for <paramref name="s"/> from its current state only (both sides of a lock-step comparison get the
        /// same command). Choice states get a matching command most of the time and an unrelated one sometimes (rejected).
        /// AutoActive → null (the caller uses Continue).
        /// </summary>
        internal static Command Pick(GameSession s, Pcg32 rng)
        {
            World w = s.World;
            Creature hero = w.Hero;
            switch (s.State)
            {
                case SessionState.AutoActive:
                    return null;
                case SessionState.AwaitingLearnChoice:
                {
                    LearnRequest lr = w.Pending.CurrentLearn;
                    if (lr == null || rng.NextBelow(8) == 0) return Command.Wait();
                    int slot = rng.NextBelow(4); // 0 = skip
                    return Command.LearnChoice(lr.MemberId, slot);
                }
                case SessionState.AwaitingItemChoice:
                {
                    ItemChoice ic = w.Pending.Item;
                    if (ic == null || ic.Candidates.Count == 0 || rng.NextBelow(8) == 0) return Command.Move(RandomDir(rng));
                    return Command.ChooseItemTarget(ic.Candidates[rng.NextBelow(ic.Candidates.Count)]);
                }
            }
            if (hero == null) return Command.Wait();
            List<Creature> wilds = VisibleWilds(w);
            Creature near = Nearest(hero, wilds);
            if (w.Floor.StairsDown.HasValue && hero.Pos == w.Floor.StairsDown.Value && rng.NextBelow(2) == 0) return Command.Descend();
            int roll = rng.NextBelow(100);
            if (roll < 30 && near != null)
            {
                if (Pos.Chebyshev(hero.Pos, near.Pos) == 1 && Dirs.TryBetween(hero.Pos, near.Pos, out Dir d)) return Command.Move(d);
                return Command.Move(Toward(hero.Pos, near.Pos));
            }
            if (roll < 45)
            {
                if (near == null && w.Floor.StairsDown.HasValue && rng.NextBelow(3) == 0) return Command.Travel(w.Floor.StairsDown.Value);
                return Command.Move(RandomDir(rng));
            }
            if (roll < 58) return Command.UseMove(1 + rng.NextBelow(3), near != null ? near.Pos : (Pos?)null);
            if (roll < 66) return Command.Wait();
            if (roll < 72 && wilds.Count > 0) return Command.Focus(wilds[rng.NextBelow(wilds.Count)].Id);
            if (roll < 75) return Command.SetPartyMode((PartyMode)rng.NextBelow(3));
            if (roll < 82)
            {
                int slot = rng.NextBelow(Bag.Slots);
                if (rng.NextBelow(2) == 0 && near != null) return Command.UseItem(slot, TargetRef.Creature(near.Id));
                return Command.UseItem(slot);
            }
            if (roll < 85) return Command.Throw(rng.NextBelow(Bag.Slots), near != null ? near.Pos : hero.Pos.Step(RandomDir(rng)));
            if (roll < 88 && w.Floor.StairsDown.HasValue) return Command.Travel(w.Floor.StairsDown.Value);
            if (roll < 91)
            {
                if (w.Floor.StairsDown.HasValue && hero.Pos == w.Floor.StairsDown.Value) return Command.Descend();
                return Command.Rest();
            }
            if (roll < 94) return Command.PickUp();
            if (roll < 96) return Command.Search();
            if (roll < 98 && w.Allies.Count > 0) return Command.Equip(rng.NextBelow(Bag.Slots), w.Allies[rng.NextBelow(w.Allies.Count)].Id);
            if (roll < 99 && w.Allies.Count > 1) return Command.Release(w.Allies[rng.NextBelow(w.Allies.Count)].Id);
            return Command.Wait();
        }

        /// <summary>Submit the picked command, or Continue when an auto action runs.</summary>
        internal static StepResult Step(GameSession s, Command c) => c == null ? s.Continue() : s.Submit(c);

        internal static StepResult Step(GameHost h, Command c) => c == null ? h.Continue() : h.Submit(c);

        internal static List<Creature> VisibleWilds(World w)
        {
            var list = new List<Creature>();
            Creature hero = w.Hero;
            if (hero == null) return list;
            foreach (Creature c in w.Creatures)
            {
                if (c.Side == Side.Wild && w.Sees(hero, c)) list.Add(c);
            }
            return list;
        }

        internal static Creature Nearest(Creature from, List<Creature> list)
        {
            Creature best = null;
            int bestD = int.MaxValue;
            foreach (Creature c in list)
            {
                int d = Pos.DistSq(from.Pos, c.Pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = c;
                }
            }
            return best;
        }

        internal static Dir RandomDir(Pcg32 rng) => Dirs.All[rng.NextBelow(Dirs.All.Count)];

        internal static Dir Toward(Pos from, Pos to)
        {
            int dx = Math.Sign(to.X - from.X), dy = Math.Sign(to.Y - from.Y);
            foreach (Dir d in Dirs.All)
            {
                if (Dirs.Dx(d) == dx && Dirs.Dy(d) == dy) return d;
            }
            return Dirs.All[0];
        }

        /// <summary>A free passable cell next to <paramref name="p"/> (Dirs order); none → null.</summary>
        internal static Pos? FreeNeighbour(World w, Pos p)
        {
            foreach (Dir d in Dirs.All)
            {
                Pos q = p.Step(d);
                if (w.Floor.Grid.InBounds(q) && Tiles.Passable(w.Floor.Grid[q]) && w.CreatureAt(q) == null) return q;
            }
            return null;
        }
    }
}
