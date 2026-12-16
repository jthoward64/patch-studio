// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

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

    /// <summary>The modlist's keywords and those created, shared for each set of keywords and keywords created while a layer holds it.</summary>
    public static KidEditorIds Of(IModlistContext modlist, IReadOnlyDictionary<string, string> created) =>
        Kept.GetValue(modlist.Keywords, static _ => new())
            .Of(KeyOf(created), () => new KidEditorIds(
            [
                .. modlist.Keywords.Select(k => (EditorId: AsciiText.Lower(modlist.KeywordEditorId(k) ?? ""), Keyword: new KidKeyword(k, null)))
                    .Concat(created.Select(c => (EditorId: c.Key, Keyword: new KidKeyword(null, c.Value))))
                    .Where(e => e.EditorId.Length > 0)
                    .OrderBy(e => e.EditorId, StringComparer.Ordinal),
            ]));

    /// <summary>A short key for the keywords created, equal for equal sets.</summary>
    public static string KeyOf(IReadOnlyDictionary<string, string> created) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(
            string.Join('\n', created.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key}={c.Value}")))));

    // by the modlist's keywords, each set of keywords created's
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IEnumerable<Mutagen.Bethesda.Plugins.FormKey>, HeldMemo<string>> Kept = [];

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
