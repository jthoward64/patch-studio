// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Archives;

/// <param name="Offset">Where it starts in the archive.</param>
/// <param name="Packed">Its zlib-packed size; 0 when stored as is.</param>
/// <param name="Size">Its size unpacked.</param>
/// <param name="FirstMip">The first mip level it holds.</param>
/// <param name="LastMip">The last mip level it holds.</param>
internal sealed record Ba2Chunk(long Offset, uint Packed, uint Size, int FirstMip, int LastMip);
