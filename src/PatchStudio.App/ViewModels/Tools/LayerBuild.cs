// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>How the files a program builds for a layer stand, worded for its row.</summary>
/// <param name="Detail">How much is built; null when nothing is.</param>
/// <param name="Tag">What is not as it should be; null when nothing is.</param>
/// <param name="Reasons">More on that.</param>
internal sealed record LayerBuild(string? Detail, string? Tag, string? Reasons);
