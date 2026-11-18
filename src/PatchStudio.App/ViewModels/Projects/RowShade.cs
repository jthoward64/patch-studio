// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a record list row is shaded for.</summary>
internal enum RowShade
{
    None,

    /// <summary>A plugin other than the one that adds it wins.</summary>
    Overridden,

    /// <summary>The project changes it.</summary>
    Edited,
}
