// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Caching;

/// <summary>A file's size and last write, which change whenever it is replaced or written.</summary>
/// <param name="Length">Its size in bytes.</param>
/// <param name="Ticks">Its last write, in UTC ticks.</param>
public readonly record struct FileStamp(long Length, long Ticks)
{
    /// <param name="path">The file; a link stands for the file it points at.</param>
    /// <returns>Null when the file is absent.</returns>
    public static FileStamp? Of(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists)
        {
            return null;
        }
        try
        {
            var target = info.ResolveLinkTarget(returnFinalTarget: true) as FileInfo ?? info;
            return target.Exists ? new FileStamp(target.Length, target.LastWriteTimeUtc.Ticks) : null;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            // gone since
            return null;
        }
    }
}
