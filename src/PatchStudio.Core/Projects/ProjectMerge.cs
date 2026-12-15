// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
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
        var left = source.Layers.Where(l => !chosen.Contains(l.Id)).SelectMany(l => l.Created).Select(c => c.Record.ToString()).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. source.Layers.Where(l => chosen.Contains(l.Id))
                .Select(l => new MergeGap(l.Name, Values(LayerXml.ToXml(l with { Run = null })).Where(left.Contains).Distinct(StringComparer.Ordinal).Count()))
                .Where(g => g.Records > 0),
        ];
    }

    /// <param name="target">The open project.</param>
    /// <param name="source">The project the layers come from.</param>
    /// <param name="chosen">The IDs of the source's layers to bring in.</param>
    /// <param name="annotations">Whether the source's review flags and dismissals come too, for the records they name.</param>
    public static Project Merge(Project target, Project source, IReadOnlySet<string> chosen, bool annotations = false)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(chosen);
        var used = target.Layers.SelectMany(l => l.Created).Select(c => c.Record.ID).Concat(target.Ids.Records.Keys).ToHashSet();
        var next = ProjectRecords.FirstId;
        var forms = new Dictionary<FormKey, FormKey>();
        foreach (var created in source.Layers.Where(l => chosen.Contains(l.Id)).SelectMany(l => l.Created).Select(c => c.Record).Distinct())
        {
            while (used.Contains(next))
            {
                next++;
            }
            used.Add(next);
            forms[created] = new FormKey(ProjectRecords.Plugin, next);
        }
        // each new ID counted as taken before the next is given, folders' among them
        var project = target;
        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in StackOrder.Layers(source.Stack).Where(l => chosen.Contains(l.Layer)))
        {
            ids[item.Layer] = LayerOperations.NewId(project);
            project = project with { Layers = [.. project.Layers, new RulesLayer(ids[item.Layer], "", "")] };
        }
        List<RulesLayer> moved = [.. source.Layers.Where(l => chosen.Contains(l.Id)).Select(l => Moved(l, ids[l.Id], forms, ids))];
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

    // the layer under its new ID, every form and layer it names as they are here
    private static RulesLayer Moved(RulesLayer layer, string id, Dictionary<FormKey, FormKey> forms, Dictionary<string, string> layers)
    {
        var written = LayerXml.ToXml(layer with { Run = null });
        var named = forms.ToDictionary(f => f.Key.ToString(), f => f.Value.ToString(), StringComparer.Ordinal);
        foreach (var attribute in written.DescendantsAndSelf().Attributes())
        {
            if (named.TryGetValue(attribute.Value, out var form))
            {
                attribute.Value = form;
            }
            else if (attribute.Name.LocalName == "layer" && attribute.Parent?.Name.LocalName == "carryField" && layers.TryGetValue(attribute.Value, out var into))
            {
                attribute.Value = into;
            }
        }
        foreach (var text in written.DescendantNodes().OfType<XText>().Where(t => named.ContainsKey(t.Value)))
        {
            text.Value = named[text.Value];
        }
        var read = LayerXml.FromXml(written, lenient: false) ?? throw new InvalidOperationException($"Layer {layer.Name} did not read back");
        List<IMajorRecordGetter> carried = [];
        foreach (var record in layer.Carried)
        {
            var copy = record.Duplicate(forms.GetValueOrDefault(record.FormKey, record.FormKey));
            copy.RemapLinks(forms);
            carried.Add(copy);
        }
        return read with { Id = id, Run = layer.Run, Carried = carried };
    }

    // every attribute value and text the layer's file holds
    private static IEnumerable<string> Values(XElement written) =>
        written.DescendantsAndSelf().Attributes().Select(a => a.Value).Concat(written.DescendantNodes().OfType<XText>().Select(t => t.Value));
}
