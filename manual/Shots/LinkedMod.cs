// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Manual.Shots;

/// <summary>A real mod some shots need, linked into <c>manual/mods</c> by whoever takes them.</summary>
/// <param name="Folder">The link's name.</param>
/// <param name="Page">Where the mod is published.</param>
/// <param name="Version">The version the manual's images show.</param>
/// <param name="Scripts">Whether it is a folder of xEdit's <c>Edit Scripts</c> rather than of the game's data.</param>
internal sealed record LinkedMod(string Folder, Uri Page, string Version, bool Scripts = false)
{
    public static LinkedMod SkyUI { get; } = new("SkyUI", new("https://www.nexusmods.com/skyrimspecialedition/mods/12604"), "5.2SE");

    public static LinkedMod Fis { get; } = new("FIS", new("https://www.nexusmods.com/fallout4/mods/60580"), "2.1");

    public static LinkedMod FallUIIcons { get; } = new("FallUI Icon Library", new("https://www.nexusmods.com/fallout4/mods/60579"), "1.0");

    public static LinkedMod FallUIInventory { get; } = new("FallUI Inventory", new("https://www.nexusmods.com/fallout4/mods/48758"), "2.2.1");

    public static LinkedMod ComplexSorter { get; } = new("M8r Complex Item Sorter", new("https://www.nexusmods.com/fallout4/mods/48826"), "1.12.0", Scripts: true);
}
