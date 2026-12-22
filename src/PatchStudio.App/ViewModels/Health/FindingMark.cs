// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Health;

/// <summary>How the user set a finding aside.</summary>
internal enum FindingMark
{
    None,

    /// <summary>By itself, until what it is about changes.</summary>
    Acknowledged,

    /// <summary>With every finding of its kind or check, for good.</summary>
    Ignored,
}
