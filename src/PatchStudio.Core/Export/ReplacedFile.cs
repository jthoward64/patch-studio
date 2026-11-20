// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;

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
    public static void Write(Stream source, string target) => Write(target, source.CopyTo);

    /// <param name="target">The file; its folder must exist.</param>
    /// <param name="write">Writes what the file holds.</param>
    public static void Write(string target, Action<Stream> write)
    {
        var temporary = ExportedMods.Partial(target);
        try
        {
            using (var written = File.Create(temporary))
            {
                write(written);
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
