// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Import;

/// <summary>Why a project cannot take a rule file in as it is.</summary>
public enum UnimportableReason
{
    /// <summary>Some of its lines do things only the framework can tell, such as a chance or a filter kept as written.</summary>
    FrameworkDecides,

    /// <summary>Some of its lines cannot be reproduced.</summary>
    Unreproducible,
}

/// <summary>An installed rule file of one framework.</summary>
/// <param name="Framework">The framework's name.</param>
/// <param name="Path">The file, as a data folder path.</param>
/// <param name="Mod">The mod that installs it; null when none does.</param>
/// <param name="Rules">Its rules in the order the framework applies them.</param>
/// <param name="Unimportable">Why the project cannot take it in as it is; null when it can.</param>
/// <param name="Unmatched">How many of its rules match no record in this load order, left out of <paramref name="Rules"/>.</param>
public sealed record RuleFile(string Framework, string Path, string? Mod, IReadOnlyList<Rule> Rules, UnimportableReason? Unimportable, int Unmatched = 0)
{
    /// <summary>The ID of the writer of the framework's patcher, whose layers the file's rules go into; null for one that writes none.</summary>
    public string? Writer { get; init; }
}

/// <summary>Takes installed frameworks' rule files into the project, whole files at a time.</summary>
public static class RuleImport
{
    /// <param name="layers">The frameworks, in the order they patch in game, each with the writer its patcher writes its files with.</param>
    /// <param name="modOf">The mod that installs a data file, null for none.</param>
    public static IReadOnlyList<RuleFile> Files(IEnumerable<(IRuntimeLayer Layer, string? Writer)> layers, Func<string, string?> modOf) =>
    [
        .. layers.SelectMany(written =>
        {
            var layer = written.Layer;
            var problems = (Untrusted.Try(() => layer.Problems) ?? []).SelectMany(p => p.Lines).Select(l => l.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return (Untrusted.Try(() => layer.Rules) ?? [])
                .Where(r => r.Source is not null)
                .GroupBy(r => r.Source!.Path, StringComparer.OrdinalIgnoreCase)
                .Select(file =>
                {
                    List<Rule> matching = [.. file.Where(r => !Never(r.Filter))];
                    return new RuleFile(
                        layer.Info.Name, file.Key, modOf(file.Key), matching,
                        !matching.All(Modelled) ? UnimportableReason.FrameworkDecides
                        : problems.Contains(file.Key) ? UnimportableReason.Unreproducible
                        : null,
                        file.Count() - matching.Count) { Writer = written.Writer };
                });
        }),
    ];

    /// <summary>The actions taking the files in: their rules in game order with the changes kept.</summary>
    /// <param name="files">Files to take in, in the order <see cref="Files"/> lists them.</param>
    /// <param name="keep">Whether a change is taken in; every one when null.</param>
    public static IReadOnlyList<ProjectAction> Actions(IReadOnlyList<RuleFile> files, Func<Change, bool>? keep = null) =>
    [
        .. files.SelectMany(f => f.Rules).Select(r => r with { Changes = [.. r.Changes.Where(c => keep?.Invoke(c) ?? true)] }).Where(r => r.Changes.Count > 0)
            .Select(r => new AddRule(r)),
    ];

    /// <summary>The files taken in as new generated layers, one per framework writer in the order the frameworks patch, each listing its files.</summary>
    /// <param name="files">Files to take in, in the order <see cref="Files"/> lists them.</param>
    /// <param name="generator">What took them in, such as <c>import:rules</c>.</param>
    /// <param name="keep">Whether a change is taken in; every one when null.</param>
    public static IReadOnlyList<GeneratedStep> Steps(IReadOnlyList<RuleFile> files, string generator, Func<Change, bool>? keep = null) =>
    [
        .. files.GroupBy(f => f.Writer ?? Export.EspWriter.Id, StringComparer.Ordinal)
            .Select(g => new GeneratedStep(
                g.First().Framework, g.Key,
                LayerRun.Imported(generator, new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["files"] = (IReadOnlyList<TableRow>)[.. g.Select(f => new TableRow([f.Path, f.Mod ?? ""]))],
                }),
                Actions([.. g], keep)))
            .Where(s => s.Actions.Count > 0),
    ];

    // the project can match it and do what it does the same way
    private static bool Modelled(Rule rule) => Decided(rule.Filter) && !rule.Changes.Any(c => c is FrameworkAction);

    // holds for no record, such as a filter naming only forms of plugins not loaded
    private static bool Never(RuleFilter filter) => filter switch
    {
        AnyOf any => any.Filters.All(Never),
        AllOf all => all.Filters.Any(Never),
        Negated negated => Always(negated.Filter),
        _ => false,
    };

    private static bool Always(RuleFilter filter) => filter switch
    {
        AllOf all => all.Filters.All(Always),
        AnyOf any => any.Filters.Any(Always),
        Negated negated => Never(negated.Filter),
        _ => false,
    };

    private static bool Decided(RuleFilter filter) => filter switch
    {
        AllOf all => all.Filters.All(Decided),
        AnyOf any => any.Filters.All(Decided),
        Negated negated => Decided(negated.Filter),
        FrameworkFilter or Chance => false,
        _ => true,
    };
}
