// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>What RobCo Patcher's installed rules do to a record, folder by folder and line by line as it applies them.</summary>
public sealed class RobCoRuntimeLayer : IRuntimeLayer
{
    private readonly RobCoRules _rules;
    private readonly IModlistContext _modlist;
    private readonly Dictionary<string, CompiledRule[]> _byType;

    internal RobCoRuntimeLayer(RobCoRules rules, IModlistContext modlist)
    {
        _rules = rules;
        _modlist = modlist;
        // each type's rules in folder order, as the folders apply one after another; one that can never match changes nothing
        _byType = rules.ByFolder.SelectMany(f => f.Folder.RecordTypes.Distinct().Select(t => (Type: t, f.Rules)))
            .GroupBy(f => f.Type, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.SelectMany(f => f.Rules).Where(r => r.Filter.CanMatch).Select(r => CompiledRule.Of(r, modlist)).ToArray(), StringComparer.Ordinal);
        var slots = rules.ByFolder.SelectMany(f => f.Rules).SelectMany(r => r.Changes).Any(c => c is AddBipedSlot or RemoveBipedSlot);
        Info = new(
            "RobCo Patcher",
            new HashSet<Type>(RuleLayerChanges.Of(slots)) { typeof(DistributeItem), typeof(AddToFormList), typeof(SetLink), typeof(AddAttachParentSlot), typeof(RemoveAttachParentSlot), typeof(AddObjectModProperty) },
            new RuntimeStage(ExtenderMessage.F4seGameDataReady, "RobCo_Patcher.dll"),
            "Changes RobCo Patcher makes from the INI files installed");
    }

    public RuntimeLayerInfo Info { get; }

    public IReadOnlyList<string> Problems => _rules.Problems;

    // each line applies to every record before the next, so a keyword one line adds counts for the lines after it
    public IReadOnlyList<Rule> Rules => [.. _rules.ByFolder.SelectMany(f => f.Rules)];

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => Run(record)?.Edits() ?? [];

    public IEnumerable<RuleMatch> Matches(IRecordContext record) => Run(record)?.Matches ?? [];

    private RuleRun? Run(IRecordContext record)
    {
        if (!_byType.TryGetValue(record.RecordType, out var rules))
        {
            return null;
        }
        var run = new RuleRun(record, _modlist);
        foreach (var rule in rules)
        {
            run.Apply(rule);
        }
        return run;
    }
}
