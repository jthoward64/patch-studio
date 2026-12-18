// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using PatchStudio.Views.Controls;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class SegmentedSwitchTests
{
    [Fact]
    public Task TheChosenValuePressesItsSegmentAndAClickChoosesAnotherButNeverNone() => Headless.Run(() =>
    {
        var choice = new Choice();
        var (window, view, off, on) = Shown(choice);
        var chosen = 0;
        view.Chosen += (_, _) => chosen++;

        (off.IsChecked, on.IsChecked).ShouldBe((true, false));
        choice.On = true;
        (off.IsChecked, on.IsChecked).ShouldBe((false, true));
        Click(window, off);
        (choice.On, off.IsChecked, on.IsChecked, chosen).ShouldBe((false, true, false, 1));
        Click(window, off);
        (choice.On, off.IsChecked, on.IsChecked, chosen).ShouldBe((false, true, false, 2));
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task ADisabledSegmentIsNotChosenByAClick() => Headless.Run(() =>
    {
        var choice = new Choice();
        var (window, _, off, on) = Shown(choice);
        on.IsEnabled = false;

        Click(window, on);

        (choice.On, off.IsChecked, on.IsChecked).ShouldBe((false, true, false));
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheSegmentsAreAsWideAsEachOtherAndOnlyTheStripsOuterEndsAreRounded() => Headless.Run(() =>
    {
        var (window, _, off, on) = Shown(new Choice());

        (off.CornerRadius, on.CornerRadius).ShouldBe((new CornerRadius(3, 0, 0, 3), new CornerRadius(0, 3, 3, 0)));
        Cell(on).ShouldBe(Cell(off), $"segments in a {off.GetVisualParent()?.GetType().Name}");
        window.Close();
        return Task.CompletedTask;
    });

    private static (Window Window, SegmentedSwitch View, Segment Off, Segment On) Shown(Choice choice)
    {
        var (off, on) = (new Segment { Content = "Switched off", Value = false }, new Segment { Content = "On", Value = true });
        var view = new SegmentedSwitch { [!SegmentedSwitch.SelectedValueProperty] = new ReflectionBinding(nameof(Choice.On)) { Mode = BindingMode.TwoWay } };
        view.Items.Add(off);
        view.Items.Add(on);
        var window = new Window { Width = 300, Height = 100, Content = view, DataContext = choice };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        return (window, view, off, on);
    }

    // the width a segment takes in its strip, where each but the last overlaps the next by its border
    private static double Cell(Control segment) => segment.Bounds.Width + segment.Margin.Left + segment.Margin.Right;

    private static void Click(Window window, Control control)
    {
        var centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    private sealed class Choice : ReactiveObject
    {
        public bool On
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        }
    }
}
