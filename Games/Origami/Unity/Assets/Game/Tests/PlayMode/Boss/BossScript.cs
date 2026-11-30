using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Room;
using Origami.Core.Screens;
using Origami.Tests.PlayMode.Workshop;

namespace Origami.Tests.PlayMode.Boss
{
    /// <summary>
    /// The scripted 12-day run to the boss eve through the public <see cref="ScreenFlow"/> commands of a <see cref="WorkshopRig"/> app
    /// (the same script as Core <c>BossFlowTests.ToBossEve</c> and PlayMode <c>WorkshopStoryScreensTests</c>): B1 days 1–5
    /// {house, plane, envelope, hat, house, plane}, buy B6 on the morning of day 6, B6 days 6–12 {cicada, tulip, cicada, tulip, house,
    /// plane}. Every quota is paid; sales end at plane 17, house 17, cicada 14, tulip 14, envelope 5, hat 5, so the boss demands start
    /// with plane, house (tie → catalogue order).
    /// </summary>
    internal static class BossScript
    {
        private static readonly string[] B1Day =
            { ModelIds.House, ModelIds.Plane, ModelIds.Envelope, ModelIds.Hat, ModelIds.House, ModelIds.Plane };

        private static readonly string[] B6Day =
            { ModelIds.Cicada, ModelIds.Tulip, ModelIds.Cicada, ModelIds.Tulip, ModelIds.House, ModelIds.Plane };

        private static void Ok(CommandResult r, string what) => Assert.IsTrue(r.Accepted, what + ": " + r.Reason);

        private static void FlowDay(ScreenFlow f, string[] models)
        {
            Ok(f.Interact(InteractTargets.Table), "sit");
            foreach (var m in models)
            {
                Ok(f.TakeSheet(), "take");
                foreach (var step in ModelCatalog.Find(m).Steps)
                {
                    var r = step.Kind == FoldStepKind.Crease ? f.Crease(step.Grab, step.Drop, step.Layers)
                        : step.Kind == FoldStepKind.Flip ? f.Flip()
                        : f.Fold(step.Grab, step.Drop, step.Mountain, step.Layers);
                    Ok(r, m);
                }
                Ok(f.Finish(), "finish " + m);
            }
            Ok(f.StandUp(), "stand");
            Ok(f.Interact(InteractTargets.Bed), "bed");
            Ok(f.Sleep(true), "sleep");
            f.AcknowledgeSettlement();
            for (int i = 0; i < 8 && f.Overlay == Overlay.Story; i++) f.AcknowledgeStory();
            Assert.IsFalse(f.Snapshot.IsEnded, "day " + f.Snapshot.Day);
        }

        /// <summary>Plays the 12 days, then idles 1 s (frames): day 13 walking, no overlay, 4 quotas paid.</summary>
        public static void ToBossEve(WorkshopRig rig)
        {
            var f = rig.Flow;
            for (int d = 1; d <= 5; d++) FlowDay(f, B1Day);
            Ok(f.Interact(InteractTargets.Bookshelf), "shelf");
            Ok(f.BuyBook(BookIds.B6), "B6");
            Ok(f.CloseBook(), "close");
            for (int d = 6; d <= 12; d++) FlowDay(f, B6Day);
            rig.Idle(1f);
            Assert.AreEqual(RuleConstants.BossDay, rig.Snap.Day);
            Assert.AreEqual(4, rig.Snap.QuotasPaidCount);
            Assert.AreEqual(WorkshopMode.Walking, rig.Mode);
            Assert.AreEqual(Overlay.None, rig.Flow.Overlay);
        }

        /// <summary>Stands 0.5 m south of the table point facing it (the "E: 마지막 밤" range) and runs one frame.</summary>
        public static void ToTable(WorkshopRig rig)
        {
            var table = RoomLayout.InteractPoint(InteractTargets.Table);
            rig.Place(table.X, table.Y - 0.5, 0f);
            rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Table, rig.App.InteractCandidate);
        }
    }
}
