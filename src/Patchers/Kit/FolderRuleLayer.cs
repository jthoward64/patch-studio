// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>What a framework's installed rules do to a record, folder by folder and line by line as it applies them, where each folder
/// holds the rules for some record types (RobCo Patcher, SkyPatcher).</summary>
public sealed class FolderRuleLayer : IRuntimeLayer
{
    private readonly IModlistContext _modlist;
    private readonly Dictionary<string, CompiledRule[]> _byType;

    /// <param name="byFolder">Each folder's record types and rules, in the order the framework applies the folders.</param>
    /// <param name="problems">What reading the rules found wrong.</param>
    /// <param name="problemFiles">The files of the lines in <paramref name="problems"/>.</param>
    /// <param name="modlist">The modlist the rules match in.</param>
    /// <param name="info">The layer's description, given whether any rule changes biped slots.</param>
    public FolderRuleLayer(
        IReadOnlyList<(IReadOnlyList<string> RecordTypes, IReadOnlyList<Rule> Rules)> byFolder, IReadOnlyList<string> problems, IReadOnlySet<string> problemFiles,
        IModlistContext modlist, Func<bool, RuntimeLayerInfo> info)
    {
        _modlist = modlist;
        (Problems, ProblemFiles) = (problems, problemFiles);
        Rules = [.. byFolder.SelectMany(f => f.Rules)];
        // each type's rules in folder order, as the folders apply one after another; one that can never match changes nothing
        _byType = byFolder.SelectMany(f => f.RecordTypes.Distinct().Select(t => (Type: t, f.Rules)))
            .GroupBy(f => f.Type, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.SelectMany(f => f.Rules).Where(r => r.Filter.CanMatch).Select(r => CompiledRule.Of(r, modlist)).ToArray(), StringComparer.Ordinal);
        Info = info(Rules.SelectMany(r => r.Changes).Any(c => c is AddBipedSlot or RemoveBipedSlot));
    }

    public RuntimeLayerInfo Info { get; }

    public IReadOnlyList<string> Problems { get; }

    public IReadOnlySet<string> ProblemFiles { get; }

    // each line applies to every record before the next, so a keyword one line adds counts for the lines after it
    public IReadOnlyList<Rule> Rules { get; }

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
