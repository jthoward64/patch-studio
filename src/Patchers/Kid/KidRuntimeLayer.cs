// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>The keywords KID adds to a record: one pass over its type's keywords in dependency order, the first matching line of each adding it.</summary>
public sealed class KidRuntimeLayer : RuleRunLayer
{
    private const string Effect = "MagicEffect";

    private readonly IModlistContext _modlist;
    private readonly KidRules _rules;
    private readonly Dictionary<string, KidIndex> _byType;
    private readonly ILookup<KidKeyword, KidKeyword> _excluding;
    private readonly HashSet<(KidKeyword, KidKeyword)> _exclusions;
    private readonly Lock _changesGate = new();
    private (KidRuntimeLayer Before, Lazy<Dictionary<string, KidIndex?>> ByType)? _changes;
    private readonly bool _tweaks;
    // the types whose lines look through to the effect a record carries, and those effects as this layer's own pass over them, KID's first, leaves them
    private readonly HashSet<string> _seeingEffects;
    private readonly RuntimeRead<(IRuntimeRecords? Records, ConcurrentDictionary<FormKey, EffectiveContext?> ByForm)> _effects = new(records => (records, new()));
    // held so a layer opened again while this one lives shares it
    private readonly KidEditorIds _editorIds;

    internal KidRuntimeLayer(IModlistContext modlist, KidRules rules)
    {
        _modlist = modlist;
        _rules = rules;
        _tweaks = modlist.FileExists(Po3Tweaks.Path);
        _editorIds = rules.Lines.Any(l => l.Partials.Count > 0) ? KidEditorIds.Of(modlist, rules.Created) : KidEditorIds.None;
        _byType = rules.Lines.GroupBy(l => l.RecordType, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => new KidIndex(KidOrder.Of([.. g], _editorIds), modlist), StringComparer.Ordinal);
        _excluding = rules.ExclusiveGroups.SelectMany(g => g.SelectMany(k => g.Where(o => o != k).Select(o => (Keyword: k, Other: o))))
            .Distinct().ToLookup(p => p.Keyword, p => p.Other);
        _exclusions = [.. _excluding.SelectMany(g => g.Select(o => (g.Key, o)))];
        _seeingEffects = [.. rules.Lines.Where(l => l.References.Count > 0 && KidFilterField.Carriers.Contains(l.RecordType)).Select(l => l.RecordType)];
        var effects = _seeingEffects.Count > 0;
        Info = KidFramework.Identity.Layer(
            new HashSet<Type> { typeof(AddKeyword) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "po3_KeywordItemDistributor.dll"), Strings.LayerDescription,
            effects ? new HashSet<string>(StringComparer.Ordinal) { Effect } : null, effects ? _seeingEffects : null,
            _byType.Keys.ToHashSet(StringComparer.Ordinal));
    }

    public override RuntimeLayerInfo Info { get; }

    public override IReadOnlyList<UnreadLines> Problems => _rules.Problems;

    public override IReadOnlyList<Rule> Rules => [.. _rules.Lines.Select(l => l.Rule)];

    public override void Connect(IRuntimeRecords records) => _effects.Connect(records);

    // the record with the effect it carries as KID leaves it, and as it may
    private IRecordContext Seen(IRecordContext record)
    {
        if (!_seeingEffects.Contains(record.RecordType) || record.CostliestEffect is not { } form || _effects.Value is not { Records: { } records, ByForm: var byForm }
            || byForm.GetOrAdd(form, f => records.Record(f, Effect) is { } effect ? Run(effect)?.Current ?? EffectiveContext.From(effect, _modlist) : null) is not { } carried)
        {
            return record;
        }
        var seen = new EffectiveContext(record, _modlist) { Effect = carried };
        if ((seen.Possible ?? carried.Possible) is not null)
        {
            seen.Possible = new EffectiveContext(seen.Possible ?? record, _modlist) { Effect = carried.Possible ?? carried };
        }
        return seen;
    }

    protected override RuleRun? Run(IRecordContext record)
    {
        if (!_byType.TryGetValue(record.RecordType, out var index))
        {
            return null;
        }
        var run = new RuleRun(Seen(record), _modlist);
        // an item's editor ID exists in game only through po3 Tweaks; races keep theirs
        var candidates = index.For(run.Current, _tweaks || record.RecordType == "Race");
        while (candidates.Any)
        {
            var position = candidates.Take();
            var node = index.Nodes[position];
            var free = run.Lacks(Holds, node.Keyword).And(run.Try(static (r, keywords) => HoldsAny(r, keywords), _excluding[node.Keyword]).Not());
            if (free == Verdict.No)
            {
                continue;
            }
            // a later keyword's filters see this one; an earlier keyword's never do
            if (Add(run, index.Rules[position], free))
            {
                AddAfter(candidates.Added, index.Holding(index.Keys[position]), position);
                if (index.Texts[position] is { } added)
                {
                    AddAfter(candidates.Added, index.HoldingText(added), position);
                }
            }
        }
        return run;
    }

