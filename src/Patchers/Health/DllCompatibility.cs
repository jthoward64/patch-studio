// SPDX-FileCopyrightText: 2026 ChrisDKN
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/ChrisDKN/Amethyst-Mod-Manager edde06e518c0a3ca5ba47a8bbf065c4ecc4a8f92: src/Utils/bethesda/skse_plugins.py

using System.Reflection.PortableExecutable;
using Mutagen.Bethesda;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Health;

/// <summary>Why a script extender does not load a plugin on the game's version.</summary>
internal enum DllProblem
{
    ThirtyTwoBit,
    GameVersion,
    OlderStructures,
    NewerStructures,
    ExtenderTooOld,
}

/// <param name="Problem">Why.</param>
/// <param name="Versions">The game versions it lists for <see cref="DllProblem.GameVersion"/>, the extender it needs for
/// <see cref="DllProblem.ExtenderTooOld"/>.</param>
internal sealed record DllIssue(DllProblem Problem, IReadOnlyList<Version> Versions);

/// <summary>Whether SKSE or F4SE loads a plugin on a game version, from what the plugin declares.</summary>
internal static class DllCompatibility
{
    private const uint SkseAddressLibrary = 1;
    private const uint SkseSignatures = 2;
    private const uint SkseStructsPost629 = 4;
    private const uint SkseNoStructs = 1;
    private const uint SkseAddressLibraryV5 = 2;

    private static readonly Version Anniversary = new(1, 6, 0);
    private static readonly Version Structures629 = new(1, 6, 629);
    private static readonly Version AddressLibraryV5 = new(1, 7, 99);
    private static readonly Version NextGen = new(1, 10, 980);
    private static readonly Version Fallout4Anniversary = new(1, 11, 137);

    // a real build time between Bethesda's founding and the day the new Address Library's flag became required
    private static readonly DateTimeOffset BuildTimesFrom = DateTimeOffset.FromUnixTimeSeconds(520128000);
    private static readonly DateTimeOffset BuildTimesBefore = DateTimeOffset.FromUnixTimeSeconds(1748217600);

    /// <returns>Null when it loads, or when what it declares is not something these rules know.</returns>
    public static DllIssue? Of(ExtenderPlugin plugin, GameRelease release, Version runtime, Version? extender)
    {
        ArgumentNullException.ThrowIfNull(plugin);
        ArgumentNullException.ThrowIfNull(runtime);
        var game = Release(runtime);
        var fallout4 = release.ToCategory() == GameCategory.Fallout4;
        if (plugin.Machine == Machine.I386)
        {
            return new(DllProblem.ThirtyTwoBit, []);
        }
        if (plugin.Machine != Machine.Amd64)
        {
            return null;
        }
        if (game < (fallout4 ? NextGen : Anniversary))
        {
            return plugin.HasQuery ? null : new(DllProblem.GameVersion, []);
        }
        if (plugin.VersionData is not { } data)
        {
            return null;
        }
        uint flags = data.Independence, extended = data.ExtendedIndependence;
        bool independent;
        if (fallout4)
        {
            if ((flags & ~7u) != 0 || (extended & ~7u) != 0)
            {
                return null;
            }
            var layout = game >= Fallout4Anniversary ? 4u : game >= NextGen ? 2u : 0u;
            independent = (flags & (1 | layout)) != 0 && (extended & (1 | layout)) != 0 && data.ReservedBreaking == 0;
        }
        else
        {
            if ((flags & ~7u) != 0 || (extended & ~3u) != 0)
            {
                return null;
            }
            independent = (flags & (SkseAddressLibrary | SkseSignatures)) != 0;
            if (game >= AddressLibraryV5 && (flags & SkseAddressLibrary) != 0 && (extended & SkseAddressLibraryV5) == 0
                && plugin.Built >= BuildTimesFrom && plugin.Built < BuildTimesBefore)
            {
                independent = false;
            }
            var anyStructures = (extended & SkseNoStructs) != 0;
            if (independent && game >= Structures629 && (flags & SkseStructsPost629) == 0 && !anyStructures)
            {
                return new(DllProblem.OlderStructures, []);
            }
            if (independent && game < Structures629 && (flags & SkseStructsPost629) != 0 && !anyStructures)
            {
                return new(DllProblem.NewerStructures, []);
            }
        }
        if (!independent && !data.CompatibleVersions.Any(v => Release(v) == game))
        {
            return new(DllProblem.GameVersion, [.. data.CompatibleVersions.Select(Release).Distinct()]);
        }
        return extender is not null && data.MinimumExtender is { } minimum && minimum > extender ? new(DllProblem.ExtenderTooOld, [minimum]) : null;
    }

    // the version without its last part, which names the store rather than the build
    private static Version Release(Version version) => new(version.Major, version.Minor, Math.Max(version.Build, 0));
}
