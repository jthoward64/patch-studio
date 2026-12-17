// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.PgPatcher;

/// <summary>Why PGPatcher gave nothing.</summary>
public enum PatchFailure
{
    /// <summary>Wine is not installed.</summary>
    NoWine,

    /// <summary>Another PatchStudio runs it.</summary>
    Running,

    /// <summary>It gave up, and said why.</summary>
    GaveUp,

    /// <summary>It ended before it was done.</summary>
    Stopped,

    /// <summary>The drive is full.</summary>
    NoRoom,
}
