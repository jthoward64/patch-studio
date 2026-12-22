// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Health;

/// <summary>Whether a check the user asked for is under way.</summary>
internal enum CheckProgress
{
    None,

    /// <summary>It runs once what was asked before it is done.</summary>
    Waiting,

    Running,
}
