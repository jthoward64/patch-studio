// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using PatchStudio.Core.Assets.Swf;

namespace PatchStudio.Views.Previews;

/// <summary>A SWF frame's paths as a vector image, sized to what they cover.</summary>
internal sealed class SwfDrawingConverter : IValueConverter
{
    public static readonly SwfDrawingConverter Instance = new();

    // Flash's gradient square
    private const double GradientEdge = 16384;

    private static readonly RelativePoint Origin = new(0, 0, RelativeUnit.Absolute);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not IReadOnlyList<SwfPath> { Count: > 0 } paths)
        {
            return null;
        }
        var group = new DrawingGroup();
        foreach (var path in paths)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.SetFillRule(path.NonZero ? FillRule.NonZero : FillRule.EvenOdd);
                var filled = path.StrokeWidth is null;
                foreach (var contour in path.Contours)
                {
                    context.BeginFigure(Point(contour.Start), filled);
                    foreach (var segment in contour.Segments)
                    {
                        if (segment.Control is { } control)
                        {
                            context.QuadraticBezierTo(Point(control), Point(segment.To));
                        }
                        else
                        {
                            context.LineTo(Point(segment.To));
                        }
                    }
                    context.EndFigure(filled);
                }
            }
            var brush = Brush(path.Paint);
            group.Children.Add(path.StrokeWidth is { } width
                ? new GeometryDrawing { Geometry = geometry, Pen = new Pen(brush, width) }
                : new GeometryDrawing { Geometry = geometry, Brush = brush });
        }
        return new DrawingImage(group);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();

    private static IBrush Brush(SwfPaint paint) => paint switch
    {
        SolidPaint solid => new ImmutableSolidColorBrush(Color(solid.Color)),
        GradientPaint { Radial: false } linear => new LinearGradientBrush
        {
            StartPoint = new RelativePoint(-GradientEdge, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(GradientEdge, 0, RelativeUnit.Absolute),
            GradientStops = Stops(linear),
            Transform = new MatrixTransform(Matrix(linear.Transform)),
            TransformOrigin = Origin,
        },
        GradientPaint radial => new RadialGradientBrush
        {
            Center = Origin,
            GradientOrigin = Origin,
            RadiusX = new RelativeScalar(GradientEdge, RelativeUnit.Absolute),
            RadiusY = new RelativeScalar(GradientEdge, RelativeUnit.Absolute),
            GradientStops = Stops(radial),
            Transform = new MatrixTransform(Matrix(radial.Transform)),
            TransformOrigin = Origin,
        },
        BitmapPaint bitmap => Image(bitmap),
    };

    [SuppressMessage("Reliability", "CA2000", Justification = "The brush holds the bitmap for as long as the image is drawn")]
    private static ImageBrush Image(BitmapPaint paint)
    {
        var bitmap = SwfBitmaps.Of(paint.Bitmap, paint.Tint);
        return new ImageBrush(bitmap)
        {
            Stretch = Stretch.Fill,
            DestinationRect = new RelativeRect(0, 0, bitmap.Size.Width, bitmap.Size.Height, RelativeUnit.Absolute),
            TileMode = paint.Repeat ? TileMode.Tile : TileMode.None,
            Transform = new MatrixTransform(Matrix(paint.Transform)),
            TransformOrigin = Origin,
        };
    }

    private static GradientStops Stops(GradientPaint paint) => [.. paint.Stops.Select(s => new GradientStop(Color(s.Color), s.Offset))];

    private static Color Color(SwfColor color) => Avalonia.Media.Color.FromArgb(color.A, color.R, color.G, color.B);

    private static Point Point(Vector2 point) => new(point.X, point.Y);

    private static Matrix Matrix(Matrix3x2 m) => new(m.M11, m.M12, m.M21, m.M22, m.M31, m.M32);
}
