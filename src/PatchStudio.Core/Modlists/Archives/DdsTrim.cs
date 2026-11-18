// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>A DDS texture cut down to its mip levels from the first no wider or taller than asked, the larger ones not read.</summary>
internal static class DdsTrim
{
    private const int Chunk = 1 << 20;

    /// <summary>The texture from that level on, read into memory; the whole file when its layout is not one <see cref="DdsLayout"/> reads.</summary>
    /// <param name="dds">The texture, at its start.</param>
    /// <param name="maxSize">The largest width or height wanted.</param>
    public static MemoryStream From(Stream dds, int maxSize)
    {
        if (!dds.CanSeek)
        {
            using var whole = Whole(dds);
            return From(whole, maxSize);
        }
        var start = dds.Position;
        var header = new byte[DdsLayout.Dx10HeaderLength];
        var read = dds.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        var layout = DdsLayout.Of(header.AsSpan(0, read));
        var level = layout is null ? 0 : DdsLayout.Level(layout.Width, layout.Height, layout.Mips, maxSize);
        if (layout is null || level == 0)
        {
            dds.Position = start;
            return Whole(dds);
        }
        var output = new MemoryStream();
        output.Write(layout.HeaderFrom(header.AsSpan(0, read), level));
        dds.Position = start + layout.HeaderLength + layout.Offset(level);
        dds.CopyTo(output, Chunk);
        output.Position = 0;
        return output;
    }

    private static MemoryStream Whole(Stream dds)
    {
        var memory = new MemoryStream(dds.CanSeek ? (int)Math.Min(dds.Length - dds.Position, int.MaxValue) : 0);
        dds.CopyTo(memory, Chunk);
        memory.Position = 0;
        return memory;
    }
}
