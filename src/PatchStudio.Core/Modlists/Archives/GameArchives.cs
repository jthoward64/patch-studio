// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;

namespace PatchStudio.Core.Modlists.Archives;

internal static class GameArchives
{
    /// <summary>Opens a game's archive: BA2 for Fallout 4, BSA otherwise.</summary>
    public static IGameArchive Open(GameRelease release, string path) =>
        release.ToCategory() == GameCategory.Fallout4 ? new Ba2Archive(path) : new BsaArchive(release, path);

    /// <summary>A game's archive as the game counts it: a DX10 BA2 as a texture archive.</summary>
    public static LoadedArchive Loaded(GameRelease release, DataFile archive) =>
        release.ToCategory() == GameCategory.Fallout4 && Ba2Archive.Header(archive.FullPath) is { } header
            ? new(archive.Path, header.Textures, header.Version)
            : new(archive.Path, false);
}
