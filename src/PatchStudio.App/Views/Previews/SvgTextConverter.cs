// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Svg.Skia;

namespace PatchStudio.Views.Previews;

/// <summary>An SVG's text as an image.</summary>
internal sealed class SvgTextConverter : IValueConverter
{
    public static readonly SvgTextConverter Instance = new();

    [SuppressMessage("Reliability", "CA2000", Justification = "The image holds its source for as long as it is drawn")]
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string svg ? new SvgImage { Source = SvgSource.LoadFromSvg(svg) } : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
