using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using UnityEngine.TestTools;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// ShotTour (AD-25, IC-18): argument parsing and an editor run of every registered pose (the screen itself is captured
    /// only by the Windows player in the CI "screenshots" job, so no PNG is expected here).
    /// </summary>
    public class ShotTourTests
    {
        private string _dir;
        private GameObject _tourGo;

        [TearDown]
        public void TearDown()
        {
            if (_tourGo != null) UnityEngine.Object.Destroy(_tourGo);
            _tourGo = null;
            GameApp.Shutdown();
            if (_dir != null && Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void AD25_ParseArgument()
        {
            Assert.AreEqual("-origami-shots", ShotTour.Argument);
            Assert.AreEqual("out", ShotTour.ParseArgument(new[] { "game.exe", "-origami-shots", "out" }));
            Assert.IsNull(ShotTour.ParseArgument(new[] { "game.exe", "-origami-shots" }));
            Assert.IsNull(ShotTour.ParseArgument(new[] { "game.exe", "-origami-shots", "-logFile" }));
            Assert.IsNull(ShotTour.ParseArgument(new[] { "game.exe" }));
            Assert.IsNull(ShotTour.ParseArgument(null));
        }

        [UnityTest]
        public IEnumerator AD25_EditorTourVisitsEveryPoseAndWritesTheReport()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "ShotTourTests", Guid.NewGuid().ToString("N"));
            GameApp app = AppRig.Boot();
            int poses = app.Services.ShotPoses.Count;
            Assert.Greater(poses, 0);
            ShotTour tour = ShotTour.Begin(app, _dir, quitWhenDone: false);
            _tourGo = tour.gameObject;
            for (int i = 0; i < 400 && !tour.IsDone; i++) yield return null;
            Assert.IsTrue(tour.IsDone, "finished within 400 frames");
            Assert.AreEqual("ok", tour.Result.status, tour.Result.error);
            Assert.AreEqual(0, tour.Result.exitCode);
            Assert.AreEqual(poses, tour.Result.shots.Count);
            Assert.AreEqual(GameApp.BoardPose, tour.Result.shots[0].name);
            Assert.IsTrue(File.Exists(Path.Combine(_dir, ShotTour.ReportFile)));
            if (app.Services.Host != null) Assert.IsNotNull(app.Services.Host.Session, "the board pose has a run");
        }
    }
}
