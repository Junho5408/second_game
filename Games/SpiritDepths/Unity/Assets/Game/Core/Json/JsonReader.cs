using System;
using System.Collections.Generic;
using System.Text;

namespace SpiritDepths.Core.Json
{
    /// <summary>
    /// Strict RFC 8259 parser (AD-05): duplicate keys, comments, trailing commas, NaN/Infinity, leading zeros,
    /// raw control characters in strings and trailing content are rejected with <see cref="JsonException"/>
    /// carrying the 1-based line and column. Numbers are kept as text (interpretation is invariant-culture, see JsonValue).
    /// </summary>
    public static class JsonReader
    {
        private const int MaxDepth = 256;

        public static JsonValue Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var p = new Parser(text);
            p.SkipWhitespace();
            JsonValue v = p.ParseValue("", 0);
            p.SkipWhitespace();
            if (!p.AtEnd) throw p.Error("unexpected content after the JSON value");
            return v;
        }

        private sealed class Parser
        {
            private readonly string _s;
            private int _pos;
            private int _line = 1;
            private int _lineStart;

            public Parser(string s)
            {
                _s = s;
            }

            public bool AtEnd => _pos >= _s.Length;

            public JsonException Error(string message) => ErrorAt(message, _pos);

            private JsonException ErrorAt(string message, int pos)
            {
                // Column is computed from the start of the current line (the position never precedes it).
                return new JsonException(message, _line, pos - _lineStart + 1);
            }

            public void SkipWhitespace()
            {
                while (_pos < _s.Length)
                {
                    char c = _s[_pos];
                    if (c == ' ' || c == '\t' || c == '\r')
                    {
                        _pos++;
                    }
                    else if (c == '\n')
                    {
                        _pos++;
                        _line++;
                        _lineStart = _pos;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            public JsonValue ParseValue(string path, int depth)
            {
                if (depth > MaxDepth) throw Error("nesting deeper than " + MaxDepth);
                if (AtEnd) throw Error("unexpected end of input, expected a value");
                char c = _s[_pos];
                switch (c)
                {
                    case '{':
                        return ParseObject(path, depth);
                    case '[':
                        return ParseArray(path, depth);
                    case '"':
                        return JsonValue.ParsedString(ParseString(), path);
                    case 't':
                        ExpectWord("true");
                        return JsonValue.ParsedBool(true, path);
                    case 'f':
                        ExpectWord("false");
                        return JsonValue.ParsedBool(false, path);
                    case 'n':
                        ExpectWord("null");
                        return JsonValue.ParsedNull(path);
                    case '/':
                        throw Error("comments are not allowed");
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber(path);
                        if (c == 'N' || c == 'I') throw Error("NaN and Infinity are not allowed");
                        throw Error("unexpected character '" + Printable(c) + "'");
                }
            }

            private JsonValue ParseObject(string path, int depth)
            {
                _pos++; // {
                var members = new List<KeyValuePair<string, JsonValue>>();
                var index = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
                SkipWhitespace();
                if (!AtEnd && _s[_pos] == '}')
                {
                    _pos++;
                    return JsonValue.ParsedObject(members, index, path);
                }
                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd) throw Error("unexpected end of input inside an object");
                    char c = _s[_pos];
                    if (c == '}') throw Error("trailing comma is not allowed");
                    if (c == '/') throw Error("comments are not allowed");
                    if (c != '"') throw Error("expected a string key");
                    int keyPos = _pos;
                    string key = ParseString();
                    if (index.ContainsKey(key)) throw ErrorAt("duplicate key \"" + key + "\"", keyPos);
                    SkipWhitespace();
                    if (AtEnd || _s[_pos] != ':')
                    {
                        if (!AtEnd && _s[_pos] == '/') throw Error("comments are not allowed");
                        throw Error("expected ':' after a key");
                    }
                    _pos++;
                    SkipWhitespace();
                    JsonValue v = ParseValue(path.Length == 0 ? key : path + "." + key, depth + 1);
                    members.Add(new KeyValuePair<string, JsonValue>(key, v));
                    index.Add(key, v);
                    SkipWhitespace();
                    if (AtEnd) throw Error("unexpected end of input inside an object");
                    c = _s[_pos];
                    if (c == ',')
                    {
                        _pos++;
                        continue;
                    }
                    if (c == '}')
                    {
                        _pos++;
                        return JsonValue.ParsedObject(members, index, path);
                    }
                    if (c == '/') throw Error("comments are not allowed");
                    throw Error("expected ',' or '}'");
                }
            }

            private JsonValue ParseArray(string path, int depth)
            {
                _pos++; // [
                var items = new List<JsonValue>();
                SkipWhitespace();
                if (!AtEnd && _s[_pos] == ']')
                {
                    _pos++;
                    return JsonValue.ParsedArray(items, path);
                }
                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd) throw Error("unexpected end of input inside an array");
                    if (_s[_pos] == ']') throw Error("trailing comma is not allowed");
                    items.Add(ParseValue(path + "[" + items.Count + "]", depth + 1));
                    SkipWhitespace();
                    if (AtEnd) throw Error("unexpected end of input inside an array");
                    char c = _s[_pos];
                    if (c == ',')
                    {
                        _pos++;
                        continue;
                    }
                    if (c == ']')
                    {
                        _pos++;
                        return JsonValue.ParsedArray(items, path);
                    }
                    if (c == '/') throw Error("comments are not allowed");
                    throw Error("expected ',' or ']'");
                }
            }

