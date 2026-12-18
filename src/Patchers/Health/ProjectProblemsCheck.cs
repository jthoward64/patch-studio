// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Patchers.Health;

/// <summary>The open project's problems of one area, as the host describes them.</summary>
/// <param name="area">The area.</param>
/// <param name="info">The check's name and what it looks for.</param>
/// <param name="ok">Its line with nothing found.</param>
/// <param name="found">Its line with something found.</param>
internal sealed class ProjectProblemsCheck(ProblemArea area, HealthCheckInfo info, string ok, string found) : IHealthCheck
{
    public HealthCheckInfo Info => info;

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Project is not { } project)
        {
            return HealthResult.Ok(Strings.NoProject);
        }
        List<Finding> findings = [.. project.Problems.Where(p => p.Area == area).Select(p => p.Finding)];
        return findings.Count == 0 ? HealthResult.Ok(ok) : new HealthResult(found, findings);
    }

    /// <summary>A check for each area.</summary>
    public static IReadOnlyList<IHealthCheck> All() =>
    [
        new ProjectProblemsCheck(ProblemArea.Patchers, new("patchers", Strings.CheckPatchersName, Strings.CheckPatchersDescription), Strings.CheckPatchersOk, Strings.CheckPatchersFound),
        new ProjectProblemsCheck(ProblemArea.Frameworks, new("frameworks", Strings.CheckFrameworksName, Strings.CheckFrameworksDescription), Strings.CheckFrameworksOk, Strings.CheckFrameworksFound),
        new ProjectProblemsCheck(ProblemArea.Output, new("output", Strings.CheckOutputName, Strings.CheckOutputDescription), Strings.CheckOutputOk, Strings.CheckOutputFound),
        new ProjectProblemsCheck(ProblemArea.Layers, new("layers", Strings.CheckLayersName, Strings.CheckLayersDescription), Strings.CheckLayersOk, Strings.CheckLayersFound),
        new ProjectProblemsCheck(ProblemArea.Rules, new("rules", Strings.CheckRulesName, Strings.CheckRulesDescription), Strings.CheckRulesOk, Strings.CheckRulesFound),
        new ProjectProblemsCheck(ProblemArea.Records, new("records", Strings.CheckRecordsName, Strings.CheckRecordsDescription), Strings.CheckRecordsOk, Strings.CheckRecordsFound),
    ];
}
