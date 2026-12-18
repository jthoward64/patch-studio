// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>Installed rule lines a runtime framework cannot reproduce, which it leaves out.</summary>
/// <param name="Framework">The framework's name.</param>
/// <param name="Lines">Each line and why, as the framework words it.</param>
/// <param name="Files">The files holding them, as data folder paths.</param>
public sealed record FrameworkLinesUnread(string Framework, IReadOnlyList<string> Lines, IReadOnlyList<string> Files) : Problem
{
    public bool Equals(FrameworkLinesUnread? other) =>
        base.Equals(other) && Framework == other.Framework && Lines.SequenceEqual(other.Lines) && Files.SequenceEqual(other.Files);

    public override int GetHashCode() => HashCode.Combine(Framework, Lines.Count, Files.Count);
}
