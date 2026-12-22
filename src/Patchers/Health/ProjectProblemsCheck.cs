// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Patchers.Health;

/// <summary>The open project's problems of one area, as the host describes them.</summary>
/// <param name="area">The area.</param>
/// <param name="info">The check's name and what it looks for.</param>
/// <param name="ok">Its line with nothing found.</param>
/// <param name="found">Its line for what was found.</param>
internal sealed class ProjectProblemsCheck(ProblemArea area, HealthCheckInfo info, string ok, Func<IReadOnlyList<Finding>, string> found) : IHealthCheck
{
    public HealthCheckInfo Info => info;

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        List<Finding> findings = [.. ask.Project.Problems.Where(p => p.Area == area).Select(p => p.Finding)];
        return findings.Count == 0 ? HealthResult.Ok(ok) : new HealthResult(found(findings), findings);
    }

    /// <summary>A check for each area.</summary>
    public static IReadOnlyList<IHealthCheck> All() =>
    [
        new ProjectProblemsCheck(ProblemArea.Patchers, new("patchers", Strings.CheckPatchersName, Strings.CheckPatchersDescription), Strings.CheckPatchersOk, _ => Strings.CheckPatchersFound),
        new ProjectProblemsCheck(ProblemArea.Frameworks, new("frameworks", Strings.CheckFrameworksName, Strings.CheckFrameworksDescription), Strings.CheckFrameworksOk, FrameworksFound),
        new ProjectProblemsCheck(ProblemArea.Output, new("output", Strings.CheckOutputName, Strings.CheckOutputDescription), Strings.CheckOutputOk, _ => Strings.CheckOutputFound),
        new ProjectProblemsCheck(ProblemArea.Layers, new("layers", Strings.CheckLayersName, Strings.CheckLayersDescription), Strings.CheckLayersOk, _ => Strings.CheckLayersFound),
        new ProjectProblemsCheck(ProblemArea.Rules, new("rules", Strings.CheckRulesName, Strings.CheckRulesDescription), Strings.CheckRulesOk, _ => Strings.CheckRulesFound),
        new ProjectProblemsCheck(ProblemArea.Records, new("records", Strings.CheckRecordsName, Strings.CheckRecordsDescription), Strings.CheckRecordsOk, _ => Strings.CheckRecordsFound),
    ];

    private static string FrameworksFound(IReadOnlyList<Finding> findings) =>
        Any(findings, UnreadKind.Unsupported) ? Strings.CheckFrameworksFound
        : Any(findings, UnreadKind.Failing) ? Strings.CheckFrameworksFailing
        : Strings.CheckFrameworksNoted;

    // the host ends each finding's code with the kind of its lines
    private static bool Any(IReadOnlyList<Finding> findings, UnreadKind kind) => findings.Any(f => f.Code.EndsWith($".{kind}", StringComparison.Ordinal));
}