            private string ParseString()
            {
                _pos++; // opening quote
                StringBuilder sb = null;
                int runStart = _pos;
                while (true)
                {
                    if (AtEnd) throw Error("unterminated string");
                    char c = _s[_pos];
                    if (c == '"')
                    {
                        string result;
                        if (sb == null) result = _s.Substring(runStart, _pos - runStart);
                        else
                        {
                            sb.Append(_s, runStart, _pos - runStart);
                            result = sb.ToString();
                        }
                        _pos++;
                        return result;
                    }
                    if (c < 0x20)
                    {
                        throw Error("control character U+" + ((int)c).ToString("X4", System.Globalization.CultureInfo.InvariantCulture) + " must be escaped in a string");
                    }
                    if (c != '\\')
                    {
                        _pos++;
                        continue;
                    }
                    if (sb == null) sb = new StringBuilder();
                    sb.Append(_s, runStart, _pos - runStart);
                    _pos++; // backslash
                    if (AtEnd) throw Error("unterminated escape sequence");
                    char e = _s[_pos];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (_pos + 4 >= _s.Length) throw Error("incomplete \\u escape");
                            int code = 0;
                            for (int k = 1; k <= 4; k++)
                            {
                                int h = HexValue(_s[_pos + k]);
                                if (h < 0) throw ErrorAt("invalid hex digit in \\u escape", _pos + k);
                                code = code * 16 + h;
                            }
                            sb.Append((char)code);
                            _pos += 4;
                            break;
                        default:
                            throw Error("invalid escape '\\" + Printable(e) + "'");
                    }
                    _pos++;
                    runStart = _pos;
                }
            }

            private JsonValue ParseNumber(string path)
            {
                int start = _pos;
                if (_s[_pos] == '-') _pos++;
                if (AtEnd) throw Error("incomplete number");
                char c = _s[_pos];
                if (c == 'I') throw Error("NaN and Infinity are not allowed");
                if (c == '0')
                {
                    _pos++;
                    if (!AtEnd && _s[_pos] >= '0' && _s[_pos] <= '9') throw Error("leading zeros are not allowed");
                }
                else if (c >= '1' && c <= '9')
                {
                    while (!AtEnd && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                }
                else
                {
                    throw Error("invalid number");
                }
                if (!AtEnd && _s[_pos] == '.')
                {
                    _pos++;
                    int digits = _pos;
                    while (!AtEnd && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                    if (_pos == digits) throw Error("expected a digit after '.'");
                }
                if (!AtEnd && (_s[_pos] == 'e' || _s[_pos] == 'E'))
                {
                    _pos++;
                    if (!AtEnd && (_s[_pos] == '+' || _s[_pos] == '-')) _pos++;
                    int digits = _pos;
                    while (!AtEnd && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                    if (_pos == digits) throw Error("expected a digit in the exponent");
                }
                return JsonValue.FromNumberText(_s.Substring(start, _pos - start), path);
            }

            private void ExpectWord(string word)
            {
                if (_pos + word.Length > _s.Length || string.CompareOrdinal(_s, _pos, word, 0, word.Length) != 0)
                    throw Error("invalid literal, expected '" + word + "'");
                _pos += word.Length;
            }

            private static int HexValue(char c)
            {
                if (c >= '0' && c <= '9') return c - '0';
                if (c >= 'a' && c <= 'f') return c - 'a' + 10;
                if (c >= 'A' && c <= 'F') return c - 'A' + 10;
                return -1;
            }

            private static string Printable(char c)
            {
                if (c < 0x20 || c == 0x7F || c == 0xFEFF)
                    return "U+" + ((int)c).ToString("X4", System.Globalization.CultureInfo.InvariantCulture);
                return c.ToString();
            }
        }
    }
}
