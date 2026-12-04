// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Import;

/// <summary>An installed rule file of one framework.</summary>
/// <param name="Framework">The framework's name.</param>
/// <param name="Path">The file, as a data folder path.</param>
/// <param name="Mod">The mod that installs it; null when none does.</param>
/// <param name="Rules">Its rules in the order the framework applies them.</param>
/// <param name="Unimportable">Why the project cannot take it in as it is; null when it can.</param>
/// <param name="Unmatched">How many of its rules match no record in this load order, left out of <paramref name="Rules"/>.</param>
public sealed record RuleFile(string Framework, string Path, string? Mod, IReadOnlyList<Rule> Rules, string? Unimportable, int Unmatched = 0);

/// <summary>Takes installed frameworks' rule files into the project, whole files at a time.</summary>
public static class RuleImport
{
    /// <param name="layers">The frameworks, in the order they patch in game.</param>
    /// <param name="modOf">The mod that installs a data file, null for none.</param>
    /// <param name="ignored">Files the project has already taken in, left out.</param>
    public static IReadOnlyList<RuleFile> Files(IEnumerable<IRuntimeLayer> layers, Func<string, string?> modOf, IReadOnlySet<string> ignored) =>
    [
        .. layers.SelectMany(layer =>
        {
            var problems = Untrusted.Try(() => layer.ProblemFiles) ?? new HashSet<string>();
            return (Untrusted.Try(() => layer.Rules) ?? [])
                .Where(r => r.Source is not null && !ignored.Contains(r.Source.Path))
                .GroupBy(r => r.Source!.Path, StringComparer.OrdinalIgnoreCase)
                .Select(file =>
                {
                    List<Rule> matching = [.. file.Where(r => !Never(r.Filter))];
                    return new RuleFile(
                        layer.Info.Name, file.Key, modOf(file.Key), matching,
                        !matching.All(Modelled) ? "some of its lines do things only the framework can tell, such as a chance or a filter kept as written"
                        : problems.Contains(file.Key) ? "some of its lines cannot be reproduced"
                        : null,
                        file.Count() - matching.Count);
                });
        }),
    ];

    /// <summary>The actions taking the files in: their rules in game order with the changes kept, and running files whose every change is kept no longer run in the editor.</summary>
    /// <param name="files">Files to take in, in the order <see cref="Files"/> lists them.</param>
    /// <param name="keep">Whether a change is taken in; every one when null.</param>
    /// <param name="running">Whether the files are installed, so the frameworks run them.</param>
    public static IReadOnlyList<ProjectAction> Actions(IReadOnlyList<RuleFile> files, Func<Change, bool>? keep = null, bool running = true)
    {
        var kept = files.Select(f => (File: f, Rules: f.Rules.Select(r => r with { Changes = [.. r.Changes.Where(c => keep?.Invoke(c) ?? true)] }).ToList())).ToList();
        List<string> whole = running ? [.. kept.Where(k => k.Rules.Zip(k.File.Rules).All(r => r.First.Changes.Count == r.Second.Changes.Count)).Select(k => k.File.Path)] : [];
        return
        [
            .. kept.SelectMany(k => k.Rules).Where(r => r.Changes.Count > 0).Select(r => new AddRule(r)),
            .. whole.Count == 0 ? Array.Empty<ProjectAction>() : [new IgnoreRuleFiles(whole)],
        ];
    }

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
