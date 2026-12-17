// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>A quality to choose.</summary>
/// <param name="Quality">As DynDOLOD names it; null for that of the preset.</param>
/// <param name="Name">What it is called.</param>
internal sealed record LodQualityRow(string? Quality, string Name);
