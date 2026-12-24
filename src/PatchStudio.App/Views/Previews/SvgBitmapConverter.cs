// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Platform;
using PatchStudio.Svg;

namespace PatchStudio.Views.Previews;

/// <summary>A drawn SVG as a bitmap.</summary>
internal sealed class SvgBitmapConverter : IValueConverter
{
    public static readonly SvgBitmapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is SvgPicture svg ? PixelBitmap.Of(svg.Width, svg.Height, svg.Rgba, PixelFormat.Rgba8888, AlphaFormat.Unpremul) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
