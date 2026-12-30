// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>An installed rule: a line of a framework's file.</summary>
/// <param name="Path">The file, relative to the data folder.</param>
/// <param name="Line">The line, from 1; 0 for the whole file.</param>
public sealed record RuleSource(string Path, int Line)
{
    /// <summary>The rule as <c>path:line</c>, or the path alone for the whole file.</summary>
    public override string ToString() => Line == 0 ? Path : $"{Path}:{Line}";
}

/// <summary>An Edit a runtime framework makes, and the rule that decides it: the last to change what it changes.</summary>
public sealed record RuntimeEdit(Edit Edit, RuleSource Source);

/// <summary>What a runtime framework does to a record.</summary>
/// <param name="Edits">The Edits it makes, each with the rule that decides it.</param>
/// <param name="Rolled">Everything it does in order if every roll it makes comes out right, <paramref name="Edits"/> among it; null when it makes none.</param>
public sealed record RuntimeOutcome(IReadOnlyList<RuntimeEdit> Edits, IReadOnlyList<Edit>? Rolled = null)
{
    /// <summary>Nothing.</summary>
    public static RuntimeOutcome None { get; } = new([]);

    /// <summary>Every Edit it makes or may make.</summary>
    public IEnumerable<Edit> All => Rolled ?? Edits.Select(e => e.Edit);
}
