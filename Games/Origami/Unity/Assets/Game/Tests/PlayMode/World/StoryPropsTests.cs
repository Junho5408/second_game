using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Story;
using Origami.Runtime.World;
using Origami.Tests.PlayMode.Workshop;
using UnityEngine;

namespace Origami.Tests.PlayMode.WorldTests
{
    /// <summary>
    /// ORIGAMI-052 (T11, C-395 "이야기 소품", CONTENT §6.10): the <see cref="StoryPropsView"/> — door letter (S1), counter receipt
    /// (the morning after a paid quota, its amount), paper scale (S6: F-015 AC-07 — day 8 on, not day 7, also with a display, day 12)
    /// and the day-13 lamp oil (price card until bought). States of later days come from <c>new OrigamiGame(new RunSetup(…))</c>
    /// snapshots (C-360, PlayMode tests only) shown on a stand-alone view; one integrated check runs through a <see cref="WorkshopRig"/>.
    /// </summary>
    public class StoryPropsTests
    {
        private const float Tol = 1e-4f;
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _spawned)
                if (go != null) Object.Destroy(go);
            _spawned.Clear();
            _rig?.Destroy();
            _rig = null;
        }

        private StoryPropsView Loose()
        {
            var go = new GameObject("LooseStoryProps");
            _spawned.Add(go);
            return go.AddComponent<StoryPropsView>();
        }

        private static GameSnapshot Day(int day, int money = 500, params string[] books) =>
            new OrigamiGame(new RunSetup(day, money, books.Length > 0 ? books : new[] { BookIds.B1 })).Snapshot;

        private static void AssertAt(Vector3 expected, Vector3 actual, string what)
        {
            Assert.AreEqual(expected.x, actual.x, Tol, what + " x");
            Assert.AreEqual(expected.y, actual.y, Tol, what + " y");
            Assert.AreEqual(expected.z, actual.z, Tol, what + " z");
        }

        [Test]
        public void NewRun_TheDoorLetterLiesInFrontOfTheDoor_NothingElse()
        {
            var v = Loose();
            v.Show(new OrigamiGame().Snapshot);
            Assert.IsTrue(v.LetterVisible, "S1 fired with the run (CONTENT §6.10)");
            Assert.IsTrue(v.PartShown("letter"));
            AssertAt(new Vector3(-3.0f, 0.005f, -2.75f), v.PartPosition("letter"), "door letter (−3.0, 0.005, −2.75)");
            Assert.IsFalse(v.ReceiptVisible);
            Assert.IsFalse(v.PartShown("receipt"));
            Assert.IsFalse(v.ScaleVisible);
            Assert.IsFalse(v.PartShown("scale"));
            Assert.IsFalse(v.OilVisible);
            Assert.IsFalse(v.PartShown("oil"));
            Assert.IsFalse(v.PartShown("oilCard"));
            Assert.AreEqual("", v.ReceiptText);

            v.Show(null);
            Assert.IsFalse(v.LetterVisible, "null snapshot → nothing");
            Assert.IsFalse(v.PartShown("letter"));
        }

        [Test]
        public void Receipt_OnTheMorningAfterAPaidQuota_WithItsAmount()
        {
            var v = Loose();
            var expected = new Dictionary<int, int> { { 4, 30 }, { 7, 100 }, { 10, 260 }, { 13, 610 } };
            for (int d = 1; d <= 13; d++)
            {
                var s = Day(d);
                v.Show(s);
                bool receipt = expected.TryGetValue(d, out int amount);
                Assert.AreEqual(receipt, v.ReceiptVisible, "day " + d);
                Assert.AreEqual(receipt, v.PartShown("receipt"), "day " + d + " renderer");
                Assert.AreEqual(receipt ? amount : 0, v.ReceiptAmount, "day " + d);
                Assert.AreEqual(receipt ? amount.ToString() : "", v.ReceiptText, "day " + d);
                string beat = StoryPropsView.ReceiptBeatId(s);
                if (receipt)
                {
                    Assert.AreEqual(amount, StoryPropsView.ReceiptQuota(s).Amount);
                    Assert.AreEqual(d == 4 ? StoryBeatIds.S3 : d == 7 ? StoryBeatIds.S5 : d == 10 ? StoryBeatIds.S7 : StoryBeatIds.S8, beat);
                    CollectionAssert.Contains(new List<string>(s.StoryLog), beat, "the receipt beat fired");
                    Assert.IsNotNull(v.ReceiptTexture);
                }
                else
                {
                    Assert.IsNull(beat, "day " + d);
                    Assert.IsNull(StoryPropsView.ReceiptQuota(s), "day " + d);
                }
            }
            AssertAt(new Vector3(1.75f, 1.005f, -2.1f), v.PartPosition("receipt"), "receipt in front of slot 1");
            Assert.IsNull(StoryPropsView.ReceiptQuota(null));
        }

        [Test]
        public void F015_AC07_PaperScale_Day8On_NotDay7_EvenWithADisplay_AndOnDay12()
        {
            var v = Loose();
            v.Show(Day(7));
            Assert.IsFalse(v.ScaleVisible, "day 7: no scale yet");
            Assert.IsFalse(v.PartShown("scale"));

            var g = new OrigamiGame(new RunSetup(8, 100, new[] { BookIds.B1 }));
            CollectionAssert.Contains(new List<string>(g.Snapshot.StoryLog), StoryBeatIds.S6);
            v.Show(g.Snapshot);
            Assert.IsTrue(v.ScaleVisible, "day 8 morning (S6)");
            Assert.IsTrue(v.PartShown("scale"));
            AssertAt(new Vector3(2.5f, 1.005f, -2.5f), v.PartPosition("scale"), "behind the display row");

            // Day 8 after displaying a piece: still there.
            Assert.IsTrue(g.Interact(InteractTargets.Table).Accepted);
            Assert.IsTrue(g.TakeSheet().Accepted);
            foreach (var step in ModelCatalog.Find(ModelIds.Plane).Steps)
            {
                var r = step.Kind == FoldStepKind.Crease ? g.Crease(step.Grab, step.Drop, step.Layers)
                    : step.Kind == FoldStepKind.Flip ? g.Flip()
                    : g.Fold(step.Grab, step.Drop, step.Mountain, step.Layers);
                Assert.IsTrue(r.Accepted);
            }
            Assert.IsTrue(g.Finish().Accepted);
            Assert.AreEqual(1, g.Snapshot.Display.Count);
            v.Show(g.Snapshot);
            Assert.IsTrue(v.ScaleVisible, "with a piece on display");

            v.Show(Day(12));
            Assert.IsTrue(v.ScaleVisible, "day 12 morning");
            v.Show(Day(13));
            Assert.IsTrue(v.ScaleVisible, "to the end of the run");
        }

        [Test]
        public void LampOil_OnlyOnDay13_PriceCardUntilBought()
        {
            var v = Loose();
            v.Show(Day(12));
            Assert.IsFalse(v.OilVisible);
            Assert.IsFalse(v.PartShown("oil"));

            var g = new OrigamiGame(new RunSetup(13, 150, new[] { BookIds.B1 }));
            v.Show(g.Snapshot);
            Assert.IsTrue(v.OilVisible, "day 13 morning");
            Assert.IsTrue(v.PartShown("oil"));
            Assert.IsTrue(v.OilPriceVisible);
            Assert.IsTrue(v.PartShown("oilCard"));
            Assert.AreEqual("100", StoryPropsView.OilPriceText);
            AssertAt(new Vector3(3.35f, 1.0f, -2.35f), v.PartPosition("oil"), "bottle bottom on the counter's right end");

            Assert.IsTrue(g.Interact(InteractTargets.Counter).Accepted);
            Assert.IsTrue(g.BuyLampOil().Accepted);
            v.Show(g.Snapshot);
            Assert.IsTrue(v.OilVisible, "the bottle stays for the night");
            Assert.IsFalse(v.OilPriceVisible, "bought: no price card");
            Assert.IsFalse(v.PartShown("oilCard"));
        }

        [Test]
        public void Show_SameValues_AppliesNothing()
        {
            var v = Loose();
            var s = Day(4);
            v.Show(s);
            int n = v.ApplyCount;
            var tex = v.ReceiptTexture;
            v.Show(s);
            v.Show(Day(4, 300));
            Assert.AreEqual(n, v.ApplyCount, "same letter / receipt / scale / oil → no change");
            Assert.AreSame(tex, v.ReceiptTexture, "the receipt texture is kept");
            v.Show(Day(5));
            Assert.AreEqual(n + 1, v.ApplyCount);
        }

        [Test]
        public void Integrated_TheRoomShowsTheLetter_AndAfterNight3TheReceipt()
        {
            _rig = new WorkshopRig();
            var props = _rig.World().StoryProps;
            Assert.IsNotNull(props, "a child of WorldProps (C-395)");
            _rig.Idle(0.02f);
            Assert.IsTrue(props.LetterVisible);
            Assert.IsFalse(props.ReceiptVisible);

            // F-011 AC-01 then two nights: F-001 AC-08 (night 3 pays 30 → day 4, money 12).
            _rig.Sit();
            for (int i = 0; i < 6; i++) _rig.Ref(ModelIds.Plane);
            _rig.Night();
            _rig.Night();
            Assert.IsFalse(props.ReceiptVisible, "day 3: no receipt");
            _rig.Night();
            Assert.AreEqual(4, _rig.Snap.Day);
            Assert.AreEqual(12, _rig.Snap.Money);
            Assert.IsTrue(props.ReceiptVisible, "the 4th morning: the S3 receipt on the counter");
            Assert.AreEqual(30, props.ReceiptAmount);
            _rig.Night();
            Assert.AreEqual(5, _rig.Snap.Day);
            Assert.IsFalse(props.ReceiptVisible, "gone after the next settlement");
        }
    }
}
