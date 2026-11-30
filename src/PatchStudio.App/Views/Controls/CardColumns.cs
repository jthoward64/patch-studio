// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace PatchStudio.Views.Controls;

/// <summary>
/// Cards one under another across the whole width, a card marked <see cref="SharesRowWithNextProperty"/> in a row with the one after it, up to
/// <see cref="MaxRow"/> to a row at equal widths. A row too narrow for its cards at <see cref="MinColumnWidth"/> each goes one under another, a row of
/// four going two by two first; each line is as tall as its tallest card.
/// </summary>
internal sealed class CardColumns : Panel
{
    public const int MaxRow = 4;

    public static readonly AttachedProperty<bool> SharesRowWithNextProperty = AvaloniaProperty.RegisterAttached<CardColumns, Layoutable, bool>("SharesRowWithNext");

    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<CardColumns, double>(nameof(Spacing));

    public static readonly StyledProperty<double> MinColumnWidthProperty = AvaloniaProperty.Register<CardColumns, double>(nameof(MinColumnWidth));

    static CardColumns()
    {
        AffectsMeasure<CardColumns>(SpacingProperty, MinColumnWidthProperty);
        AffectsParentMeasure<CardColumns>(SharesRowWithNextProperty);
    }

    /// <summary>The gap between lines and between cards in a line.</summary>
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

    public static bool GetSharesRowWithNext(Layoutable card) => card.GetValue(SharesRowWithNextProperty);

    public static void SetSharesRowWithNext(Layoutable card, bool value) => card.SetValue(SharesRowWithNextProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = 0.0;
        var lines = Lines(availableSize.Width);
        var height = Math.Max(0, lines.Count - 1) * Spacing;
        foreach (var line in lines)
        {
            var across = Across(availableSize.Width, line.Count);
            foreach (var card in line)
            {
                card.Measure(new Size(across, double.PositiveInfinity));
            }
            width = Math.Max(width, line.Sum(c => c.DesiredSize.Width) + ((line.Count - 1) * Spacing));
            height += line.Max(c => c.DesiredSize.Height);
        }
        return new Size(double.IsInfinity(availableSize.Width) ? width : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var top = 0.0;
        foreach (var line in Lines(finalSize.Width))
        {
            var (across, tall) = (Across(finalSize.Width, line.Count), line.Max(c => c.DesiredSize.Height));
            for (var i = 0; i < line.Count; i++)
            {
                line[i].Arrange(new Rect(i * (across + Spacing), top, across, tall));
            }
            top += tall + Spacing;
        }
        return finalSize;
    }

    private double Across(double width, int count) => double.IsInfinity(width) ? double.PositiveInfinity : (width - ((count - 1) * Spacing)) / count;

    // the shown cards in rows as marked, each row split into lines as narrow as the width needs
    private List<List<Control>> Lines(double width)
    {
        List<List<Control>> rows = [];
        var joins = false;
        foreach (var card in Children.Where(c => c.IsVisible))
        {
            if (joins && rows[^1].Count < MaxRow)
            {
                rows[^1].Add(card);
            }
            else
            {
                rows.Add([card]);
            }
            joins = GetSharesRowWithNext(card);
        }
        return [.. rows.SelectMany(row => row.Chunk(Columns(width, row.Count)).Select(line => line.ToList()))];
    }

    private int Columns(double width, int count) =>
        !double.IsInfinity(width) && Across(width, count) >= MinColumnWidth ? count
        : count == MaxRow && !double.IsInfinity(width) && Across(width, 2) >= MinColumnWidth ? 2
        : 1;
}
