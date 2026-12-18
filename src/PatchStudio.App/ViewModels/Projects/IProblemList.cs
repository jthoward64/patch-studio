// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>What the problems window lists.</summary>
internal interface IProblemList
{
    IReadOnlyList<string> Problems { get; }
}
