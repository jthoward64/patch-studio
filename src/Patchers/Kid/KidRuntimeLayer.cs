// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kid;

/// <summary>The keywords KID adds to a record from the installed rules.</summary>
public sealed class KidRuntimeLayer : IRuntimeLayer
{
    // KID orders rules so a keyword used as a filter is distributed first; repeating until nothing changes reaches the same end
    private const int MaxPasses = 16;

    private static readonly KidRuleIndex Empty = new([]);

    private readonly IModlistContext _modlist;
    private readonly KidConfig _config;
    private readonly Dictionary<string, KidRuleIndex> _general;
    private readonly ILookup<FormKey, IndexedRule> _byRecord;

    internal KidRuntimeLayer(IModlistContext modlist, KidConfig config)
    {
        _modlist = modlist;
        _config = config;
        var groups = config.ExclusiveGroups.SelectMany(g => g.Select(k => (Keyword: k, Group: g))).ToLookup(p => p.Keyword, p => p.Group);
        KidKeyword[] Excluding(KidKeyword keyword) => [.. groups[keyword].SelectMany(g => g).Where(k => k != keyword).Distinct()];
        bool IsKeyword(FormKey form) => modlist.KeywordEditorId(form) is not null;
        var rules = config.Rules.Select((r, i) => (Indexed: new IndexedRule(i, r, r.Filters.WatchesKeywords(IsKeyword), Excluding(r.Keyword)), Records: r.Filters.OnlyRecords(IsKeyword))).ToList();
        // a rule naming only records by form can match only those, so it is looked up by record
        _general = rules.Where(r => r.Records is null).GroupBy(r => r.Indexed.Rule.RecordType, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => new KidRuleIndex([.. g.Select(r => r.Indexed)]), StringComparer.Ordinal);
        _byRecord = rules.Where(r => r.Records is not null).SelectMany(r => r.Records!.Select(k => (Key: k, r.Indexed))).ToLookup(p => p.Key, p => p.Indexed);
    }

    public RuntimeLayerInfo Info { get; } = new("Keyword Item Distributor (KID)", new HashSet<Type> { typeof(AddKeyword) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "po3_KeywordItemDistributor.dll"), "Keywords Keyword Item Distributor adds from the _KID.ini files installed");

    public IReadOnlyList<string> Problems => _config.Problems;

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
    {
        var general = _general.GetValueOrDefault(record.RecordType) ?? Empty;
        var named = _byRecord[record.FormKey].Where(r => r.Rule.RecordType == record.RecordType).ToList();
        if (general == Empty && named.Count == 0)
        {
            return [];
        }
        var state = new KidRecord(record, _modlist);
        var added = new List<KidRule>();
        for (var pass = 0; pass < MaxPasses; pass++)
        {
            var changed = false;
            var candidates = general.For(state, named);
            while (candidates.Next(out var candidate))
            {
                var (_, rule, watchesKeywords, excluding) = candidate;
                // after the first pass only rules that look at keywords can newly match
                if ((pass > 0 && !watchesKeywords) || state.Holds(rule.Keyword) || Excluded(state, excluding)
                    || (rule.Traits is { } traits && !traits(record)) || !rule.Filters.Matches(state))
                {
                    continue;
                }
                state.Add(rule.Keyword);
                added.Add(rule);
                candidates.Include(general.Holding(rule.Keyword));
                changed = true;
            }
            if (!changed)
            {
                break;
            }
        }
        return [.. added.Select(r => new RuntimeEdit(
            new Edit(record.FormKey, new AddKeyword(r.Keyword.Form is { } form ? new KeywordForm(form) : new RuntimeKeyword(r.Keyword.EditorId!))), r.Source))];
    }

    private static bool Excluded(KidRecord state, KidKeyword[] excluding)
    {
        foreach (var other in excluding)
        {
            if (state.Holds(other))
            {
                return true;
            }
        }
        return false;
    }
}
