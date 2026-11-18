// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>What RobCo Patcher's installed rules do to a record, folder by folder and line by line as it applies them.</summary>
public sealed class RobCoRuntimeLayer : IRuntimeLayer
{
    private readonly RobCoRules _rules;
    private readonly IModlistContext _modlist;

    internal RobCoRuntimeLayer(RobCoRules rules, IModlistContext modlist)
    {
        _rules = rules;
        _modlist = modlist;
        var slots = rules.ByFolder.SelectMany(f => f.Rules).SelectMany(r => r.Changes).Any(c => c is AddBipedSlot or RemoveBipedSlot);
        Info = new(
            "RobCo Patcher",
            new HashSet<Type>(RuleLayerChanges.Of(slots)) { typeof(DistributeItem), typeof(AddToFormList) },
            new RuntimeStage(ExtenderMessage.F4seGameDataReady, "RobCo_Patcher.dll"),
            "Changes RobCo Patcher makes from the INI files installed");
    }

    public RuntimeLayerInfo Info { get; }

    public IReadOnlyList<string> Problems => _rules.Problems;

    // each line applies to every record before the next, so a keyword one line adds counts for the lines after it
    public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
    {
        var run = new RuleRun(record, _modlist);
        foreach (var (folder, rules) in _rules.ByFolder.Where(f => f.Folder.RecordTypes.Contains(record.RecordType)))
        {
            foreach (var rule in rules)
            {
                run.Apply(rule);
            }
        }
        return [.. run.Edits()];
    }
}
