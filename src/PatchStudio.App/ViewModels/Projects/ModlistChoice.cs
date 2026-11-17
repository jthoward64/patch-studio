// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

internal sealed record ModlistChoice(Modlist Modlist)
{
    public string Game { get; } = Modlist.Source.ReadGame() is { } game ? SupportedGames.Name(game) : Strings.UnknownGame;
}
