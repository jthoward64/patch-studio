// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Core.Caching;

namespace PatchStudio.Tools;

/// <summary>The stamps of files before a run, which tell those changed since.</summary>
internal sealed class FileStamps
{
    private readonly ConcurrentDictionary<string, FileStamp?> _stamps = new(StringComparer.Ordinal);

    public FileStamps(IEnumerable<string> files) => Parallel.ForEach(files, file => _stamps[file] = FileStamp.Of(file));

    /// <summary>Each file's stamp by its path on disk, null for one that was not there.</summary>
    public IReadOnlyDictionary<string, FileStamp?> Before => _stamps;

    /// <summary>The files whose stamp is no longer what it was.</summary>
    public IReadOnlyList<string> Changed()
    {
        var changed = new ConcurrentBag<string>();
        Parallel.ForEach(_stamps, stamp =>
        {
            if (FileStamp.Of(stamp.Key) != stamp.Value)
            {
                changed.Add(stamp.Key);
            }
        });
        return [.. changed.Order(StringComparer.Ordinal)];
    }
}
