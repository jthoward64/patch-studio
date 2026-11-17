// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PatchStudio.Core.Assets;

namespace PatchStudio.Views.Models;

/// <summary>A decoded texture as a bitmap to draw.</summary>
internal sealed class DdsBitmapConverter : IValueConverter
{
    public static readonly DdsBitmapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DdsImage image)
        {
            return null;
        }
        var bitmap = new WriteableBitmap(new PixelSize(image.Width, image.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using var buffer = bitmap.Lock();
        var row = image.Width * 4;
        var pixels = MemoryMarshal.TryGetArray(image.Bgra, out var segment) ? segment : new ArraySegment<byte>(image.Bgra.ToArray());
        for (var y = 0; y < image.Height; y++)
        {
            Marshal.Copy(pixels.Array!, pixels.Offset + (y * row), buffer.Address + (y * buffer.RowBytes), row);
        }
        return bitmap;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
