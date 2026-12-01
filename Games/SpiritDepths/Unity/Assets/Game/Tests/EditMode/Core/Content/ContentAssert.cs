using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Content
{
    /// <summary>Assertions over content errors.</summary>
    internal static class ContentAssert
    {
        /// <summary>
        /// Applies one change to the valid fixture (raw "-" removes the path) and asserts that loading reports an error in
        /// <paramref name="errorFile"/> at <paramref name="errorPath"/> whose message contains <paramref name="messagePart"/>.
        /// </summary>
        internal static void Reports(string file, string path, string raw, string errorFile, string errorPath, string messagePart)
        {
            var src = new FixtureSource();
            if (raw == "-") src.Remove(file, path);
            else src.Set(file, path, raw);
            src.Load(out IReadOnlyList<ContentError> errors);
            Has(errors, errorFile, errorPath, messagePart);
        }

        internal static void Has(IReadOnlyList<ContentError> errors, string file, string path, string messagePart)
        {
            string fileName = file + ".json";
            foreach (ContentError e in errors)
            {
                if (e.File == fileName && e.Path == path && e.Message.Contains(messagePart)) return;
            }
            Assert.Fail("expected error \"" + fileName + " " + path + ": …" + messagePart + "…\" but got:\n" + Describe(errors));
        }

        internal static string Describe(IReadOnlyList<ContentError> errors)
        {
            var sb = new StringBuilder();
            foreach (ContentError e in errors) sb.Append(e).Append('\n');
            return errors.Count == 0 ? "(no errors)" : sb.ToString();
        }
    }
}
