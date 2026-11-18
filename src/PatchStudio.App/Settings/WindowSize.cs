// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Settings;

/// <summary>A window's size as the user last left it.</summary>
/// <param name="Width">Its width when last not maximized.</param>
/// <param name="Height">Its height when last not maximized.</param>
/// <param name="Maximized">Whether it was maximized.</param>
internal sealed record WindowSize(double Width, double Height, bool Maximized);
