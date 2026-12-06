using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Save
{
    /// <summary>
    /// The P10 codec behind <see cref="GameHost.Persistence"/> (IC-14a/IC-14b): <see cref="SaveCodec"/>,
    /// <see cref="ProfileCodec"/> and <see cref="RecordKeeper"/>. Stateless.
    /// </summary>
    public sealed class RunPersistence : IRunPersistence
    {
        /// <summary>
        /// null/empty → None (W3-06); a JSON object whose <c>saveVersion</c> is 1 → Resumable; anything else (another version,
        /// not JSON, no readable saveVersion) → Incompatible (delete only, no record — R-028). The whole text is parsed as
        /// JSON (<see cref="SaveCodec.PeekVersion"/>) but only <c>saveVersion</c> is read — the world is not decoded, so a v1
        /// save whose world is broken or cannot be resumed shows Resumable and fails at <see cref="GameHost.ContinueRun"/>
        /// with Corrupt.
        /// </summary>
        public SaveSlotStatus Probe(string runJson)
        {
            if (string.IsNullOrEmpty(runJson)) return SaveSlotStatus.None;
            return SaveCodec.PeekVersion(runJson) == SaveCodec.Version ? SaveSlotStatus.Resumable : SaveSlotStatus.Incompatible;
        }

        public string EncodeRun(World w) => SaveCodec.Encode(w);

        public LoadResult DecodeRun(string runJson, ContentDb db, RuleSet rules) => SaveCodec.Decode(runJson, db, rules);

        public Profile DecodeProfile(string json) => ProfileCodec.Decode(json);

        public string EncodeProfile(Profile p) => ProfileCodec.Encode(p);

        public void RecordRunEnd(Profile p, World w) => RecordKeeper.OnRunEnd(p, w);

        public void RecordAbandon(Profile p, World savedWorld) => RecordKeeper.OnAbandon(p, savedWorld);
    }
}
