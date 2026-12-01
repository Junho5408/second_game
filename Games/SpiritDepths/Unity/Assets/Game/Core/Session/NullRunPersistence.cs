using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    /// <summary>Default persistence before P10: saves nothing, records nothing. Stateless.</summary>
    public sealed class NullRunPersistence : IRunPersistence
    {
        /// <summary>Always None.</summary>
        public SaveSlotStatus Probe(string runJson) => SaveSlotStatus.None;

        /// <summary>Always null (nothing is written).</summary>
        public string EncodeRun(World w) => null;

        public LoadResult DecodeRun(string runJson, ContentDb db, RuleSet rules) =>
            LoadResult.Failure(LoadError.Corrupt, 0, "persistence not installed");

        /// <summary>Always a new profile.</summary>
        public Profile DecodeProfile(string json) => new Profile();

        /// <summary>Always null (nothing is written).</summary>
        public string EncodeProfile(Profile p) => null;

        public void RecordRunEnd(Profile p, World w)
        {
        }

        public void RecordAbandon(Profile p, World savedWorld)
        {
        }
    }
}
