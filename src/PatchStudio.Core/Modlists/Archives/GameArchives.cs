// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Modlists.Archives;

internal static class GameArchives
{
    /// <summary>Opens a game's archive: BA2 for Fallout 4, BSA otherwise.</summary>
    public static IGameArchive Open(GameRelease release, string path) =>
        release.ToCategory() == GameCategory.Fallout4 ? new Ba2Archive(path) : new BsaArchive(release, path);

    /// <summary>Whether a game's archive is one the game counts as a texture archive: a DX10 BA2.</summary>
    public static bool HoldsTextures(GameRelease release, string path) =>
        release.ToCategory() == GameCategory.Fallout4 && Ba2Archive.HoldsTextures(path);
}
