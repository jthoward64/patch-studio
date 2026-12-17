// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

namespace PatchStudio.Manual.Shots;

/// <summary>What is drawn over a picture of the window, and the part of it kept, by the controls they go around.</summary>
internal sealed class Marks
{
    private const double Gap = 3;
    private const double Thickness = 2;
    private const double Radius = 10;
    private const double CropMargin = 10;

    private static readonly IBrush Ink = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x1F)).ToImmutable();

    private readonly List<(Visual Control, int? Number)> _outlined = [];
    private readonly List<Visual> _kept = [];

    /// <summary>Draws a box around each control.</summary>
    public void Outline(params ReadOnlySpan<Visual> controls)
    {
        foreach (var control in controls)
        {
            _outlined.Add((control, null));
        }
    }

    /// <summary>Draws a box around each control, numbered from 1 in the order given.</summary>
    public void Number(params ReadOnlySpan<Visual> controls)
    {
        foreach (var control in controls)
        {
            _outlined.Add((control, _outlined.Count(o => o.Number is not null) + 1));
        }
    }

    /// <summary>Draws a box around each control a step of the page uses, with the step's number.</summary>
    public void Step(int number, params ReadOnlySpan<Visual> controls)
    {
        foreach (var control in controls)
        {
            _outlined.Add((control, number));
        }
    }

    /// <summary>Keeps only the part of the picture holding these controls.</summary>
    public void Crop(params IEnumerable<Visual> controls) => _kept.AddRange(controls);

    /// <returns>The picture as a PNG; the one given when nothing is marked.</returns>
    public byte[] Apply(byte[] png)
    {
        if (_outlined.Count == 0 && _kept.Count == 0)
        {
            return png;
        }
        using var read = new MemoryStream(png);
        using var picture = new Bitmap(read);
        var whole = new Rect(picture.Size);
        var part = _kept.Count == 0 ? whole : PixelRect.FromRect(_kept.Select(Area).Aggregate((a, b) => a.Union(b)).Inflate(CropMargin).Intersect(whole), 1).ToRect(1);
        using var marked = new RenderTargetBitmap(PixelSize.FromSize(part.Size, 1));
        using (var context = marked.CreateDrawingContext())
        using (context.PushTransform(Matrix.CreateTranslation(-part.X, -part.Y)))
        {
            context.DrawImage(picture, whole);
            var boxes = _outlined.Select(o => (Box: Area(o.Control).Inflate(Gap).Intersect(part.Deflate(Thickness / 2)), o.Number)).ToList();
            foreach (var (box, _) in boxes)
            {
                context.DrawRectangle(new Pen(Ink, Thickness), box, 4);
            }
            // over every box, as neighbours' boxes may touch
            foreach (var (box, number) in boxes)
            {
                if (number is { } n)
                {
                    Badge(context, box.TopLeft, n, part);
                }
            }
        }
        using var written = new MemoryStream();
        marked.Save(written, PngBitmapEncoderOptions.Default);
        return written.ToArray();
    }

    private static void Badge(DrawingContext context, Point corner, int number, Rect part)
    {
        var center = new Point(
            Math.Clamp(corner.X, part.Left + Radius, part.Right - Radius),
            Math.Clamp(corner.Y, part.Top + Radius, part.Bottom - Radius));
        context.DrawEllipse(Ink, null, center, Radius, Radius);
        var text = new FormattedText(
            number.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, weight: FontWeight.Bold), 13, Brushes.Black);
        context.DrawText(text, center - new Point(text.Width / 2, text.Height / 2));
    }

    // what shows of a control, in the window
    private static Rect Area(Visual control)
    {
        var area = control.GetTransformedBounds() is { } bounds ? bounds.Bounds.TransformToAABB(bounds.Transform).Intersect(bounds.Clip) : default;
        return area.Width > 0 && area.Height > 0 ? area : throw new InvalidOperationException($"{control.GetType().Name} {control.Name} is marked but does not show");
    }
}
