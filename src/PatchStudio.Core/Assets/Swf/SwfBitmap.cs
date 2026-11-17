// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A bitmap a fill draws.</summary>
public closed record SwfBitmap;

/// <param name="Width">In pixels.</param>
/// <param name="Height">In pixels.</param>
/// <param name="Bgra">Four bytes a pixel, blue first, premultiplied, rows top to bottom.</param>
public sealed record SwfPixels(int Width, int Height, ReadOnlyMemory<byte> Bgra) : SwfBitmap;

/// <param name="Data">A JPEG, PNG or GIF still to decode.</param>
/// <param name="Alpha">A JPEG's alpha, one byte a pixel, when it has one.</param>
public sealed record SwfEncodedImage(ReadOnlyMemory<byte> Data, ReadOnlyMemory<byte>? Alpha) : SwfBitmap;
