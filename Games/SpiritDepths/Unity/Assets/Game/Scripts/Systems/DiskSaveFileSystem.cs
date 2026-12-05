using System.IO;
using System.Text;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary><see cref="ISaveFileSystem"/> on the real disk (System.IO; netstandard2.1 has no File.Move overwrite).</summary>
    public sealed class DiskSaveFileSystem : ISaveFileSystem
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public bool FileExists(string path) => File.Exists(path);

        public string ReadAllText(string path) => File.ReadAllText(path, Utf8NoBom);

        public void WriteAllText(string path, string text) => File.WriteAllText(path, text, Utf8NoBom);

        public void Replace(string source, string destination) => File.Replace(source, destination, null);

        public void Move(string source, string destination) => File.Move(source, destination);

        public void Delete(string path) => File.Delete(path);

        public void CreateDirectory(string path) => Directory.CreateDirectory(path);
    }
}
