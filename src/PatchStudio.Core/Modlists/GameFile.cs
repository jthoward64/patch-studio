// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Archives;

namespace PatchStudio.Core.Modlists;

/// <summary>A file as the game sees it.</summary>
/// <param name="Path">Relative to the data folder, <c>/</c> separated.</param>
/// <param name="Source">The loose file or archive entry it is read from.</param>
public sealed record GameFile(string Path, FileSource Source)
{
    /// <summary>The file a mod installs for it: the loose file itself, or the archive holding it.</summary>
    public DataFile Installed => Source switch
    {
        DataFile loose => loose,
        ArchivedFile archived => archived.Archive,
    };
}
