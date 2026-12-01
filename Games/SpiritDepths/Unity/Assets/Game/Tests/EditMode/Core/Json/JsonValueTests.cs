using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Tests.Json
{
    public class JsonValueTests
    {
        private static JsonValue Num(string text) => JsonReader.Parse(text);

        [TestCase("4.5", 45)]
        [TestCase("4", 40)]
        [TestCase("4.0", 40)]
        [TestCase("0.9", 9)]
        [TestCase("-0.5", -5)]
        [TestCase("-3", -30)]
        [TestCase("214748364.7", 2147483647)]
        public void IC02_AsTenths(string text, int expected)
        {
            Assert.AreEqual(expected, Num(text).AsTenths);
        }

        [TestCase("4.55")]
        [TestCase("4.50")]
        [TestCase("1e1")]
        public void IC02_AsTenthsRejectsTwoDecimalsOrExponent(string text)
        {
            Assert.Throws<JsonException>(() => { int _ = Num(text).AsTenths; });
        }

        [TestCase("1844674407370955162")]
        [TestCase("-1844674407370955162")]
        [TestCase("214748365")]
        [TestCase("99999999999999999999")]
        public void IC02_AsTenthsRejectsOutOfRange(string text)
        {
            // Review L-02: the whole part must not wrap around when multiplied by 10.
            var e = Assert.Throws<JsonException>(() => { int _ = Num(text).AsTenths; });
            StringAssert.Contains("out of range", e.Message);
        }

        [Test]
        public void IC02_AsLongAndAsInt()
        {
            Assert.AreEqual(-3L, Num("-3").AsLong);
            Assert.AreEqual(9007199254740993L, Num("9007199254740993").AsLong);
            Assert.AreEqual(int.MaxValue, Num("2147483647").AsInt);
            Assert.Throws<JsonException>(() => { long _ = Num("4.5").AsLong; });
            Assert.Throws<JsonException>(() => { long _ = Num("1e2").AsLong; });
            Assert.Throws<JsonException>(() => { long _ = Num("99999999999999999999").AsLong; });
            Assert.Throws<JsonException>(() => { int _ = Num("2147483648").AsInt; });
        }

        [Test]
        public void IC02_AsDoubleIsInvariantCulture()
        {
            CultureInfo saved = CultureInfo.CurrentCulture;
            try
            {
                // A culture whose decimal separator is ',' and group separator '.' (like de-DE), built without ICU data.
                var comma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
                comma.NumberFormat.NumberDecimalSeparator = ",";
                comma.NumberFormat.NumberGroupSeparator = ".";
                CultureInfo.CurrentCulture = comma;
                Assert.AreEqual(4.5, Num("4.5").AsDouble);
                Assert.AreEqual(-0.25, Num("-0.25").AsDouble);
                Assert.AreEqual(1500.0, Num("1.5e3").AsDouble);
                Assert.AreEqual(45, Num("4.5").AsTenths);
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        [Test]
        public void IC02_AsDoubleRejectsInfinityAndNaN()
        {
            // NaN/Infinity literals never parse (JsonReader); an out-of-range number would become Infinity.
            Assert.Throws<JsonException>(() => { double _ = Num("1e400").AsDouble; });
            Assert.Throws<JsonException>(() => { double _ = Num("-1e400").AsDouble; });
            Assert.Throws<JsonException>(() => JsonReader.Parse("NaN"));
            Assert.Throws<JsonException>(() => JsonReader.Parse("Infinity"));
            Assert.AreEqual(0.0, Num("1e-400").AsDouble); // underflow is a finite value
        }

        [Test]
        public void IC02_WrongKindAccessThrowsWithPath()
        {
            JsonValue v = JsonReader.Parse("{\"a\":{\"b\":\"text\"}}");
            JsonValue b = v["a"]["b"];
            var e = Assert.Throws<JsonException>(() => { long _ = b.AsLong; });
            Assert.AreEqual("a.b", e.JsonPath);
            Assert.Throws<JsonException>(() => { bool _ = b.AsBool; });
            Assert.Throws<JsonException>(() => { IReadOnlyList<JsonValue> _ = b.Items; });
            Assert.Throws<JsonException>(() => { IReadOnlyList<KeyValuePair<string, JsonValue>> _ = b.Members; });
            Assert.Throws<JsonException>(() => { JsonValue _ = b["x"]; });
            Assert.Throws<JsonException>(() => { string _ = v.AsString; });
            Assert.Throws<JsonException>(() => { string _ = JsonReader.Parse("null").AsString; });
        }

        [Test]
        public void AD20_FactoriesMakeNullToMakeObject()
        {
            Assert.AreEqual(JsonKind.Null, JsonValue.MakeNull().Kind);
            Assert.IsTrue(JsonValue.MakeBool(true).AsBool);
            Assert.AreEqual(-42L, JsonValue.MakeNumber(-42).AsLong);
            Assert.AreEqual("-42", JsonValue.MakeNumber(-42).NumberText);
            Assert.AreEqual("가", JsonValue.MakeString("가").AsString);
            JsonValue arr = JsonValue.MakeArray(new[] { JsonValue.MakeNumber(1), JsonValue.MakeNull() });
            Assert.AreEqual(2, arr.Items.Count);
            JsonValue obj = JsonValue.MakeObject(new[]
            {
                new KeyValuePair<string, JsonValue>("b", JsonValue.MakeNumber(1)),
                new KeyValuePair<string, JsonValue>("a", arr),
            });
            Assert.AreEqual("b", obj.Members[0].Key);
            Assert.AreSame(arr, obj["a"]);
            Assert.AreEqual("", obj.Path);
        }

        [Test]
        public void IC02_MakeObjectRejectsDuplicateKeys()
        {
            Assert.Throws<ArgumentException>(() => JsonValue.MakeObject(new[]
            {
                new KeyValuePair<string, JsonValue>("a", JsonValue.MakeNull()),
                new KeyValuePair<string, JsonValue>("a", JsonValue.MakeNull()),
            }));
            Assert.Throws<ArgumentException>(() => new JsonObjectBuilder().Add("k", 1).Add("k", true));
        }
    }
}
