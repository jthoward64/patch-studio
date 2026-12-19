// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Health;

/// <summary>A project's health as read off the UI thread, ready to list.</summary>
/// <param name="State">Its checks and what they last found.</param>
/// <param name="Acknowledged">The user's acknowledgements against the modlist as it is.</param>
/// <param name="Checks">A line per check, the worst first.</param>
/// <param name="Unused">The acknowledgements nothing matches now.</param>
internal sealed record HealthReading(HealthState State, Acknowledged Acknowledged, IReadOnlyList<CheckRowViewModel> Checks, IReadOnlyList<UnusedRowViewModel> Unused)
{
    /// <summary>The worst level, leaving out what the user acknowledged.</summary>
    public HealthLevel Worst => State.Worst(Acknowledged);

    /// <summary>Lists the checks as they stand; reads records and files, so not for the UI thread.</summary>
    public static HealthReading Of(ProjectSession session, HealthState state)
    {
        var acknowledged = Acknowledged.Of(session.Project, session.Modlist);
        var names = SubjectNames.Of(session, [
            .. state.Checks.SelectMany(c => c.Findings).SelectMany(f => f.Subjects),
            .. session.Project.Acknowledged.OfType<FindingAcknowledged>().SelectMany(a => a.Stamps.Keys)]);
        var lines = new RuleLines(session.Modlist);
        string? Details(IEnumerable<Subject> subjects) => subjects.Select(s => names[s]).ToArray() is { Length: > 0 } named ? Punctuation.List(named) : null;
        FindingRowViewModel Row(string check, Finding finding)
        {
            List<string> named = [.. finding.Subjects.Select(s => names[s])];
            return finding.Problem.Rule?.Source is { } source
                ? new(check, finding, Details(finding.Subjects.Where(s => s != new FileSubject(source.Path))), acknowledged.Covers(check, finding), named,
                    source.ToString(), lines.Of(source), session.Modlist.Data.LoosePath(source.Path))
                : new(check, finding, Details(finding.Subjects), acknowledged.Covers(check, finding), named);
        }
        string Title(string check) => state.Checks.FirstOrDefault(c => c.Check.Name == check)?.Check.Info.DisplayName ?? check;
        List<CheckRowViewModel> checks =
        [
            .. state.Checks.Select(c => new CheckRowViewModel(
                    c.Check.Name, c.Check.Info.DisplayName, c.Check.Info.Description, c.Level(acknowledged), TextOf(c), !c.Check.Live, !c.Check.Live && c.Check.Info.Thorough,
                    [
                        .. c.Findings.Select(f => Row(c.Check.Name, f))
                            .OrderBy(f => f.IsAcknowledged).ThenByDescending(f => f.Finding.Level),
                    ]))
                .OrderByDescending(c => c.Level).ThenBy(c => c.Title, StringComparer.CurrentCulture),
        ];
        List<UnusedRowViewModel> unused =
        [
            .. acknowledged.Unused(state).Select(a => new UnusedRowViewModel(a, a switch
            {
                CheckAcknowledged => Formats.Format(Formats.HealthUnusedCheck, Title(a.Check)),
                CodeAcknowledged code => Formats.Format(Formats.HealthUnusedCode, Title(a.Check), code.Code),
                FindingAcknowledged one => Punctuation.Labeled(Title(a.Check), Details(one.Stamps.Keys) ?? one.Code),
            })),
        ];
        return new(state, acknowledged, checks, unused);
    }

    private static string TextOf(CheckState check) =>
        check.Result is null ? Strings.HealthNotRun
        : check.Result.TryGet(out var result, out var problem) ? result.Text
        : ProblemText.Of(problem);
}
