// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Assets;

/// <summary>Data files read for their assets.</summary>
public static class AssetFiles
{
    private const int Chunk = 1 << 20;

    /// <summary>A data file read whole into memory, in large reads, for parsers that read it a few bytes at a time; null when the data folder lacks it.</summary>
    /// <param name="modlist">The modlist whose data folder holds it.</param>
    /// <param name="path">Relative to the data folder.</param>
    /// <param name="mod">A mod whose own copy is read where it has one, enabled or not; null for the copy the game loads.</param>
    public static MemoryStream? ReadFile(this ModlistContext modlist, string path, string? mod = null)
    {
        ArgumentNullException.ThrowIfNull(modlist);
        using var stream = mod is not null && ModFiles.Of(modlist.Data, path, mod) is { } own ? modlist.Data.OpenRead(own) : modlist.OpenFile(path);
        if (stream is null)
        {
            return null;
        }
        var memory = new MemoryStream(stream.CanSeek ? (int)Math.Min(stream.Length, int.MaxValue) : 0);
        stream.CopyTo(memory, Chunk);
        memory.Position = 0;
        return memory;
    }

    /// <summary>A DDS texture from its first mip level no wider or taller than asked, read into memory, the larger levels not read where the file allows; null when the data folder lacks it.</summary>
    /// <param name="modlist">The modlist whose data folder holds it.</param>
    /// <param name="path">Relative to the data folder.</param>
    /// <param name="maxSize">The largest width or height wanted.</param>
    /// <param name="mod">A mod whose own copy is read where it has one, enabled or not; null for the copy the game loads.</param>
    public static Stream? ReadTexture(this ModlistContext modlist, string path, int maxSize, string? mod = null)
    {
        ArgumentNullException.ThrowIfNull(modlist);
        return ModFiles.Read(modlist.Data, path, mod) is { } file ? modlist.Data.OpenTexture(file, maxSize) : null;
    }
}
