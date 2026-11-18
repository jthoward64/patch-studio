// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using BCnEncoder.Decoder;
using BCnEncoder.Shared;
using BCnEncoder.Shared.ImageFiles;

namespace PatchStudio.Core.Assets;

/// <summary>Alpha kept block-compressed, each 4 by 4 block decoded the first time a pixel of it is read.</summary>
public sealed class BlockAlpha : AlphaMap
{
    private readonly byte[] _data;
    private readonly CompressionFormat _format;
    private readonly int _blockSize;
    private readonly int _blocksWide;

    // each block's sixteen alphas, row by row, null until read; a block two threads read at once is decoded twice, the same
    private readonly byte[]?[] _blocks;

    /// <param name="level">The mip level.</param>
    /// <param name="format">Its block compression.</param>
    public BlockAlpha(DdsMipMap level, CompressionFormat format)
        : base((int)level.Width, (int)level.Height)
    {
        _data = level.Data;
        _format = format;
        _blockSize = new BcDecoder().GetBlockSize(format);
        _blocksWide = (Width + 3) / 4;
        _blocks = new byte[]?[_blocksWide * ((Height + 3) / 4)];
    }

    // a reference per block, and each block decoded as a sixteen byte array
    public override long Bytes => _data.Length + ((long)_blocks.Length * (IntPtr.Size + 40));

    public override byte At(int x, int y)
    {
        var index = (y / 4 * _blocksWide) + (x / 4);
        var block = Volatile.Read(ref _blocks[index]) ?? Decode(index);
        return block[(y % 4 * 4) + (x % 4)];
    }

    private byte[] Decode(int index)
    {
        var pixels = new BcDecoder().DecodeBlock(_data.AsSpan(index * _blockSize, _blockSize), _format);
        var alpha = new byte[16];
        for (var y = 0; y < 4; y++)
        {
            for (var x = 0; x < 4; x++)
            {
                alpha[(y * 4) + x] = pixels.Span[y, x].a;
            }
        }
        Volatile.Write(ref _blocks[index], alpha);
        return alpha;
    }
}
