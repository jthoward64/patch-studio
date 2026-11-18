// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using BCnEncoder.Shared;

namespace PatchStudio.Core.Assets;

/// <summary>A texture's alpha channel: all a ray needs to know whether a cut-out shape is there.</summary>
public abstract class AlphaMap
{
    /// <param name="width">In pixels.</param>
    /// <param name="height">In pixels.</param>
    protected AlphaMap(int width, int height) => (Width, Height) = (width, height);

    public int Width { get; }

    public int Height { get; }

    /// <summary>The most memory it holds, once every pixel has been read.</summary>
    public abstract long Bytes { get; }

    /// <summary>A pixel's alpha, 0 to 255.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public abstract byte At(int x, int y);

    /// <summary>A DDS texture's alpha, at the first mip level no wider or taller than asked.</summary>
    public static AlphaMap Read(Stream dds, int maxSize)
    {
        var file = BCnEncoder.Shared.ImageFiles.DdsFile.Load(dds);
        var format = new BCnEncoder.Decoder.BcDecoder().GetFormat(file);
        return format is CompressionFormat.Bc1 or CompressionFormat.Bc1WithAlpha or CompressionFormat.Bc2 or CompressionFormat.Bc3 or CompressionFormat.Bc4 or CompressionFormat.Bc5 or CompressionFormat.Bc7
            ? new BlockAlpha(DdsLevels.Pick(file, maxSize), format)
            : PixelAlpha.Of(DdsImage.Decode(file, maxSize));
    }
}
