// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>What a run is at.</summary>
/// <param name="Stage">What it does.</param>
/// <param name="World">The world it does it for; null when that is not told.</param>
/// <param name="Share">How much of that is done, up to 1; null when that is not told.</param>
public readonly record struct LodProgress(LodStage Stage, string? World = null, double? Share = null);
