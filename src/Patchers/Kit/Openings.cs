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
        PatcherOpening.NotOpened($"Only for {string.Join(" and ", games.Select(g => g == GameCategory.Fallout4 ? "Fallout 4" : g.ToString()))}");

    /// <summary>A patcher whose editor would be useless without mods the load order lacks.</summary>
    /// <param name="mods">The mods, by name.</param>
    public static PatcherOpening Needs(params IEnumerable<string> mods) => PatcherOpening.NotOpened($"Needs {Listed(mods)}");

    /// <summary>Mods named as one phrase, such as <c>SkyUI and Inventory Injector</c>.</summary>
    public static string Listed(IEnumerable<string> mods) => string.Join(" and ", mods);
}
