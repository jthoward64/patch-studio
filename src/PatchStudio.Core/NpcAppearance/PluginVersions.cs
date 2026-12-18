// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.NpcAppearance;

internal static class PluginVersions
{
    /// <summary>Hands over each plugin's version of the records named for it, each plugin opened once and plugins read side by side; a plugin that
    /// cannot be opened is left out, as its catalog already reports.</summary>
    public static void Each(PluginReader reader, IEnumerable<(ModKey Plugin, RecordKind Kind, FormKey Record)> wanted, Action<ModKey, IMajorRecordGetter> read) =>
        Parallel.ForEach(wanted.GroupBy(w => w.Plugin), group =>
        {
            if (Untrusted.Try(() => reader.Open(group.Key)) is not { } mod)
            {
                return;
            }
            using (mod)
            {
                foreach (var byKind in group.GroupBy(w => w.Kind))
                {
                    var records = byKind.Select(w => w.Record).ToHashSet();
                    foreach (var record in byKind.Key.In(mod).Where(r => records.Contains(r.FormKey)))
                    {
                        read(group.Key, record);
                    }
                }
            }
        });

    /// <summary>Copies of each plugin's version of the records named for it.</summary>
    public static IReadOnlyDictionary<(ModKey Plugin, FormKey Record), IMajorRecord> Copies(PluginReader reader, IEnumerable<(ModKey Plugin, RecordKind Kind, FormKey Record)> wanted)
    {
        var copies = new System.Collections.Concurrent.ConcurrentDictionary<(ModKey, FormKey), IMajorRecord>();
        Each(reader, wanted, (plugin, record) => copies[(plugin, record.FormKey)] = record.DeepCopy());
        return copies;
    }
}
