namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// String storage of the save slot (run.json) and the profile (profile.json) — Core never touches files (IC-14a,
    /// CODING_CONVENTION §1.1). Runtime: FileSaveStore (P12); tests: <see cref="MemorySaveStore"/>.
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>The saved run; none → null.</summary>
        string ReadRun();

        void WriteRun(string json);

        void DeleteRun();

        bool HasRun { get; }

        /// <summary>The profile; none → null.</summary>
        string ReadProfile();

        void WriteProfile(string json);
    }
}
