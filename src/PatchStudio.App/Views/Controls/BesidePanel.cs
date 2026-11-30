// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;

namespace PatchStudio.Views.Controls;

/// <summary>
/// A field filling its line with what follows it beside it, or under it at full width once the field would be narrower than its
/// <see cref="Avalonia.Layout.Layoutable.MinWidth"/>. Lays out its first two children only.
/// </summary>
internal sealed class BesidePanel : Panel
{
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<BesidePanel, double>(nameof(Spacing));

    static BesidePanel() => AffectsMeasure<BesidePanel>(SpacingProperty);

    /// <summary>The gap between the two, across or down.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    private bool _under;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children is not [var field, var after, ..] || !after.IsVisible)
        {
            return Children is [var only, ..] ? Measured(only, availableSize) : default;
        }
        after.Measure(new Size(double.PositiveInfinity, availableSize.Height));
        var beside = after.DesiredSize.Width + Spacing;
        _under = availableSize.Width - beside < field.MinWidth;
        if (_under)
        {
            field.Measure(availableSize);
            after.Measure(availableSize.WithHeight(double.PositiveInfinity));
            return new Size(Math.Max(field.DesiredSize.Width, after.DesiredSize.Width), field.DesiredSize.Height + Spacing + after.DesiredSize.Height);
        }
        field.Measure(availableSize.WithWidth(Math.Max(0, availableSize.Width - beside)));
        return new Size(field.DesiredSize.Width + beside, Math.Max(field.DesiredSize.Height, after.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children is not [var field, var after, ..] || !after.IsVisible)
        {
            if (Children is [var only, ..])
            {
                only.Arrange(new Rect(0, 0, finalSize.Width, only.DesiredSize.Height));
            }
            return finalSize;
        }
        if (_under)
        {
            field.Arrange(new Rect(0, 0, finalSize.Width, field.DesiredSize.Height));
            after.Arrange(new Rect(0, field.DesiredSize.Height + Spacing, finalSize.Width, after.DesiredSize.Height));
            return finalSize;
        }
        var line = Math.Max(field.DesiredSize.Height, after.DesiredSize.Height);
        var afterWidth = after.DesiredSize.Width;
        var fieldWidth = Math.Max(0, finalSize.Width - afterWidth - Spacing);
        field.Arrange(new Rect(0, (line - field.DesiredSize.Height) / 2, fieldWidth, field.DesiredSize.Height));
        after.Arrange(new Rect(fieldWidth + Spacing, (line - after.DesiredSize.Height) / 2, afterWidth, after.DesiredSize.Height));
        return finalSize;
    }

    private static Size Measured(Control child, Size available)
    {
        child.Measure(available);
        return child.DesiredSize;
    }
}
