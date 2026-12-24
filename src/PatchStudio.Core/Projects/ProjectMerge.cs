// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Projects;

/// <summary>A chosen layer that edits records an unchosen layer of the source creates, which the project would not have.</summary>
/// <param name="Layer">The chosen layer's name.</param>
/// <param name="Records">How many of those records it edits.</param>
public sealed record MergeGap(string Layer, int Records);

/// <summary>Brings layers of another project into this one: new layer IDs, the records they create at IDs free here with every reference following,
/// a folder per section named after the source project at the top of that section.</summary>
public static class ProjectMerge
{
    /// <summary>The chosen layers that edit records an unchosen layer of the source creates.</summary>
    public static IReadOnlyList<MergeGap> Gaps(Project source, IReadOnlySet<string> chosen)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(chosen);
        var left = source.Layers.Where(l => !chosen.Contains(l.Id)).SelectMany(l => l.Created).Select(c => c.Record).ToHashSet();
        return
        [
            .. source.Layers.Where(l => chosen.Contains(l.Id))
                .Select(l => new MergeGap(l.Name, FormRemap.Named(l).Concat(l.Carried.SelectMany(r => r.EnumerateFormLinks().Select(k => k.FormKey))).Distinct().Count(left.Contains)))
                .Where(g => g.Records > 0),
        ];
    }

    /// <param name="target">The open project.</param>
    /// <param name="source">The project the layers come from.</param>
    /// <param name="chosen">The IDs of the source's layers to bring in.</param>
    /// <param name="release">The open project's game.</param>
    /// <param name="annotations">Whether the source's review flags and dismissals come too, for the records they name.</param>
    public static Project Merge(Project target, Project source, IReadOnlySet<string> chosen, GameRelease release, bool annotations = false)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(chosen);
        var sourced = source.Layers.SelectMany(l => l.Created).Select(c => c.Record).ToHashSet();
        var allocator = StableAllocator.For(target, release, avoid: sourced.Select(r => r.ID));
        var forms = new Dictionary<FormKey, FormKey>();
        foreach (var created in source.Layers.Where(l => chosen.Contains(l.Id)).SelectMany(l => l.Created).Select(c => c.Record).Distinct())
        {
            forms[created] = allocator.GetNextFormKey();
        }
        // a record only layers left out create keeps naming nothing here
        var taken = StableAllocator.Taken(target);
        var left = sourced.Where(r => !forms.ContainsKey(r)).ToHashSet();
        foreach (var record in left.Where(r => taken.Contains(r.ID)))
        {
            forms[record] = allocator.GetNextFormKey();
        }
        // each new ID counted as taken before the next is given, folders' among them
        var project = target;
        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in StackOrder.Layers(source.Stack).Where(l => chosen.Contains(l.Layer)))
        {
            ids[item.Layer] = LayerOperations.NewId(project);
            project = project with { Layers = [.. project.Layers, new RulesLayer(ids[item.Layer], "", "")] };
        }
        List<RulesLayer> moved = [.. source.Layers.Where(l => chosen.Contains(l.Id)).Select(l => Moved(l, ids[l.Id], forms, left))];
        List<StackItem> folders = [];
        foreach (var section in moved.GroupBy(l => l.Target, StringComparer.Ordinal))
        {
            var folder = new FolderItem(
                LayerOperations.NewId(project with { Stack = [.. project.Stack, .. folders] }), source.Name,
                [.. StackOrder.Layers(source.Stack).Where(i => ids.TryGetValue(i.Layer, out var to) && section.Any(l => l.Id == to)).Select(i => new LayerItem(ids[i.Layer], i.Enabled))]);
            folders.Add(folder);
        }
        project = target with { Layers = [.. target.Layers, .. moved], Stack = [.. target.Stack, .. folders] };
        if (!annotations)
        {
            return project;
        }
        FormKey Map(FormKey form) => forms.GetValueOrDefault(form, form);
        var flags = target.Flags.ToDictionary();
        foreach (var (record, flag) in source.Flags)
        {
            flags.TryAdd(Map(record), flag);
        }
        var dismissals = target.Dismissals.ToDictionary();
        foreach (var (record, traits) in source.Dismissals)
        {
            dismissals[Map(record)] = dismissals.TryGetValue(Map(record), out var had) ? had.Union(traits, StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal) : traits;
        }
        return project with { Flags = flags, Dismissals = dismissals };
    }

    // the layer under its new ID, every form it names, every record it stores and every record its run was asked about as they are here; a record
    // only layers left out create is no longer asked about
    private static RulesLayer Moved(RulesLayer layer, string id, Dictionary<FormKey, FormKey> forms, HashSet<FormKey> left)
    {
        List<IMajorRecordGetter> carried = [];
        foreach (var record in layer.Carried)
        {
            var copy = record.Duplicate(forms.GetValueOrDefault(record.FormKey, record.FormKey));
            copy.RemapLinks(forms);
            carried.Add(copy);
        }
        return CarriedValues.Named(FormRemap.Layer(layer, f => forms.GetValueOrDefault(f, f)) with
        {
            Id = id,
            Carried = carried,
            Run = layer.Run is { } run
                ? run with { Inputs = run.Inputs with { Asked = run.Inputs.Asked.Where(a => !left.Contains(a)).Select(a => forms.GetValueOrDefault(a, a)).ToHashSet() } }
                : null,
        });
    }
}
