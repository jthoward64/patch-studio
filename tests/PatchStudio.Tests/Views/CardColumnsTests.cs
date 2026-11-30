// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Cards across the whole width, a paired one beside the next while each half keeps its minimum width.</summary>
public sealed class CardColumnsTests
{
    [Fact]
    public Task WithRoomAPairSharesARowAsTallAsItsTallerCardAndTheRestSpan() => Headless.Run(() =>
    {
        var (top, bottom, other) = Laid(700, pairTop: true);

        Slot(top).ShouldBe(new Rect(0, 0, (700 - 8) / 2.0, 80));
        Slot(bottom).ShouldBe(new Rect(((700 - 8) / 2.0) + 8, 0, (700 - 8) / 2.0, 80));
        Slot(other).ShouldBe(new Rect(0, 80 + 8, 700, 30));
        return Task.CompletedTask;
    });

    [Fact]
    public Task TooNarrowForTwoMinimumColumnsAPairGoesOneUnderTheOther() => Headless.Run(() =>
    {
        var (top, bottom, _) = Laid(500, pairTop: true);

        Slot(top).ShouldBe(new Rect(0, 0, 500, 40));
        Slot(bottom).ShouldBe(new Rect(0, 40 + 8, 500, 80));
        return Task.CompletedTask;
    });

    [Fact]
    public Task UnpairedCardsAndAPairedLastCardSpanTheWidth() => Headless.Run(() =>
    {
        var (top, bottom, other) = Laid(700, pairTop: false, pairOther: true);

        Slot(top).Width.ShouldBe(700);
        Slot(bottom).Width.ShouldBe(700);
        Slot(other).ShouldBe(new Rect(0, 40 + 8 + 80 + 8, 700, 30));
        return Task.CompletedTask;
    });

    private static Rect Slot(Control child) => LayoutInformation.GetPreviousArrangeBounds(child) ?? default;

    private static (Border Top, Border Bottom, Border Other) Laid(double width, bool pairTop, bool pairOther = false)
    {
        var top = new Border { Height = 40 };
        var bottom = new Border { Height = 80 };
        var other = new Border { Height = 30 };
        CardColumns.SetPairsWithNext(top, pairTop);
        CardColumns.SetPairsWithNext(other, pairOther);
        var panel = new CardColumns { Spacing = 8, MinColumnWidth = 300, Children = { top, bottom, other } };
        var window = new Window { Width = width, Height = 400, Content = new ScrollViewer { Content = panel } };
        window.Show();
        window.UpdateLayout();
        return (top, bottom, other);
    }
}
