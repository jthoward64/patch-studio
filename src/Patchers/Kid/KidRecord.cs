// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kid;

/// <summary>A record as KID sees it while distributing: its own keywords plus those KID has added so far.</summary>
internal sealed class KidRecord(IRecordContext record, IModlistContext modlist)
{
    private readonly HashSet<FormKey> _keywords = [.. record.Keywords];
    private readonly HashSet<string> _runtime = [with(StringComparer.OrdinalIgnoreCase)];
    private string? _searchText;

    public IRecordContext Record => record;

    public string EditorId { get; } = KidText.Lower(record.EditorId ?? "");

    public string Name { get; } = KidText.Lower(record.Name ?? "");

    /// <summary>Its keywords that are forms, KID's included.</summary>
    public IEnumerable<FormKey> Keywords => _keywords;

    /// <summary>The keywords KID created that it holds, by editor ID.</summary>
    public IEnumerable<string> RuntimeKeywords => _runtime;

    public bool Has(FormKey keyword) => _keywords.Contains(keyword);

    public bool HasRuntime(string editorId) => _runtime.Contains(editorId);

    /// <summary>The lower-case editor ID and name, then keyword editor IDs as the game has them, one per line.</summary>
    /// <remarks>A partial filter's lower-case needle holds no line break, so one search covers all three.</remarks>
    public string SearchText() =>
        _searchText ??= string.Join('\n', [EditorId, Name, .. _keywords.Select(modlist.KeywordEditorId).OfType<string>(), .. _runtime]);

    public bool Add(KidKeyword keyword)
    {
        _searchText = null;
        return keyword.Form is { } form ? _keywords.Add(form) : _runtime.Add(keyword.EditorId!);
    }

    public bool Holds(KidKeyword keyword) => keyword.Form is { } form ? Has(form) : HasRuntime(keyword.EditorId!);
}

/// <summary>A distributed keyword: a loaded one, or one KID creates from an unknown editor ID.</summary>
internal sealed record KidKeyword(FormKey? Form, string? EditorId);
