// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Projects;

/// <summary>Keywords a rule tests or takes off that no loaded plugin defines.</summary>
/// <param name="EditorIds">Their editor IDs.</param>
public sealed record UnknownKeywords(IReadOnlyList<string> EditorIds) : Problem
{
    public bool Equals(UnknownKeywords? other) => other is not null && EditorIds.SequenceEqual(other.EditorIds);

    public override int GetHashCode() => EditorIds.Count;
}

/// <summary>A rule that gives and takes nothing.</summary>
public sealed record RuleChangesNothing : Problem;
