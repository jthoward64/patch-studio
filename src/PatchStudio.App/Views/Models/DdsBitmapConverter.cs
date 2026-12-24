// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Platform;
using PatchStudio.Core.Assets;

namespace PatchStudio.Views.Models;

/// <summary>A decoded texture as a bitmap to draw.</summary>
internal sealed class DdsBitmapConverter : IValueConverter
{
    public static readonly DdsBitmapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DdsImage image ? PixelBitmap.Of(image.Width, image.Height, image.Bgra, PixelFormat.Bgra8888, AlphaFormat.Unpremul) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
