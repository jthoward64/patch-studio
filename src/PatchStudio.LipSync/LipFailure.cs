// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.LipSync;

/// <summary>Why lip data was not made.</summary>
public enum LipFailure
{
    /// <summary>Wine is not installed.</summary>
    NoWine,

    /// <summary>Another PatchStudio runs LipGenerator.</summary>
    Running,

    /// <summary>LipGenerator could not be started.</summary>
    DidNotStart,

    /// <summary>LipGenerator ran on many files and gave nothing for any.</summary>
    NothingMade,

    /// <summary>The drive is full.</summary>
    NoRoom,
}
