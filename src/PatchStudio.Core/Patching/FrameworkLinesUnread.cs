// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>Installed rule lines of a runtime framework that are not reproduced, for one kind of reason.</summary>
/// <param name="Framework">The framework's name.</param>
/// <param name="Kind">The kind of reason.</param>
/// <param name="Lines">Each line and why, as the framework words it.</param>
/// <param name="Files">The files holding them, as data folder paths.</param>
public sealed record FrameworkLinesUnread(string Framework, UnreadKind Kind, IReadOnlyList<string> Lines, IReadOnlyList<string> Files) : Problem
{
    public bool Equals(FrameworkLinesUnread? other) =>
        base.Equals(other) && Framework == other.Framework && Kind == other.Kind && Lines.SequenceEqual(other.Lines) && Files.SequenceEqual(other.Files);

    public override int GetHashCode() => HashCode.Combine(Framework, Kind, Lines.Count, Files.Count);
}
