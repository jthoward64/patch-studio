// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>One record type's keywords in distribution order, found through what their lines require instead of tried one by one.</summary>
internal sealed class KidIndex
{
    private readonly Dictionary<string, int[]> _byKey;
    private readonly SubstringIndex<int> _byText;
    private readonly int[] _scanned;

    public KidIndex(IReadOnlyList<KidNode> nodes)
    {
        Nodes = nodes;
        // a keyword is indexed only when every one of its lines requires one of a known set of keys or texts
        var indexed = nodes.Select((n, i) => (Node: n, Position: i)).Where(n => n.Node.Lines.All(l => l.Required is { Count: > 0 } || l.Needles is { Count: > 0 })).ToList();
        _scanned = [.. Enumerable.Range(0, nodes.Count).Except(indexed.Select(n => n.Position))];
        _byKey = indexed.SelectMany(n => n.Node.Lines.SelectMany(l => l.Required ?? []).Distinct().Select(k => (Key: k, n.Position)))
            .GroupBy(e => e.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Position).ToArray(), StringComparer.Ordinal);
        _byText = new SubstringIndex<int>(indexed.SelectMany(n => n.Node.Lines.Where(l => l.Required is null).SelectMany(l => l.Needles!).Distinct().Select(t => (t, n.Position))));
    }

    public IReadOnlyList<KidNode> Nodes { get; }

    /// <summary>The positions to try for a record with these keys and lowercase texts, in order.</summary>
    public SortedSet<int> For(IEnumerable<string> keys, IEnumerable<string> texts)
    {
        var positions = new SortedSet<int>(_scanned);
        foreach (var key in keys)
        {
            if (_byKey.TryGetValue(key, out var found))
            {
                positions.UnionWith(found);
            }
        }
        foreach (var text in texts)
        {
            _byText.Find(text, positions);
        }
        return positions;
    }

    /// <summary>The positions a lowercase text newly makes worth trying.</summary>
    public IEnumerable<int> HoldingText(string text)
    {
        var found = new List<int>();
        _byText.Find(text, found);
        return found;
    }

    /// <summary>The positions a key newly makes worth trying.</summary>
    public IEnumerable<int> Holding(string key) => _byKey.GetValueOrDefault(key) ?? [];

    /// <summary>The index key of a keyword a record holds.</summary>
    public static string Key(KidKeyword keyword) => keyword.Form is { } form ? $"f:{form}" : "r:" + KidText.Lower(keyword.EditorId!);
}
