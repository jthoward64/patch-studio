// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kid;

/// <summary>Every keyword's lowercase editor ID, loaded and created, in ordinal order, for finding the first holding a partial string.</summary>
internal sealed class KidEditorIds
{
    private readonly KidKeyword[] _keywords;
    private readonly int[] _starts;

    // the IDs joined by newlines, which no needle holds
    private readonly string _joined;
    private readonly ConcurrentDictionary<string, KidKeyword?> _found = new(StringComparer.Ordinal);

    private KidEditorIds(IReadOnlyList<(string EditorId, KidKeyword Keyword)> ordered)
    {
        _keywords = [.. ordered.Select(e => e.Keyword)];
        _starts = new int[ordered.Count];
        var at = 0;
        for (var i = 0; i < ordered.Count; i++)
        {
            _starts[i] = at;
            at += ordered[i].EditorId.Length + 1;
        }
        _joined = string.Join('\n', ordered.Select(e => e.EditorId));
    }

    public static KidEditorIds None { get; } = new([]);

    public static KidEditorIds Of(IModlistContext modlist, IReadOnlyDictionary<string, string> created) => new(
    [
        .. modlist.Keywords.Select(k => (EditorId: AsciiText.Lower(modlist.KeywordEditorId(k) ?? ""), Keyword: new KidKeyword(k, null)))
            .Concat(created.Select(c => (EditorId: c.Key, Keyword: new KidKeyword(null, c.Value))))
            .Where(e => e.EditorId.Length > 0)
            .OrderBy(e => e.EditorId, StringComparer.Ordinal),
    ]);

    /// <summary>The keyword of the first editor ID holding the lowercase needle; null when none does.</summary>
    public KidKeyword? FirstHolding(string needle) => _found.GetOrAdd(needle, n =>
    {
        if (n.Length == 0 || n.Contains('\n', StringComparison.Ordinal) || _joined.IndexOf(n, StringComparison.Ordinal) is not (var at and >= 0))
        {
            return n.Length == 0 && _keywords.Length > 0 ? _keywords[0] : null;
        }
        var index = Array.BinarySearch(_starts, at);
        return _keywords[index >= 0 ? index : ~index - 1];
    });
}
