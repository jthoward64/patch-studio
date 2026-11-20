// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Export;

/// <param name="Writer">The writer ID; null for not exporting the kind.</param>
/// <param name="Name">What the user sees.</param>
/// <param name="Description">What the writer produces; null when it says nothing.</param>
internal sealed record FormatOption(string? Writer, string Name, string? Description = null);
