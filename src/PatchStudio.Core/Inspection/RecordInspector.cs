// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Inspection;

public static class RecordInspector
{
    /// <summary>Reads the record from every plugin in its override chain and lines its fields up.</summary>
    public static InspectedRecord Read(GameData data, RecordKind kind, RecordSummary record)
    {
        var reader = new PluginReader(data);
        var layers = new IReadOnlyList<FieldNode>?[record.Overrides.Count];
        Parallel.For(0, layers.Length, i => layers[i] = ReadLayer(reader, record.Overrides[i], kind, record.FormKey));
        return new InspectedRecord(record.FormKey, record.Overrides, RecordInspection.Compare(layers));
    }

    private static IReadOnlyList<FieldNode>? ReadLayer(PluginReader reader, ModKey plugin, RecordKind kind, FormKey key)
    {
        using var mod = reader.Open(plugin);
        return mod.EnumerateMajorRecords(kind.Getter).FirstOrDefault(r => r.FormKey == key) is { } found ? RecordFields.Read(found) : null;
    }
}
