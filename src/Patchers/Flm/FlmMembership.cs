// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>Which collections each scanned record belongs to, matched again only for a record the host hands as a new object, which it
/// does when the record's Edits or the frameworks before FLM change it.</summary>
/// <param name="collections">The collections.</param>
internal sealed class FlmMembership(FlmCollections collections)
{
    // by the modlist's keywords, then the collections' key: one membership for layers opened again with the same collections
    private static readonly ConditionalWeakTable<IEnumerable<FormKey>, HeldMemo<string>> Shared = [];

    /// <summary>The membership of layers with these collections, shared while a layer holds it, so one opened again matches only records it has
    /// not met.</summary>
    public static FlmMembership For(IModlistContext modlist, FlmCollections collections) =>
        Shared.GetValue(modlist.Keywords, static _ => new()).Of(collections.Key, () => new FlmMembership(collections));

    private static readonly string Work = Strings.WorkingOutCollections;
    private const int ReportEvery = 2000;

    // replaced whole, never changed once set, so layers sharing the membership read it from any thread; by object, then by form and keywords, since
    // a chain made again hands records as new objects
    private volatile Dictionary<IRecordContext, int[]> _matched = [with(ReferenceEqualityComparer.Instance)];
    private volatile Dictionary<(FormKey Form, KeywordSet Keywords), int[]> _byKeywords = [];

    /// <summary>Each stored collection's members among every record of the scanned types, in FLM's order.</summary>
    /// <param name="records">The records as the frameworks before FLM leave them.</param>
    public IReadOnlyDictionary<string, IReadOnlyList<FormKey>> Members(IRuntimeRecords records)
    {
        var names = collections.Names;
        var members = names.Select(_ => new List<FormKey>()).ToArray();
        Dictionary<IRecordContext, int[]> matched = [with(_matched.Count, ReferenceEqualityComparer.Instance)];
        Dictionary<(FormKey Form, KeywordSet Keywords), int[]> byKeywords = [with(_byKeywords.Count)];
        var lists = collections.Scanned.Select(records.All).ToList();
        var total = Math.Max(1, lists.Sum(l => l.Count));
        var read = 0;
        try
        {
            foreach (var record in lists.SelectMany(l => l))
            {
                if (read++ % ReportEvery == 0)
                {
                    records.Progress.Report(new RuntimeWork(Work, (double)read / total, Timed: true));
                }
                if (!matched.TryGetValue(record, out var hits) && !_matched.TryGetValue(record, out hits))
                {
                    var key = (record.FormKey, new KeywordSet(record.KeywordRefs));
                    if (!byKeywords.TryGetValue(key, out hits) && !_byKeywords.TryGetValue(key, out hits))
                    {
                        hits = collections.Match(record);
                    }
                    byKeywords[key] = hits;
                }
                matched[record] = hits;
                foreach (var hit in hits)
                {
                    members[hit].Add(record.FormKey);
                }
            }
        }
        finally
        {
            records.Progress.Report(null);
        }
        (_matched, _byKeywords) = (matched, byKeywords);
        return names.Select((n, i) => (n, i)).ToDictionary(p => p.n, IReadOnlyList<FormKey> (p) => members[p.i], StringComparer.Ordinal);
    }

    // a record's keywords, equal for the same keywords in any order
    private sealed class KeywordSet : IEquatable<KeywordSet>
    {
        private readonly KeywordRef[] _keywords;
        private readonly int _hash;

        public KeywordSet(IEnumerable<KeywordRef> keywords)
        {
            _keywords = [.. keywords.Distinct().OrderBy(k => k.GetHashCode())];
            _hash = _keywords.Aggregate(_keywords.Length, (sum, k) => sum + k.GetHashCode());
        }

        // keywords whose hashes tie may sort apart, so two equal sets can read as different: only a match worked out again
        public bool Equals(KeywordSet? other) => other is not null && _hash == other._hash && _keywords.AsSpan().SequenceEqual(other._keywords);

        public override bool Equals(object? obj) => Equals(obj as KeywordSet);

        public override int GetHashCode() => _hash;
    }
}
