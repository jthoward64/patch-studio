// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.Games;

namespace PatchStudio.ViewModels.Modlists;

internal sealed record GameOption(GameRelease Release)
{
    public static IReadOnlyList<GameOption> All { get; } = [.. SupportedGames.Releases.Select(r => new GameOption(r))];

    public string Name => SupportedGames.Name(Release);
}
