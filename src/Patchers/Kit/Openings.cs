// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>Why a patcher does not open, worded alike across patchers.</summary>
public static class Openings
{
    /// <summary>A patcher for one game, opened for another's modlist.</summary>
    public static PatcherOpening OnlyFor(params GameCategory[] games) =>
        PatcherOpening.NotOpened(Strings.FormatOnlyFor(Listed(games.Select(g => g == GameCategory.Fallout4 ? Strings.GameFallout4 : Strings.GameSkyrim))));

    /// <summary>A patcher whose editor would be useless without mods the load order lacks.</summary>
    /// <param name="mods">The mods, by name.</param>
    public static PatcherOpening Needs(params IEnumerable<string> mods) => PatcherOpening.NotOpened(Strings.FormatNeeds(Listed(mods)));

    /// <summary>A patcher whose own file does not parse.</summary>
    /// <param name="file">The file, relative to the data folder.</param>
    /// <param name="line">Where it stops parsing, from 1.</param>
    /// <param name="column">Where on the line, from 1.</param>
    public static PatcherOpening Malformed(string file, int line, int column) => PatcherOpening.NotOpened(Strings.FormatMalformed(file, line, column));

    /// <summary>The mods a patcher needs that the modlist lacks, by name.</summary>
    /// <param name="mods">Each mod's name and whether the modlist has it.</param>
    public static IReadOnlyList<string> Missing(params IEnumerable<(string Name, bool Present)> mods) => [.. mods.Where(m => !m.Present).Select(m => m.Name)];

    /// <summary>Mods named as one phrase, such as <c>SkyUI and Inventory Injector</c>.</summary>
    public static string Listed(IEnumerable<string> mods) => string.Join(Strings.ListAnd, mods);
}
