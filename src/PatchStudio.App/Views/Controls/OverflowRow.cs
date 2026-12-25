// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace PatchStudio.Views.Controls;

/// <summary>Children on one line, each as wide as it asks, as many as fit; the first always shows, cut to the room there is.</summary>
internal sealed class OverflowRow : Panel
{
    public static readonly StyledProperty<IReadOnlyList<object?>> HiddenProperty = AvaloniaProperty.Register<OverflowRow, IReadOnlyList<object?>>(nameof(Hidden), []);

    private int _fitting;

    public OverflowRow() => ClipToBounds = true;

    /// <summary>What those that do not fit show, in order.</summary>
    public IReadOnlyList<object?> Hidden
    {
        get => GetValue(HiddenProperty);
        private set => SetValue(HiddenProperty, value);
    }

    /// <returns>How many of the widths, from the first, fit in the room there is; at least one.</returns>
    public static int Fitting(IReadOnlyList<double> widths, double room)
    {
        var fitting = 0;
        foreach (var width in widths)
        {
            room -= width;
            if (room < 0 && fitting > 0)
            {
                break;
            }
            fitting++;
        }
        return fitting;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(availableSize.WithWidth(double.PositiveInfinity));
        }
        _fitting = Fitting([.. Children.Select(c => c.DesiredSize.Width)], availableSize.Width);
        if (Children is [var first, ..] && first.DesiredSize.Width > availableSize.Width)
        {
            first.Measure(availableSize);
        }
        return new Size(Children.Take(_fitting).Sum(c => c.DesiredSize.Width), Children.Select(c => c.DesiredSize.Height).DefaultIfEmpty().Max());
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var left = 0.0;
        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            var fits = i < _fitting;
            // out of sight past the end, where Tab does not reach it either
            child.Arrange(new Rect(fits ? left : finalSize.Width, 0, child.DesiredSize.Width, finalSize.Height));
            child.SetValue(KeyboardNavigation.TabNavigationProperty, fits ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
            left += child.DesiredSize.Width;
        }
        List<object?> hidden = [.. Children.Skip(_fitting).Select(c => c.DataContext)];
        if (!Hidden.SequenceEqual(hidden))
        {
            Hidden = hidden;
        }
        return finalSize;
    }
}
