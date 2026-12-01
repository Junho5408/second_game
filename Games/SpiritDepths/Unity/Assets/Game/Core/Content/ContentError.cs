namespace SpiritDepths.Core.Content
{
    /// <summary>
    /// One content problem. File = "species.json", Path = JSON path inside the file ("species[3].growth.hp", "" for the
    /// whole file). ToString() = "species.json species[3].growth.hp: message" (DS-0).
    /// </summary>
    public sealed class ContentError
    {
        public ContentError(string file, string path, string message)
        {
            File = file ?? "";
            Path = path ?? "";
            Message = message ?? "";
        }

        public string File { get; }
        public string Path { get; }
        public string Message { get; }

        public override string ToString() => Path.Length == 0 ? File + ": " + Message : File + " " + Path + ": " + Message;
    }
}
