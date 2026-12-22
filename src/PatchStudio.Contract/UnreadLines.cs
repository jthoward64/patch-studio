// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>Why a runtime layer does not reproduce a rule line.</summary>
public enum UnreadKind
{
    /// <summary>The layer does not know what the line does in game, or cannot follow it.</summary>
    Unsupported,

    /// <summary>The framework cannot take the line and stops, or may.</summary>
    Failing,

    /// <summary>The game decides by chance what the line does.</summary>
    Random,

    /// <summary>The framework passes over the line itself, so leaving it out is what the game does.</summary>
    Skipped,
}

/// <summary>Rule lines a runtime layer does not reproduce, for one reason.</summary>
/// <param name="Kind">The kind of reason.</param>
/// <param name="Text">The reason, how many lines it is for and where some of them are, as the framework's patcher words it.</param>
/// <param name="Files">The files holding the lines, as data folder paths.</param>
public sealed record UnreadLines(UnreadKind Kind, string Text, IReadOnlyList<string> Files);
