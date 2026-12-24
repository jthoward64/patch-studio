// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>Operations on a project's layers, each giving the project after it.</summary>
public static class LayerOperations
{
    /// <summary>Adds the layer directly above the active one when it has the same target, else above the highest layer of its target, else on
    /// top, in that one's folder.</summary>
    /// <param name="project">The project.</param>
    /// <param name="layer">The new layer.</param>
    /// <param name="active">The active layer's ID; null for none.</param>
    public static Project Add(Project project, RulesLayer layer, string? active)
    {
        var item = new LayerItem(layer.Id);
        var sameTarget = project.Layers.Where(l => l.Target == layer.Target).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        var below = active is not null && sameTarget.Contains(active)
            ? active
            : StackOrder.Layers(project.Stack).Select(l => l.Layer).LastOrDefault(sameTarget.Contains);
        var stack = below is not null && Contains(project.Stack, below)
            ? Insert(project.Stack, below, item)
            : [.. project.Stack, item];
        return project with { Layers = [.. project.Layers, layer], Stack = stack };
    }

    /// <summary>Adds a layer split off from another directly above that one, in its folder, enabled when that one is.</summary>
    /// <param name="project">The project.</param>
    /// <param name="from">The ID of the layer it is split off from.</param>
    /// <param name="layer">The new layer.</param>
    public static Project Split(Project project, string from, RulesLayer layer)
    {
        var item = StackOrder.Layers(project.Stack).First(l => l.Layer == from) with { Layer = layer.Id };
        return project with { Layers = [.. project.Layers, layer], Stack = Insert(project.Stack, from, item) };
    }

    /// <summary>Takes the layer out.</summary>
    public static Project Delete(Project project, string layer) =>
        project with { Layers = [.. project.Layers.Where(l => l.Id != layer)], Stack = Without(project.Stack, layer) };

    /// <summary>Moves the layer to directly above another, in that one's folder, keeping whether it is enabled.</summary>
    public static Project MoveAbove(Project project, string layer, string below)
    {
        if (layer == below || StackOrder.Layers(project.Stack).FirstOrDefault(l => l.Layer == layer) is not { } item)
        {
            return project;
        }
        return project with { Stack = Insert(Without(project.Stack, layer), below, item) };
    }

