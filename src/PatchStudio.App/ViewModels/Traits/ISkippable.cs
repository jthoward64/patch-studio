// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits;

/// <summary>Something set by hand on the selected records that its last change may have left out on some of them.</summary>
internal interface ISkippable
{
    /// <summary>Which records its last change left out and why; null when it left none.</summary>
    string? Skipped { get; set; }
}
