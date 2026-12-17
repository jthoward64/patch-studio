// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Records;

/// <summary>A <see cref="LinkIndex"/> kept in a file between sessions, built again whenever the active plugins, their order, or any one's size or time changes.</summary>
public static class LinkIndexCache
{
    // raised whenever what the file holds changes shape
    private const int Format = 2;

    /// <summary>The index mapped from the file when it is current, else built from the plugins, written there and mapped.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="kinds">The record types to read.</param>
    /// <param name="path">The cache file; null to build into a temporary one.</param>
    public static LinkIndex Get(GameData data, IReadOnlyList<RecordKind> kinds, string? path)
    {
        var stamp = LoadOrderStamp.Of(data, Format);
        var kept = stamp is null ? null : path;
        if (kept is not null && CacheFile.Map(kept, stamp!) is { } cached)
        {
            return LinkIndex.Open(cached);
        }
        var built = kept is null ? Path.Combine(Path.GetTempPath(), $"patchstudio-links-{Guid.NewGuid():N}.bin") : $"{kept}.{Guid.NewGuid():N}.bin";
        var header = stamp ?? built;
        CacheFile.Write(built, header, w => LinkIndex.Write(data, kinds, w));
        // Windows refuses to replace a file an earlier index still maps
        var replaced = kept is not null && Untrusted.Holds((from, to) =>
        {
            File.Move(from, to, overwrite: true);
            return true;
        }, built, kept);
        return LinkIndex.Open(CacheFile.Map(replaced ? kept! : built, header, temporary: !replaced)
            ?? throw new IOException($"The link index could not be written to {built}"));
    }
}
