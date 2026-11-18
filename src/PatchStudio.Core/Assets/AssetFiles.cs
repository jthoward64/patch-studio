// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Assets;

/// <summary>Data files read for their assets.</summary>
public static class AssetFiles
{
    private const int Chunk = 1 << 20;

    /// <summary>A data file read whole into memory, in large reads, for parsers that read it a few bytes at a time; null when the data folder lacks it.</summary>
    /// <param name="modlist">The modlist whose data folder holds it.</param>
    /// <param name="path">Relative to the data folder.</param>
    public static MemoryStream? ReadFile(this ModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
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
    public static Stream? ReadTexture(this ModlistContext modlist, string path, int maxSize) =>
        modlist.Data.TryGet(path, out var file) ? modlist.Data.OpenTexture(file, maxSize) : null;
}
