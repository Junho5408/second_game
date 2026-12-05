using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// Save/record codec used by <see cref="GameHost"/> (IC-14a, AD-30). Default <see cref="NullRunPersistence"/>; P10 installs
    /// RunPersistence through <c>HostWiring.InstallPersistence</c>. Every implementation returns None from
    /// <see cref="Probe"/> for null or empty text (W3-06).
    /// </summary>
    public interface IRunPersistence
    {
        /// <param name="runJson">May be null (no save).</param>
        SaveSlotStatus Probe(string runJson);

        /// <summary>null = do not write.</summary>
        string EncodeRun(World w);

        LoadResult DecodeRun(string runJson, ContentDb db, RuleSet rules);

        /// <summary>null or unreadable → a new <see cref="Profile"/>.</summary>
        Profile DecodeProfile(string json);

        /// <summary>null = do not write.</summary>
        string EncodeProfile(Profile p);

        /// <summary>Victory or defeat (R-027).</summary>
        void RecordRunEnd(Profile p, World w);

        /// <summary>Abandon (R-028): the saved run is replaced by a new run.</summary>
        void RecordAbandon(Profile p, World savedWorld);
    }
}
