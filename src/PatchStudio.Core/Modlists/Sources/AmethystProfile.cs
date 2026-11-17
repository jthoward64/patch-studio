// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Modlists.ModManagers.Amethyst;

namespace PatchStudio.Core.Modlists.Sources;

/// <param name="StagingDirectory">Amethyst's staging folder for the game, named after the game.</param>
/// <param name="Profile">The profile's name.</param>
/// <param name="ConfigDirectory">Amethyst's config folder; found in the usual places when null.</param>
public sealed record AmethystProfile(string StagingDirectory, string Profile, string? ConfigDirectory = null) : ModlistSource
{
    public override DataSource Open() => AmethystSource.FromProfile(StagingDirectory, Profile, ConfigDirectory);

    // the staging folder is named after the game
    public override GameRelease? ReadGame() =>
        Untrusted.Try(() => GameInfo.FromManagerName(Path.GetFileName(Path.TrimEndingDirectorySeparator(StagingDirectory))))?.Release;
}
