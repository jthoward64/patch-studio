// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;

namespace PatchStudio.Views.Health;

/// <summary>Virtualized rows of one height that stay where they are when some are added, wherever the list is scrolled.</summary>
internal sealed class SteadyRowsPanel : VirtualizingStackPanel
{
    // measured again while the view touches the panel's end, the base class moves the last row to the view's bottom; this much
    // past the last row, out of the scrolled area, keeps the end out of reach
    private const double Slack = 28;

    public SteadyRowsPanel() => Margin = new Thickness(0, 0, 0, -Slack);

    protected override Size MeasureOverride(Size availableSize)
    {
        var rows = base.MeasureOverride(availableSize);
        return Items.Count == 0 ? rows : rows.WithHeight(rows.Height + Slack);
    }
}
