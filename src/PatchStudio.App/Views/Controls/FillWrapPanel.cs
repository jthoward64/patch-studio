// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;

namespace PatchStudio.Views.Controls;

/// <summary>Children flowing in lines as a wrap panel lays them, each line's spare width shared among its children so every line fills the width.</summary>
internal sealed class FillWrapPanel : Panel
{
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<FillWrapPanel, double>(nameof(Spacing));

    static FillWrapPanel() => AffectsMeasure<FillWrapPanel>(SpacingProperty);

    /// <summary>The gap between children in a line and between lines.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(Size.Infinity);
        }
        var lines = Lines(availableSize.Width);
        var widest = lines.Select(LineWidth).DefaultIfEmpty(0).Max();
        var height = lines.Sum(l => l.Max(c => c.DesiredSize.Height)) + (Math.Max(0, lines.Count - 1) * Spacing);
        return new Size(double.IsInfinity(availableSize.Width) ? widest : Math.Min(availableSize.Width, widest), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var top = 0.0;
        foreach (var line in Lines(finalSize.Width))
        {
            var (spare, tall, left) = (Math.Max(0, finalSize.Width - LineWidth(line)) / line.Count, line.Max(c => c.DesiredSize.Height), 0.0);
            foreach (var child in line)
            {
                var wide = child.DesiredSize.Width + spare;
                child.Arrange(new Rect(left, top, wide, tall));
                left += wide + Spacing;
            }
            top += tall + Spacing;
        }
        return finalSize;
    }

    private double LineWidth(List<Control> line) => line.Sum(c => c.DesiredSize.Width) + ((line.Count - 1) * Spacing);

    // the shown children, a new line wherever the next would overflow
    private List<List<Control>> Lines(double width)
    {
        List<List<Control>> lines = [];
        foreach (var child in Children.Where(c => c.IsVisible))
        {
            if (lines.Count == 0 || LineWidth([.. lines[^1], child]) > width)
            {
                lines.Add([child]);
            }
            else
            {
                lines[^1].Add(child);
            }
        }
        return lines;
    }
}
