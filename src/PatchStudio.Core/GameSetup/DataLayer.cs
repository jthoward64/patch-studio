// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup;

/// <summary>One folder contributing files to the game's data folder.</summary>
/// <param name="Kind">What the folder is.</param>
/// <param name="Root">The folder.</param>
/// <param name="Mod">The mod this layer is, for mod layers.</param>
/// <param name="Map">Where the folder's files land in the data folder.</param>
public sealed record DataLayer(DataLayerKind Kind, string Root, ModMetadata? Mod, IDataPathMap Map)
{
    public string Name => Mod?.Name ?? Path.GetFileName(Path.TrimEndingDirectorySeparator(Root));
}
