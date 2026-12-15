// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Models;

namespace PatchStudio.Views.Models;

/// <summary>The nodes a scene draws parts with, each made once and made again only for a part, by reference, not in the parts shown before.</summary>
/// <param name="make">Makes a node for a part.</param>
/// <param name="add">Puts a node in the scene.</param>
/// <param name="remove">Takes a node out of the scene.</param>
internal sealed class ShownParts<TNode>(Func<RenderPart, TNode> make, Action<TNode> add, Action<TNode> remove)
    where TNode : notnull
{
    private List<(RenderPart Part, TNode Node)> _shown = [];

    /// <summary>Whether any part is shown.</summary>
    public bool Any => _shown.Count > 0;

    /// <summary>Whether a node of the part is shown.</summary>
    public bool Shows(RenderPart part) => _shown.Any(s => ReferenceEquals(s.Part, part));

    /// <summary>Takes every node out and puts the parts' nodes in, in the parts' order, reusing those of parts shown before.</summary>
    /// <param name="parts">The parts.</param>
    /// <param name="made">Nodes made ahead for parts not shown before, used before making more.</param>
    public void Show(IReadOnlyList<RenderPart> parts, IReadOnlyDictionary<RenderPart, Queue<TNode>>? made = null)
    {
        Dictionary<RenderPart, Queue<TNode>> spare = [with(ReferenceEqualityComparer.Instance)];
        foreach (var (part, node) in _shown)
        {
            remove(node);
            if (!spare.TryGetValue(part, out var nodes))
            {
                spare[part] = nodes = [];
            }
            nodes.Enqueue(node);
        }
        _shown =
        [
            .. parts.Select(part => (part, spare.TryGetValue(part, out var nodes) && nodes.TryDequeue(out var node) ? node
                : made is not null && made.TryGetValue(part, out var ahead) && ahead.TryDequeue(out var early) ? early
                : make(part))),
        ];
        foreach (var (_, node) in _shown)
        {
            add(node);
        }
    }
}
