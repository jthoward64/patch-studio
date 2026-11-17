// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

/// <param name="Claimed">Whether a rule claims the file.</param>
/// <param name="Destination">Where a claimed file goes, relative to the game root; null for the Wine prefix.</param>
internal readonly record struct RouteResult(bool Claimed, string? Destination)
{
    public static readonly RouteResult Unclaimed = new(false, null);
}
