// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace PatchStudio.Patchers.Kit;

/// <summary>Reads JSON as SKSE plugins built on jsoncpp's default <c>CharReaderBuilder</c> do.</summary>
public static class Jsoncpp
{
    // comments and trailing commas are accepted
    private static readonly JsonDocumentOptions Options = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <exception cref="JsonException">The file does not parse; jsoncpp fails on it too.</exception>
    public static JsonDocument Parse(Stream stream) => JsonDocument.Parse(stream, Options);

    /// <summary>An object's members as <c>getMemberNames</c> lists them: in ordinal order, the last of a repeated name winning.</summary>
    public static IEnumerable<(string Name, JsonElement Value)> Members(JsonElement element) =>
        element.ValueKind != JsonValueKind.Object
            ? []
            : element.EnumerateObject()
                .GroupBy(p => p.Name, StringComparer.Ordinal)
                .Select(g => (g.Key, g.Last().Value))
                .OrderBy(p => p.Key, StringComparer.Ordinal);
}
