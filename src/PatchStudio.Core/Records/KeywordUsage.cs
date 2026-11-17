// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;

namespace PatchStudio.Core.Records;

/// <summary>The keywords each record type's winning records carry, read once per type when first asked.</summary>
public sealed class KeywordUsage(RecordResolver records)
{
    private readonly ConcurrentDictionary<string, Lazy<IReadOnlySet<FormKey>>> _byType = [with(StringComparer.Ordinal)];

    /// <param name="recordType">A record type's name, such as <c>Armor</c>; one the game lacks carries none.</param>
    public IReadOnlySet<FormKey> On(string recordType) =>
        _byType.GetOrAdd(recordType, type => new Lazy<IReadOnlySet<FormKey>>(() => Read(type), LazyThreadSafetyMode.PublicationOnly)).Value;

    private HashSet<FormKey> Read(string recordType) =>
        records.Kinds.FirstOrDefault(k => k.Name == recordType) is { } kind
            ? [.. records.Records(kind, records.Catalog(kind).Records).Values.SelectMany(r => (r as IKeywordedGetter)?.Keywords?.Select(k => k.FormKey) ?? [])]
            : [];
}
