using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using UnityEngine.TestTools;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// FileSaveStore write order and recovery (ARCHITECTURE §8, AD-34, W2-05, W3-04, W3-05) in a temporary folder under
    /// temporaryCachePath (never persistentDataPath), deleted in TearDown. Failures are produced in a way that also fails as root
    /// on Linux CI: a folder where run.json should be, or an injected failing file operation.
    /// </summary>
    public class FileSaveStoreTests
    {
        private string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "FileSaveStoreTests", Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private string Run => Path.Combine(_dir, "run.json");
        private string Tmp => Run + ".tmp";
        private string Bak => Run + ".bak";

        private static void Write(string path, string text) => File.WriteAllText(path, text, new UTF8Encoding(false));

        private static string Read(string path) => File.ReadAllText(path, new UTF8Encoding(false));

        [Test]
        public void AD24_EditorDefaultRootIsTemporaryCacheEditorSave()
        {
            Assert.IsTrue(Application.isEditor);
            Assert.AreEqual(Path.Combine(Application.temporaryCachePath, "EditorSave"), FileSaveStore.DefaultRoot());
            Assert.AreNotEqual(Application.persistentDataPath, FileSaveStore.DefaultRoot());
        }

        [Test]
        public void AD34_ConstructorCreatesTheFolder()
        {
            var store = new FileSaveStore(_dir);
            Assert.IsTrue(Directory.Exists(_dir));
            Assert.AreEqual(_dir, store.RootDirectory);
            Assert.IsFalse(store.HasRun);
            Assert.IsNull(store.ReadRun());
            Assert.IsNull(store.ReadProfile());
            Assert.AreEqual(0, store.WarningCount);
        }

        [Test]
        public void AD34_NewWriteCreatesTargetWithoutTmp()
        {
            var store = new FileSaveStore(_dir);
            store.WriteRun("{\"a\":1}");
            Assert.IsTrue(store.HasRun);
            Assert.AreEqual("{\"a\":1}", Read(Run));
            Assert.AreEqual("{\"a\":1}", store.ReadRun());
            Assert.IsFalse(File.Exists(Tmp));
            Assert.IsFalse(File.Exists(Bak));
        }

        [Test]
        public void AD34_OverwriteReplacesContent()
        {
            var store = new FileSaveStore(_dir);
            store.WriteRun("first");
            store.WriteRun("second");
            Assert.AreEqual("second", store.ReadRun());
            Assert.IsFalse(File.Exists(Tmp));
            Assert.IsFalse(File.Exists(Bak));
            Assert.AreEqual(0, store.WarningCount);
        }

        [Test]
        public void AD34_Utf8WithoutBomRoundTrip()
        {
            var store = new FileSaveStore(_dir);
            store.WriteProfile("{\"이름\":\"불씨톨\"}");
            byte[] bytes = File.ReadAllBytes(Path.Combine(_dir, "profile.json"));
            Assert.IsFalse(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "no BOM");
            Assert.AreEqual("{\"이름\":\"불씨톨\"}", store.ReadProfile());
        }

        [Test]
        public void AD34_LeftoverTmpIsDeletedAtConstruction()
        {
            Directory.CreateDirectory(_dir);
            Write(Run, "complete");
            Write(Tmp, "half writ");
            var store = new FileSaveStore(_dir);
            Assert.IsFalse(File.Exists(Tmp), "interrupted write is not trusted");
            Assert.AreEqual("complete", store.ReadRun());
        }

        [Test]
        public void AD34_OnlyBakIsRestored()
        {
            Directory.CreateDirectory(_dir);
            Write(Bak, "last complete");
            Write(Tmp, "partial");
            var store = new FileSaveStore(_dir);
            Assert.AreEqual("last complete", store.ReadRun());
            Assert.IsTrue(store.HasRun);
            Assert.IsFalse(File.Exists(Bak));
            Assert.IsFalse(File.Exists(Tmp));
        }

        [Test]
        public void AD34_TargetAndBakKeepsTargetDeletesBak()
        {
            Directory.CreateDirectory(_dir);
            Write(Run, "new");
            Write(Bak, "old");
            var store = new FileSaveStore(_dir);
            Assert.AreEqual("new", store.ReadRun());
            Assert.IsFalse(File.Exists(Bak));
        }

        [Test]
        public void AD34_ProfileIsRecoveredToo()
        {
            Directory.CreateDirectory(_dir);
            string profile = Path.Combine(_dir, "profile.json");
            Write(profile + ".bak", "p");
            var store = new FileSaveStore(_dir);
            Assert.AreEqual("p", store.ReadProfile());
        }

        [Test]
        public void W3_05_WriteOntoAFolderWarnsOnceAndNeverThrows()
        {
            Directory.CreateDirectory(Run);   // a folder where run.json must go: Move fails on every platform, also as root
            var store = new FileSaveStore(_dir);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[FileSaveStore\] write failed"));
            Assert.DoesNotThrow(() => store.WriteRun("x"));
            Assert.DoesNotThrow(() => store.WriteRun("y"));
            Assert.AreEqual(1, store.WarningCount, "one warning per kind");
            Assert.AreEqual(2, store.FailureCount);
            Assert.IsFalse(File.Exists(Tmp), "the .tmp of a failed write is removed");
            Assert.IsNull(store.ReadRun());
            Assert.IsFalse(store.HasRun);
            Assert.IsTrue(Directory.Exists(Run), "nothing else was touched");
        }

        [Test]
        public void AD34_FallbackPathWhenReplaceIsUnsupported()
        {
            var fs = new FaultyFileSystem { ReplaceError = new PlatformNotSupportedException("no Replace here") };
            var store = new FileSaveStore(_dir, fs);
            store.WriteRun("old");
            store.WriteRun("new");
            Assert.AreEqual(1, fs.ReplaceCalls);
            Assert.AreEqual("new", store.ReadRun());
            Assert.IsFalse(File.Exists(Bak));
            Assert.IsFalse(File.Exists(Tmp));
            Assert.AreEqual(0, store.WarningCount, "the fallback is not a failure");
        }

        [Test]
        public void AD34_FallbackDeletesALeftoverBakFirst()
        {
            var fs = new FaultyFileSystem { ReplaceError = new IOException("replace failed") };
            var store = new FileSaveStore(_dir, fs);
            store.WriteRun("old");
            Write(Bak, "stale");
            store.WriteRun("new");
            Assert.AreEqual("new", store.ReadRun());
            Assert.IsFalse(File.Exists(Bak));
        }

        [Test]
        public void W3_04_FallbackRollsBackWhenTheSecondMoveFails()
        {
            var fs = new FaultyFileSystem
            {
                ReplaceError = new IOException("replace failed"),
                FailMove = (src, dst) => src.EndsWith(".tmp", StringComparison.Ordinal) && File.Exists(dst + ".bak"),
            };
            var store = new FileSaveStore(_dir, fs);
            store.WriteRun("old");   // first write: plain Move tmp → target (no .bak yet), succeeds
            LogAssert.Expect(LogType.Warning, new Regex(@"\[FileSaveStore\] write failed"));
            store.WriteRun("new");   // target → .bak ok, tmp → target fails → .bak moved back
            Assert.AreEqual("old", store.ReadRun(), "the previous save is back in place");
            Assert.IsTrue(store.HasRun, "a New Run would still record the abandon");
            Assert.IsFalse(File.Exists(Bak));
            Assert.IsFalse(File.Exists(Tmp));
            Assert.AreEqual(1, store.WarningCount);
        }

        [Test]
        public void W3_04_DeleteRunAlsoDeletesBak()
        {
            Directory.CreateDirectory(_dir);
            var store = new FileSaveStore(_dir);
            store.WriteRun("save");
            Write(Bak, "older");   // e.g. left by a crash between ③'s steps
            store.DeleteRun();
            Assert.IsFalse(File.Exists(Run));
            Assert.IsFalse(File.Exists(Bak));
            Assert.IsFalse(store.HasRun);
            var reopened = new FileSaveStore(_dir);
            Assert.IsFalse(reopened.HasRun, "a deleted save does not come back at the next start");
        }

        [Test]
        public void L1_DeleteRunKeepsTheSaveWhenTheBakCannotBeDeleted()
        {
            // Review L1: deleting the target first and then failing on the .bak would let the next start restore the older .bak.
            var fs = new FaultyFileSystem { FailDelete = path => path.EndsWith(".bak", StringComparison.Ordinal) };
            var store = new FileSaveStore(_dir, fs);
            store.WriteRun("current");
            Write(Bak, "older");
            LogAssert.Expect(LogType.Warning, new Regex(@"\[FileSaveStore\] delete failed"));
            store.DeleteRun();
            Assert.AreEqual("current", store.ReadRun(), "the target is kept while its .bak cannot go");
            var reopened = new FileSaveStore(_dir);
            Assert.AreEqual("current", reopened.ReadRun(), "never the older .bak");
        }

        [Test]
        public void L1_DeleteRunRemovesBakFirst()
        {
            var deleted = new System.Collections.Generic.List<string>();
            var fs = new FaultyFileSystem { FailDelete = path => { deleted.Add(Path.GetFileName(path)); return false; } };
            var store = new FileSaveStore(_dir, fs);
            store.WriteRun("save");
            deleted.Clear();
            store.DeleteRun();
            CollectionAssert.AreEqual(new[] { "run.json.bak", "run.json.tmp", "run.json" }, deleted);
            Assert.IsFalse(store.HasRun);
        }

        [Test]
        public void W3_04_DeleteProfileAlsoDeletesBak()
        {
            var store = new FileSaveStore(_dir);
            store.WriteProfile("p");
            string profile = Path.Combine(_dir, "profile.json");
            Write(profile + ".bak", "older");
            store.DeleteProfile();
            Assert.IsFalse(File.Exists(profile));
            Assert.IsFalse(File.Exists(profile + ".bak"));
            Assert.IsNull(new FileSaveStore(_dir).ReadProfile());
        }

        [Test]
        public void AD34_ReadFailureReturnsNullWithAWarning()
        {
            var fs = new FaultyFileSystem { ReadError = new UnauthorizedAccessException("denied") };
            var store = new FileSaveStore(_dir, fs);
            store.WriteRun("x");
            LogAssert.Expect(LogType.Warning, new Regex(@"\[FileSaveStore\] read failed"));
            Assert.IsNull(store.ReadRun());
            Assert.IsNull(store.ReadProfile());
            Assert.AreEqual(1, store.WarningCount);
        }

        [Test]
        public void AD34_ArgumentErrors()
        {
            Assert.Throws<ArgumentException>(() => new FileSaveStore(""));
            Assert.Throws<ArgumentNullException>(() => new FileSaveStore(_dir, null));
            var store = new FileSaveStore(_dir);
            Assert.Throws<ArgumentNullException>(() => store.WriteRun(null));
        }

        /// <summary>The real disk with injectable failures.</summary>
        private sealed class FaultyFileSystem : ISaveFileSystem
        {
            private readonly DiskSaveFileSystem _disk = new DiskSaveFileSystem();

            public Exception ReplaceError;
            public Exception ReadError;
            public Func<string, string, bool> FailMove;
            public Func<string, bool> FailDelete;
            public int ReplaceCalls;

            public bool FileExists(string path) => _disk.FileExists(path);

            public string ReadAllText(string path)
            {
                if (ReadError != null) throw ReadError;
                return _disk.ReadAllText(path);
            }

            public void WriteAllText(string path, string text) => _disk.WriteAllText(path, text);

            public void Replace(string source, string destination)
            {
                ReplaceCalls++;
                if (ReplaceError != null) throw ReplaceError;
                _disk.Replace(source, destination);
            }

            public void Move(string source, string destination)
            {
                if (FailMove != null && FailMove(source, destination)) throw new IOException("injected move failure");
                _disk.Move(source, destination);
            }

            public void Delete(string path)
            {
                if (FailDelete != null && FailDelete(path)) throw new IOException("injected delete failure");
                _disk.Delete(path);
            }

            public void CreateDirectory(string path) => _disk.CreateDirectory(path);
        }
    }
}
