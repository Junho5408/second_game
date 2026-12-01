using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>P02: the 15 real content files load without errors (DS-0, DS-16) and follow the file conventions.</summary>
    public class ContentDataLoadTests
    {
        [Test]
        public void P02_RealContentLoadsWithZeroErrors()
        {
            ContentLoader.LoadUnchecked(new DiskSource(), out IReadOnlyList<ContentError> errors);
            var lines = new List<string>();
            foreach (ContentError e in errors) lines.Add(e.ToString());
            Assert.AreEqual(0, errors.Count, string.Join("\n", lines));
            Assert.DoesNotThrow(() => ContentLoader.Load(new DiskSource()));
            Assert.IsNotNull(TestContent.Db);
        }

        [Test]
        public void DS16_Counts()
        {
            ContentDb db = TestContent.Db;
            Assert.AreEqual(6, db.ElementList.Count);
            Assert.AreEqual(16, db.SpeciesList.Count);
            Assert.AreEqual(31, db.MoveList.Count);
            Assert.AreEqual(11, db.StatusList.Count);
            Assert.AreEqual(20, db.ItemList.Count);
            Assert.AreEqual(4, db.TrapList.Count);
            Assert.AreEqual(8, db.Names.DewColors.Count);
            Assert.AreEqual(8, db.Names.CharmGlyphs.Count);
            Assert.AreEqual(10, db.Floors.Count);
            Assert.AreEqual(2, db.Regions.Count);
            Assert.AreEqual(9, db.RoomTypes.Count);
            Assert.AreEqual(2, db.Bosses.Count);
            Assert.AreEqual(12, db.Guides.Count);
        }

        [TestCaseSource(nameof(FileNames))]
        public void DS0_FileIsUtf8WithoutBomAndVersionIsFirstKey(string file)
        {
            string text = TestContent.ReadContent(file);
            Assert.IsNotNull(text, file + ".json missing");
            Assert.IsNotEmpty(text, file + ".json is empty");
            Assert.AreNotEqual('\uFEFF', text[0], file + ".json starts with a BOM");
            // DS-0: the root object's first key is "version" with value 1 (whitespace-insensitive). Line endings are not part of DS-0.
            Assert.IsTrue(VersionFirstKey.IsMatch(text), file + ".json: first key must be \"version\": 1");
        }

        private static readonly Regex VersionFirstKey = new Regex(@"^\s*\{\s*""version""\s*:\s*1\s*,", RegexOptions.CultureInvariant);

        private static IEnumerable<string> FileNames() => ContentFiles.All;

        /// <summary>IP principle (GAME_DESIGN): every display name is the Korean original — no Latin letters.</summary>
        [Test]
        public void P02_DisplayNamesAreKoreanOriginals()
        {
            ContentDb db = TestContent.Db;
            var names = new List<string>();
            foreach (ElementDef e in db.ElementList) names.Add(e.Name);
            foreach (SpeciesDef s in db.SpeciesList) names.Add(s.Name);
            foreach (MoveDef m in db.MoveList) names.Add(m.Name);
            foreach (StatusDef s in db.StatusList) names.Add(s.Name);
            foreach (ItemDef i in db.ItemList) names.Add(i.Name);
            foreach (TrapDef t in db.TrapList) names.Add(t.Name);
            foreach (NamePoolEntry n in db.Names.DewColors) names.Add(n.Name);
            foreach (NamePoolEntry n in db.Names.CharmGlyphs) names.Add(n.Name);
            foreach (RegionDef r in db.Regions) names.Add(r.Name);
            foreach (RoomTypeDef r in db.RoomTypes) names.Add(r.Name);
            foreach (string n in names)
            {
                Assert.IsFalse(string.IsNullOrEmpty(n));
                foreach (char c in n)
                {
                    bool latin = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
                    Assert.IsFalse(latin, "name with Latin letters: " + n);
                }
            }
        }

        [Test]
        public void DS5_DS6_DescriptionsAreNotEmpty()
        {
            foreach (ItemDef i in TestContent.Db.ItemList) Assert.IsFalse(string.IsNullOrEmpty(i.Description), i.Id);
            foreach (TrapDef t in TestContent.Db.TrapList) Assert.IsFalse(string.IsNullOrEmpty(t.Description), t.Id);
        }

        private sealed class DiskSource : IContentSource
        {
            public string Read(string fileName) => TestContent.ReadContent(fileName);
        }
    }
}
