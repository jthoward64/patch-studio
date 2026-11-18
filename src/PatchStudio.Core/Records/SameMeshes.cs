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
    /// <param name="textures">Whether their texture overrides must match too.</param>
    public static IReadOnlySet<FormKey> As(RecordResolver records, RecordKind kind, IEnumerable<RecordSummary> selected, bool textures)
    {
        var keys = Keys(records, kind, records.Catalog(kind).Records, textures);
        var wanted = selected.Select(s => keys.GetValueOrDefault(s.FormKey)).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return keys.Where(k => k.Value is { } key && wanted.Contains(key)).Select(k => k.Key).ToHashSet();
    }

    /// <summary>The records built from the same meshes as another, a group each.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="kind">The records' type.</param>
    /// <param name="summaries">The records.</param>
    /// <param name="textures">Whether their texture overrides must match too.</param>
    /// <returns>Each group of two or more, the record whose plugin loads first leading it.</returns>
    public static IReadOnlyList<IReadOnlyList<FormKey>> Stacks(RecordResolver records, RecordKind kind, IReadOnlyList<RecordSummary> summaries, bool textures)
    {
        var order = records.Data.LoadOrder.Plugins.Select((p, i) => (p.ModKey, i)).ToDictionary(p => p.ModKey, p => p.i);
        var byKey = summaries.ToDictionary(s => s.FormKey);
        return
        [
            .. Keys(records, kind, summaries, textures).Where(k => k.Value is not null)
                .GroupBy(k => k.Value, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => (IReadOnlyList<FormKey>)
                [
                    .. g.Select(k => byKey[k.Key])
                        .OrderBy(s => order.GetValueOrDefault(s.Origin, int.MaxValue))
                        .ThenBy(s => s.Name ?? s.EditorId, StringComparer.OrdinalIgnoreCase)
                        .Select(s => s.FormKey),
                ]),
        ];
    }

    /// <summary>What each record is drawn from, as a <see cref="MeshKey"/>: an armor's addons' models, another record's own.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="kind">The records' type.</param>
    /// <param name="summaries">The records.</param>
    /// <param name="textures">Whether texture overrides count too.</param>
    /// <returns>Each record's key; null for a record drawn from nothing.</returns>
    public static IReadOnlyDictionary<FormKey, string?> Keys(RecordResolver records, RecordKind kind, IEnumerable<RecordSummary> summaries, bool textures)
    {
        var reader = RecordReaders.For(records.Data.Source.Release);
        var read = records.Records(kind, summaries);
        var addons = read.ToDictionary(r => r.Key, r => reader.Addons(r.Value));
        if (addons.Values.All(a => a.Count == 0))
        {
            return read.ToDictionary(r => r.Key, r => reader.Meshes(r.Value, textures));
        }
        var addonKind = records.Kinds.Single(k => k.Name == "ArmorAddon");
        var catalog = records.Catalog(addonKind);
        var addonKeys = records.Records(addonKind, addons.Values.SelectMany(a => a).Distinct().Select(catalog.Find).OfType<RecordSummary>())
            .ToDictionary(a => a.Key, a => reader.Meshes(a.Value, textures));
        return addons.ToDictionary(a => a.Key, a => MeshKey.Combine(a.Value.Select(addonKeys.GetValueOrDefault)));
    }
}
