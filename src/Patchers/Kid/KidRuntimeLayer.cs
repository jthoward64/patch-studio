// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>The keywords KID adds to a record: one pass over its type's keywords in dependency order, the first matching line of each adding it.</summary>
public sealed class KidRuntimeLayer : IRuntimeLayer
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
        _tweaks = modlist.FileExists("SKSE/Plugins/po3_Tweaks.dll");
        var editorIds = rules.Lines.Any(l => l.Partials.Count > 0) ? KidOrder.EditorIds(modlist, rules.Created) : [];
        _byType = rules.Lines.GroupBy(l => l.RecordType, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => new KidIndex(KidOrder.Of([.. g], editorIds)), StringComparer.Ordinal);
        _excluding = rules.ExclusiveGroups.SelectMany(g => g.SelectMany(k => g.Where(o => o != k).Select(o => (Keyword: k, Other: o))))
            .Distinct().ToLookup(p => p.Keyword, p => p.Other);
    }

    public RuntimeLayerInfo Info { get; } = new("Keyword Item Distributor (KID)", new HashSet<Type> { typeof(AddKeyword) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "po3_KeywordItemDistributor.dll"), "Keywords Keyword Item Distributor adds from the _KID.ini files installed");

    public IReadOnlyList<string> Problems => _rules.Problems;

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
    {
        if (!_byType.TryGetValue(record.RecordType, out var index))
        {
            return [];
        }
        var run = new RuleRun(record, _modlist);
        var candidates = index.For(Keys(record), Texts(record));
        while (candidates.Min is var position && candidates.Count > 0)
        {
            candidates.Remove(position);
            var node = index.Nodes[position];
            if (Holds(run.Current, node.Keyword) || _excluding[node.Keyword].Any(k => Holds(run.Current, k)))
            {
                continue;
            }
            // a later keyword's filters see this one; an earlier keyword's never do
            if (node.Lines.FirstOrDefault(l => l.Rule.Filter.Matches(run.Current, _modlist) == true) is { } line)
            {
                run.Apply(line.Rule.Changes, line.Rule.Source!);
                candidates.UnionWith(index.Holding(KidIndex.Key(node.Keyword)).Where(p => p > position));
                if ((node.Keyword.EditorId ?? _modlist.KeywordEditorId(node.Keyword.Form!.Value)) is { } added)
                {
                    candidates.UnionWith(index.HoldingText(KidText.Lower(added)).Where(p => p > position));
                }
            }
        }
        return [.. run.Edits()];
    }

    // what partial strings search: the editor ID where the game keeps it, the name, each keyword's editor ID, lowercased
    private IEnumerable<string> Texts(IRecordContext record)
    {
        if (record.EditorId is { } editorId && (_tweaks || record.RecordType == "Race"))
        {
            yield return KidText.Lower(editorId);
        }
        if (record.Name is { } name)
        {
            yield return KidText.Lower(name);
        }
        foreach (var keyword in record.Keywords)
        {
            if (_modlist.KeywordEditorId(keyword) is { } id)
            {
                yield return KidText.Lower(id);
            }
        }
    }

    private static bool Holds(IRecordContext record, KidKeyword keyword) =>
        keyword.Form is { } form ? record.Keywords.Contains(form) : record.HasKeyword(keyword.EditorId!);

    // what the index finds a record's lines by: the form, its keywords and its effect's, its lowercase editor ID and name, its plugin
    private IEnumerable<string> Keys(IRecordContext record)
    {
        yield return $"f:{record.FormKey}";
        foreach (var keyword in record.Keywords.Concat(record.EffectKeywords ?? new HashSet<Mutagen.Bethesda.Plugins.FormKey>()))
        {
            yield return $"f:{keyword}";
        }
        if (record.EditorId is { } editorId && (_tweaks || record.RecordType == "Race"))
        {
            yield return "t:" + KidText.Lower(editorId);
        }
        if (record.Name is { } name)
        {
            yield return "t:" + KidText.Lower(name);
        }
        yield return "p:" + KidText.Lower(record.FormKey.ModKey.FileName.String);
    }
}
