// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Cards across the whole width, those sharing a row beside each other while each keeps its minimum width.</summary>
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

    [Theory]
    [InlineData(1400, 4, 1)]
    [InlineData(700, 2, 2)]
    [InlineData(500, 1, 4)]
    public Task ARowOfFourGoesTwoByTwoThenOneUnderAnother(double width, int across, int lines) => Headless.Run(() =>
    {
        var cards = Row(width, 4);

        cards.Select(c => Slot(c).X).Distinct().Count().ShouldBe(across);
        cards.Select(c => Slot(c).Y).Distinct().Count().ShouldBe(lines);
        cards.ShouldAllBe(c => Math.Abs(Slot(c).Width - ((width - ((across - 1) * 8)) / across)) < 0.01);
        return Task.CompletedTask;
    });

    [Theory]
    [InlineData(1000, 3, 1)]
    [InlineData(700, 1, 3)]
    public Task ARowOfThreeGoesStraightToOneUnderAnother(double width, int across, int lines) => Headless.Run(() =>
    {
        var cards = Row(width, 3);

        cards.Select(c => Slot(c).X).Distinct().Count().ShouldBe(across);
        cards.Select(c => Slot(c).Y).Distinct().Count().ShouldBe(lines);
        return Task.CompletedTask;
    });

    [Fact]
    public Task AHiddenCardLeavesItsRowToTheOthers() => Headless.Run(() =>
    {
        var cards = Row(1000, 3, hide: 1);

        Slot(cards[0]).Width.ShouldBe((1000 - 8) / 2.0);
        Slot(cards[2]).X.ShouldBe(((1000 - 8) / 2.0) + 8);
        return Task.CompletedTask;
    });

    private static List<Border> Row(double width, int count, int hide = -1)
    {
        List<Border> cards = [.. Enumerable.Range(0, count).Select(i => new Border { Height = 40, IsVisible = i != hide })];
        foreach (var card in cards.SkipLast(1))
        {
            CardColumns.SetSharesRowWithNext(card, true);
        }
        var panel = new CardColumns { Spacing = 8, MinColumnWidth = 300 };
        panel.Children.AddRange(cards);
        var window = new Window { Width = width, Height = 400, Content = new ScrollViewer { Content = panel } };
        window.Show();
        window.UpdateLayout();
        return cards;
    }

    private static Rect Slot(Control child) => LayoutInformation.GetPreviousArrangeBounds(child) ?? default;

    private static (Border Top, Border Bottom, Border Other) Laid(double width, bool pairTop, bool pairOther = false)
    {
        var top = new Border { Height = 40 };
        var bottom = new Border { Height = 80 };
        var other = new Border { Height = 30 };
        CardColumns.SetSharesRowWithNext(top, pairTop);
        CardColumns.SetSharesRowWithNext(other, pairOther);
        var panel = new CardColumns { Spacing = 8, MinColumnWidth = 300, Children = { top, bottom, other } };
        var window = new Window { Width = width, Height = 400, Content = new ScrollViewer { Content = panel } };
        window.Show();
        window.UpdateLayout();
        return (top, bottom, other);
    }
}
