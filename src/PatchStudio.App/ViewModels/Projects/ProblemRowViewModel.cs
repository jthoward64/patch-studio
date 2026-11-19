// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A problem as the problems window lists it.</summary>
/// <param name="Text">What the user reads.</param>
/// <param name="Rule">The project's rule it is with; null for none.</param>
/// <param name="Place">The rule's installed line as <c>path:line</c>; empty for none.</param>
/// <param name="Line">That line as written; empty for none, or when it cannot be read.</param>
/// <param name="File">Where the line's file is on disk; null for none, or one only in an archive.</param>
internal sealed record ProblemRowViewModel(string Text, Rule? Rule = null, string Place = "", string Line = "", string? File = null)
{
    /// <summary>The step taking the rule back; null for no rule.</summary>
    public IReadOnlyList<ProjectAction>? Removing => Rule is null ? null : [new RemoveRule(Rule)];
}
