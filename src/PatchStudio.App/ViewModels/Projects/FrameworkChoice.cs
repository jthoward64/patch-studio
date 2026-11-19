// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>A runtime framework the record list can be narrowed to the records of that it changes.</summary>
/// <param name="Framework">Its name as the session gives it; null for no narrowing.</param>
/// <param name="Label">What the choice says.</param>
internal sealed record FrameworkChoice(string? Framework, string Label);
