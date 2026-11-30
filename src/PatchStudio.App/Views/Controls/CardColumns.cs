// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace PatchStudio.Views.Controls;

/// <summary>
/// Cards one under another across the whole width, a card marked <see cref="PairsWithNextProperty"/> beside the one after it at half
/// the width each, while each half stays at least <see cref="MinColumnWidth"/> wide; a pair's row is as tall as its taller card.
/// </summary>
internal sealed class CardColumns : Panel
{
    public static readonly AttachedProperty<bool> PairsWithNextProperty = AvaloniaProperty.RegisterAttached<CardColumns, Layoutable, bool>("PairsWithNext");

    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<CardColumns, double>(nameof(Spacing));

    public static readonly StyledProperty<double> MinColumnWidthProperty = AvaloniaProperty.Register<CardColumns, double>(nameof(MinColumnWidth));

    static CardColumns()
    {
        AffectsMeasure<CardColumns>(SpacingProperty, MinColumnWidthProperty);
        AffectsParentMeasure<CardColumns>(PairsWithNextProperty);
    }

    /// <summary>The gap between rows and between a pair.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public double MinColumnWidth
    {
        get => GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    public static bool GetPairsWithNext(Layoutable card) => card.GetValue(PairsWithNextProperty);

    public static void SetPairsWithNext(Layoutable card, bool value) => card.SetValue(PairsWithNextProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = 0.0;
        var rows = Rows(availableSize.Width);
        var height = Math.Max(0, rows.Count - 1) * Spacing;
        foreach (var (first, second) in rows)
        {
            var across = second is null ? availableSize.Width : (availableSize.Width - Spacing) / 2;
            first.Measure(new Size(across, double.PositiveInfinity));
            second?.Measure(new Size(across, double.PositiveInfinity));
            width = Math.Max(width, second is null ? first.DesiredSize.Width : first.DesiredSize.Width + Spacing + second.DesiredSize.Width);
            height += Math.Max(first.DesiredSize.Height, second?.DesiredSize.Height ?? 0);
        }
        return new Size(double.IsInfinity(availableSize.Width) ? width : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var top = 0.0;
        foreach (var (first, second) in Rows(finalSize.Width))
        {
            var tall = Math.Max(first.DesiredSize.Height, second?.DesiredSize.Height ?? 0);
            if (second is null)
            {
                first.Arrange(new Rect(0, top, finalSize.Width, tall));
            }
            else
            {
                var half = (finalSize.Width - Spacing) / 2;
                first.Arrange(new Rect(0, top, half, tall));
                second.Arrange(new Rect(half + Spacing, top, half, tall));
            }
            top += tall + Spacing;
        }
        return finalSize;
    }

    // the shown cards a row each, or two to a row where paired and there is room
    private List<(Control First, Control? Second)> Rows(double width)
    {
        var shown = Children.Where(c => c.IsVisible).ToList();
        var room = !double.IsInfinity(width) && (width - Spacing) / 2 >= MinColumnWidth;
        var rows = new List<(Control, Control?)>();
        for (var i = 0; i < shown.Count; i++)
        {
            rows.Add(room && GetPairsWithNext(shown[i]) && i + 1 < shown.Count ? (shown[i], shown[++i]) : (shown[i], null));
        }
        return rows;
    }
}
