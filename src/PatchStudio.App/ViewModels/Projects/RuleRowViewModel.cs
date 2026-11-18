// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>A rule touching some of a tab's records, the same way on each of them.</summary>
/// <param name="Framework">The runtime framework, or the project.</param>
/// <param name="Line">The installed line as <c>path:line</c>; empty for the project's own.</param>
/// <param name="Mod">The mod installing the line's file; empty for none.</param>
/// <param name="Text">The line as written in its file; empty for the project's own.</param>
/// <param name="Does">What it does to the records, overridden changes marked.</param>
/// <param name="Records">How many of the tab's records it touches this way.</param>
/// <param name="Outcome">Whether it stands, is overridden or cannot be told.</param>
internal sealed record RuleRowViewModel(string Framework, string Line, string Mod, string Text, string Does, string Records, string Outcome);
