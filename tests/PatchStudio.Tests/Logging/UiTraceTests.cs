// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Logging;

[Collection(GlobalLog.Name)]
public sealed class UiTraceTests
{
    [Fact]
    public Task WhatIsDoneInAWindowIsLoggedWithTheControlItsCommandAndItsView() => Headless.Run(async () =>
    {
        using var log = LogCapture.Start();
        var commands = new Commands();
        var go = new Button { Content = "Go", Command = commands.Go };
        var wrap = new ToggleButton { Content = "Wrap" };
        var icon = new Button { Content = new Avalonia.Controls.Shapes.Rectangle { Width = 10, Height = 10 } };
        ToolTip.SetTip(icon, "Expand");
        var menu = new Menu { ItemsSource = new[] { new MenuItem { Header = "File" } } };
        var list = new ListBox { ItemsSource = new object[] { new Row("Iron Sword", "000ABC:Skyrim.esm"), new Row("Steel", null), new Unnamed() } };
        var window = new Window
        {
            Title = "Test",
            Width = 400,
            Height = 400,
            Content = new TestView { DataContext = commands, Content = new StackPanel { Children = { menu, go, wrap, icon, list } } },
        };
        window.Show();
        await Ui.Until(() => go.IsVisible && go.Bounds.Width > 0, "the buttons laid out").ConfigureAwait(true);

        Click(window, go);
        Click(window, wrap);
        Click(window, icon);
        menu.SelectedIndex = 0;
        list.SelectedIndex = 0;
        list.SelectedIndex = 2;
        list.SelectedItem = null;
        go.Focus();
        window.KeyPress(Key.S, RawInputModifiers.Control, PhysicalKey.S, "s");
        window.KeyPress(Key.A, RawInputModifiers.None, PhysicalKey.A, "a");
        window.Close();

        commands.Ran.ShouldBe(1);
        var lines = log.Text.Split(Environment.NewLine).Where(l => l.Contains(" Ui: ", StringComparison.Ordinal)).Select(l => l[13..]).ToList();
        lines.ShouldBe([
            "info Ui: Opened Window 'Test'",
            "info Ui: Clicked Button 'Go' (Commands.Go) in TestView",
            "info Ui: Turned ToggleButton 'Wrap' on in TestView",
            "info Ui: Clicked Button 'Expand' in TestView",
            "dbug Ui: Selected 'Iron Sword' [000ABC:Skyrim.esm] in ListBox in TestView",
            "dbug Ui: Selected Unnamed in ListBox in TestView",
            "dbug Ui: Cleared the selection of ListBox in TestView",
            "dbug Ui: Pressed Ctrl+S on Button 'Go' (Commands.Go) in TestView",
            "info Ui: Closed Window 'Test'",
        ]);
    });

    private static void Click(Window window, Control control)
    {
        var centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
    }

    private sealed class TestView : UserControl;

    private sealed class Commands
    {
        public Commands() => Go = ReactiveCommand.Create(() => { Ran++; });

        public int Ran { get; private set; }

        public ReactiveCommand<Unit, Unit> Go { get; }
    }

    private sealed record Row(string Name, string? FormKey);

    private sealed class Unnamed;
}
