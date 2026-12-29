// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.DynDolod;

/// <summary>What of a modlist, apart from its plugins with worlds, something for far away is made from.</summary>
/// <param name="Folders">The folders of its files.</param>
/// <param name="Noted">Whether the files that count are those a run read or looked for, and what it listed in these folders; every file in them otherwise.</param>
/// <param name="Types">The records Edits of layers below count for.</param>
internal sealed partial record LodSources(IReadOnlyList<string> Folders, bool Noted, IReadOnlySet<string> Types)
{
    /// <summary>For TexGen and DynDOLOD: the records that are placed in worlds or make them up.</summary>
    public static LodSources Detail { get; } = new(
        ["dyndolod", "grass", "lodsettings", "meshes/dlc01/lod", "meshes/dlc02/lod", "meshes/dyndolod", "meshes/lod", "meshes/terrain", "textures/dlc01/lod", "textures/dlc02/lod", "textures/lod", "textures/terrain"], Noted: true,
        new HashSet<string>(StringComparer.Ordinal)
        {
            "Activator", "Cell", "Container", "Door", "Furniture", "Grass", "Landscape", "LandscapeTexture", "Light", "MoveableStatic", "PlacedObject", "Static", "Tree", "Worldspace",
        });

    /// <summary>For xLODGen's terrain.</summary>
    public static LodSources Terrain { get; } = new(
        ["lodsettings", "textures/dlc01/landscape", "textures/dlc02/landscape", "textures/landscape"], Noted: false,
        new HashSet<string>(StringComparer.Ordinal) { "Cell", "Landscape", "LandscapeTexture", "TextureSet", "Worldspace" });

    /// <summary>For a grass cache: where grass grows, and what it grows around.</summary>
    public static LodSources Grass { get; } = new(
        ["grass", "meshes/landscape"], Noted: true,
        new HashSet<string>(Detail.Types, StringComparer.Ordinal) { "Flora", "TalkingActivator" })
    {
        Groups = ["WRLD", "GRAS", "LTEX"],
        ReadsSettings = true,
        Makes = "grass/",
    };

    /// <summary>For EasyLODF4, which tells the files it looked for.</summary>
    public static LodSources Fallout4 { get; } = new(
        [], Noted: true,
        new HashSet<string>(Detail.Types, StringComparer.Ordinal) { "Flora", "MaterialSwap", "StaticCollection", "TextureSet" })
    {
        Groups = ["WRLD", "ACTI", "CONT", "DOOR", "FLOR", "FURN", "GRAS", "LIGH", "LTEX", "MSTT", "MSWP", "SCOL", "STAT", "TREE", "TXST"],
    };

    /// <summary>For lodlite, which tells the files it looked for, but finds some by listing folders that hold far more.</summary>
    public static LodSources Skyrim { get; } = new(
        [], Noted: true,
        new HashSet<string>(Detail.Types, StringComparer.Ordinal) { "Flora", "Location", "MaterialObject", "Quest", "Region", "TextureSet" })
    {
        Groups = ["WRLD", "ACTI", "CONT", "DOOR", "FLOR", "FURN", "LCTN", "LIGH", "LTEX", "MATO", "MSTT", "QUST", "REGN", "STAT", "TREE", "TXST"],
        Finds = ForFarAway().IsMatch,
        ReadsSettings = true,
    };

    /// <summary>The groups of records that make a plugin count.</summary>
    public IReadOnlyList<string> Groups { get; init; } = ["WRLD"];

    /// <summary>Whether a file counts, by path, also when no run told of it.</summary>
    public Func<string, bool> Finds { get; init; } = _ => false;

    /// <summary>Whether it reads INI files beside the plugins.</summary>
    public bool ReadsSettings { get; init; }

    /// <summary>The folder it writes into, whose files tell nothing it reads; null when it writes elsewhere.</summary>
    public string? Makes { get; init; }

    /// <summary>Whether a file it read or looked for counts: plugins are told by their records, archives by the files looked for in them, and scripts only run in the game.</summary>
    public bool Matters(string path) => path.Contains('/', StringComparison.Ordinal)
        ? !path.StartsWith("scripts/", StringComparison.OrdinalIgnoreCase) && (Makes is null || !path.StartsWith(Makes, StringComparison.OrdinalIgnoreCase))
        : ReadsSettings && path.EndsWith(".ini", StringComparison.OrdinalIgnoreCase);

    public bool Counts(string path) => Folders.Any(f => path.Equals(f, StringComparison.OrdinalIgnoreCase) || path.StartsWith(f + "/", StringComparison.OrdinalIgnoreCase));

    // models and textures named for far away, and Base Object Swapper's files
    [GeneratedRegex(@"^(?:(?!meshes/(?:terrain|lodlite)/)meshes/(?:dyndolod/.+|.*_lod[^/]*)\.nif|(?!textures/(?:terrain|lodlite)/)textures/(?:lod/.+|.*(?:_lod[^/]*|noalpha|lod|lod_n))\.dds|[^/]+_swap\.ini)$", RegexOptions.IgnoreCase)]
    private static partial Regex ForFarAway();
}
