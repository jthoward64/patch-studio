// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;

namespace PatchStudio.Core.Modlists.Games;

public static class SupportedGames
{
    public static IReadOnlyList<GameRelease> Releases { get; } = [.. GameInfo.All.Select(g => g.Release)];

    /// <returns>The game's own name, such as <c>Skyrim Special Edition</c>.</returns>
    public static string Name(GameRelease release) => GameInfo.Of(release).ManagerName;

    /// <returns>The game's script extender; null for a game PatchStudio does not support.</returns>
    public static ScriptExtender? Extender(GameRelease release) => GameInfo.All.FirstOrDefault(g => g.Release == release)?.Extender;
}
