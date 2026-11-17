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
    private List<string>? _editorIds;

    public IRecordContext Record => record;

    public string EditorId { get; } = KidText.Lower(record.EditorId ?? "");

    public string Name { get; } = KidText.Lower(record.Name ?? "");

    public bool Has(FormKey keyword) => _keywords.Contains(keyword);

    public bool HasRuntime(string editorId) => _runtime.Contains(editorId);

    /// <summary>Keyword editor IDs as the game has them, original case.</summary>
    public IReadOnlyList<string> KeywordEditorIds => _editorIds ??= [.. _keywords.Select(modlist.KeywordEditorId).OfType<string>().Concat(_runtime)];

    public bool Add(KidKeyword keyword)
    {
        _editorIds = null;
        return keyword.Form is { } form ? _keywords.Add(form) : _runtime.Add(keyword.EditorId!);
    }

    public bool Holds(KidKeyword keyword) => keyword.Form is { } form ? Has(form) : HasRuntime(keyword.EditorId!);
}

/// <summary>A distributed keyword: a loaded one, or one KID creates from an unknown editor ID.</summary>
internal sealed record KidKeyword(FormKey? Form, string? EditorId);
