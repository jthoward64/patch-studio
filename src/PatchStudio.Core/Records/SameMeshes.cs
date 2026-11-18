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
        var keys = Keys(records, kind, records.Catalog(kind).Records);
        var wanted = selected.Select(s => keys.GetValueOrDefault(s.FormKey)).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        return keys.Where(k => k.Value is { } key && wanted.Contains(key)).Select(k => k.Key).ToHashSet();
    }

    /// <summary>What each record is built from; records with equal keys, ignoring case, share their meshes.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="kind">The records' type.</param>
    /// <param name="summaries">The records.</param>
    /// <returns>Each record's key; null for a record built from nothing.</returns>
    public static IReadOnlyDictionary<FormKey, string?> Keys(RecordResolver records, RecordKind kind, IEnumerable<RecordSummary> summaries)
    {
        var reader = RecordReaders.For(records.Data.Source.Release);
        return records.Records(kind, summaries).ToDictionary(r => r.Key, r => reader.Meshes(r.Value));
    }
}
