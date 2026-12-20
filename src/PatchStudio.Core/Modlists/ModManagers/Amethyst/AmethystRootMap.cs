// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>A mod deployed to the game's folder (<c>rootFolder</c> in its <c>meta.ini</c>); only its <c>Data</c> folder reaches the game's data.</summary>
internal sealed class AmethystRootMap(AmethystModFiles files, AmethystBlacklist blacklist)
    : AmethystMap(files, blacklist, new AmethystPrefixes([], files.StripPrefixes))
{
    private const string DataPrefix = "data/";

    /// <param name="gamePath">Relative to the game's folder; null for a file outside it.</param>
    public static string? InData(string? gamePath) =>
        gamePath?.StartsWith(DataPrefix, StringComparison.OrdinalIgnoreCase) == true ? gamePath[DataPrefix.Length..] : null;

    protected override string? Destination(string layerPath, string staged) => InData(staged);

    protected override string? GameDestination(string layerPath, string staged) => InData(staged) is null ? staged : null;
}
