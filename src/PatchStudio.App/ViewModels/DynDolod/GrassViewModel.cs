// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Asks how a grass cache layer makes the cache.</summary>
/// <param name="worlds">The worlds that can have one.</param>
/// <param name="settings">What the layer sets so far.</param>
internal sealed class GrassViewModel(GrassWorlds worlds, GrassSettings settings)
{
    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    public SwitchRow AsInGame { get; } = new(Strings.GrassAsInGame, Strings.GrassAsInGameTip, settings.AsInGame);

    public SwitchRow OnGraphicsCard { get; } = new(Strings.GrassGraphicsCard, Strings.GrassGraphicsCardTip, settings.OnGraphicsCard);

    public WorldChoice Worlds { get; } = new(worlds.All, Strings.GrassWorldsTold, worlds.Told, settings.Worlds);

    public GrassSettings Settings => new() { Worlds = Worlds.Custom, AsInGame = AsInGame.IsOn, OnGraphicsCard = OnGraphicsCard.IsOn };
}
