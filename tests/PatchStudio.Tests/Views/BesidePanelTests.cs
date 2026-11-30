// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>A field with what follows it on its line while the field keeps its minimum width, and under it once it would not.</summary>
public sealed class BesidePanelTests
{
    [Fact]
    public Task WithRoomTheFieldFillsWhatTheTogglesLeaveOnTheLine() => Headless.Run(() =>
    {
        var (field, after) = Laid(600);

        Slot(field).ShouldBe(new Rect(0, 0, 600 - 200 - 8, 28));
        Slot(after).ShouldBe(new Rect(600 - 200, 0, 200, 28));
        return Task.CompletedTask;
    });

    [Fact]
    public Task TooNarrowForTheFieldsMinimumTheTogglesGoUnderItAtFullWidth() => Headless.Run(() =>
    {
        var (field, after) = Laid(300);

        Slot(field).ShouldBe(new Rect(0, 0, 300, 28));
        Slot(after).ShouldBe(new Rect(0, 28 + 8, 300, 28));
        return Task.CompletedTask;
    });

    [Fact]
    public Task WithNothingShownAfterItTheFieldTakesTheWholeLine() => Headless.Run(() =>
    {
        var (field, _) = Laid(600, afterVisible: false);

        Slot(field).ShouldBe(new Rect(0, 0, 600, 28));
        return Task.CompletedTask;
    });

    private static Rect Slot(Control child) => LayoutInformation.GetPreviousArrangeBounds(child) ?? default;

    private static (Border Field, Border After) Laid(double width, bool afterVisible = true)
    {
        var field = new Border { MinWidth = 160, Height = 28 };
        var after = new Border { Width = 200, Height = 28, IsVisible = afterVisible };
        var panel = new BesidePanel { Spacing = 8, Children = { field, after } };
        var window = new Window { Width = width, Height = 200, Content = panel, Padding = default };
        window.Show();
        window.UpdateLayout();
        return (field, after);
    }
}
