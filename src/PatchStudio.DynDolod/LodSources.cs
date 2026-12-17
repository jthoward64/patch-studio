// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>What of a modlist, apart from its plugins with worlds, something for far away is made from.</summary>
/// <param name="Folders">The folders of its files.</param>
/// <param name="Noted">Whether the files that count are those a run read or looked for, and what it listed in these folders; every file in them otherwise.</param>
/// <param name="Types">The records Edits of layers below count for.</param>
internal sealed record LodSources(IReadOnlyList<string> Folders, bool Noted, IReadOnlySet<string> Types)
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

    public bool Counts(string path) => Folders.Any(f => path.Equals(f, StringComparison.OrdinalIgnoreCase) || path.StartsWith(f + "/", StringComparison.OrdinalIgnoreCase));
}
