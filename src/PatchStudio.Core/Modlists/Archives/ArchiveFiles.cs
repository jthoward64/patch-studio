// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Archives;
using PatchStudio.Contract;

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>The data folder's archives, loaded and not.</summary>
public static class ArchiveFiles
{
    /// <summary>The archives the game loads, and those in the data folder it does not; one it loads but cannot read counts as loaded.</summary>
    /// <param name="data">The modlist's data.</param>
    public static ArchiveListing Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var extension = Archive.GetExtension(data.Source.Release);
        var loaded = data.Archives.Archives.Concat(data.Archives.Unreadable).Select(a => a.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new(
            [.. data.Archives.Archives.Select(a => new LoadedArchive(a.Path, GameArchives.HoldsTextures(data.Source.Release, a.FullPath)))],
            [.. data.Loose.Files.Select(f => f.Path)
                .Where(p => !p.Contains('/', StringComparison.Ordinal) && p.EndsWith(extension, StringComparison.OrdinalIgnoreCase) && !loaded.Contains(p))
                .Order(StringComparer.OrdinalIgnoreCase)]);
    }
}
