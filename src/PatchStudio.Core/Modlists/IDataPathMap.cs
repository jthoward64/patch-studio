// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists;

/// <summary>How a mod manager places a layer's files in the data folder.</summary>
public interface IDataPathMap
{
    /// <summary>Whether symlinks below the layer's root are files and folders of the layer.</summary>
    bool FollowsLinks => true;

    /// <param name="layerPath">Relative to the layer's root, <c>/</c> separated, cased as on disk.</param>
    /// <returns>The path relative to the data folder, or null when the file does not reach it.</returns>
    string? ToDataPath(string layerPath);

    /// <param name="layerPaths">The layer's files as its folders list them: a folder's own files, then its subfolders' from the last listed to the first.</param>
    /// <returns>The files that reach the data folder and where; of two at one path in any case, the later is the one there.</returns>
    IEnumerable<(string LayerPath, string DataPath)> Place(IReadOnlyList<string> layerPaths) =>
        layerPaths.Order(StringComparer.Ordinal)
            .Select(path => (LayerPath: path, DataPath: ToDataPath(path)))
            .Where(f => f.DataPath is not null)
            .Select(f => (f.LayerPath, f.DataPath!));

    /// <param name="layerPaths">As for <see cref="Place"/>.</param>
    /// <returns>The files that go to the game's folder outside its data folder, and where, relative to the game's folder.</returns>
    IEnumerable<(string LayerPath, string GamePath)> PlaceInGame(IReadOnlyList<string> layerPaths) => [];

    /// <param name="layerPath">A folder, relative to the layer's root, <c>/</c> separated.</param>
    /// <returns>Whether any file below the folder can reach the data folder.</returns>
    bool EntersDirectory(string layerPath) => true;
}
