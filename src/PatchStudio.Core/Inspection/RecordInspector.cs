// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Inspection;

public static class RecordInspector
{
    /// <summary>Reads the record from every plugin in its override chain and lines its fields up.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="kind">The record's type.</param>
    /// <param name="record">The record.</param>
    /// <param name="after">Layers after the plugins, such as the record with runtime frameworks and with the project's Edits.</param>
    /// <param name="name">Names a form, such as a keyword's editor ID; values naming one show it.</param>
    public static InspectedRecord Read(
        GameData data, RecordKind kind, RecordSummary record, IReadOnlyList<(string Name, IMajorRecordGetter Record)>? after = null, Func<FormKey, string?>? name = null)
    {
        after ??= [];
        var reader = new PluginReader(data);
        var layers = new IReadOnlyList<FieldNode>?[record.Overrides.Count + after.Count];
        Parallel.For(0, record.Overrides.Count, i => layers[i] = ReadLayer(reader, record.Overrides[i], kind, record.FormKey));
        for (var i = 0; i < after.Count; i++)
        {
            layers[record.Overrides.Count + i] = RecordFields.Read(after[i].Record);
        }
        return new InspectedRecord(
            record.FormKey,
            [.. record.Overrides.Select(p => p.FileName.String), .. after.Select(a => a.Name)],
            [.. RecordInspection.Compare(layers).Select(f => Named(f, name))]);
    }

    private static InspectedField Named(InspectedField field, Func<FormKey, string?>? name) =>
        name is null ? field : field with
        {
            Values = [.. field.Values.Select(v => FormKey.TryFactory(v) is { } form && name(form) is { } named ? $"{named} ({v})" : v)],
            Children = [.. field.Children.Select(c => Named(c, name))],
        };

    private static IReadOnlyList<FieldNode>? ReadLayer(PluginReader reader, ModKey plugin, RecordKind kind, FormKey key)
    {
        using var mod = reader.Open(plugin);
        return mod.EnumerateMajorRecords(kind.Getter).FirstOrDefault(r => r.FormKey == key) is { } found ? RecordFields.Read(RecordCopy.WithoutChildren(found)) : null;
    }
}
