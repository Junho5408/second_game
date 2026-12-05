using System;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    /// <summary>Result of loading a save (IC-14a, AD-30). Session defines it, Save (P10) creates it (Save → Session only).</summary>
    public sealed class LoadResult
    {
        private LoadResult(LoadError error, int foundVersion, World world, string message)
        {
            Error = error;
            FoundVersion = foundVersion;
            World = world;
            Message = message;
        }

        /// <summary>Error == None and World != null.</summary>
        public bool Ok => Error == LoadError.None && World != null;

        public LoadError Error { get; }

        /// <summary>saveVersion read from the header; unreadable → 0.</summary>
        public int FoundVersion { get; }

        /// <summary>Only when <see cref="Ok"/>, otherwise null.</summary>
        public World World { get; }

        /// <summary>Diagnostic text (English, logs and tests); none → null.</summary>
        public string Message { get; }

        /// <summary><paramref name="w"/> null → <see cref="ArgumentNullException"/>.</summary>
        public static LoadResult Success(World w, int foundVersion) =>
            new LoadResult(LoadError.None, foundVersion, w ?? throw new ArgumentNullException(nameof(w)), null);

        /// <summary><paramref name="error"/> == None → <see cref="ArgumentException"/>.</summary>
        /// <param name="message">May be null.</param>
        public static LoadResult Failure(LoadError error, int foundVersion, string message)
        {
            if (error == LoadError.None) throw new ArgumentException("a failure needs an error", nameof(error));
            return new LoadResult(error, foundVersion, null, message);
        }
    }
}
