// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;

namespace PatchStudio.Core.GameSetup.Archives;

internal static class ArchiveContents
{
    /// <returns>The paths inside the archive, or null when it cannot be read.</returns>
    public static IReadOnlyList<string>? List(GameRelease release, DataFile archive) =>
        Untrusted.Try(() => release.ToCategory() == GameCategory.Fallout4
            ? Ba2.ListFiles(archive.FullPath)
            : [.. Archive.CreateReader(release, archive.FullPath).Files.Select(f => f.Path)]);
}
