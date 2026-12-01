using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Tests.Support
{
    /// <summary>In-memory <see cref="IContentSource"/>. Starts as the valid <see cref="ContentFixture"/> unless <c>empty</c>.</summary>
    internal sealed class FixtureSource : IContentSource
    {
        private readonly Dictionary<string, string> _files = new Dictionary<string, string>(StringComparer.Ordinal);

        internal FixtureSource(bool empty = false)
        {
            if (empty) return;
            foreach (string name in ContentFiles.All) _files[name] = ContentFixture.Json(name);
        }

        public string Read(string fileName) => _files.TryGetValue(fileName, out string text) ? text : null;

        /// <summary>Replaces the whole file text (null deletes the file).</summary>
        internal FixtureSource Text(string file, string text)
        {
            if (text == null) _files.Remove(file);
            else _files[file] = text;
            return this;
        }

        internal FixtureSource Set(string file, string path, string rawValue)
        {
            _files[file] = JsonEdit.Set(_files[file], path, rawValue);
            return this;
        }

        internal FixtureSource Remove(string file, string path)
        {
            _files[file] = JsonEdit.Remove(_files[file], path);
            return this;
        }

        internal ContentDb Load(out IReadOnlyList<ContentError> errors) => ContentLoader.LoadUnchecked(this, out errors);

        internal static ContentDb ValidDb() => ContentLoader.Load(new FixtureSource());
    }
}
