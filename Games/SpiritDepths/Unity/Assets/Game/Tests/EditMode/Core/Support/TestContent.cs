using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Tests.Support
{
    /// <summary>
    /// The only place where tests read files (CODING_CONVENTION §2). Finds the game's data folders on disk for both runners:
    /// dotnet starts in Core.Tests/bin/… (walks up to Games/SpiritDepths and looks in Unity/Assets/Game/…),
    /// Unity EditMode starts in the project root (Assets/Game/…). Search starts at
    /// TestContext.CurrentContext.TestDirectory and the current directory and walks up every parent (DS-17).
    /// </summary>
    internal static class TestContent
    {
        internal const string ContentFolder = "Data/Resources/Content";
        internal const string ArtFolder = "Art/Resources/Art";
        internal const string AudioFolder = "Audio/Resources/Audio";

        private static readonly Lazy<ContentDb> LazyDb = new Lazy<ContentDb>(() => ContentLoader.Load(new DiskSource(ContentDir)));

        /// <summary>Real content (P02 files), loaded once and shared. Throws ContentException when the data is invalid.</summary>
        internal static ContentDb Db => LazyDb.Value;

        internal static string ContentDir => FindGameFolder(ContentFolder);
        internal static string ArtDir => FindGameFolder(ArtFolder);
        internal static string AudioDir => FindGameFolder(AudioFolder);

        /// <summary>Content file text ("species" → species.json), null when absent.</summary>
        internal static string ReadContent(string name) => ReadIfExists(Path.Combine(ContentDir, name + ".json"));

        /// <summary>Art file text ("creatures" → creatures.json), null when absent.</summary>
        internal static string ReadArt(string name) => ReadIfExists(Path.Combine(ArtDir, name + ".json"));

        /// <summary>Audio file text ("sfx" → sfx.json), null when absent.</summary>
        internal static string ReadAudio(string name) => ReadIfExists(Path.Combine(AudioDir, name + ".json"));

        /// <summary>
        /// Absolute path of Assets/Game/&lt;relative&gt;. Throws <see cref="DirectoryNotFoundException"/> listing every path tried.
        /// </summary>
        internal static string FindGameFolder(string relative)
        {
            return FindGameFolder(relative, StartDirectories());
        }

        internal static string FindGameFolder(string relative, IEnumerable<string> startDirectories)
        {
            string rel = relative.Replace('/', Path.DirectorySeparatorChar);
            var tried = new List<string>();
            foreach (string start in startDirectories)
            {
                if (string.IsNullOrEmpty(start)) continue;
                DirectoryInfo dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string[] candidates =
                    {
                        Path.Combine(dir.FullName, "Unity", "Assets", "Game", rel),
                        Path.Combine(dir.FullName, "Assets", "Game", rel),
                    };
                    foreach (string c in candidates)
                    {
                        if (tried.Contains(c)) continue;
                        tried.Add(c);
                        if (Directory.Exists(c)) return c;
                    }
                    dir = dir.Parent;
                }
            }
            var sb = new StringBuilder();
            sb.Append("TestContent: folder Assets/Game/").Append(relative).Append(" not found. Tried:");
            foreach (string t in tried) sb.Append('\n').Append(t);
            throw new DirectoryNotFoundException(sb.ToString());
        }

        private static IEnumerable<string> StartDirectories()
        {
            yield return TestContext.CurrentContext.TestDirectory;
            yield return Directory.GetCurrentDirectory();
        }

        // Bytes → UTF-8 without BOM stripping, so a BOM reaches the loader and is reported (DS-0).
        private static string ReadIfExists(string path) => File.Exists(path) ? new UTF8Encoding(false).GetString(File.ReadAllBytes(path)) : null;

        private sealed class DiskSource : IContentSource
        {
            private readonly string _dir;

            internal DiskSource(string dir)
            {
                _dir = dir;
            }

            public string Read(string fileName) => ReadIfExists(Path.Combine(_dir, fileName + ".json"));
        }
    }
}