    // a record runs as before unless a line added or taken out could be tried on it, at first or for a keyword it gained, or the lines kept run in
    // another order
    public override bool ExpandsAsBefore(IRuntimeLayer before, IRecordContext record, RuntimeOutcome expanded)
    {
        if (before is not KidRuntimeLayer earlier || earlier._tweaks != _tweaks || !earlier._exclusions.SetEquals(_exclusions))
        {
            return false;
        }
        var changes = ChangesFrom(earlier);
        if (changes.ContainsKey(Effect) && (_seeingEffects.Contains(record.RecordType) || earlier._seeingEffects.Contains(record.RecordType)) && record.CostliestEffect is not null)
        {
            return false;
        }
        if (!changes.TryGetValue(record.RecordType, out var changed))
        {
            return true;
        }
        if (changed is null || changed.For(EffectiveContext.From(Seen(record), _modlist), _tweaks || record.RecordType == "Race").Any)
        {
            return false;
        }
        foreach (var keyword in expanded.All.Select(e => e.Change).OfType<AddKeyword>().Select(a => a.Keyword))
        {
            var text = keyword switch
            {
                KeywordForm form => _modlist.KeywordEditorId(form.FormKey),
                RuntimeKeyword runtime => runtime.EditorId,
                _ => null,
            };
            var key = keyword switch
            {
                KeywordForm form => KidKey.Of(form.FormKey),
                RuntimeKeyword runtime => KidKey.Of(KidKeyKind.Runtime, AsciiText.Lower(runtime.EditorId)),
                _ => (KidKey?)null,
            };
            if ((key is { } k && changed.Holding(k).Any()) || (text is not null && changed.HoldingText(AsciiText.Lower(text)).Any()))
            {
                return false;
            }
        }
        return true;
    }

    // per record type whose lines differ from those of the layer before: an index of the lines added and taken out, or null when every record of
    // the type may run otherwise; a type missing ran alike
    private Dictionary<string, KidIndex?> ChangesFrom(KidRuntimeLayer earlier)
    {
        Lazy<Dictionary<string, KidIndex?>> changes;
        lock (_changesGate)
        {
            if (_changes is not { } known || !ReferenceEquals(known.Before, earlier))
            {
                _changes = known = (earlier, new Lazy<Dictionary<string, KidIndex?>>(() => Diff(earlier)));
            }
            changes = known.ByType;
        }
        try
        {
            return changes.Value;
        }
        catch
        {
            // a failure is not kept: the next record works it out again
            lock (_changesGate)
            {
                if (_changes is { } failed && ReferenceEquals(failed.ByType, changes))
                {
                    _changes = null;
                }
            }
            throw;
        }
    }

    private Dictionary<string, KidIndex?> Diff(KidRuntimeLayer earlier)
    {
        var byType = new Dictionary<string, KidIndex?>(StringComparer.Ordinal);
        foreach (var type in _byType.Keys.Union(earlier._byType.Keys))
        {
            IReadOnlyList<KidLine> mine = _byType.TryGetValue(type, out var own) ? [.. own.Nodes.SelectMany(n => n.Lines)] : [];
            IReadOnlyList<KidLine> theirs = earlier._byType.TryGetValue(type, out var other) ? [.. other.Nodes.SelectMany(n => n.Lines)] : [];
            var kept = mine.Select(l => l.Rule).ToHashSet(RuleContent.Instance);
            kept.IntersectWith(theirs.Select(l => l.Rule));
            List<KidLine> changed = [.. mine.Concat(theirs).Where(l => !kept.Contains(l.Rule))];
            var reordered = !mine.Select(l => l.Rule).Where(kept.Contains).SequenceEqual(theirs.Select(l => l.Rule).Where(kept.Contains), RuleContent.Instance);
            if (reordered)
            {
                byType[type] = null;
            }
            else if (changed.Count > 0)
            {
                var index = new KidIndex([.. changed.GroupBy(l => l.Keyword).Select(g => new KidNode(g.Key, [.. g]))], _modlist);
                byType[type] = index.Scans ? null : index;
            }
        }
        return byType;
    }

    private static void AddAfter(SortedSet<int> added, IEnumerable<int> positions, int position)
    {
        foreach (var later in positions)
        {
            if (later > position)
            {
                added.Add(later);
            }
        }
    }

    private static bool HoldsAny(EffectiveContext record, IEnumerable<KidKeyword> keywords)
    {
        foreach (var keyword in keywords)
        {
            if (Holds(record, keyword))
            {
                return true;
            }
        }
        return false;
    }

    // applies the first line that matches, noting those before it that only a roll keeps from being told
    private static bool Add(RuleRun run, CompiledRule[] lines, Verdict free)
    {
        var added = false;
        foreach (var line in lines)
        {
            var verdict = run.Try(line).And(free);
            if (verdict == Verdict.Yes)
            {
                run.Apply(line.Rule.Changes, line.Rule.Source!);
                return true;
            }
            if (verdict == Verdict.Possible)
            {
                run.Possible(line.Rule.Changes, line.Rule.Source!, line.Percent);
                added = true;
            }
        }
        return added;
    }

    private static bool Holds(EffectiveContext record, KidKeyword keyword) =>
        keyword.Form is { } form ? record.Keywords.Contains(form) : record.HasKeyword(keyword.EditorId!);
}
