// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>Installed rule lines of a runtime framework that are not reproduced, for one kind of reason.</summary>
/// <param name="Framework">The framework's name.</param>
/// <param name="Kind">The kind of reason.</param>
/// <param name="Reasons">The lines by reason.</param>
public sealed record FrameworkLinesUnread(string Framework, UnreadKind Kind, IReadOnlyList<UnreadLines> Reasons) : Problem
{
    /// <summary>Each line once, whatever reasons it is listed for.</summary>
    public IEnumerable<RuleSource> Lines => Reasons.SelectMany(r => r.Lines).Distinct();

    public bool Equals(FrameworkLinesUnread? other) =>
        base.Equals(other) && Framework == other.Framework && Kind == other.Kind && Reasons.SequenceEqual(other.Reasons);

    public override int GetHashCode() => HashCode.Combine(Framework, Kind, Reasons.Count);
}