    /// <summary>The project with the entries added to the layer's mask, each once.</summary>
    public static Project Mask(Project project, string layer, IEnumerable<MaskEntry> entries) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer ? l with { Mask = [.. l.Mask.Concat(entries).Distinct()] } : l)] };

    /// <summary>The project with the entries taken out of the layer's mask.</summary>
    public static Project Unmask(Project project, string layer, IEnumerable<MaskEntry> entries)
    {
        var gone = entries.ToHashSet();
        return project with { Layers = [.. project.Layers.Select(l => l.Id == layer ? l with { Mask = [.. l.Mask.Where(m => !gone.Contains(m))] } : l)] };
    }

    /// <summary>The project with a generated layer's content and run replaced by what running it again gave, its mask and place kept.</summary>
    /// <param name="project">The project.</param>
    /// <param name="layer">The generated layer's ID.</param>
    /// <param name="rules">The new content's rules.</param>
    /// <param name="created">The new content's created records.</param>
    /// <param name="run">The new run.</param>
    public static Project Rerun(Project project, string layer, IReadOnlyList<Contract.Rules.Rule> rules, IReadOnlyList<CreateRecord> created, LayerRun run) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer ? l with { Rules = rules, Created = created, Run = LayerSettings.Stamped(l, run) } : l)] };

    /// <summary>The project with what a BodySlide layer has built replaced.</summary>
    public static Project Choose(Project project, string layer, OutfitChoices outfits) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Outfits is not null ? l with { Outfits = outfits } : l)] };

    /// <summary>The project with the faces an NPC Appearance layer gives replaced.</summary>
    public static Project Choose(Project project, string layer, NpcFaceChoices faces) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Faces is not null ? l with { Faces = faces } : l)] };

    /// <summary>The project with how a PGPatcher layer patches meshes replaced.</summary>
    public static Project Choose(Project project, string layer, MeshPatching patching) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Patching is not null ? l with { Patching = patching } : l)] };

    /// <summary>The project with which patches a Pandora layer applies replaced.</summary>
    public static Project Choose(Project project, string layer, BehaviorPatching patching) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Behaviors is not null ? l with { Behaviors = patching } : l)] };

    /// <summary>The project with how a DynDOLOD layer makes distant detail replaced.</summary>
    public static Project Choose(Project project, string layer, LodSettings settings) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Lod is not null ? l with { Lod = settings } : l)] };

    /// <summary>The project with how an xLODGen layer makes distant terrain replaced.</summary>
    public static Project Choose(Project project, string layer, TerrainSettings settings) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Terrain is not null ? l with { Terrain = settings } : l)] };

    /// <summary>The project with how a grass cache layer makes the cache replaced.</summary>
    public static Project Choose(Project project, string layer, GrassSettings settings) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Grass is not null ? l with { Grass = settings } : l)] };

    /// <summary>The project with which mods' voice files a LipGenerator layer makes lip data for replaced.</summary>
    public static Project Choose(Project project, string layer, LipChoices choices) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Lips is not null ? l with { Lips = choices } : l)] };

    /// <summary>The project with what an xVASynth layer makes voice files for replaced.</summary>
    public static Project Choose(Project project, string layer, VoiceChoices choices) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Voices is not null ? l with { Voices = choices } : l)] };

    /// <summary>The project with which fields a Restored Fields layer gives back replaced.</summary>
    public static Project Choose(Project project, string layer, FieldPicks picks) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer && l.Derived is DerivedLayer.RestoredFields ? l with { Picks = picks } : l)] };

    public static Project SetEnabled(Project project, string layer, bool enabled) => project with { Stack = Map(project.Stack, layer, l => l with { Enabled = enabled }) };

    public static Project Rename(Project project, string layer, string name) =>
        project with { Layers = [.. project.Layers.Select(l => l.Id == layer ? l with { Name = name } : l)] };

    /// <summary>The ID of the layer active as a project opens: the topmost made by hand, else the topmost; null when it has none.</summary>
    public static string? FirstActive(Project project)
    {
        var made = project.Layers.Where(l => l.TakesEdits).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        List<string> order = [.. StackOrder.Layers(project.Stack).Select(l => l.Layer)];
        return order.LastOrDefault(made.Contains) ?? order.LastOrDefault();
    }

    /// <summary>The ID of the active layer once a project is another: the same while it is there, else the nearest one left below it, else the
    /// lowest; null when none is left.</summary>
    /// <param name="active">The active layer's ID before; null for none.</param>
    /// <param name="before">The project before.</param>
    /// <param name="after">The project after.</param>
    public static string? StillActive(string? active, Project before, Project after)
    {
        var left = after.Layers.Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        return active is null ? FirstActive(after)
            : left.Contains(active) ? active
            : StackOrder.Layers(before.Stack).Select(l => l.Layer).TakeWhile(l => l != active).LastOrDefault(left.Contains)
                ?? StackOrder.Layers(after.Stack).Select(l => l.Layer).FirstOrDefault();
    }

    /// <summary>A layer ID the project does not hold yet.</summary>
    public static string NewId(Project project)
    {
        var taken = project.Layers.Select(l => l.Id).Concat(Folders(project.Stack).Select(f => f.Id)).ToHashSet(StringComparer.Ordinal);
        var next = project.Layers.Count + 1;
        while (taken.Contains(next.ToString(System.Globalization.CultureInfo.InvariantCulture)))
        {
            next++;
        }
        return next.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Layer IDs for that many new layers, none the project holds and each told apart.</summary>
    public static IReadOnlyList<string> NewIds(Project project, int count)
    {
        List<string> ids = [];
        for (var i = 0; i < count; i++)
        {
            ids.Add(NewId(project));
            project = project with { Layers = [.. project.Layers, new RulesLayer(ids[^1], "", "")] };
        }
        return ids;
    }

    /// <summary>The project with every layer above the given one in game order switched off, what the project is through that layer.</summary>
    public static Project Through(Project project, string layer, LayerOrder order) =>
        Keeping(project, [.. project.InGameOrder(order).Select(l => l.Id).TakeWhile(l => l != layer), layer]);

    /// <summary>The project with the given layer and every layer above it in game order switched off, what the layers below it make.</summary>
    public static Project Below(Project project, string layer, LayerOrder order) => Keeping(project, project.InGameOrder(order).Select(l => l.Id).TakeWhile(l => l != layer));

    /// <summary>The project as a run reads it: the layers below the layer run again, or for a new run those through the active one; none without an
    /// active layer.</summary>
    /// <param name="project">The project.</param>
    /// <param name="again">The layer run again; null for a new run.</param>
    /// <param name="active">The active layer's ID; null for none.</param>
    /// <param name="order">The order the game applies the project's sections in.</param>
    public static Project ReadBy(Project project, string? again, string? active, LayerOrder order) =>
        again is not null ? Below(project, again, order)
        : active is not null ? Through(project, active, order)
        : Keeping(project, []);

    /// <summary>The project with every layer but those given switched off.</summary>
    public static Project Keeping(Project project, IEnumerable<string> layers)
    {
        var kept = layers.ToHashSet(StringComparer.Ordinal);
        StackItem Off(StackItem item) => item switch
        {
            LayerItem l => kept.Contains(l.Layer) ? l : l with { Enabled = false },
            FolderItem f => f with { Items = [.. f.Items.Select(Off)] },
            _ => item,
        };
        return project with { Stack = [.. project.Stack.Select(Off)] };
    }

    /// <summary>Moves the layer to directly below another, in that one's folder, keeping whether it is enabled.</summary>
    public static Project MoveBelow(Project project, string layer, string above)
    {
        if (layer == above || StackOrder.Layers(project.Stack).FirstOrDefault(l => l.Layer == layer) is not { } item)
        {
            return project;
        }
        return project with { Stack = InsertBelow(Without(project.Stack, layer), above, item) };
    }

    /// <summary>The section a layer sits in: the plugin's for a layer a plugin holds, else its target's writer ID.</summary>
    public static string SectionOf(RulesLayer layer) => layer.Framework is null ? Export.EspWriter.Id : layer.Target;

    /// <summary>Moves the layer past as many layers of its section as asked, up for more than 0; nothing past either end.</summary>
    public static Project MoveWithin(Project project, string layer, int by)
    {
        var byId = project.Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
        if (!byId.TryGetValue(layer, out var moved))
        {
            return project;
        }
        var section = SectionOf(moved);
        List<string> peers = [.. StackOrder.Layers(project.Stack).Select(l => l.Layer).Where(id => byId.TryGetValue(id, out var l) && SectionOf(l) == section)];
        var to = peers.IndexOf(layer) + by;
        return to < 0 || to >= peers.Count || by == 0 ? project
            : by > 0 ? MoveAbove(project, layer, peers[to])
            : MoveBelow(project, layer, peers[to]);
    }

    /// <summary>Puts the layer in a new folder where it stands.</summary>
    /// <param name="project">The project.</param>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="name">The folder's name.</param>
    public static Project NewFolder(Project project, string layer, string name)
    {
        var id = NewId(project);
        IReadOnlyList<StackItem> Wrap(IReadOnlyList<StackItem> stack) =>
        [
            .. stack.Select(i => i switch
            {
                LayerItem l when l.Layer == layer => new FolderItem(id, name, [l]),
                FolderItem f => f with { Items = Wrap(f.Items) },
                _ => i,
            }),
        ];
        return project with { Stack = Wrap(project.Stack) };
    }

    public static Project RenameFolder(Project project, string folder, string name) => project with { Stack = MapFolder(project.Stack, folder, f => [f with { Name = name }]) };

    /// <summary>Takes the folder away, leaving what it holds where it stood.</summary>
    public static Project RemoveFolder(Project project, string folder) => project with { Stack = MapFolder(project.Stack, folder, f => f.Items) };

    /// <summary>Moves the layer to the top of the folder, keeping whether it is enabled.</summary>
    public static Project MoveInto(Project project, string layer, string folder)
    {
        if (StackOrder.Layers(project.Stack).FirstOrDefault(l => l.Layer == layer) is not { } item)
        {
            return project;
        }
        return project with { Stack = MapFolder(Without(project.Stack, layer), folder, f => [f with { Items = [.. f.Items, item] }]) };
    }

    private static IEnumerable<FolderItem> Folders(IEnumerable<StackItem> stack) =>
        stack.OfType<FolderItem>().SelectMany(f => Folders(f.Items).Prepend(f));

    private static IReadOnlyList<StackItem> MapFolder(IReadOnlyList<StackItem> stack, string folder, Func<FolderItem, IEnumerable<StackItem>> change) =>
    [
        .. stack.SelectMany(i => i is FolderItem f
            ? f.Id == folder ? change(f) : [f with { Items = MapFolder(f.Items, folder, change) }]
            : [i]),
    ];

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

    // the stack with the item put directly below the layer, in its folder
    private static IReadOnlyList<StackItem> InsertBelow(IReadOnlyList<StackItem> stack, string below, StackItem item) =>
    [
        .. stack.SelectMany(i => i switch
        {
            LayerItem l when l.Layer == below => [item, i],
            FolderItem f => [f with { Items = InsertBelow(f.Items, below, item) }],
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
