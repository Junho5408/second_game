using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Tests.Json
{
    public class JsonWriterTests
    {
        [Test]
        public void IC02_CanonicalWriteFormat()
        {
            JsonValue v = new JsonObjectBuilder()
                .Add("version", 1)
                .Add("name", "불씨톨 \"A\"\\")
                .Add("ok", true)
                .Add("none", (string)null)
                .Add("list", JsonValue.MakeArray(new[] { JsonValue.MakeNumber(-3), JsonValue.MakeString("a\nb\r\tc\u0001/") }))
                .Add("empty", JsonValue.MakeObject(new KeyValuePair<string, JsonValue>[0]))
                .Build();
            Assert.AreEqual(
                "{\"version\":1,\"name\":\"불씨톨 \\\"A\\\"\\\\\",\"ok\":true,\"none\":null," +
                "\"list\":[-3,\"a\\nb\\r\\tc\\u0001/\"],\"empty\":{}}",
                JsonWriter.Write(v));
        }

        [TestCase("{\"a\":1,\"b\":[true,false,null,\"x\"],\"c\":{\"d\":-2.50,\"e\":1E+3}}")]
        [TestCase("[]")]
        [TestCase("{}")]
        [TestCase("\"\\u001f한글\\\\\\\"\"")]
        [TestCase("[[[]],{\"\":0}]")]
        public void IC02_CanonicalRoundTrip(string canonical)
        {
            string once = JsonWriter.Write(JsonReader.Parse(canonical));
            Assert.AreEqual(canonical, once);
            Assert.AreEqual(once, JsonWriter.Write(JsonReader.Parse(once)));
        }

        [Test]
        public void IC02_WriteNormalizesWhitespaceAndEscapes()
        {
            string text = "{ \"a\" : [ 1 , 2 ] ,\n \"b\" : \"\\u0041\\/\\b\" }";
            Assert.AreEqual("{\"a\":[1,2],\"b\":\"A/\\u0008\"}", JsonWriter.Write(JsonReader.Parse(text)));
        }

        [Test]
        public void IC02_PrettyWriteParsesBackToCanonical()
        {
            JsonValue v = JsonReader.Parse("{\"a\":[1,{\"b\":null}],\"c\":{}}");
            string pretty = JsonWriter.Write(v, pretty: true);
            Assert.AreEqual("{\n  \"a\": [\n    1,\n    {\n      \"b\": null\n    }\n  ],\n  \"c\": {}\n}", pretty);
            Assert.AreEqual(JsonWriter.Write(v), JsonWriter.Write(JsonReader.Parse(pretty)));
        }
    }
}
