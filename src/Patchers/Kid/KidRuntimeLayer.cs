// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>The keywords KID adds to a record: one pass over its type's keywords in dependency order, the first matching line of each adding it.</summary>
public sealed class KidRuntimeLayer : RuleRunLayer
{
    private readonly IModlistContext _modlist;
    private readonly KidRules _rules;
    private readonly Dictionary<string, KidIndex> _byType;
    private readonly ILookup<KidKeyword, KidKeyword> _excluding;
    private readonly bool _tweaks;

    internal KidRuntimeLayer(IModlistContext modlist, KidRules rules)
    {
        _modlist = modlist;
        _rules = rules;
        _tweaks = modlist.FileExists(Po3Tweaks.Path);
        var editorIds = rules.Lines.Any(l => l.Partials.Count > 0) ? KidEditorIds.Of(modlist, rules.Created) : KidEditorIds.None;
        _byType = rules.Lines.GroupBy(l => l.RecordType, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => new KidIndex(KidOrder.Of([.. g], editorIds), modlist), StringComparer.Ordinal);
        _excluding = rules.ExclusiveGroups.SelectMany(g => g.SelectMany(k => g.Where(o => o != k).Select(o => (Keyword: k, Other: o))))
            .Distinct().ToLookup(p => p.Keyword, p => p.Other);
    }

    public override RuntimeLayerInfo Info { get; } = KidFramework.Identity.Layer(new HashSet<Type> { typeof(AddKeyword) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "po3_KeywordItemDistributor.dll"), Strings.LayerDescription);

    public override IReadOnlyList<string> Problems => _rules.Problems;

    public override IReadOnlySet<string> ProblemFiles => _rules.ProblemFiles;

    public override IReadOnlyList<Rule> Rules => [.. _rules.Lines.Select(l => l.Rule)];

    protected override RuleRun? Run(IRecordContext record)
    {
        if (!_byType.TryGetValue(record.RecordType, out var index))
        {
            return null;
        }
        var run = new RuleRun(record, _modlist);
        // an item's editor ID exists in game only through po3 Tweaks; races keep theirs
        var candidates = index.For(run.Current, _tweaks || record.RecordType == "Race");
        while (candidates.Min is var position && candidates.Count > 0)
        {
            candidates.Remove(position);
            var node = index.Nodes[position];
            if (Holds(run.Current, node.Keyword) || _excluding[node.Keyword].Any(k => Holds(run.Current, k)))
            {
                continue;
            }
            // a later keyword's filters see this one; an earlier keyword's never do
            if (FirstMatching(index.Matches[position], run.Current) is var matched and >= 0)
            {
                var line = node.Lines[matched];
                run.Apply(line.Rule.Changes, line.Rule.Source!);
                candidates.UnionWith(index.Holding(index.Keys[position]).Where(p => p > position));
                if (index.Texts[position] is { } added)
                {
                    candidates.UnionWith(index.HoldingText(added).Where(p => p > position));
                }
            }
        }
        return run;
    }

    private static int FirstMatching(RecordMatch[] lines, EffectiveContext record)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i](record) == true)
            {
                return i;
            }
        }
        return -1;
    }

    private static bool Holds(EffectiveContext record, KidKeyword keyword) =>
        keyword.Form is { } form ? record.Keywords.Contains(form) : record.HasKeyword(keyword.EditorId!);
}
