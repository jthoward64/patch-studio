// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>Why one rule line is not reproduced.</summary>
/// <param name="Kind">The kind of reason.</param>
/// <param name="Text">The reason in words.</param>
public sealed record UnreadReason(UnreadKind Kind, string Text)
{
    /// <summary>The layer cannot follow the line.</summary>
    public static UnreadReason Unsupported(string text) => new(UnreadKind.Unsupported, text);

    /// <summary>The framework stops at the line, or may.</summary>
    public static UnreadReason Failing(string text) => new(UnreadKind.Failing, text);

    /// <summary>The game decides by chance.</summary>
    public static UnreadReason Random(string text) => new(UnreadKind.Random, text);

    /// <summary>The framework passes over the line itself.</summary>
    public static UnreadReason Skipped(string text) => new(UnreadKind.Skipped, text);
}
