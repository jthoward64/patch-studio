// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;

namespace PatchStudio.Core.Documents;

internal static class ZipEntries
{
    private static readonly DateTime Earliest = new(1980, 1, 1, 0, 0, 0, DateTimeKind.Local);

    /// <summary>Streams the content into a new entry.</summary>
    /// <param name="zip">The archive.</param>
    /// <param name="path">The entry's path, with forward slashes.</param>
    /// <param name="content">What it holds.</param>
    /// <param name="written">When it was written, in UTC; now when null.</param>
    public static void Add(this ZipArchive zip, string path, Stream content, DateTime? written = null)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Fastest);
        if (written?.ToLocalTime() is { } time)
        {
            entry.LastWriteTime = time < Earliest ? Earliest : time;
        }
        using var into = entry.Open();
        content.CopyTo(into);
    }
}
