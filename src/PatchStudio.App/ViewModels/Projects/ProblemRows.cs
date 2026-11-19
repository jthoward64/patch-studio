// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

internal static class ProblemRows
{
    /// <param name="problem">The problem.</param>
    /// <param name="line">An installed line as written.</param>
    /// <param name="loosePath">Where a data folder file is on disk; null when it is not loose.</param>
    public static ProblemRowViewModel Of(Problem problem, Func<RuleSource, string> line, Func<string, string?> loosePath) =>
        problem.Rule?.Source is { } source
            ? new ProblemRowViewModel(ProblemText.Of(problem), problem.Rule, source.ToString(), line(source), loosePath(source.Path))
            : new ProblemRowViewModel(ProblemText.Of(problem), problem.Rule);
}
