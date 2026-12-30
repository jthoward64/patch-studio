// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection;

/// <summary>Lines up one record's fields as each plugin in its override chain has them.</summary>
public static class RecordInspection
{
    /// <param name="layers">Each plugin's fields, in load order; null where a plugin lacks the record.</param>
    /// <param name="decided">Each layer's fields as only its changes that decide a value again leave them, where those differ from the layer's own.</param>
    public static IReadOnlyList<InspectedField> Compare(IReadOnlyList<IReadOnlyList<FieldNode>?> layers, IReadOnlyDictionary<int, IReadOnlyList<FieldNode>?>? decided = null) =>
        Merge(layers, decided ?? new Dictionary<int, IReadOnlyList<FieldNode>?>()).Fields;

    private static (List<InspectedField> Fields, int[][] Signatures) Merge(IReadOnlyList<IReadOnlyList<FieldNode>?> layers, IReadOnlyDictionary<int, IReadOnlyList<FieldNode>?> decided)
    {
        var byName = layers.Select(ByName).ToList();
        var decidedByName = decided.ToDictionary(d => d.Key, d => ByName(d.Value));
        var names = layers.OfType<IReadOnlyList<FieldNode>>().SelectMany(l => l.Select(n => n.Name)).Distinct(StringComparer.Ordinal);
        var fields = new List<InspectedField>();
        var signatures = new List<int[]>();
        foreach (var name in names)
        {
            var nodes = byName.Select(d => d is not null && d.TryGetValue(name, out var node) ? node : null).ToList();
            var decidedNodes = decidedByName.ToDictionary(d => d.Key, d => d.Value is not null && d.Value.TryGetValue(name, out var node) ? node : null);
            var (children, childSignatures) = Merge([.. nodes.Select(n => n?.Children)], decidedNodes.ToDictionary(d => d.Key, d => d.Value?.Children));
            var signature = nodes.Select((n, i) => n is null ? 0 : HashCode.Combine(n.Value, n.Error, Combine(childSignatures, i), Order(n))).ToArray();
            IReadOnlyList<string?>? decidedValues = decidedNodes.Count == 0 ? null : [.. nodes.Select((n, i) => decidedNodes.TryGetValue(i, out var d) ? d?.Value : n?.Value)];
            fields.Add(new InspectedField(name, [.. nodes.Select(n => n?.Value)], [.. nodes.Select(n => n?.Error)], LastChange(signature), children, decidedValues) { Form = nodes.Select(n => n?.Form).FirstOrDefault(f => f is not null) });
            signatures.Add(signature);
        }
        return (fields, [.. signatures]);
    }

    private static Dictionary<string, FieldNode>? ByName(IReadOnlyList<FieldNode>? layer) =>
        layer?.GroupBy(n => n.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

    // entries matched by value still change their list when a layer reorders them, as the game reads some lists in order
    private static int Order(FieldNode node)
    {
        var hash = new HashCode();
        foreach (var child in node.Children)
        {
            hash.Add(child.Name, StringComparer.Ordinal);
        }
        return hash.ToHashCode();
    }

    private static int Combine(int[][] childSignatures, int layer)
    {
        var hash = new HashCode();
        foreach (var child in childSignatures)
        {
            hash.Add(child[layer]);
        }
        return hash.ToHashCode();
    }

    private static int LastChange(int[] signature)
    {
        for (var i = signature.Length - 1; i > 0; i--)
        {
            if (signature[i] != signature[i - 1])
            {
                return i;
            }
        }
        return 0;
    }
}
