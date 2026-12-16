// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.Json;

namespace PatchStudio.Patchers.Dsd;

/// <summary>One object of a DSD file's array, as DSD's <c>ParseData</c> holds it (Shared.h).</summary>
/// <param name="FormId">Its <c>form_id</c>; empty when it has none.</param>
/// <param name="Type">Its <c>type</c>; empty when it has none.</param>
/// <param name="Text">Its <c>string</c>; empty when it has none.</param>
/// <param name="Original">Its <c>original</c>.</param>
/// <param name="Index">Its <c>index</c>.</param>
/// <param name="EditorId">Its <c>editor_id</c>.</param>
/// <param name="Line">The line its object starts on, from 1.</param>
internal sealed record DsdLine(string FormId, string Type, string Text, string? Original, uint? Index, string? EditorId, int Line)
{
    /// <summary>The objects of a file as glaze reads them into DSD's array: strict JSON, keys it does not know skipped, a repeated key's last value kept.</summary>
    /// <exception cref="JsonException">The file is not that, so DSD skips it whole.</exception>
    public static IReadOnlyList<DsdLine> Read(byte[] json)
    {
        var reader = new Utf8JsonReader(json, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Disallow, AllowTrailingCommas = false });
        Next(ref reader);
        Expect(reader, JsonTokenType.StartArray, json);
        var lines = new List<DsdLine>();
        var (counted, at) = (0, 1);
        while (Next(ref reader) != JsonTokenType.EndArray)
        {
            Expect(reader, JsonTokenType.StartObject, json);
            at += json.AsSpan(counted, (int)reader.TokenStartIndex - counted).Count((byte)'\n');
            counted = (int)reader.TokenStartIndex;
            var line = at;
            var (formId, type, text, original, index, editorId) = ("", "", "", (string?)null, (uint?)null, (string?)null);
            while (Next(ref reader) != JsonTokenType.EndObject)
            {
                var key = reader.GetString();
                Next(ref reader);
                switch (key)
                {
                    case "form_id":
                        formId = String(reader);
                        break;
                    case "type":
                        type = String(reader);
                        break;
                    case "string":
                        text = String(reader);
                        break;
                    case "original":
                        original = reader.TokenType == JsonTokenType.Null ? null : String(reader);
                        break;
                    case "editor_id":
                        editorId = reader.TokenType == JsonTokenType.Null ? null : String(reader);
                        break;
                    case "index":
                        index = reader.TokenType == JsonTokenType.Null ? null
                            : reader.TokenType == JsonTokenType.Number && reader.TryGetUInt32(out var number) ? number
                            : throw new JsonException($"index is not a whole number from 0 to {uint.MaxValue} on line {LineOf(json, (int)reader.TokenStartIndex)}");
                        break;
                    default:
                        reader.Skip();
                        break;
                }
            }
            lines.Add(new DsdLine(formId, type, text, original, index, editorId, line));
        }
        if (reader.Read())
        {
            throw new JsonException($"text after the array on line {LineOf(json, (int)reader.TokenStartIndex)}");
        }
        return lines;
    }

    private static JsonTokenType Next(ref Utf8JsonReader reader) =>
        reader.Read() ? reader.TokenType : throw new JsonException("the file ends early");

    private static void Expect(Utf8JsonReader reader, JsonTokenType type, byte[] json)
    {
        if (reader.TokenType != type)
        {
            throw new JsonException($"{reader.TokenType} where {type} belongs on line {LineOf(json, (int)reader.TokenStartIndex)}");
        }
    }

    private static string String(Utf8JsonReader reader) =>
        reader.TokenType == JsonTokenType.String ? reader.GetString()! : throw new JsonException($"{reader.TokenType} where text belongs");

    private static int LineOf(byte[] json, int offset) => 1 + json.AsSpan(0, offset).Count((byte)'\n');

    /// <summary>Whether the file starts with a UTF-8 byte order mark.</summary>
    public static bool Marked(byte[] json) => json.AsSpan().StartsWith(Encoding.UTF8.Preamble);
}
