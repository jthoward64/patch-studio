// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Health;

/// <summary>How many general and texture archives Fallout 4 loads, and what raises that.</summary>
internal static class ArchiveSlots
{
    public static Version Raised { get; } = new(1, 11, 240);

    public static IReadOnlyList<string> Raisers { get; } = ["Addictol.dll", "Daytripper4.dll", "x-cell-og.dll", "x-cell-ng2.dll", "x-cell-ae.dll", "BSALimitExpander.dll"];

    /// <summary>The general and texture archives the game loads; the older, lower limits when its version is unknown.</summary>
    public static (int General, int Textures) For(Version? game) => game >= Raised ? (1024, 1024) : (255, 254);
}
