// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>The keywords each record type's winning records carry, read once per type when first asked.</summary>
public sealed class KeywordUsage(RecordResolver records)
{
    private readonly PluginReader _reader = new(records.Data);
    private readonly ConcurrentDictionary<string, Lazy<IReadOnlySet<FormKey>?>> _byType = [with(StringComparer.Ordinal)];

    /// <param name="recordType">A record type's name, such as <c>Armor</c>; one the game lacks carries none.</param>
    /// <returns>Null when the type's records cannot be read.</returns>
    public IReadOnlySet<FormKey>? On(string recordType) =>
        _byType.GetOrAdd(recordType, type => new Lazy<IReadOnlySet<FormKey>?>(() => Untrusted.Try(() => Read(type)))).Value;

    // reads only the keywords, from each winning plugin, without copying records
    private HashSet<FormKey> Read(string recordType)
    {
        if (records.Kinds.FirstOrDefault(k => k.Name == recordType) is not { } kind)
        {
            return [];
        }
        var used = new ConcurrentBag<FormKey>();
        Parallel.ForEach(records.Catalog(kind).Records.GroupBy(r => r.Plugin), group =>
        {
            var keys = group.Select(r => r.FormKey).ToHashSet();
            using var mod = _reader.Open(group.Key);
            foreach (var record in mod.EnumerateMajorRecords(kind.Getter).Where(r => keys.Contains(r.FormKey)))
            {
                foreach (var keyword in (record as IKeywordedGetter)?.Keywords ?? [])
                {
                    used.Add(keyword.FormKey);
                }
            }
        });
        return [.. used];
    }
}
