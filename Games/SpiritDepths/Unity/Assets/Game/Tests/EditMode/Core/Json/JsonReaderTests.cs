using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Tests.Json
{
    public class JsonReaderTests
    {
        [Test]
        public void IC02_ParsesAllValueKinds()
        {
            JsonValue v = JsonReader.Parse("{\"a\": [1, -2.5, 3e2, true, false, null, \"x\"], \"b\": {}, \"c\": []}");
            Assert.AreEqual(JsonKind.Object, v.Kind);
            IReadOnlyList<JsonValue> a = v["a"].Items;
            Assert.AreEqual(7, a.Count);
            Assert.AreEqual(JsonKind.Number, a[0].Kind);
            Assert.AreEqual("-2.5", a[1].NumberText);
            Assert.AreEqual("3e2", a[2].NumberText);
            Assert.IsTrue(a[3].AsBool);
            Assert.IsFalse(a[4].AsBool);
            Assert.AreEqual(JsonKind.Null, a[5].Kind);
            Assert.AreEqual("x", a[6].AsString);
            Assert.AreEqual(0, v["b"].Members.Count);
            Assert.AreEqual(0, v["c"].Items.Count);
            Assert.IsNull(v["missing"]);
            Assert.IsTrue(v.Has("b"));
            Assert.IsFalse(v.Has("z"));
        }

        [Test]
        public void IC02_TopLevelScalarsAndWhitespace()
        {
            Assert.AreEqual(5, JsonReader.Parse(" \t\r\n5\n").AsInt);
            Assert.AreEqual("s", JsonReader.Parse("\"s\"").AsString);
        }

        [Test]
        public void IC02_MembersKeepSourceOrder()
        {
            JsonValue v = JsonReader.Parse("{\"z\":1,\"a\":2,\"m\":3}");
            Assert.AreEqual("z", v.Members[0].Key);
            Assert.AreEqual("a", v.Members[1].Key);
            Assert.AreEqual("m", v.Members[2].Key);
        }

        [Test]
        public void IC02_StringEscapesAndKorean()
        {
            JsonValue v = JsonReader.Parse("\"a\\\"b\\\\c\\/d\\n\\r\\t\\b\\f\\u0041\\u00e9\\uAC00 불씨톨\"");
            Assert.AreEqual("a\"b\\c/d\n\r\t\b\fAé가 불씨톨", v.AsString);
            Assert.AreEqual("\U0001F600", JsonReader.Parse("\"\\ud83d\\ude00\"").AsString);
        }

        [Test]
        public void IC02_PathsForErrorMessages()
        {
            JsonValue v = JsonReader.Parse("{\"species\":[{},{},{},{\"growth\":{\"hp\":4.55}}]}");
            JsonValue hp = v["species"].Items[3]["growth"]["hp"];
            Assert.AreEqual("species[3].growth.hp", hp.Path);
            Assert.AreEqual("", v.Path);
            var e = Assert.Throws<JsonException>(() => { int _ = hp.AsTenths; });
            Assert.AreEqual("species[3].growth.hp", e.JsonPath);
            StringAssert.Contains("species[3].growth.hp", e.Message);
        }

        [TestCase("{\"a\":1,\"a\":2}", 1, 8, "duplicate key")]
        [TestCase("{\n  \"a\": 1,\n  \"a\": 2\n}", 3, 3, "duplicate key")]
        [TestCase("{\"a\":1 // c\n}", 1, 8, "comment")]
        [TestCase("/* c */ {}", 1, 1, "comment")]
        [TestCase("[1,2,]", 1, 6, "trailing comma")]
        [TestCase("{\"a\":1,}", 1, 8, "trailing comma")]
        [TestCase("{\"a\":\n  NaN}", 2, 3, "NaN")]
        [TestCase("[Infinity]", 1, 2, "Infinity")]
        [TestCase("[-Infinity]", 1, 3, "Infinity")]
        [TestCase("[01]", 1, 3, "leading zero")]
        [TestCase("[1.]", 1, 4, "digit")]
        [TestCase("[.5]", 1, 2, "unexpected character")]
        [TestCase("[+1]", 1, 2, "unexpected character")]
        [TestCase("{'a':1}", 1, 2, "string key")]
        [TestCase("[\"a\tb\"]", 1, 4, "control character")]
        [TestCase("[\"\\x\"]", 1, 4, "invalid escape")]
        [TestCase("[\"\\u12G4\"]", 1, 7, "hex")]
        [TestCase("[tru]", 1, 2, "literal")]
        [TestCase("{\"a\" 1}", 1, 6, "':'")]
        [TestCase("[1 2]", 1, 4, "','")]
        [TestCase("{} {}", 1, 4, "after the JSON value")]
        [TestCase("", 1, 1, "end of input")]
        [TestCase("[\"abc", 1, 6, "unterminated")]
        [TestCase("\uFEFF{}", 1, 1, "U+FEFF")]
        public void IC02_RejectsInvalidJsonWithLineAndColumn(string text, int line, int column, string messagePart)
        {
            var e = Assert.Throws<JsonException>(() => JsonReader.Parse(text));
            Assert.AreEqual(line, e.Line, e.Message);
            Assert.AreEqual(column, e.Column, e.Message);
            StringAssert.Contains(messagePart, e.Message);
            StringAssert.StartsWith("line " + line + ", column " + column + ":", e.Message);
        }

        [Test]
        public void IC02_DeepNestingIsRejectedNotCrashing()
        {
            string deep = new string('[', 1000) + new string(']', 1000);
            var e = Assert.Throws<JsonException>(() => JsonReader.Parse(deep));
            StringAssert.Contains("nesting", e.Message);
        }
    }
}
