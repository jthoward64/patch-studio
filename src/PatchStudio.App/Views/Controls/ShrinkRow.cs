// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;

namespace PatchStudio.Views.Controls;

/// <summary>Children on one line, each as wide as it asks; short of room, the widest are cut to one width that fits them all.</summary>
internal sealed class ShrinkRow : Panel
{
    /// <summary>The most any of the widths may take for all to fit in the room there is.</summary>
    public static double Widest(IEnumerable<double> widths, double room)
    {
        var ascending = widths.Order().ToArray();
        for (var i = 0; i < ascending.Length; i++)
        {
            var share = room / (ascending.Length - i);
            if (ascending[i] > share)
            {
                return share;
            }
            room -= ascending[i];
        }
        return double.PositiveInfinity;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(availableSize.WithWidth(double.PositiveInfinity));
        }
        var widest = Widest(Children.Select(c => c.DesiredSize.Width), availableSize.Width);
        foreach (var child in Children.Where(c => c.DesiredSize.Width > widest))
        {
            child.Measure(availableSize.WithWidth(widest));
        }
        return new Size(Children.Sum(c => c.DesiredSize.Width), Children.Select(c => c.DesiredSize.Height).DefaultIfEmpty().Max());
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var left = 0.0;
        foreach (var child in Children)
        {
            child.Arrange(new Rect(left, 0, child.DesiredSize.Width, finalSize.Height));
            left += child.DesiredSize.Width;
        }
        return finalSize;
    }
}
