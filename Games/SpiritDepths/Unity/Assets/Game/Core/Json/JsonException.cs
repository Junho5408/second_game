using System;

namespace SpiritDepths.Core.Json
{
    /// <summary>
    /// JSON syntax error (Line/Column set, 1-based) or a value access error (JsonPath set, Line/Column 0).
    /// </summary>
    public sealed class JsonException : Exception
    {
        /// <summary>Syntax error at a text position.</summary>
        public JsonException(string message, int line, int column)
            : base("line " + line + ", column " + column + ": " + message)
        {
            Line = line;
            Column = column;
            JsonPath = "";
        }

        /// <summary>Value access error (wrong kind, not an integer, …) at a value path.</summary>
        public JsonException(string message, string jsonPath)
            : base((string.IsNullOrEmpty(jsonPath) ? "(root)" : jsonPath) + ": " + message)
        {
            JsonPath = jsonPath ?? "";
        }

        /// <summary>1-based line of a syntax error, 0 for access errors.</summary>
        public int Line { get; }

        /// <summary>1-based column (UTF-16 code units) of a syntax error, 0 for access errors.</summary>
        public int Column { get; }

        /// <summary>Path of the offending value ("species[3].growth.hp"), "" for syntax errors and the root.</summary>
        public string JsonPath { get; }
    }
}
