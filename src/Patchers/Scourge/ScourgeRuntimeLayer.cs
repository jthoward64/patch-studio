// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Scourge;

/// <summary>The range SCOURGE rolls each stat of an NPC from, once it loads into the world.</summary>
/// <remarks>
/// Every matching filter lays its Globals over those before it, one Global at a time, and sets every stat's multiplier, so the last
/// matching filter that changes a stat's range decides it (PapyrusManager.cpp BuildValueList).
/// </remarks>
internal sealed class ScourgeRuntimeLayer : RuleRunLayer
{
    private static readonly IReadOnlySet<string> Npc = new HashSet<string>(StringComparer.Ordinal) { "Npc" };

    private readonly IModlistContext _modlist;
    private readonly ScourgeGlobals _globals;
    private readonly IReadOnlyList<(ScourgeFilter Filter, CompiledRule Rule)> _filters;
    private readonly ProblemLog _problems = new();

    public ScourgeRuntimeLayer(IModlistContext modlist)
    {
        (_modlist, _globals) = (modlist, new ScourgeGlobals(modlist));
        var filters = ScourgeFilters.Read(modlist, _problems);
        foreach (var filter in filters.Where(f => !_globals.Has(f.GlobalString)))
        {
            _problems.Add(Strings.FormatProblemNoGlobals(filter.GlobalString), filter.Source.ToString());
        }
        _filters = [.. filters.Select(f => (f, CompiledRule.Of(new Rule(f.Filter, Own(f), f.Source), modlist)))];
    }

    public override RuntimeLayerInfo Info { get; } = ScourgeFramework.Identity.Layer(
        new HashSet<Type> { typeof(SetStatRange) }, new RuntimeStage(ExtenderMessage.F4seActorLoad, ScourgeFramework.Dll), Strings.LayerDescription, types: Npc);

    public override IReadOnlyList<string> Problems => _problems.Lines;

    public override IReadOnlySet<string> ProblemFiles => _problems.Files;

    /// <summary>Each filter, with the ranges its own Globals give.</summary>
    public override IReadOnlyList<Rule> Rules => [.. _filters.Select(f => f.Rule.Rule)];

    public override double StatScale(NpcStat stat) => _globals.Mult(stat);

    protected override bool Leaves(string recordType) => recordType != "Npc";

    protected override RuleRun? Run(IRecordContext record)
    {
        if (Leaves(record.RecordType))
        {
            return null;
        }
        var run = new RuleRun(record, _modlist);
        if (run.Current.Keywords.Contains(ScourgeFramework.ExcludeAll))
        {
            return null;
        }
        var held = ScourgeStats.All.ToDictionary(s => s, _ => ScourgeFields.None);
        foreach (var (filter, rule) in _filters)
        {
            var matched = rule.Matches(run.Current);
            if (matched is null)
            {
                run.Undecided(rule.Rule.Changes, filter.Source);
            }
            else if (matched.Value)
            {
                var own = _globals.Of(filter.GlobalString);
                foreach (var stat in ScourgeStats.All)
                {
                    held[stat] = own[stat].Over(held[stat]);
                }
                run.Apply([.. Ranges(held, filter, run.Current).Where(s => run.Current.StatRanges.GetValueOrDefault(s.Stat) != s.Range)], filter.Source);
            }
        }
        return run;
    }

    private SetStatRange[] Own(ScourgeFilter filter) => Ranges(_globals.Of(filter.GlobalString), filter, null);

    private static SetStatRange[] Ranges(IReadOnlyDictionary<NpcStat, ScourgeFields> fields, ScourgeFilter filter, EffectiveContext? npc) =>
    [
        .. ScourgeStats.All
            .Select(s => (Stat: s, Range: fields[s].Range(s, filter.Mults[s], npc?.Keywords.Contains(ScourgeStats.Exclusion(s)) == true)))
            .Where(r => r.Range is not null)
            .Select(r => new SetStatRange(r.Stat, r.Range!)),
    ];
}
