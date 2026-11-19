// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

internal sealed record ModlistChoice(Modlist Modlist)
{
    public string Name { get; } = ModlistNames.Of(Modlist);

    public string Game { get; } = Modlist.Source.ReadGame() is { } game ? SupportedGames.Name(game) : Strings.UnknownGame;

    /// <summary>What assistive technology reads for the choice.</summary>
    public string AccessibleName => Formats.Format(Formats.ModlistChoiceName, Name, Game);

    public bool Matches(string search) =>
        Name.Contains(search, StringComparison.CurrentCultureIgnoreCase) || Game.Contains(search, StringComparison.CurrentCultureIgnoreCase);
}
