// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Modlists.Games;

public static class SupportedGames
{
    public static IReadOnlyList<GameRelease> Releases { get; } = [.. GameInfo.All.Select(g => g.Release)];

    /// <returns>The game's own name, such as <c>Skyrim Special Edition</c>.</returns>
    public static string Name(GameRelease release) => GameInfo.Of(release).ManagerName;
}
