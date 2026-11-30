// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Layout;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>What one patcher's layout keeps across selections: its node view models, and the Traits each layout node names.</summary>
/// <param name="title">The patcher's name.</param>
/// <param name="fold">Whether the patcher's Traits are open under its title.</param>
internal sealed class TraitLayoutCache(string title, Fold fold) : IDisposable
{
    private readonly Dictionary<string, TraitNodeViewModel> _nodes = [with(StringComparer.Ordinal)];
    private readonly Dictionary<TraitNode, IReadOnlySet<string>> _traits = [with(ReferenceEqualityComparer.Instance)];

    public TraitLayoutViewModel Layout { get; } = new(title, fold);

    /// <summary>The node at a path, made when there is none of its type yet.</summary>
    public T Node<T>(string path, Func<T> make)
        where T : TraitNodeViewModel
    {
        if (_nodes.GetValueOrDefault(path) is T node)
        {
            return node;
        }
        (_nodes.GetValueOrDefault(path) as IDisposable)?.Dispose();
        return (T)(_nodes[path] = make());
    }

    /// <summary>Every node made so far.</summary>
    public IEnumerable<TraitNodeViewModel> Nodes => _nodes.Values;

    /// <summary>The Traits a layout node names, qualified.</summary>
    public IReadOnlySet<string> Traits(TraitNode node, Func<TraitNode, IReadOnlySet<string>> find)
    {
        if (!_traits.TryGetValue(node, out var traits))
        {
            _traits[node] = traits = find(node);
        }
        return traits;
    }

    public void Dispose()
    {
        foreach (var node in _nodes.Values.OfType<IDisposable>())
        {
            node.Dispose();
        }
    }
}
