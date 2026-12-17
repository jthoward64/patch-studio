// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Synthesis;

/// <summary>The size and last write time of files, which tell those changed since.</summary>
internal sealed class FileStamps
{
    private readonly ConcurrentDictionary<string, (long Size, DateTime Written)> _stamps = new(StringComparer.Ordinal);

    public FileStamps(IEnumerable<string> files) => Parallel.ForEach(files, file => _stamps[file] = Stamp(file));

    /// <summary>The files whose size or last write time is no longer what it was.</summary>
    public IReadOnlyList<string> Changed()
    {
        var changed = new ConcurrentBag<string>();
        Parallel.ForEach(_stamps, stamp =>
        {
            if (Stamp(stamp.Key) != stamp.Value)
            {
                changed.Add(stamp.Key);
            }
        });
        return [.. changed.Order(StringComparer.Ordinal)];
    }

    // a file gone reads as no size at no time
    private static (long, DateTime) Stamp(string path)
    {
        var info = new FileInfo(path);
        return info.Exists ? (info.Length, info.LastWriteTimeUtc) : (-1, DateTime.MinValue);
    }
}
