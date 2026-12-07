using System;
using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Session;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 — R-004 / R-023 leak fuzz on real generated floors, light companion of <c>Qa013LeakFuzzSimTests</c> (AD-22).
    /// At every bot decision of puddlit#3 (290 decisions with the SPIRITDEPTHS-044 data; the earlier run puddlit#2 now has
    /// samples whose party vision differs between the copies, so it would skip comparisons) the party view — Inspect of every cell, the move/throw/ribbon
    /// cursors, the throw preview toward every cell within range + 1, the world-state guide conditions — must be the same
    /// for the real world, a copy with the hidden state stripped (unseen wilds, hidden traps, hidden secret doors) and a copy
    /// with hidden state added (an unseen wild on every unseen free cell within 9, a hidden trap on every free cell, a secret
    /// door in every wall next to a passable cell). Unidentified items in any ItemInfo must not show their kind (R-023).
    /// <para>ForMove failed on the earlier run puddlit#2 (pre-044 data, f1 t13, a bolt line through an unseen cell): BUG-SPIRITDEPTHS-013-1.</para>
    /// </summary>
    public sealed class Qa013LeakFuzzTests
    {
        private static readonly Lazy<Qa013.LeakReport> Report = new Lazy<Qa013.LeakReport>(() => Qa013.LeakFuzz(3, "puddlit", 1, 1000));

        private static void Clean(string part)
        {
            Qa013.LeakReport r = Report.Value;
            Assert.AreEqual(0, r.Count(part), part + " depends on hidden state:\n" + r.Examples(part));
        }

        [Test]
        public void Premises_ManySamplesAndHiddenThingsToHide()
        {
            Qa013.LeakReport r = Report.Value;
            Assert.GreaterOrEqual(r.Samples, 30);
            Assert.Greater(r.WildsAdded, 0, "hidden wilds were added");
            Assert.Greater(r.HiddenTrapsInView, 0, "hidden traps stood in party vision");
            Assert.Greater(r.UnidentifiedSeen, 0, "unidentified items were inspected");
            Assert.AreEqual(0, r.VisionChanged, "the copies saw the same cells (comparisons were made)");
        }

        [Test]
        public void F020_AC01_QueryingEveryDecisionChangesNothing()
        {
            // The probes ran before every decision; the run still ends in exactly the runner's world.
            BotRunResult plain = BotRunner.Run(Qa013.Db, RuleSetFactory.CreateDefault(), 3, "puddlit");
            Assert.AreEqual(plain.Fingerprints[0], BotRunner.Digest(Report.Value.FinalFingerprint));
        }

        [Test]
        public void Inspect_RevealsNoHiddenState() => Clean("Inspect");

        [Test]
        public void R023_UnidentifiedItemsNeverShowTheirKind()
        {
            Qa013.LeakReport r = Report.Value;
            CollectionAssert.IsEmpty(r.ItemProblems);
        }

        [Test]
        public void ForThrow_RevealsNoHiddenState() => Clean("ForThrow");

        [Test]
        public void ForRibbon_RevealsNoHiddenState() => Clean("ForRibbon");

        [Test]
        public void ThrowPath_RevealsNoHiddenState() => Clean("ThrowPath");

        [Test]
        public void GuideConditions_RevealNoHiddenState() => Clean("Guides");

        /// <summary>Re-test of the BUG-1 fix: ForMove of bolt and beam probe moves (ranges 4–7) is the same with unseen wilds
        /// removed, added on every unseen cell near the hero, or added on every unseen door (held open).</summary>
        [Test]
        public void Aim_UnseenWildsOnLinesAndDoorsChangeNoCandidate()
        {
            Qa013.LeakReport r = Report.Value;
            Assert.Greater(r.AimCandidates, 0, "premise: the probe moves had candidates");
            Assert.Greater(r.AimLinesThroughUnseen, 0, "premise: lines to visible wilds crossed unseen cells");
            Assert.AreEqual(0, r.Count("Aim"), "ForMove depends on unseen creatures:\n" + r.Examples("Aim"));
        }

        /// <summary>BUG-SPIRITDEPTHS-013-1 on a real floor: fails until ForMove ignores creatures the party cannot see.</summary>
        [Test]
        public void BUG1_ForMove_RevealsNoHiddenState() => Clean("ForMove");
    }
}
