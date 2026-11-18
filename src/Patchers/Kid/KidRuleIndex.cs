// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Patchers.Kid;

/// <param name="Order">Its place among every rule installed; unique.</param>
/// <param name="Rule">The rule.</param>
/// <param name="WatchesKeywords">Whether keywords added since can make it match.</param>
/// <param name="Excluding">The keywords sharing an exclusive group with its keyword, any of which a record holding keeps it from matching.</param>
internal sealed record IndexedRule(int Order, KidRule Rule, bool WatchesKeywords, KidKeyword[] Excluding);

/// <summary>One record type's general rules, found through what their required entries name instead of tried one by one.</summary>
internal sealed class KidRuleIndex
{
    private static readonly Comparer<IndexedRule> ByOrder = Comparer<IndexedRule>.Create((a, b) => a.Order.CompareTo(b.Order));

    private readonly Dictionary<FormKey, IndexedRule[]> _byForm;
    private readonly Dictionary<string, IndexedRule[]> _byText;
    private readonly Dictionary<string, IndexedRule[]> _byPlugin;
    private readonly Dictionary<string, IndexedRule[]> _byRuntime;

    /// <param name="rules">The rules, in order.</param>
    public KidRuleIndex(IReadOnlyList<IndexedRule> rules)
    {
        // a rule is indexed only when every entry it requires is one the lookups below find
        var indexed = rules.Where(r => r.Rule.Filters.Required is { Count: > 0 } required
            && required.All(f => f is FormFilter or ExactString or PluginFilter or RuntimeKeywordFilter)).ToHashSet();
        Scanned = [.. rules.Where(r => !indexed.Contains(r))];
        var entries = indexed.SelectMany(r => r.Rule.Filters.Required.Select(f => (Filter: f, Rule: r))).ToList();
        _byForm = By(entries.Where(e => e.Filter is FormFilter).Select(e => (((FormFilter)e.Filter).Form, e.Rule)), EqualityComparer<FormKey>.Default);
        _byText = By(entries.Where(e => e.Filter is ExactString).Select(e => (KidText.Lower(((ExactString)e.Filter).Text), e.Rule)), StringComparer.Ordinal);
        _byPlugin = By(entries.Where(e => e.Filter is PluginFilter).Select(e => (((PluginFilter)e.Filter).Plugin, e.Rule)), StringComparer.OrdinalIgnoreCase);
        _byRuntime = By(entries.Where(e => e.Filter is RuntimeKeywordFilter).Select(e => (((RuntimeKeywordFilter)e.Filter).EditorId, e.Rule)), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Rules tried on every record, in order.</summary>
    public IndexedRule[] Scanned { get; }

    /// <summary>The rules to try on the record as it stands, in order, with others besides.</summary>
    /// <param name="record">The record.</param>
    /// <param name="others">Rules to try as well.</param>
    public KidCandidates For(KidRecord record, IEnumerable<IndexedRule> others)
    {
        var hits = new List<IndexedRule>(others);
        hits.AddRange(Find(_byForm, record.Record.FormKey));
        foreach (var keyword in record.Keywords)
        {
            hits.AddRange(Find(_byForm, keyword));
        }
        hits.AddRange(Find(_byText, record.EditorId));
        hits.AddRange(Find(_byText, record.Name));
        hits.AddRange(Find(_byPlugin, record.Record.FormKey.ModKey.FileName.String));
        foreach (var keyword in record.RuntimeKeywords)
        {
            hits.AddRange(Find(_byRuntime, keyword));
        }
        return new KidCandidates(Scanned, new SortedSet<IndexedRule>(hits, ByOrder));
    }

    /// <summary>The indexed rules a record can newly match once it holds the keyword.</summary>
    public IReadOnlyList<IndexedRule> Holding(KidKeyword keyword) =>
        keyword.Form is { } form ? Find(_byForm, form) : Find(_byRuntime, keyword.EditorId!);

    private static IndexedRule[] Find<TKey>(Dictionary<TKey, IndexedRule[]> index, TKey key) where TKey : notnull =>
        index.GetValueOrDefault(key) ?? [];

    private static Dictionary<TKey, IndexedRule[]> By<TKey>(IEnumerable<(TKey Key, IndexedRule Rule)> entries, IEqualityComparer<TKey> comparer) where TKey : notnull =>
        entries.GroupBy(e => e.Key, comparer).ToDictionary(g => g.Key, g => g.Select(e => e.Rule).Distinct().ToArray(), comparer);

    /// <summary>Scanned rules and found ones merged in order; rules can join ahead of the current one.</summary>
    internal sealed class KidCandidates(IndexedRule[] scanned, SortedSet<IndexedRule> found)
    {
        private int _next;
        private int _current = -1;

        public bool Next(out IndexedRule rule)
        {
            var scan = _next < scanned.Length ? scanned[_next] : null;
            var hit = found.Min;
            if (scan is null && hit is null)
            {
                rule = null!;
                return false;
            }
            if (hit is null || (scan is not null && scan.Order < hit.Order))
            {
                rule = scan!;
                _next++;
            }
            else
            {
                rule = hit;
                found.Remove(hit);
            }
            _current = rule.Order;
            return true;
        }

        /// <summary>Adds the rules that come after the current one; earlier ones wait for the next pass.</summary>
        public void Include(IEnumerable<IndexedRule> rules) => found.UnionWith(rules.Where(r => r.Order > _current));
    }
}
