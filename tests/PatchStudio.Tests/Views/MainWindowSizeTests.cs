// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using PatchStudio.Core.Patchers;
using PatchStudio.Settings;
using PatchStudio.ViewModels;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class MainWindowSizeTests
{
    [Fact]
    public Task TheWindowOpensAtTheSizeLastLeftAndUnmaximizesToItAfterClosingMaximized() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var data = new UserData(tree.Path("modlists.xml"), tree.Path("settings.xml"), tree.Path("gui.xml"), () => []);
        var gui = GuiSettings.Load(data.Gui);
        gui.MainWindow = new WindowSize(900, 600, Maximized: false);
        gui.Save();

        var window = Open(tree, data);
        (window.Width, window.Height).ShouldBe((900, 600));
        window.Show();
        await Ui.Until(() => window.ClientSize.Width == 900, "the window shown at its size").ConfigureAwait(true);
        (window.Width, window.Height) = (1000, 700);
        await Ui.Until(() => window.ClientSize.Width == 1000, "the window resized").ConfigureAwait(true);
        window.Close();
        GuiSettings.Load(data.Gui).MainWindow.ShouldBe(new WindowSize(1000, 700, Maximized: false));

        var maximized = Open(tree, data);
        (maximized.Width, maximized.Height).ShouldBe((1000, 700));
        maximized.Show();
        maximized.WindowState = WindowState.Maximized;
        await Ui.Until(() => maximized.WindowState == WindowState.Maximized, "the window maximized").ConfigureAwait(true);
        maximized.Close();
        GuiSettings.Load(data.Gui).MainWindow.ShouldBe(new WindowSize(1000, 700, Maximized: true));

        var reopened = Open(tree, data);
        reopened.WindowState.ShouldBe(WindowState.Maximized);
        (reopened.Width, reopened.Height).ShouldBe((1000, 700));
    });

    [Fact]
    public Task AWindowOnlyEverMaximizedKeepsItsDefaultSizeToUnmaximizeTo() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var data = new UserData(tree.Path("modlists.xml"), tree.Path("settings.xml"), tree.Path("gui.xml"), () => []);
        var window = Open(tree, data);
        window.WindowState = WindowState.Maximized;
        var (width, height) = (window.Width, window.Height);

        window.Show();
        await Ui.Until(() => window.IsVisible, "the window shown").ConfigureAwait(true);
        window.Close();

        GuiSettings.Load(data.Gui).MainWindow.ShouldBe(new WindowSize(width, height, Maximized: true));
    });

    private static MainWindow Open(TempTree tree, UserData data) =>
        new() { ViewModel = new MainWindowViewModel(PatcherLoader.LoadAll(tree.Path("patchers")), data) };
}
