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
    /// <param name="edited">A last layer: the record with the project's Edits, under a name.</param>
    public static InspectedRecord Read(GameData data, RecordKind kind, RecordSummary record, (string Name, IMajorRecordGetter Record)? edited = null)
    {
        var reader = new PluginReader(data);
        var layers = new IReadOnlyList<FieldNode>?[record.Overrides.Count + (edited is null ? 0 : 1)];
        Parallel.For(0, record.Overrides.Count, i => layers[i] = ReadLayer(reader, record.Overrides[i], kind, record.FormKey));
        if (edited is { } last)
        {
            layers[^1] = RecordFields.Read(last.Record);
        }
        return new InspectedRecord(
            record.FormKey,
            [.. record.Overrides.Select(p => p.FileName.String), .. edited is { } named ? [named.Name] : Array.Empty<string>()],
            RecordInspection.Compare(layers));
    }

    private static IReadOnlyList<FieldNode>? ReadLayer(PluginReader reader, ModKey plugin, RecordKind kind, FormKey key)
    {
        using var mod = reader.Open(plugin);
        return mod.EnumerateMajorRecords(kind.Getter).FirstOrDefault(r => r.FormKey == key) is { } found ? RecordFields.Read(found) : null;
    }
}
