// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Children wrap as in a wrap panel, each line stretched to the full width.</summary>
public sealed class FillWrapPanelTests
{
    [Fact]
    public Task WithRoomForAllOneLineSharesItsSpareWidth() => Headless.Run(() =>
    {
        var children = Laid(400, 100, 60, 40);

        children.Select(c => Slot(c).Y).Distinct().ShouldHaveSingleItem();
        children.Sum(c => Slot(c).Width).ShouldBe(400 - (2 * 4), 0.01);
        Slot(children[0]).Width.ShouldBe(100 + ((400 - 8 - 200) / 3.0), 0.01);
        Slot(children[2]).Right.ShouldBe(400, 0.01);
        return Task.CompletedTask;
    });

    [Fact]
    public Task NarrowerTheyWrapAndEachLineStillFillsTheWidth() => Headless.Run(() =>
    {
        var children = Laid(170, 100, 60, 40);

        Slot(children[0]).Y.ShouldBe(Slot(children[1]).Y);
        Slot(children[2]).Y.ShouldBeGreaterThan(Slot(children[0]).Y);
        Slot(children[1]).Right.ShouldBe(170, 0.01);
        Slot(children[2]).Width.ShouldBe(170, 0.01);
        return Task.CompletedTask;
    });

    private static Rect Slot(Control child) => LayoutInformation.GetPreviousArrangeBounds(child) ?? default;

    private static List<Border> Laid(double width, params double[] widths)
    {
        List<Border> children = [.. widths.Select(w => new Border { Width = double.NaN, MinWidth = w, Height = 20 })];
        var panel = new FillWrapPanel { Spacing = 4 };
        panel.Children.AddRange(children);
        var window = new Window { Width = width, Height = 400, Content = new ScrollViewer { Content = panel } };
        window.Show();
        window.UpdateLayout();
        return children;
    }
}
