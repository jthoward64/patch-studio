// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Health;

/// <summary>A project's health as read off the UI thread, ready to list.</summary>
/// <param name="State">Its checks and what they last found.</param>
/// <param name="Acknowledged">The user's acknowledgements against the modlist as it is.</param>
/// <param name="Checks">Each check, the worst first.</param>
/// <param name="Unused">The acknowledgements nothing matches now.</param>
internal sealed record HealthReading(HealthState State, Acknowledged Acknowledged, IReadOnlyList<CheckRowViewModel> Checks, IReadOnlyList<UnusedRowViewModel> Unused)
{
    /// <summary>The worst level, leaving out what the user acknowledged.</summary>
    public HealthLevel Worst => State.Worst(Acknowledged);

    /// <summary>Lists the checks as they stand; reads records and files, so not for the UI thread.</summary>
    /// <param name="session">The project's session.</param>
    /// <param name="state">The checks and what they last found.</param>
    /// <param name="project">The project as the checks are asked through it.</param>
    /// <param name="machine">The computer.</param>
    /// <param name="lines">The text of installed rules' lines, those read before among it.</param>
    public static HealthReading Of(ProjectSession session, HealthState state, IProjectView project, IMachine machine, ShownRuleLines lines)
    {
        var acknowledged = Acknowledged.Of(session.Project, session.Modlist);
        List<Finding> found = [.. state.Checks.SelectMany(c => c.Findings)];
        var names = SubjectNames.Of(session, [
            .. found.SelectMany(f => f.Subjects),
            .. session.Project.Acknowledged.OfType<FindingAcknowledged>().SelectMany(a => a.Stamps.Keys)]);
        var forms = SubjectNames.Forms(session, found.SelectMany(f => f.Details).SelectMany(DetailRow.Forms));
        var texts = lines.Of(found.Select(f => f.Problem).SelectMany(p => p is FrameworkLinesUnread unread ? unread.Lines : p.Rule?.Source is { } source ? [source] : []));
        FindingRowViewModel Row(CheckState check, Finding finding, string key)
        {
            IReadOnlyList<string> named = [.. finding.Subjects.Select(s => names[s])];
            var details = finding.Details.ToLookup(d => d.About, d => DetailRow.Of(d, forms));
            var rows = finding.Problem is FrameworkLinesUnread unread
                ? DetailRow.Reasons(unread, l => texts[l])
                : [.. finding.Subjects.Select((s, i) => new SubjectRowViewModel(named[i], [.. details[s]], s as RecordSubject))];
            var row = new FindingRowViewModel(
                check.Check.Name, finding, key, MarkOf(acknowledged.Covering(check.Check.Name, finding)), named, rows, KindOf(check.Check.Info, finding.Code));
            return finding.Problem.Rule?.Source is { } source
                ? row with { Place = source.ToString(), Line = texts[source], File = session.Modlist.Data.LoosePath(source.Path) }
                : row;
        }
        List<CheckRowViewModel> checks =
        [
            .. state.Checks.Select(c => new CheckRowViewModel(
                    c.Check.Name, c.Check.Info.DisplayName, c.Check.Info.Description, c.Level(acknowledged), TextOf(c), c.Result is not null, c.Result is { Problem: not null },
                    !c.Check.Live, !c.Check.Live && c.Check.Info.Thorough, !c.Check.Live && c.Outdated(session.Modlist, project, machine),
                    [.. Keyed(c.Findings).Select(f => Row(c, f.Finding, f.Key)).OrderByDescending(f => f.Finding.Level)]))
                .OrderByDescending(c => c.Level).ThenBy(c => c.Title, StringComparer.CurrentCulture),
        ];
        List<UnusedRowViewModel> unused = [.. acknowledged.Unused(state).Select(a => new UnusedRowViewModel(a, TextOf(a, state, names)))];
        return new(state, acknowledged, checks, unused);
    }

    // what it is about in any order, as its identity has it, counting those of a code about the same
    private static IEnumerable<(Finding Finding, string Key)> Keyed(IReadOnlyList<Finding> findings)
    {
        var seen = new Dictionary<(string Code, string About), int>();
        foreach (var finding in findings)
        {
            var about = string.Join('\n', finding.Subjects.Distinct().Select(s => s.ToString()).Order(StringComparer.Ordinal));
            var nth = seen[(finding.Code, about)] = seen.GetValueOrDefault((finding.Code, about)) + 1;
            yield return (finding, $"{nth}\n{about}");
        }
    }

    private static FindingMark MarkOf(IReadOnlyList<Acknowledgement> covering) =>
        covering.Count == 0 ? FindingMark.None : covering.All(a => a is FindingAcknowledged) ? FindingMark.Acknowledged : FindingMark.Ignored;

    private static string? KindOf(HealthCheckInfo? check, string code) => check?.Kinds?.GetValueOrDefault(code) ?? ProblemKindText.Of(code);

    private static string TextOf(CheckState check) =>
        check.Result is null ? Strings.HealthNotRun
        : check.Result.TryGet(out var result, out var problem) ? result.Text
        : ProblemText.Of(problem);

    private static string TextOf(Acknowledgement acknowledgement, HealthState state, IReadOnlyDictionary<Subject, string> names)
    {
        var check = state.Checks.FirstOrDefault(c => c.Check.Name == acknowledgement.Check)?.Check.Info;
        var title = check?.DisplayName ?? acknowledgement.Check;
        return acknowledgement switch
        {
            CodeAcknowledged code when KindOf(check, code.Code) is { } kind => Formats.Format(Formats.HealthUnusedCode, title, kind),
            CheckAcknowledged or CodeAcknowledged => Formats.Format(Formats.HealthUnusedCheck, title),
            FindingAcknowledged { Stamps.Count: > 0 } one => Punctuation.Labeled(title, Punctuation.List(one.Stamps.Keys.Select(s => names[s]))),
            FindingAcknowledged one => KindOf(check, one.Code) is { } kind ? Punctuation.Labeled(title, kind) : title,
        };
    }
}
