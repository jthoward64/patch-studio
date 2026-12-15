// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Operations on a project's layers, each giving the project after it.</summary>
public static class LayerOperations
{
    /// <summary>Adds the layer directly above the active one when it has the same target, else above the highest layer of its target, else on
    /// top, in that one's folder, and makes it active.</summary>
    public static Project Add(Project project, RulesLayer layer)
    {
        var item = new LayerItem(layer.Id);
        var sameTarget = project.Layers.Where(l => l.Target == layer.Target).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        var below = project.ActiveLayer is { } active && sameTarget.Contains(active)
            ? active
            : StackOrder.Layers(project.Stack).Select(l => l.Layer).LastOrDefault(sameTarget.Contains);
        var stack = below is not null && Contains(project.Stack, below)
            ? Insert(project.Stack, below, item)
            : [.. project.Stack, item];
        return project with { Layers = [.. project.Layers, layer], Stack = stack, ActiveLayer = layer.Id };
    }

    /// <summary>Takes the layer out; the active layer becomes the one below it, or the lowest left.</summary>
    public static Project Delete(Project project, string layer)
    {
        var order = StackOrder.Layers(project.Stack).Select(l => l.Layer).ToList();
        var at = order.IndexOf(layer);
        var stack = Without(project.Stack, layer);
        var active = project.ActiveLayer != layer
            ? project.ActiveLayer
            : (at > 0 ? order[at - 1] : order.Skip(1).FirstOrDefault());
        return project with { Layers = [.. project.Layers.Where(l => l.Id != layer)], Stack = stack, ActiveLayer = active };
    }

    /// <summary>Moves the layer to directly above another, in that one's folder, keeping whether it is enabled.</summary>
    public static Project MoveAbove(Project project, string layer, string below)
    {
        if (layer == below || StackOrder.Layers(project.Stack).FirstOrDefault(l => l.Layer == layer) is not { } item)
        {
            return project;
        }
        return project with { Stack = Insert(Without(project.Stack, layer), below, item) };
    }

    /// <summary>Moves the layer to the bottom of the stack, keeping whether it is enabled.</summary>
    public static Project MoveToBottom(Project project, string layer) =>
        StackOrder.Layers(project.Stack).FirstOrDefault(l => l.Layer == layer) is { } item ? project with { Stack = [item, .. Without(project.Stack, layer)] } : project;

    public static Project SetEnabled(Project project, string layer, bool enabled) => project with { Stack = Map(project.Stack, layer, l => l with { Enabled = enabled }) };

    public static Project Rename(Project project, string layer, string name) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer ? l with { Name = name } : l)] };

    public static Project Activate(Project project, string layer) => project with { ActiveLayer = layer };

    /// <summary>A layer ID the project does not hold yet.</summary>
    public static string NewId(Project project)
    {
        var taken = project.Layers.Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        var next = taken.Count + 1;
        while (taken.Contains(next.ToString(System.Globalization.CultureInfo.InvariantCulture)))
        {
            next++;
        }
        return next.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The project with every layer above the given one in game order switched off, what the project is through that layer.</summary>
    public static Project Through(Project project, string layer)
    {
        var kept = project.Enabled.Select(l => l.Id).TakeWhile(l => l != layer).Append(layer).ToHashSet(StringComparer.Ordinal);
        StackItem Off(StackItem item) => item switch
        {
            LayerItem l => kept.Contains(l.Layer) ? l : l with { Enabled = false },
            FolderItem f => f with { Items = [.. f.Items.Select(Off)] },
            _ => item,
        };
        return project with { Stack = [.. project.Stack.Select(Off)] };
    }

    private static bool Contains(IReadOnlyList<StackItem> stack, string layer) => StackOrder.Layers(stack).Any(l => l.Layer == layer);

    // the stack with the item put directly above the layer, in its folder
    private static IReadOnlyList<StackItem> Insert(IReadOnlyList<StackItem> stack, string above, StackItem item) =>
    [
        .. stack.SelectMany(i => i switch
        {
            LayerItem l when l.Layer == above => [i, item],
            FolderItem f => [f with { Items = Insert(f.Items, above, item) }],
            _ => (IEnumerable<StackItem>)[i],
        }),
    ];

    private static IReadOnlyList<StackItem> Without(IReadOnlyList<StackItem> stack, string layer) =>
    [
        .. stack.Where(i => i is not LayerItem l || l.Layer != layer).Select(i => i is FolderItem f ? f with { Items = Without(f.Items, layer) } : i),
    ];

    private static IReadOnlyList<StackItem> Map(IReadOnlyList<StackItem> stack, string layer, Func<LayerItem, LayerItem> change) =>
    [
        .. stack.Select(i => i switch
        {
            LayerItem l when l.Layer == layer => change(l),
            FolderItem f => f with { Items = Map(f.Items, layer, change) },
            _ => i,
        }),
    ];
}
