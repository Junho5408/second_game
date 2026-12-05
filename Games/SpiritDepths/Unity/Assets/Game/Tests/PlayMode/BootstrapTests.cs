using System.Collections;
using NUnit.Framework;
using SpiritDepths.Runtime;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using UnityEngine.TestTools;

namespace SpiritDepths.Tests.PlayMode
{
    public class BootstrapTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        [UnityTest]
        public IEnumerator BootstrapCreatesCamera()
        {
            yield return null;
            Assert.IsNotNull(Camera.main, "Bootstrap should create a main camera");
            Assert.IsNotNull(GameObject.Find(Bootstrap.RootName), "Bootstrap root object missing");
        }

        /// <summary>
        /// AD-24: a test Boot replaces whatever app exists (also the one Bootstrap booted with AppOptions.Default) and keeps
        /// using the scene camera; the editor default store never points at persistentDataPath.
        /// </summary>
        [UnityTest]
        public IEnumerator TestBootReplacesTheBootstrapApp()
        {
            yield return null;
            GameApp before = GameApp.Current;
            GameApp app = GameApp.Boot(AppOptions.ForTests());
            Assert.AreSame(app, GameApp.Current);
            Assert.AreNotSame(before, app);
            yield return null;
            Assert.AreSame(app, GameApp.Current);
            Assert.IsTrue(before == null, "the previous app (if any) is gone");
            Assert.IsNotNull(Camera.main, "the board uses the scene camera");
            Assert.AreNotEqual(Application.persistentDataPath, FileSaveStore.DefaultRoot());
        }
    }
}
