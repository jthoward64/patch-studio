// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>The outfit keyword catalogue, <c>Keywords.json</c>: keyword groups per target mod, and suggestion rules.</summary>
public sealed record Catalog(
    [property: JsonPropertyName("groups")] IReadOnlyList<CatalogGroup> Groups,
    [property: JsonPropertyName("links")] IReadOnlyList<CatalogLink> Links,
    [property: JsonPropertyName("name_rules")] IReadOnlyList<NameRule> NameRules,
    [property: JsonPropertyName("type_rules")] IReadOnlyList<TypeRule> TypeRules,
    [property: JsonPropertyName("opposites")] IReadOnlyList<IReadOnlyList<string>> Opposites)
{
    public static Catalog Load()
    {
        using var stream = typeof(Catalog).Assembly.GetManifestResourceStream("Keywords.json")!;
        return JsonSerializer.Deserialize<Catalog>(stream)!;
    }
}

public sealed record CatalogGroup(
    [property: JsonPropertyName("name_en")] string Name,
    [property: JsonPropertyName("description_en")] string? Description,
    [property: JsonPropertyName("plugin")] string Plugin,
    [property: JsonPropertyName("keywords")] IReadOnlyList<CatalogKeyword> Keywords);

/// <summary>A keyword; its own plugin overrides the group's, and a runtime one is created by another mod, not a plugin.</summary>
public sealed record CatalogKeyword(
    [property: JsonPropertyName("editorID")] string EditorId,
    [property: JsonPropertyName("formID")] string? FormId,
    [property: JsonPropertyName("plugin")] string? Plugin,
    [property: JsonPropertyName("note_en")] string? Note,
    [property: JsonPropertyName("runtime")] bool Runtime,
    [property: JsonPropertyName("if_loaded")] IReadOnlyList<LoadedNote>? IfLoaded);

public sealed record LoadedNote(
    [property: JsonPropertyName("plugin")] string Plugin,
    [property: JsonPropertyName("note_en")] string? Note);

/// <summary>Either a set, any member of which brings the others, or keywords that bring others.</summary>
public sealed record CatalogLink(
    [property: JsonPropertyName("set")] IReadOnlyList<string>? Set,
    [property: JsonPropertyName("when")] IReadOnlyList<string>? When,
    [property: JsonPropertyName("add")] IReadOnlyList<string>? Add,
    [property: JsonPropertyName("reason_en")] string? Reason);

/// <summary>Words in a name that suggest keywords, except inside the longer forms in <c>not</c>.</summary>
public sealed record NameRule(
    [property: JsonPropertyName("words")] IReadOnlyList<string> Words,
    [property: JsonPropertyName("not")] IReadOnlyList<string>? Not,
    [property: JsonPropertyName("add")] IReadOnlyList<string> Add);

/// <summary>Keywords, as <c>Plugin|0xID</c>, and an armor rating that suggest further keywords.</summary>
public sealed record TypeRule(
    [property: JsonPropertyName("has_any")] IReadOnlyList<string>? HasAny,
    [property: JsonPropertyName("also_any")] IReadOnlyList<string>? AlsoAny,
    [property: JsonPropertyName("has_all")] IReadOnlyList<string>? HasAll,
    [property: JsonPropertyName("has_none")] IReadOnlyList<string>? HasNone,
    [property: JsonPropertyName("min_rating")] float? MinRating,
    [property: JsonPropertyName("add")] IReadOnlyList<string> Add,
    [property: JsonPropertyName("reason_en")] string? Reason);
