// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>A line of a notice, with what explains it and the lines it stands for.</summary>
/// <param name="Text">The line.</param>
/// <param name="Help">What it means and what to do; null for none.</param>
/// <param name="Page">A web page about it; null for none.</param>
/// <param name="Details">The lines it stands for, folded away; null for none.</param>
internal sealed record NoticeRow(string Text, string? Help = null, Uri? Page = null, IReadOnlyList<string>? Details = null);
