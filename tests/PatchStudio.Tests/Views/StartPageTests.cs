// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.Views;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Settings;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class StartPageTests
{
    [Fact]
    public Task WithNoProjectTheWindowStartsOneAndAPickerWithNoModlistsLeadsToAddingOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var main = Opened(game);
        var window = new MainWindow { ViewModel = main };
        window.Show();
        await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
        Titled(window, Strings.StartOpenProject).Command.ShouldBeSameAs(main.OpenProject);
        Shown<ItemsControl>(window).ShouldNotContain(i => i.Name == "StartRecents");

        Press(Titled(window, Strings.StartNewProject));
        await Ui.Until(() => window.OwnedWindows.OfType<ModlistPickerWindow>().Any(w => w.IsLoaded), "the modlist picker", () => main.Status?.Text ?? "").ConfigureAwait(true);
        var picker = window.OwnedWindows.OfType<ModlistPickerWindow>().Single();
        Shown<TextBlock>(picker).ShouldContain(t => t.Text == Strings.ModlistsNoneFound);

        Press(Titled(picker, Strings.ModlistsAdd));
        await Ui.Until(() => window.OwnedWindows.OfType<SettingsWindow>().Any(w => w.IsLoaded), "the settings", () => main.Status?.Text ?? "").ConfigureAwait(true);
        var settings = window.OwnedWindows.ShouldHaveSingleItem().ShouldBeOfType<SettingsWindow>();
        settings.ViewModel.ShouldNotBeNull().Selected.ShouldBeOfType<ModlistsViewModel>();
        settings.Close();
        window.Close();
    });

    [Fact]
    public Task ARecentProjectOpensFromTheStartPageAndOneNoLongerThereSaysSo() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var gone = game.Tree.Path("Gone_Project");
        var gui = GuiSettings.Load(game.Tree.Path("gui.xml"));
        gui.Bind(gone, null);
        gui.Save();
        var main = Opened(game);
        var window = new MainWindow { ViewModel = main };
        window.Show();
        await Ui.Until(() => Shown<Button>(window).Any(b => (b.CommandParameter as string) == gone), "the recent project").ConfigureAwait(true);
        var recent = Shown<Button>(window).Single(b => (b.CommandParameter as string) == gone);
        recent.Command.ShouldBeSameAs(main.OpenRecent);

        Press(recent);

        await Ui.Until(() => main.Status is { IsError: true }, "the failure").ConfigureAwait(true);
        main.Project.ShouldBeNull();
        window.Close();
    });

    private static MainWindowViewModel Opened(SkyrimMo2 game) =>
        new(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")),
            new UserData(game.Tree.Path("modlists.xml"), game.Tree.Path("settings.xml"), game.Tree.Path("gui.xml"), () => []));

    private static List<T> Shown<T>(Window window) where T : Control =>
        [.. window.GetVisualDescendants().OfType<T>().Where(c => c.IsEffectivelyVisible)];

    private static Button Titled(Window window, string content) => Shown<Button>(window).Single(b => (b.Content as string) == content);

    private static void Press(Button button) => button.Command.ShouldNotBeNull().Execute(button.CommandParameter);
}
