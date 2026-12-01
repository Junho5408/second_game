using System.IO;
using NUnit.Framework;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Content
{
    /// <summary>TestContent finds the game folders from both runners (dotnet: Core.Tests/bin/…; Unity: project root).</summary>
    public class TestContentTests
    {
        [Test]
        public void DS17_FindsGameFolderFromTestDirectory()
        {
            // Core exists in every checkout; the data folders (P02/P13) are found the same way.
            string core = TestContent.FindGameFolder("Core");
            Assert.IsTrue(Directory.Exists(core));
            StringAssert.Contains(Path.Combine("Assets", "Game", "Core"), core);
        }

        [Test]
        public void DS17_FindsBothLayouts()
        {
            string core = TestContent.FindGameFolder("Core");
            string game = Directory.GetParent(core).FullName;            // …/Assets/Game
            string assets = Directory.GetParent(game).FullName;          // …/Assets (Unity project = its parent)
            string unityProject = Directory.GetParent(assets).FullName;  // Unity layout start (Assets/Game/…)
            Assert.AreEqual(core, TestContent.FindGameFolder("Core", new[] { unityProject }));
            Assert.AreEqual(core, TestContent.FindGameFolder("Core", new[] { Path.Combine(unityProject, "Assets", "Game", "Core") }));
            if (Path.GetFileName(unityProject) == "Unity")
            {
                // dotnet layout: Games/SpiritDepths/Unity/Assets/Game/… seen from Games/SpiritDepths (and its Core.Tests/bin/…).
                string gameRoot = Directory.GetParent(unityProject).FullName;
                Assert.AreEqual(core, TestContent.FindGameFolder("Core", new[] { gameRoot }));
                Assert.AreEqual(core, TestContent.FindGameFolder("Core", new[] { Path.Combine(gameRoot, "Core.Tests", "bin", "Debug") }));
            }
        }

        [Test]
        public void DS17_MissingFolderThrowsWithTriedPaths()
        {
            var e = Assert.Throws<DirectoryNotFoundException>(() => TestContent.FindGameFolder("NoSuchFolder_P01"));
            StringAssert.Contains("NoSuchFolder_P01", e.Message);
            StringAssert.Contains("Tried:", e.Message);
            StringAssert.Contains(Path.Combine("Assets", "Game", "NoSuchFolder_P01"), e.Message);
            StringAssert.Contains(Path.Combine("Unity", "Assets", "Game", "NoSuchFolder_P01"), e.Message);
        }

        [Test]
        public void DS17_DataDirectoriesUseTheirOwnFolders()
        {
            // Review L-06: each property searches its own folder (works before and after P02/P13 add the data).
            AssertFolder(() => TestContent.ContentDir, TestContent.ContentFolder);
            AssertFolder(() => TestContent.ArtDir, TestContent.ArtFolder);
            AssertFolder(() => TestContent.AudioDir, TestContent.AudioFolder);
        }

        private static void AssertFolder(System.Func<string> dir, string folder)
        {
            string expected = folder.Replace('/', Path.DirectorySeparatorChar);
            string path;
            try
            {
                path = dir();
            }
            catch (DirectoryNotFoundException e)
            {
                StringAssert.Contains("Assets/Game/" + folder + " not found", e.Message);
                StringAssert.Contains(expected, e.Message);
                return;
            }
            Assert.IsTrue(path.EndsWith(expected, System.StringComparison.Ordinal), path);
            Assert.IsTrue(Directory.Exists(path));
        }

        [Test]
        public void DS17_ContentArtAudioFolderNames()
        {
            Assert.AreEqual("Data/Resources/Content", TestContent.ContentFolder);
            Assert.AreEqual("Art/Resources/Art", TestContent.ArtFolder);
            Assert.AreEqual("Audio/Resources/Audio", TestContent.AudioFolder);
        }
    }
}
