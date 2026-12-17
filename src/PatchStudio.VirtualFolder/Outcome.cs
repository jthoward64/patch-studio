// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VirtualFolder;

/// <summary>How a change to the folder went.</summary>
public enum Outcome
{
    Done,

    /// <summary>Nothing there has that name.</summary>
    NotFound,

    /// <summary>Something there already has that name.</summary>
    Exists,

    NotAFolder,

    IsAFolder,

    /// <summary>The folder still holds something.</summary>
    NotEmpty,

    /// <summary>The name cannot be one, or a folder was to go inside itself.</summary>
    Invalid,
}
