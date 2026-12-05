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
        /// AD-24: a test Boot replaces an existing app (the one Bootstrap booted at play-mode start is usually gone by now — other
        /// fixtures' TearDown shut it down — so this test boots the app to replace itself, review L4) and keeps using the scene
        /// camera; the editor default store never points at persistentDataPath.
        /// </summary>
        [UnityTest]
        public IEnumerator TestBootReplacesAnExistingApp()
        {
            yield return null;
            GameApp before = GameApp.Boot(AppOptions.ForTests());
            Assert.IsNotNull(before);
            GameApp app = GameApp.Boot(AppOptions.ForTests());
            Assert.AreSame(app, GameApp.Current);
            Assert.AreNotSame(before, app);
            yield return null;
            Assert.AreSame(app, GameApp.Current);
            Assert.IsTrue(before == null, "the replaced app is destroyed");
            Assert.IsNotNull(Camera.main, "the board uses the scene camera");
            Assert.AreNotEqual(Application.persistentDataPath, FileSaveStore.DefaultRoot());
        }
    }
}
