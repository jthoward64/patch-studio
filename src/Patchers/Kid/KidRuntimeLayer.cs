// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kid;

/// <summary>The keywords KID adds to a record from the installed rules.</summary>
public sealed class KidRuntimeLayer : IRuntimeLayer
{
    // KID orders rules so a keyword used as a filter is distributed first; repeating until nothing changes reaches the same end
    private const int MaxPasses = 16;

    private readonly IModlistContext _modlist;
    private readonly KidConfig _config;
    private readonly ILookup<string, KidRule> _rules;

    internal KidRuntimeLayer(IModlistContext modlist, KidConfig config)
    {
        _modlist = modlist;
        _config = config;
        _rules = config.Rules.ToLookup(r => r.RecordType, StringComparer.Ordinal);
    }

    public RuntimeLayerInfo Info { get; } = new("KID", "Keywords Keyword Item Distributor adds from the _KID.ini files installed");

    public IReadOnlyList<string> Problems => _config.Problems;

    public IEnumerable<Edit> Expand(IRecordContext record)
    {
        var rules = _rules[record.RecordType].ToList();
        if (rules.Count == 0)
        {
            return [];
        }
        var state = new KidRecord(record, _modlist);
        var added = new List<KidKeyword>();
        for (var pass = 0; pass < MaxPasses; pass++)
        {
            var changed = false;
            foreach (var rule in rules)
            {
                if (state.Holds(rule.Keyword) || Excluded(state, rule.Keyword) || (rule.Traits is { } traits && !traits(record.Record)) || !rule.Filters.Matches(state))
                {
                    continue;
                }
                state.Add(rule.Keyword);
                added.Add(rule.Keyword);
                changed = true;
            }
            if (!changed)
            {
                break;
            }
        }
        return [.. added.Select(k => new AddKeyword(record.FormKey, k.Form is { } form ? new KeywordForm(form) : new RuntimeKeyword(k.EditorId!)))];
    }

    private bool Excluded(KidRecord state, KidKeyword keyword) =>
        _config.ExclusiveGroups.Any(g => g.Contains(keyword) && g.Any(other => other != keyword && state.Holds(other)));
}
