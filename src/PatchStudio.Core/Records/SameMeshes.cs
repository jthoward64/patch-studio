// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Records;

public static class SameMeshes
{
    /// <summary>Every record of the type built from the same meshes as any of the records, those included.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="kind">The records' type.</param>
    /// <param name="selected">The records to match.</param>
    public static IReadOnlySet<FormKey> As(RecordResolver records, RecordKind kind, IEnumerable<RecordSummary> selected)
    {
        var reader = RecordReaders.For(records.Data.Source.Release);
        var all = records.Records(kind, records.Catalog(kind).Records);
        var wanted = selected.Select(s => all.GetValueOrDefault(s.FormKey)).OfType<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter>()
            .Select(reader.Meshes).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        return all.Where(r => reader.Meshes(r.Value) is { } meshes && wanted.Contains(meshes)).Select(r => r.Key).ToHashSet();
    }
}
