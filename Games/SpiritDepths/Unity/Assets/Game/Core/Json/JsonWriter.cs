using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpiritDepths.Core.Json
{
    /// <summary>
    /// Canonical writer (saves, profile, state fingerprint): members in their order, no whitespace, numbers as their text,
    /// string escapes \" \\ \n \r \t and \u00XX (lower-case hex) for the other control characters only. Korean and every
    /// other character are written as is. <c>pretty</c> adds a newline + 2-space indentation and ": " (not canonical).
    /// </summary>
    public static class JsonWriter
    {
        public static string Write(JsonValue v, bool pretty = false)
        {
            if (v == null) throw new ArgumentNullException(nameof(v));
            var sb = new StringBuilder();
            WriteValue(sb, v, pretty, 0);
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, JsonValue v, bool pretty, int indent)
        {
            switch (v.Kind)
            {
                case JsonKind.Null:
                    sb.Append("null");
                    break;
                case JsonKind.Bool:
                    sb.Append(v.AsBool ? "true" : "false");
                    break;
                case JsonKind.Number:
                    sb.Append(v.NumberText);
                    break;
                case JsonKind.String:
                    WriteString(sb, v.AsString);
                    break;
                case JsonKind.Array:
                {
                    IReadOnlyList<JsonValue> items = v.Items;
                    sb.Append('[');
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        if (pretty) NewLine(sb, indent + 1);
                        WriteValue(sb, items[i], pretty, indent + 1);
                    }
                    if (pretty && items.Count > 0) NewLine(sb, indent);
                    sb.Append(']');
                    break;
                }
                default:
                {
                    IReadOnlyList<KeyValuePair<string, JsonValue>> members = v.Members;
                    sb.Append('{');
                    for (int i = 0; i < members.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        if (pretty) NewLine(sb, indent + 1);
                        WriteString(sb, members[i].Key);
                        sb.Append(pretty ? ": " : ":");
                        WriteValue(sb, members[i].Value, pretty, indent + 1);
                    }
                    if (pretty && members.Count > 0) NewLine(sb, indent);
                    sb.Append('}');
                    break;
                }
            }
        }

        private static void NewLine(StringBuilder sb, int indent)
        {
            sb.Append('\n');
            sb.Append(' ', indent * 2);
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
