// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>What a framework's installed rules do to a record, folder by folder and line by line as it applies them, where each folder
/// holds the rules for some record types (RobCo Patcher, SkyPatcher).</summary>
public sealed class FolderRuleLayer : RuleRunLayer
{
    private readonly IModlistContext _modlist;
    private readonly Dictionary<string, IReadOnlyList<Rule>> _rulesByType;
    private readonly Dictionary<string, FormRuleIndex> _byType;
    // the types whose rules look through a link at a record of a type the layer reads, compiled against those records as they stand
    private readonly HashSet<string> _linking;
    private readonly RuntimeRead<Dictionary<string, FormRuleIndex>> _linked;

    /// <param name="framework">The framework.</param>
    /// <param name="stage">When it patches records in game.</param>
    /// <param name="description">What the layer shows.</param>
    /// <param name="changes">What it changes beyond keywords, names, fields and, where a rule changes them, biped slots.</param>
    /// <param name="byFolder">Each folder's record types and rules, in the order the framework applies the folders.</param>
    /// <param name="problems">What reading the rules found wrong.</param>
    /// <param name="problemFiles">The files of the lines in <paramref name="problems"/>.</param>
    /// <param name="modlist">The modlist the rules match in.</param>
    public FolderRuleLayer(
        FrameworkIdentity framework, RuntimeStage stage, string description, IEnumerable<Type> changes,
        IReadOnlyList<(IReadOnlyList<string> RecordTypes, IReadOnlyList<Rule> Rules)> byFolder, IReadOnlyList<string> problems, IReadOnlySet<string> problemFiles,
        IModlistContext modlist)
    {
        ArgumentNullException.ThrowIfNull(framework);
        _modlist = modlist;
        (Problems, ProblemFiles) = (problems, problemFiles);
        Rules = [.. byFolder.SelectMany(f => f.Rules)];
        // each type's rules in folder order, as the folders apply one after another; one that can never match changes nothing
        _rulesByType = byFolder.SelectMany(f => f.RecordTypes.Distinct().Select(t => (Type: t, f.Rules)))
            .GroupBy(f => f.Type, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Rule>)[.. g.SelectMany(f => f.Rules).Where(r => r.Filter.CanMatch)], StringComparer.Ordinal);
        var reads = _rulesByType.Values.SelectMany(r => r).SelectMany(r => LinkedTypes(r.Filter)).ToHashSet(StringComparer.Ordinal);
        _linking = _rulesByType.Where(t => t.Value.Any(r => LinkedTypes(r.Filter).Any())).Select(t => t.Key).ToHashSet(StringComparer.Ordinal);
        _byType = _rulesByType.Where(t => !_linking.Contains(t.Key)).ToDictionary(t => t.Key, t => Index(t.Value, modlist), StringComparer.Ordinal);
        _linked = new RuntimeRead<Dictionary<string, FormRuleIndex>>(records => Linked(records, reads));
        var slots = Rules.SelectMany(r => r.Changes).Any(c => c is AddBipedSlot or RemoveBipedSlot);
        Info = framework.Layer(new HashSet<Type>([.. RuleLayerChanges.Of(slots), .. changes]), stage, description, reads.Count > 0 ? reads : null, _linking);
    }

    public override RuntimeLayerInfo Info { get; }

    public override IReadOnlyList<string> Problems { get; }

    public override IReadOnlySet<string> ProblemFiles { get; }

    public override void Connect(IRuntimeRecords records) => _linked.Connect(records);

    // each line applies to every record before the next, so a keyword one line adds counts for the lines after it
    public override IReadOnlyList<Rule> Rules { get; }

    protected override RuleRun? Run(IRecordContext record)
    {
        if (!_byType.TryGetValue(record.RecordType, out var rules) && !(_linking.Contains(record.RecordType) && _linked.Value.TryGetValue(record.RecordType, out rules)))
        {
            return null;
        }
        var run = new RuleRun(record, _modlist);
        foreach (var rule in rules.For(record.FormKey))
        {
            run.Apply(rule);
        }
        return run;
    }

    private static FormRuleIndex Index(IReadOnlyList<Rule> rules, IModlistContext modlist) => new([.. rules.Select(r => CompiledRule.Of(r, modlist))]);

    // a record of a type read is as the layers before leave it and then this layer's own rules for its type, applied before the rules that
    // read it, as each folder patches every record before the next folder starts
    private Dictionary<string, FormRuleIndex> Linked(IRuntimeRecords? records, IReadOnlySet<string> reads)
    {
        var read = reads.ToDictionary(t => t, t => records is null ? [] : Own(t, records.All(t)), StringComparer.Ordinal);
        var view = new RuntimeLinks(_modlist, read);
        return _linking.ToDictionary(t => t, t => Index(_rulesByType[t], view), StringComparer.Ordinal);
    }

    // a read type's own rules, where they look through a link themselves, see the records as the load order leaves them
    private Dictionary<FormKey, IRecordContext> Own(string recordType, IReadOnlyList<IRecordContext> records)
    {
        var rules = _byType.GetValueOrDefault(recordType) ?? (_rulesByType.TryGetValue(recordType, out var own) ? Index(own, _modlist) : null);
        return records.ToDictionary(r => r.FormKey, r => rules is null ? r : Apply(r, rules));
    }

    protected override bool Leaves(string recordType) => !_byType.ContainsKey(recordType) && !_linking.Contains(recordType);

    // a type whose rules look through a link depends on other records too
    protected override IReadOnlyList<Rule>? RulesFor(IRecordContext record, IReadOnlyList<RuntimeEdit> expanded) =>
        _linking.Contains(record.RecordType) ? null : _byType.TryGetValue(record.RecordType, out var rules) ? [.. rules.For(record.FormKey).Select(r => r.Rule)] : [];

    private EffectiveContext Apply(IRecordContext record, FormRuleIndex rules)
    {
        var run = new RuleRun(record, _modlist);
        foreach (var rule in rules.For(record.FormKey))
        {
            run.Apply(rule);
        }
        return run.Current;
    }

    private static IEnumerable<string> LinkedTypes(RuleFilter filter) => RuleFilters.Leaves(filter).OfType<LinkedRecord>().Select(l => l.RecordType);
}
