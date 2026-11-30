using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Screens;
using Origami.Runtime.World;
using Origami.Tests.PlayMode.Workshop;
using UnityEngine;

namespace Origami.Tests.PlayMode.WorldTests
{
    /// <summary>
    /// Game steps of the FEATURE_SPECS common notation for the world-prop tests (ORIGAMI-029), driven through the public
    /// <see cref="ScreenFlow"/> commands of a <see cref="WorkshopRig"/> app, then one app frame (dt 0.02) so the views refresh:
    /// <c>Ref(id)</c> (catalogue steps, ★3), <c>Var(dy)</c> (house roof by hand: dy 0.06 → ★2, 0.15 → ★1) and <c>Night</c>
    /// (stand → bed → Enter → settlement → Enter → receipt card closed with E).
    /// </summary>
    internal static class WorldRigSteps
    {
        public static WorldProps World(this WorkshopRig rig) => rig.App.Workshop.WorldProps;

        public static void Ref(this WorkshopRig rig, string modelId)
        {
            var f = rig.Flow;
            Assert.IsTrue(f.TakeSheet().Accepted, "TakeSheet");
            foreach (var step in ModelCatalog.Find(modelId).Steps)
            {
                CommandResult r;
                switch (step.Kind)
                {
                    case FoldStepKind.Crease: r = f.Crease(step.Grab, step.Drop, step.Layers); break;
                    case FoldStepKind.Flip: r = f.Flip(); break;
                    default: r = f.Fold(step.Grab, step.Drop, step.Mountain, step.Layers); break;
                }
                Assert.IsTrue(r.Accepted, modelId + " step");
            }
            Assert.IsTrue(f.Finish().Accepted, "Finish");
            rig.Frame(new Origami.Runtime.Gameplay.InputFrame());
        }

        public static void Var(this WorkshopRig rig, double dy)
        {
            var f = rig.Flow;
            Assert.IsTrue(f.TakeSheet().Accepted, "Var take");
            Assert.IsTrue(f.Fold(new Vec2(-1, 1), new Vec2(-1, -1), false, 0).Accepted, "Var f1");
            Assert.IsTrue(f.Fold(new Vec2(-1, 0), new Vec2(-0.6, -0.8 + dy), false, 0).Accepted, "Var f2");
            Assert.IsTrue(f.Fold(new Vec2(1, 0), new Vec2(0.6, -0.8 + dy), false, 0).Accepted, "Var f3");
            Assert.IsTrue(f.Finish().Accepted, "Var finish");
            rig.Frame(new Origami.Runtime.Gameplay.InputFrame());
        }

        /// <summary>
        /// Stand up if seated, sleep at the bed, acknowledge the settlement, then close the quota receipt card (S3·S5·S7·S8, v3 A3-16)
        /// if one opened: the next morning (or the result screen when the run ended).
        /// </summary>
        public static void Night(this WorkshopRig rig)
        {
            if (rig.Mode == WorkshopMode.Seated) rig.Stand();
            rig.Place(-1.5, 1.5);
            rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.SleepConfirm, rig.Mode, "at the bed");
            rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Settlement, rig.Flow.Overlay);
            rig.Key(GameKeys.Enter);
            rig.CloseStories();
        }

        /// <summary>Viewport point of <paramref name="world"/> through the rig camera.</summary>
        public static Vector3 Viewport(this WorkshopRig rig, Vector3 world) => rig.Camera.WorldToViewportPoint(world);

        public static void AssertInView(Vector3 v, string what)
        {
            Assert.Greater(v.z, 0f, what + " in front of the camera");
            Assert.That(v.x, Is.InRange(0.02f, 0.98f), what + " viewport x");
            Assert.That(v.y, Is.InRange(0.02f, 0.98f), what + " viewport y");
        }

        public static bool Near(Color32 a, Color32 b, int tolerance = 12) =>
            Mathf.Abs(a.r - b.r) <= tolerance && Mathf.Abs(a.g - b.g) <= tolerance && Mathf.Abs(a.b - b.b) <= tolerance;
    }
}
