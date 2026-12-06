using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Guides;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 — F-021 guides on real bot runs played through <see cref="GameHost"/> (the way the game plays them): each guide
    /// fires at most once per profile, the record survives new hosts and new runs, nothing fires on the step that ends the
    /// run, the world-state guides (G01, G02, G06, G11, G12) fire on the first step their condition holds and only then,
    /// several guides of one step come in id order, and guides change nothing in the world (F-021 AC-05).
    /// </summary>
    public sealed class Qa013GuideTests
    {
        private static readonly (uint Seed, string Starter)[] Runs =
        {
            (2, "puddlit"), (14, "frostbun"), (11, "sparknut"), (1, "sparknut"), (9, "frostbun"), (4, "puddlit"),
            (29, "frostbun"), // SPIRITDEPTHS-044 data: the run whose run-ending step has an unseen guide's condition (premise below)
        };

        internal sealed class HostedRun
        {
            internal readonly List<string> Fired = new List<string>();
            internal readonly List<string> Problems = new List<string>();
            internal string FinalFingerprint;
            internal int RunEndPremises; // run-ending steps on which an unseen guide's condition held
        }

        private static List<string> Guides(StepResult r)
        {
            var ids = new List<string>();
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is GuideTriggeredEvent g) ids.Add(g.GuideId);
            }
            return ids;
        }

        private static bool Has(StepResult r, EventKind k)
        {
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i].Kind == k) return true;
            }
            return false;
        }

        private static bool BossFloorEntered(StepResult r)
        {
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is FloorEnteredEvent f && f.IsBoss) return true;
            }
            return false;
        }

        private static bool AnyVisiblePile(World w)
        {
            for (int i = 0; i < w.Floor.Piles.Count; i++)
            {
                if (w.Floor.Piles[i].Stacks.Count > 0 && w.IsPartyVisible(w.Floor.Piles[i].Cell)) return true;
            }
            return false;
        }

        /// <summary>QA's own reading of the CONTENT §12 world-state conditions (null = not judged here).</summary>
        private static bool? Holds(string id, World w, StepResult r)
        {
            switch (id)
            {
                case "G01": return Qa013.VisibleWilds(w).Count > 0;
                case "G02": return AnyVisiblePile(w);
                case "G06": return w.Light <= Qa013.Db.Balance.Get("lightDim");
                case "G11": return BossFloorEntered(r);
                case "G12": return Qa013.HpPct(w.Hero) <= 30;
                default: return null;
            }
        }

        /// <summary>The event a fired event-based guide needs in its step.</summary>
        private static bool EventPresent(string id, StepResult r)
        {
            switch (id)
            {
                case "G03": return Has(r, EventKind.ItemPickedUp);
                case "G04": return true; // world state + bag, checked by GuideTests; nothing to cross-check cheaply
                case "G05": return Has(r, EventKind.RecruitAttempted);
                case "G07": return Has(r, EventKind.LearnChoiceRequired);
                case "G08": return Has(r, EventKind.Evolved);
                case "G09": return Has(r, EventKind.TrapRevealed) || Has(r, EventKind.TrapTriggered);
                case "G10": return Has(r, EventKind.AttackResolved);
                default: return true;
            }
        }

        private static bool Contains(IReadOnlyList<string> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == id) return true;
            }
            return false;
        }

        private static readonly string[] WorldStateIds = { "G01", "G02", "G06", "G11", "G12" };

        /// <summary>Plays the bot through a new host on <paramref name="store"/> and checks every step's guides.</summary>
        internal static HostedRun Play(MemorySaveStore store, uint seed, string starter, bool guidesOn = true)
        {
            var run = new HostedRun();
            var h = new GameHost(Qa013.Db, store);
            if (!guidesOn) h.SetGuidesEnabled(false);
            var seen = new HashSet<string>(h.Profile.GuidesSeen);
            var bot = new ReferenceBot();

            void Check(StepResult r, string what)
            {
                World w = h.Session.World;
                List<string> fired = Guides(r);
                bool ended = w.Run.Ended;
                if (ended && fired.Count > 0) run.Problems.Add(what + ": guides on the run-ending step " + string.Join(",", fired));
                if (ended)
                {
                    IReadOnlyList<string> would = GuideConditions.Evaluate(h, h.Session, r);
                    for (int i = 0; i < would.Count; i++)
                    {
                        if (!seen.Contains(would[i])) { run.RunEndPremises++; break; }
                    }
                }
                for (int i = 1; i < fired.Count; i++)
                {
                    if (string.CompareOrdinal(fired[i - 1], fired[i]) >= 0) run.Problems.Add(what + ": not in id order " + string.Join(",", fired));
                }
                for (int i = 0; i < fired.Count; i++)
                {
                    string id = fired[i];
                    if (!guidesOn) run.Problems.Add(what + ": " + id + " fired with guides off");
                    if (!seen.Add(id)) run.Problems.Add(what + ": " + id + " fired a second time for the profile");
                    bool? holds = Holds(id, w, r);
                    if (holds == false) run.Problems.Add(what + ": " + id + " fired but its condition does not hold");
                    if (!EventPresent(id, r)) run.Problems.Add(what + ": " + id + " fired without its event");
                    run.Fired.Add(id);
                }
                if (fired.Count > 0)
                {
                    // Persisted at once (not only at the run end): a new host started now — after a crash or quit — knows them.
                    Profile stored = h.Persistence.DecodeProfile(store.ReadProfile());
                    for (int i = 0; i < fired.Count; i++)
                    {
                        if (stored == null || !Contains(stored.GuidesSeen, fired[i])) run.Problems.Add(what + ": " + fired[i] + " not saved in the stored profile yet");
                    }
                }
                if (!guidesOn || ended) return;
                for (int i = 0; i < WorldStateIds.Length; i++)
                {
                    string id = WorldStateIds[i];
                    if (Holds(id, w, r) == true && !seen.Contains(id)) run.Problems.Add(what + ": " + id + " holds for the first time but did not fire");
                }
            }

            Check(h.NewRun(seed, starter), "arrival");
            int commands = 0;
            while (!h.Session.World.Run.Ended && commands < 60000)
            {
                GameSession s = h.Session;
                string where = "f" + s.World.Floor.Number + " t" + s.World.Now;
                StepResult r = h.Submit(bot.Decide(s));
                commands++;
                Check(r, where);
                if (!r.Accepted)
                {
                    Check(h.Submit(Command.Wait()), where + " wait");
                    commands++;
                }
                while (h.Session.State == SessionState.AutoActive && !h.Session.World.Run.Ended) Check(h.Continue(), where + " auto");
            }
            run.FinalFingerprint = h.Session.Fingerprint();
            return run;
        }

        [Test]
        public void F021_OncePerProfile_TheRecordSurvivesHostsAndRuns_NothingOnTheRunEndingStep()
        {
            var store = new MemorySaveStore();
            var all = new List<string>();
            foreach ((uint seed, string starter) in Runs)
            {
                CollectionAssert.AreEquivalent(all, new GameHost(Qa013.Db, store).Profile.GuidesSeen, "a new host reads the record so far");
                HostedRun run = Play(store, seed, starter);
                CollectionAssert.IsEmpty(run.Problems, starter + "#" + seed);
                all.AddRange(run.Fired);

                // F-021 AC-05 at run scale: the hosted run ends in exactly the world of the plain runner.
                BotRunResult plain = BotRunner.Run(Qa013.Db, RuleSetFactory.CreateDefault(), seed, starter);
                Assert.AreEqual(plain.Fingerprints[0], BotRunner.Digest(run.FinalFingerprint), starter + "#" + seed + ": guides changed the world");
            }
            CollectionAssert.AreEquivalent(all, new GameHost(Qa013.Db, store).Profile.GuidesSeen);
            CollectionAssert.AllItemsAreUnique(all);
            Assert.GreaterOrEqual(all.Count, 8, "premise: most guides fired over the runs: " + string.Join(",", all));
        }

        [Test]
        public void F021_FreshProfiles_TheRunEndingStepUsesNoGuideUp()
        {
            int premises = 0;
            foreach ((uint seed, string starter) in Runs)
            {
                var store = new MemorySaveStore();
                HostedRun run = Play(store, seed, starter);
                CollectionAssert.IsEmpty(run.Problems, starter + "#" + seed);
                premises += run.RunEndPremises;
                CollectionAssert.AreEquivalent(run.Fired, new GameHost(Qa013.Db, store).Profile.GuidesSeen,
                    starter + "#" + seed + ": the stored record = the guides shown (nothing added at the end)");
            }
            Assert.Greater(premises, 0, "premise: on some run-ending step an unseen guide's condition held (e.g. G12 at HP 0)");
        }

        [Test]
        public void F021_AC02_GuidesOff_AWholeRunTriggersAndRecordsNothing()
        {
            var store = new MemorySaveStore();
            HostedRun run = Play(store, 11, "sparknut", guidesOn: false);

            CollectionAssert.IsEmpty(run.Problems);
            CollectionAssert.IsEmpty(run.Fired);
            CollectionAssert.IsEmpty(new GameHost(Qa013.Db, store).Profile.GuidesSeen);
        }
    }
}
