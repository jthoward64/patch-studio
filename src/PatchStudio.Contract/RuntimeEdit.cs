// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>An installed rule: a line of a framework's file.</summary>
/// <param name="Path">The file, relative to the data folder.</param>
/// <param name="Line">The line, from 1.</param>
public sealed record RuleSource(string Path, int Line)
{
    /// <summary>The rule as <c>path:line</c>.</summary>
    public override string ToString() => $"{Path}:{Line}";
}

/// <summary>An Edit a runtime framework makes, and the rule that decides it: the last to change what it changes.</summary>
public sealed record RuntimeEdit(Edit Edit, RuleSource Source);
