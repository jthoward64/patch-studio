// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>What one read of every active plugin's records gives: the records each makes anew, and those of its masters it deletes.</summary>
/// <param name="NewForms">Each plugin's new records, in load order.</param>
/// <param name="Deleted">The masters' records each plugin deletes, in load order and then the plugin's own order.</param>
public sealed record PluginRecordWalk(IReadOnlyList<NewForms> NewForms, IReadOnlyList<DeletedRecord> Deleted)
{
    /// <summary>Reads every active plugin's records; one that cannot be read is left out.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="kinds">The record types, listed and placed, that name a deleted record's type.</param>
    public static PluginRecordWalk Of(GameData data, IReadOnlyList<RecordKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(data);
        var reader = new PluginReader(data);
        var read = data.LoadOrder.Active.AsParallel().AsOrdered().Select(p => Untrusted.Run(() =>
        {
            using var mod = reader.Open(p.ModKey);
            List<uint> ids = [];
            List<DeletedRecord> deleted = [];
            foreach (var record in mod.EnumerateMajorRecords())
            {
                if (record.FormKey.ModKey == p.ModKey)
                {
                    ids.Add(record.FormKey.ID);
                }
                else if (record.IsDeleted)
                {
                    deleted.Add(new DeletedRecord(p.ModKey, record.FormKey, NameOf(record, kinds)));
                }
            }
            return (new NewForms(p.ModKey, ids.Count, ids.Count == 0 ? null : ids.Min(), ids.Count == 0 ? null : ids.Max()), deleted);
        }).TryGet(out var plugin, out _) ? plugin : ((NewForms, List<DeletedRecord>)?)null).OfType<(NewForms New, List<DeletedRecord> Deleted)>().ToList();
        return new([.. read.Select(r => r.New)], [.. read.SelectMany(r => r.Deleted)]);
    }

    private static string NameOf(IMajorRecordGetter record, IReadOnlyList<RecordKind> kinds) =>
        kinds.FirstOrDefault(k => k.Getter.IsInstanceOfType(record))?.Name ?? record.Registration.Name;
}
