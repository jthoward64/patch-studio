// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>A file written under a temporary name beside its target, then renamed over it, so the target never holds part of it.</summary>
internal static class ReplacedFile
{
    /// <param name="source">A file holding what the target is to hold.</param>
    /// <param name="target">The file; its folder must exist.</param>
    public static void Write(string source, string target)
    {
        using var read = File.OpenRead(source);
        Write(read, target);
    }

    /// <param name="source">What the file holds.</param>
    /// <param name="target">The file; its folder must exist.</param>
    public static void Write(Stream source, string target)
    {
        var temporary = Path.Combine(Path.GetDirectoryName(target)!, $".{Path.GetFileName(target)}.{Guid.NewGuid():N}.partial");
        try
        {
            using (var written = File.Create(temporary))
            {
                source.CopyTo(written);
            }
            File.Move(temporary, target, overwrite: true);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }
}
