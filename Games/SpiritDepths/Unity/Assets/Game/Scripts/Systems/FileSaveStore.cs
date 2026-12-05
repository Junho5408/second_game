using System;
using System.Collections.Generic;
using System.IO;
using SpiritDepths.Core.Session;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// <see cref="ISaveStore"/> on files (ARCHITECTURE §8, AD-34, IC-18): <c>run.json</c> and <c>profile.json</c> in
    /// <see cref="RootDirectory"/>.
    /// <para><b>Write</b>: ① the whole text to <c>&lt;name&gt;.json.tmp</c> (UTF-8, no BOM) → ② target exists ? File.Replace(tmp,
    /// target) : File.Move(tmp, target) → ③ if ② threw IOException / PlatformNotSupportedException on an existing target: delete a
    /// leftover <c>.bak</c>, Move(target → .bak), Move(tmp → target), Delete(.bak). The target is never deleted first, so a
    /// complete copy (target or .bak) exists at every moment (W2-05). If a later step of ③ fails, .bak is moved back to the
    /// target before giving up (W3-04).</para>
    /// <para><b>Constructor recovery</b> (per name): no target + .bak → .bak becomes the target; target + .bak → .bak deleted;
    /// then a leftover .tmp is deleted (an interrupted write — its content is not trusted).</para>
    /// <para><b>Errors</b>: IOException / UnauthorizedAccessException never leave this class. One Debug.LogWarning per kind
    /// (create, recover, read, write, delete, cleanup); a failed write keeps the previous file, a failed read returns null
    /// (= no save / no profile).</para>
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        public const string RunName = "run";
        public const string ProfileName = "profile";
        public const string EditorFolder = "EditorSave";

        private readonly ISaveFileSystem _fs;
        private readonly HashSet<string> _warned = new HashSet<string>(StringComparer.Ordinal);

        public FileSaveStore(string rootDirectory)
            : this(rootDirectory, new DiskSaveFileSystem())
        {
        }

        /// <summary>Test seam (W3-05): the same store over another <see cref="ISaveFileSystem"/>.</summary>
        public FileSaveStore(string rootDirectory, ISaveFileSystem fileSystem)
        {
            if (string.IsNullOrEmpty(rootDirectory)) throw new ArgumentException("root directory required", nameof(rootDirectory));
            _fs = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
            RootDirectory = rootDirectory;
            try
            {
                _fs.CreateDirectory(rootDirectory);
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("create", e);
            }
            Recover(RunName);
            Recover(ProfileName);
        }

        /// <summary>Editor (incl. PlayMode tests): temporaryCachePath/EditorSave; player: persistentDataPath (AD-24).</summary>
        public static FileSaveStore Default() => new FileSaveStore(DefaultRoot());

        public static string DefaultRoot() =>
            Application.isEditor ? Path.Combine(Application.temporaryCachePath, EditorFolder) : Application.persistentDataPath;

        public string RootDirectory { get; }

        /// <summary>Warnings logged (at most one per kind).</summary>
        public int WarningCount { get; private set; }

        /// <summary>Every swallowed I/O failure (also the ones that did not log again).</summary>
        public int FailureCount { get; private set; }

        /// <summary>Full path of "&lt;name&gt;.json".</summary>
        public string PathOf(string name) => Path.Combine(RootDirectory, name + ".json");

        public bool HasRun => Exists(PathOf(RunName));

        /// <summary>None or unreadable → null.</summary>
        public string ReadRun() => Read(RunName);

        public void WriteRun(string json) => Write(RunName, json);

        /// <summary>Deletes run.json and its .bak (W3-04: a .bak would otherwise bring the deleted save back at the next start).</summary>
        public void DeleteRun() => Delete(RunName);

        /// <summary>None or unreadable → null.</summary>
        public string ReadProfile() => Read(ProfileName);

        public void WriteProfile(string json) => Write(ProfileName, json);

        /// <summary>Deletes profile.json and its .bak.</summary>
        public void DeleteProfile() => Delete(ProfileName);

        // ------------------------------------------------------------------ private

        private string Read(string name)
        {
            string target = PathOf(name);
            try
            {
                return _fs.FileExists(target) ? _fs.ReadAllText(target) : null;
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("read", e);
                return null;
            }
        }

        private void Write(string name, string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            string target = PathOf(name);
            string tmp = target + ".tmp";
            string bak = target + ".bak";

            // ① everything into .tmp
            try
            {
                _fs.WriteAllText(tmp, json);
            }
            catch (Exception e) when (IsIoError(e))
            {
                TryDelete(tmp);
                Warn("write", e);
                return;
            }

            // ② replace or move
            bool existed = false;
            try
            {
                existed = _fs.FileExists(target);
                if (existed) _fs.Replace(tmp, target);
                else _fs.Move(tmp, target);
                return;
            }
            catch (Exception e) when (IsIoError(e) || e is PlatformNotSupportedException)
            {
                if (!existed || e is UnauthorizedAccessException)
                {
                    TryDelete(tmp);
                    Warn("write", e);
                    return;
                }
            }

            // ③ fallback: target → .bak, tmp → target, delete .bak
            bool movedToBak = false;
            try
            {
                if (_fs.FileExists(bak)) _fs.Delete(bak);
                _fs.Move(target, bak);
                movedToBak = true;
                _fs.Move(tmp, target);
            }
            catch (Exception e) when (IsIoError(e))
            {
                if (movedToBak) RollBack(target, bak);
                TryDelete(tmp);
                Warn("write", e);
                return;
            }
            try
            {
                _fs.Delete(bak);
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("cleanup", e);   // target is complete; the constructor deletes the .bak next time
            }
        }

        private void RollBack(string target, string bak)
        {
            try
            {
                if (!_fs.FileExists(target) && _fs.FileExists(bak)) _fs.Move(bak, target);
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("rollback", e);   // the .bak stays; the constructor restores it next time
            }
        }

        /// <summary>
        /// .bak first, then .tmp, then the target, each on its own (review L1). If the .bak cannot be deleted the target is kept:
        /// otherwise the next start's recovery would bring an older save back. A failed .tmp delete does not matter (a .tmp is
        /// never trusted).
        /// </summary>
        private void Delete(string name)
        {
            string target = PathOf(name);
            try
            {
                _fs.Delete(target + ".bak");
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("delete", e);
                return;
            }
            try
            {
                _fs.Delete(target + ".tmp");
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("cleanup", e);
            }
            try
            {
                _fs.Delete(target);
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("delete", e);
            }
        }

        private void Recover(string name)
        {
            string target = PathOf(name);
            string bak = target + ".bak";
            string tmp = target + ".tmp";
            try
            {
                bool hasTarget = _fs.FileExists(target);
                bool hasBak = _fs.FileExists(bak);
                if (!hasTarget && hasBak) _fs.Move(bak, target);   // the last completed save
                else if (hasTarget && hasBak) _fs.Delete(bak);
                if (_fs.FileExists(tmp)) _fs.Delete(tmp);          // interrupted write
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("recover", e);
            }
        }

        private bool Exists(string path)
        {
            try
            {
                return _fs.FileExists(path);
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("read", e);
                return false;
            }
        }

        private void TryDelete(string path)
        {
            try
            {
                if (_fs.FileExists(path)) _fs.Delete(path);
            }
            catch (Exception e) when (IsIoError(e))
            {
                Warn("cleanup", e);
            }
        }

        private static bool IsIoError(Exception e) => e is IOException || e is UnauthorizedAccessException;

        private void Warn(string kind, Exception e)
        {
            FailureCount++;
            if (!_warned.Add(kind)) return;
            WarningCount++;
            Debug.LogWarning("[FileSaveStore] " + kind + " failed in " + RootDirectory + ": " + e.GetType().Name + ": " + e.Message);
        }
    }
}
