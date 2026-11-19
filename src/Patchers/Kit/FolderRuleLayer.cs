// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>What a framework's installed rules do to a record, folder by folder and line by line as it applies them, where each folder
/// holds the rules for some record types (RobCo Patcher, SkyPatcher).</summary>
public sealed class FolderRuleLayer : RuleRunLayer
{
    private readonly IModlistContext _modlist;
    private readonly Dictionary<string, FormRuleIndex> _byType;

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
        _byType = byFolder.SelectMany(f => f.RecordTypes.Distinct().Select(t => (Type: t, f.Rules)))
            .GroupBy(f => f.Type, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key, g => new FormRuleIndex([.. g.SelectMany(f => f.Rules).Where(r => r.Filter.CanMatch).Select(r => CompiledRule.Of(r, modlist))]), StringComparer.Ordinal);
        var slots = Rules.SelectMany(r => r.Changes).Any(c => c is AddBipedSlot or RemoveBipedSlot);
        Info = framework.Layer(new HashSet<Type>([.. RuleLayerChanges.Of(slots), .. changes]), stage, description);
    }

    public override RuntimeLayerInfo Info { get; }

    public override IReadOnlyList<string> Problems { get; }

    public override IReadOnlySet<string> ProblemFiles { get; }

    // each line applies to every record before the next, so a keyword one line adds counts for the lines after it
    public override IReadOnlyList<Rule> Rules { get; }

    protected override RuleRun? Run(IRecordContext record)
    {
        if (!_byType.TryGetValue(record.RecordType, out var rules))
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
}
