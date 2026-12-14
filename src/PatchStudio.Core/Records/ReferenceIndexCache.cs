// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Records;

/// <summary>A <see cref="ReferenceIndex"/> kept in a file between sessions, built again whenever the active plugins, their order, or any one's size or time changes.</summary>
public static class ReferenceIndexCache
{
    // raised whenever what the file holds changes shape
    private const int Format = 1;

    /// <summary>The index from the file when it is current, else built from the plugins and written there.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="path">The cache file; null to build without one.</param>
    public static ReferenceIndex Get(GameData data, string? path)
    {
        if (path is null || LoadOrderStamp.Of(data, Format) is not { } stamp)
        {
            return ReferenceIndex.Build(data);
        }
        if (CacheFile.Read(path, stamp, ReferenceIndex.ReadFrom) is { } cached)
        {
            return cached;
        }
        var built = ReferenceIndex.Build(data);
        if (built.Unreadable.Count == 0)
        {
            CacheFile.Write(path, stamp, built.WriteTo);
        }
        return built;
    }
}
