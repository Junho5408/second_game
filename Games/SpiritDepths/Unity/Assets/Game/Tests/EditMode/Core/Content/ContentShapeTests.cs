using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Content
{
    /// <summary>DS-0 rules checked by the loader (shape): version, unknown/missing keys, value kinds, file-level failures.</summary>
    public class ContentShapeTests
    {
        [TestCase("version", "elements", "version", "2", "version", "unsupported version")]
        [TestCase("versionKind", "guides", "version", "'1'", "version", "unsupported version")]
        [TestCase("unknownKey", "species", "species[0].colour", "'red'", "species[0].colour", "unknown key")]
        [TestCase("unknownTopKey", "balance", "extra", "1", "extra", "unknown key")]
        [TestCase("missingKey", "species", "species[0].name", "-", "species[0].name", "missing key")]
        [TestCase("missingNestedKey", "rooms", "layout.maxAttempts", "-", "layout.maxAttempts", "missing key")]
        [TestCase("integerKind", "species", "species[0].base.hp", "'20'", "species[0].base.hp", "expected an integer")]
        [TestCase("integerOnly", "moves", "moves[0].power", "4.5", "moves[0].power", "not an integer")]
        [TestCase("stringKind", "species", "species[0].name", "null", "species[0].name", "expected a string")]
        [TestCase("boolKind", "species", "species[0].starter", "1", "species[0].starter", "expected true or false")]
        [TestCase("arrayKind", "guides", "guides", "{}", "guides", "expected an array")]
        [TestCase("objectKind", "rooms", "layout", "[]", "layout", "expected an object")]
        [TestCase("growthOneDecimal", "species", "species[0].growth.hp", "4.25", "species[0].growth.hp", "more than one decimal")]
        [TestCase("enumValue", "species", "species[0].stage", "'third'", "species[0].stage", "unknown value")]
        [TestCase("speedEnum", "species", "species[0].speed", "'slow'", "species[0].speed", "unknown value")]
        [TestCase("shapeEnum", "moves", "moves[1].shape", "'cone'", "moves[1].shape", "unknown value")]
        [TestCase("polarityEnum", "statuses", "statuses[0].polarity", "'neutral'", "statuses[0].polarity", "unknown value")]
        [TestCase("categoryEnum", "items", "items[0].category", "'gem'", "items[0].category", "unknown value")]
        [TestCase("bossHasNoGrowth", "species", "species[14].growth", "{'hp':1,'atk':1,'def':1,'agi':1}", "species[14].growth", "no growth")]
        [TestCase("nonBossNeedsGrowth", "species", "species[0].growth", "-", "species[0].growth", "missing key")]
        [TestCase("onlyBossHasBoss", "species", "species[0].boss", "{}", "species[0].boss", "only stage boss")]
        [TestCase("bossNeedsBoss", "species", "species[14].boss", "-", "species[14].boss", "missing key")]
        [TestCase("bossFloorRowKeys", "floors", "floors[4].traps", "0", "floors[4].traps", "unknown key")]
        [TestCase("effectStatusNeedsChance", "moves", "moves[2].effects[0].chance", "-", "moves[2].effects[0].chance", "missing key")]
        [TestCase("effectSelfStatusNoChance", "moves", "moves[3].effects[0].chance", "50", "moves[3].effects[0].chance", "unknown key")]
        [TestCase("effectSummonFields", "moves", "moves[28].effects[0].cap", "-", "moves[28].effects[0].cap", "missing key")]
        [TestCase("glyphHasNoColor", "names", "charmGlyphs[0].color", "'#FFFFFF'", "charmGlyphs[0].color", "unknown key")]
        [TestCase("allyCellPair", "bosses", "bosses[0].expectedAllyCells[0]", "[10]", "bosses[0].expectedAllyCells[0]", "expected [x, y]")]
        [TestCase("paramsIntegers", "statuses", "statuses[0].params.tickPct", "'5'", "statuses[0].params.tickPct", "expected an integer")]
        public void DS0_LoaderShapeRules(string rule, string file, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports(file, path, raw, file, errorPath, messagePart);
        }

        [Test]
        public void DS0_VersionMustBeTheFirstKey()
        {
            var src = new FixtureSource().Text("traps", "{\"traps\": [], \"version\": 1}");
            src.Load(out IReadOnlyList<ContentError> errors);
            ContentAssert.Has(errors, "traps", "version", "first key");
        }

        [Test]
        public void DS0_MissingFile()
        {
            var src = new FixtureSource().Text("bosses", null);
            src.Load(out IReadOnlyList<ContentError> errors);
            ContentAssert.Has(errors, "bosses", "", "file is missing");
        }

        [Test]
        public void DS0_SyntaxErrorReportsLineAndColumn()
        {
            var src = new FixtureSource().Text("guides", "{\n  \"version\": 1,\n  \"guides\": [],\n}");
            src.Load(out IReadOnlyList<ContentError> errors);
            ContentAssert.Has(errors, "guides", "", "line 4, column 1: trailing comma");
        }

        [Test]
        public void DS0_CommentsAndDuplicateKeysAreRejected()
        {
            var src = new FixtureSource()
                .Text("traps", "{\"version\": 1, // traps\n\"traps\": []}")
                .Text("guides", "{\"version\": 1, \"guides\": [], \"guides\": []}");
            src.Load(out IReadOnlyList<ContentError> errors);
            ContentAssert.Has(errors, "traps", "", "comments are not allowed");
            ContentAssert.Has(errors, "guides", "", "duplicate key");
        }

        [Test]
        public void DS0_ByteOrderMarkIsRejected()
        {
            var src = new FixtureSource().Text("guides", "\uFEFF" + ContentFixture.Json("guides"));
            src.Load(out IReadOnlyList<ContentError> errors);
            ContentAssert.Has(errors, "guides", "", "byte order mark");
        }

        [Test]
        public void DS0_TopLevelMustBeAnObject()
        {
            var src = new FixtureSource().Text("balance", "[1, 2]");
            src.Load(out IReadOnlyList<ContentError> errors);
            ContentAssert.Has(errors, "balance", "", "top level must be an object");
        }

        [Test]
        public void DS0_ErrorToStringFormat()
        {
            Assert.AreEqual("species.json species[3].growth.hp: more than one decimal digit: 4.55",
                new ContentError("species.json", "species[3].growth.hp", "more than one decimal digit: 4.55").ToString());
            Assert.AreEqual("bosses.json: file is missing", new ContentError("bosses.json", "", "file is missing").ToString());
        }

        [Test]
        public void IC03_ValidateDataOnValidDbIsEmpty()
        {
            Assert.AreEqual(0, ContentValidator.ValidateData(FixtureSource.ValidDb()).Count);
        }

        [Test]
        public void IC03_ValidateDataToleratesPartialDatabase()
        {
            ContentDb db = ContentLoader.LoadUnchecked(new FixtureSource(empty: true), out _);
            IReadOnlyList<ContentError> errors = ContentValidator.ValidateData(db);
            ContentAssert.Has(errors, "species", "species", "exactly 16 species");
            ContentAssert.Has(errors, "balance", "values", "missing key \"wildHpPct\"");
        }
    }
}
