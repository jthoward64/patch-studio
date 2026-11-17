// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace PatchStudio.Core.GameSetup.ModManagers;

/// <summary>Lenient reads of mod manager JSON, where a missing or mistyped value counts as absent.</summary>
internal static class JsonElements
{
    public static JsonElement? Object(this JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? value : null;

    public static string? Text(this JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text
            ? text
            : null;

    public static bool? Flag(this JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.ValueKind == JsonValueKind.True
            : null;

    /// <returns>The properties of the named object, empty when it is absent.</returns>
    public static IEnumerable<JsonProperty> Entries(this JsonElement element, string name) =>
        element.Object(name) is { } map ? map.EnumerateObject() : [];

    /// <returns>The non-empty strings of an array, empty when it is not one.</returns>
    public static IEnumerable<string> Strings(this JsonElement element) =>
        element.ValueKind == JsonValueKind.Array
            ? element.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : null).OfType<string>().Where(s => s.Length > 0)
            : [];

    public static JsonDocument? ParseFile(string path) => File.Exists(path) ? JsonDocument.Parse(File.ReadAllText(path)) : null;
}
