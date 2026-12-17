// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>How the files of a built part stand on disk.</summary>
public enum BuiltState
{
    /// <summary>All as they were built.</summary>
    Whole,

    /// <summary>Some are gone, and the rest are as they were built.</summary>
    Broken,

    /// <summary>Some were changed by something else, and are no longer PatchStudio's to replace.</summary>
    Edited,
}
