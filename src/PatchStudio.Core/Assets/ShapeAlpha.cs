// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <summary>A shape's alpha property.</summary>
/// <param name="Blend">Blends with what is behind it.</param>
/// <param name="Test">Discards pixels at or below the threshold.</param>
/// <param name="Threshold">0 to 255.</param>
public sealed record ShapeAlpha(bool Blend, bool Test, byte Threshold);
