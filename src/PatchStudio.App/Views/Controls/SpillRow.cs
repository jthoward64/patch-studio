// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;

namespace PatchStudio.Views.Controls;

/// <summary>
/// Two children on one line, the first as wide as it asks and the second taking the rest, or the second on a line of its own across the whole width
/// once less than <see cref="LeastRest"/> is left.
/// </summary>
internal sealed class SpillRow : Panel
{
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<SpillRow, double>(nameof(Spacing));

    public static readonly StyledProperty<double> LeastRestProperty = AvaloniaProperty.Register<SpillRow, double>(nameof(LeastRest));

    static SpillRow() => AffectsMeasure<SpillRow>(SpacingProperty, LeastRestProperty);

    /// <summary>The gap between the two, across or down.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>The least width the second takes beside the first.</summary>
    public double LeastRest
    {
        get => GetValue(LeastRestProperty);
        set => SetValue(LeastRestProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children is not [var first, var second])
        {
            return default;
        }
        first.Measure(availableSize);
        var spills = Spills(availableSize.Width);
        var across = double.IsInfinity(availableSize.Width) ? double.PositiveInfinity : spills ? availableSize.Width : availableSize.Width - first.DesiredSize.Width - Spacing;
        second.Measure(new Size(across, availableSize.Height));
        return spills
            ? new Size(Math.Max(first.DesiredSize.Width, second.DesiredSize.Width), first.DesiredSize.Height + Spacing + second.DesiredSize.Height)
            : new Size(first.DesiredSize.Width + Spacing + second.DesiredSize.Width, Math.Max(first.DesiredSize.Height, second.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children is not [var first, var second])
        {
            return finalSize;
        }
        if (Spills(finalSize.Width))
        {
            first.Arrange(new Rect(0, 0, first.DesiredSize.Width, first.DesiredSize.Height));
            second.Arrange(new Rect(0, first.DesiredSize.Height + Spacing, finalSize.Width, second.DesiredSize.Height));
        }
        else
        {
            var tall = Math.Max(first.DesiredSize.Height, second.DesiredSize.Height);
            var left = first.DesiredSize.Width + Spacing;
            first.Arrange(new Rect(0, 0, first.DesiredSize.Width, tall));
            second.Arrange(new Rect(left, 0, Math.Max(0, finalSize.Width - left), tall));
        }
        return finalSize;
    }

    private bool Spills(double width) => Children is [var first, _] && !double.IsInfinity(width) && width - first.DesiredSize.Width - Spacing < LeastRest;
}
