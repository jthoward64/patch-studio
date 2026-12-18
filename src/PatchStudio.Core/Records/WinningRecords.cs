// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

internal static class WinningRecords
{
    /// <summary>Reads each winning record of a type from its plugin, without copying it, plugins in parallel.</summary>
    public static void Each(RecordResolver records, PluginReader reader, RecordKind kind, Action<IMajorRecordGetter> read) =>
        Parallel.ForEach(records.Catalog(kind).Records.GroupBy(r => r.Plugin), group =>
        {
            var keys = group.Select(r => r.FormKey).ToHashSet();
            using var mod = reader.Open(group.Key);
            foreach (var record in kind.In(mod).Where(r => keys.Contains(r.FormKey)))
            {
                read(record);
            }
        });
}
