// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>How a BodySlide layer stands, worded for its row.</summary>
/// <param name="Detail">How much it has built.</param>
/// <param name="Tag">What is not as it should be; null when nothing is.</param>
/// <param name="Reasons">More on that.</param>
internal sealed record LayerBuild(string Detail, string? Tag, string? Reasons);
