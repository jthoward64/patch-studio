// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Bash;

namespace PatchStudio.Core.Records.Merges;

/// <summary>The leveled lists, containers and NPC inventories of a modlist that two or more plugins override, merged over their chains.</summary>
internal static class MergeScan
{
    private sealed record Holder(ModKey Plugin, IReadOnlySet<ModKey> Masters, IReadOnlySet<string> Tags);

    /// <summary>Those whose merge differs from the winner's version, by type and then record; a plugin that cannot be read is left out.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="only">The one record to merge; every one when null.</param>
    public static IReadOnlyList<MergedRecord> Of(GameData data, RecordSummary? only = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        var kinds = MergeKind.For(data.Source.Release);
        var tags = new Lazy<BashTags>(() => BashTags.Of(data));
        var chains = OverrideChains.Of(
            data, kinds, k => k.Getter, 3,
            mod => new Holder(mod.ModKey, mod.MasterReferences.Select(m => m.Master).ToHashSet(), tags.Value.For(mod)),
            (kind, record) => (Entries: kind.Entries(record), Fields: kind.Fields?.Invoke(record)), only: only);
        List<MergedRecord> merged = [];
        foreach (var chain in chains)
        {
            var versions = chain.Versions.Select(v => (Version: new MergeVersion<object>(v.Plugin.Plugin, v.Plugin.Masters, v.Plugin.Tags, v.Value.Entries), v.Value.Fields)).ToList();
            if (Merge(chain.Kind, chain.Record, [.. versions.Select(v => v.Version)], versions.ToDictionary(v => v.Version, v => v.Fields)) is { } record)
            {
                merged.Add(record);
            }
        }
        return [.. merged.OrderBy(m => kinds.ToList().IndexOf(m.Kind)).ThenBy(m => m.Record.ToString(), StringComparer.Ordinal)];
    }

    private static MergedRecord? Merge(MergeKind kind, FormKey record, IReadOnlyList<MergeVersion<object>> chain, Dictionary<MergeVersion<object>, ListFields?> fields)
    {
        var winner = chain[^1];
        var (entries, removedBy) = kind.Level is { } level ? ListMerge.Of(chain, kind.Form, level) : InventoryMerge.Of(chain, kind.Form);
        var merged = kind.Fields is null ? null : ListMerge.Fields(chain, v => fields[v]!);
        if (entries.SequenceEqual(winner.Entries) && Equals(merged, fields[winner]))
        {
            return null;
        }
        var had = winner.Entries.Select(kind.Form).ToHashSet();
        var has = entries.Select(kind.Form).ToHashSet();
        return new(
            record, kind, winner.Plugin, entries, merged,
            [.. entries.DistinctBy(kind.Form).Where(e => !had.Contains(kind.Form(e))).Select(e => new MergedEntry(kind.Form(e), Giver(chain, e)))],
            [.. had.Where(f => !has.Contains(f)).Select(f => new MergedEntry(f, removedBy[f]))]);
    }

    // entries equal by value may come from several plugins, so the one the merge took is told by reference
    private static ModKey Giver(IReadOnlyList<MergeVersion<object>> chain, object entry) =>
        chain.First(v => v.Entries.Contains(entry, ReferenceEqualityComparer.Instance)).Plugin;
}
