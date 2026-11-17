// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.GameSetup.Archives;

internal static class ArchiveContents
{
    /// <returns>The paths inside the archive, or null when it cannot be read.</returns>
    public static IReadOnlyList<string>? List(GameRelease release, DataFile archive) =>
        Untrusted.Try(() => GameArchives.Open(release, archive.FullPath).Files);
}
