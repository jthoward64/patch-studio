// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Records;

/// <summary>A <see cref="LinkIndex"/> kept in a file between sessions, built again whenever the active plugins, their order, or any one's size or time changes.</summary>
public static class LinkIndexCache
{
    // raised whenever what the file holds changes shape
    private const int Format = 1;

    /// <summary>The index mapped from the file when it is current, else built from the plugins, written there and mapped.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="kinds">The record types to read, and whether each is placed references.</param>
    /// <param name="path">The cache file; null to build into a file deleted once mapped.</param>
    public static LinkIndex Get(GameData data, IReadOnlyList<(RecordKind Kind, bool Placed)> kinds, string? path)
    {
        var stamp = LoadOrderStamp.Of(data, Format);
        if (path is not null && stamp is not null && CacheFile.Map(path, stamp) is { } cached)
        {
            return LinkIndex.Open(cached);
        }
        var file = path is not null && stamp is not null ? path : Path.Combine(Path.GetTempPath(), $"patchstudio-links-{Guid.NewGuid():N}.bin");
        var header = stamp ?? file;
        try
        {
            CacheFile.Write(file, header, w => LinkIndex.Write(data, kinds, w));
            return LinkIndex.Open(CacheFile.Map(file, header) ?? throw new IOException($"The link index could not be written to {file}"));
        }
        finally
        {
            if (file != path)
            {
                File.Delete(file);
            }
        }
    }
}
