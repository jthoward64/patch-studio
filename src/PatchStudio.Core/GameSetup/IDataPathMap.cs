// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup;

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
