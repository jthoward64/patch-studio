// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup;

public enum DataLayerKind
{
    Game,
    Mod,
    Overwrite,
}

/// <summary>How a mod manager places a layer's files in the data folder.</summary>
public interface IDataPathMap
{
    /// <summary>Whether symlinks below the layer's root are files and folders of the layer.</summary>
    bool FollowsLinks => true;

    /// <param name="layerPath">Relative to the layer's root, <c>/</c> separated, cased as on disk.</param>
    /// <returns>The path relative to the data folder, or null when the file does not reach it.</returns>
    string? ToDataPath(string layerPath);

    /// <param name="layerPath">A folder, relative to the layer's root, <c>/</c> separated.</param>
    /// <returns>Whether any file below the folder can reach the data folder.</returns>
    bool EntersDirectory(string layerPath) => true;
}

/// <summary>One folder contributing files to the game's data folder.</summary>
/// <param name="Kind">What the folder is.</param>
/// <param name="Root">The folder.</param>
/// <param name="Mod">The mod this layer is, for mod layers.</param>
/// <param name="Map">Where the folder's files land in the data folder.</param>
public sealed record DataLayer(DataLayerKind Kind, string Root, ModMetadata? Mod, IDataPathMap Map)
{
    public string Name => Mod?.Name ?? Path.GetFileName(Path.TrimEndingDirectorySeparator(Root));
}

internal sealed class IdentityMap : IDataPathMap
{
    public static readonly IdentityMap Instance = new();

    public string? ToDataPath(string layerPath) => layerPath;
}

/// <summary>Files a mod manager keeps at a mod's root for itself; they never reach the data folder.</summary>
internal static class ManagerFiles
{
    public static bool Contains(string layerPath) =>
        layerPath.Equals(ModMetadata.FileName, StringComparison.OrdinalIgnoreCase)
        || layerPath.Equals("readme.txt", StringComparison.OrdinalIgnoreCase)
        || layerPath.StartsWith("fomod/", StringComparison.OrdinalIgnoreCase);
}
