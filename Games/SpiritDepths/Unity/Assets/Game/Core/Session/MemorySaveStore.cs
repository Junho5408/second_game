using System;

namespace SpiritDepths.Core.Session
{
    /// <summary>In-memory <see cref="ISaveStore"/> for tests and PlayMode (AppOptions.ForTests). Counts run writes.</summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        private string _run;
        private string _profile;

        /// <summary>Number of <see cref="WriteRun"/> calls.</summary>
        public int RunWrites { get; private set; }

        public bool HasRun => _run != null;

        /// <summary>none → null.</summary>
        public string ReadRun() => _run;

        public void WriteRun(string json)
        {
            _run = json ?? throw new ArgumentNullException(nameof(json));
            RunWrites++;
        }

        public void DeleteRun() => _run = null;

        /// <summary>none → null.</summary>
        public string ReadProfile() => _profile;

        public void WriteProfile(string json) => _profile = json ?? throw new ArgumentNullException(nameof(json));
    }
}
