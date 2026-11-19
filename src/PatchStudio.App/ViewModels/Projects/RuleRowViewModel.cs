// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>A rule touching some of a tab's records, the same way on each of them.</summary>
/// <param name="Framework">The runtime framework, or the project.</param>
/// <param name="File">The installed line's place as <c>path:line</c>; empty for the project's own.</param>
/// <param name="Mod">The mod installing the line's file; empty for none.</param>
/// <param name="Line">The installed line as written in its file; empty for the project's own.</param>
/// <param name="Change">What it does to the records, overridden changes marked.</param>
/// <param name="Records">How many of the tab's records it touches this way.</param>
/// <param name="Result">Whether it stands, is overridden or cannot be told.</param>
/// <param name="Own">The project's own rule, to edit or take back; null for an installed one.</param>
internal sealed record RuleRowViewModel(string Framework, string Mod, string Change, string Records, string Result, string Line, string File, Contract.Rules.Rule? Own = null);
