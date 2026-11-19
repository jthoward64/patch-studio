// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Resources;

internal static class ModlistNames
{
    /// <returns>The user's name for it, or one from its source.</returns>
    public static string Of(Modlist modlist) => modlist.Name ?? FromSource(modlist.Source);

    /// <summary>A name from where the modlist's data comes from: the game, and the mod manager's instance and profile as the user named them.</summary>
    public static string FromSource(ModlistSource source) => source switch
    {
        GameDataFolder game => SupportedGames.Name(game.Release),
        VortexDeployment vortex => Formats.Format(Formats.ModlistVortex, SupportedGames.Name(vortex.Release)),
        Mo2Profile mo2 => Formats.Format(Formats.ModlistMo2, Path.GetFileName(Path.GetDirectoryName(mo2.Instance)), mo2.Profile),
        AmethystProfile amethyst => amethyst.Profile,
        _ => source.ToString(),
    };
}
