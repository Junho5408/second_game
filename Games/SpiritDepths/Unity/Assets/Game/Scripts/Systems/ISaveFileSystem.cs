namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// The file operations <see cref="FileSaveStore"/> uses (default <see cref="DiskSaveFileSystem"/>). A seam for the failure-path
    /// tests (W3-04/W3-05): CI runs as root in a Linux container where read-only files do not fail, so tests inject a failing
    /// operation instead. Implementations throw the same exceptions as <c>System.IO.File</c>.
    /// </summary>
    public interface ISaveFileSystem
    {
        bool FileExists(string path);

        string ReadAllText(string path);

        /// <summary>UTF-8 without BOM.</summary>
        void WriteAllText(string path, string text);

        /// <summary>= File.Replace(source, destination, null) (destination exists).</summary>
        void Replace(string source, string destination);

        /// <summary>= File.Move(source, destination) (destination must not exist).</summary>
        void Move(string source, string destination);

        /// <summary>= File.Delete (no error when missing).</summary>
        void Delete(string path);

        void CreateDirectory(string path);
    }
}
