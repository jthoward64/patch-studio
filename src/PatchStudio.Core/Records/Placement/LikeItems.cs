// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Placement;

/// <summary>Items of one type compared by their tokens, each weighed by how few of the items have it.</summary>
internal sealed class LikeItems
{
    private readonly IReadOnlyList<FormKey> _items;
    private readonly IReadOnlyList<Dictionary<string, double>> _vectors;
    private readonly IReadOnlyList<string> _names;
    private readonly ConcurrentDictionary<(int Index, int Count), IReadOnlyList<(FormKey Item, double Alike)>> _nearest = new();

    /// <param name="items">Each item with its name and tokens.</param>
    public LikeItems(IReadOnlyList<(FormKey Item, string Name, IReadOnlyList<string> Tokens)> items)
    {
        _items = [.. items.Select(i => i.Item)];
        _names = [.. items.Select(i => i.Name)];
        var holding = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var token in items.SelectMany(i => i.Tokens.Distinct(StringComparer.Ordinal)))
        {
            holding[token] = holding.GetValueOrDefault(token) + 1;
        }
        var count = items.Count;
        _vectors =
        [
            .. items.Select(i =>
            {
                var vector = i.Tokens.GroupBy(t => t, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => (1 + Math.Log(g.Count())) * (Math.Log((1.0 + count) / (1 + holding[g.Key])) + 1), StringComparer.Ordinal);
                var length = Math.Sqrt(vector.Values.Sum(v => v * v));
                return length == 0 ? vector : vector.ToDictionary(v => v.Key, v => v.Value / length, StringComparer.Ordinal);
            }),
        ];
    }

    /// <summary>The items most like the one at the index, most alike first, each with how alike from 0 to 1; those of its name left out.</summary>
    /// <param name="index">The item's index among those given.</param>
    /// <param name="count">How many.</param>
    public IReadOnlyList<(FormKey Item, double Alike)> Nearest(int index, int count) => _nearest.GetOrAdd((index, count), at => Scored(at.Index, at.Count));

    private IReadOnlyList<(FormKey Item, double Alike)> Scored(int index, int count)
    {
        var own = _vectors[index];
        return
        [
            .. Enumerable.Range(0, _items.Count)
                .Where(j => j != index && !string.Equals(_names[j], _names[index], StringComparison.Ordinal))
                .Select(j => (Item: _items[j], Alike: own.Sum(t => _vectors[j].TryGetValue(t.Key, out var v) ? t.Value * v : 0)))
                .Where(n => n.Alike > 0)
                .OrderByDescending(n => n.Alike)
                .Take(count),
        ];
    }
}
