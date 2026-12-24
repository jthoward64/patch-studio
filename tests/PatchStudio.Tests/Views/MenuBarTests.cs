// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.Tests.Traits;
using PatchStudio.ViewModels;
using PatchStudio.Views;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class MenuBarTests
{
    [Fact]
    public Task TheMenuBarHoldsTheStandardMenusEachOpeningItemsAndSettingsConfiguresTheApp() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        var data = new UserData(game.Tree.Path("modlists.xml"), game.Tree.Path("settings.xml"), game.Tree.Path("gui.xml"), () => []);
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        var window = new MainWindow { ViewModel = main };
        window.Show();

        var menus = window.GetVisualDescendants().OfType<Menu>().First().Items.OfType<MenuItem>().ToList();
        menus.Select(m => m.Header).ShouldBe([Strings.MenuFile, Strings.MenuEdit, Strings.MenuView, Strings.MenuSettings, Strings.MenuHelp]);
        menus.ShouldAllBe(m => m.Command == null && m.Items.Count > 0);
        menus[0].Items.OfType<MenuItem>().Take(6).Select(m => m.Header)
            .ShouldBe([Strings.MenuNewProject, Strings.MenuOpenProject, Strings.MenuOpenRecent, Strings.MenuSave, Strings.MenuCloseProject, Strings.MenuRebind]);
        var configure = menus[3].Items.OfType<MenuItem>().ShouldHaveSingleItem();
        configure.Header.ShouldBe(Strings.MenuConfigure);
        configure.Command.ShouldBeSameAs(main.OpenSettings);
        var load = menus[2].Items.OfType<MenuItem>().Single(m => (string?)m.Header == Strings.MenuLoadLayout);
        load.IsEnabled.ShouldBeFalse();
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheHelpMenuOffersTheManual() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        var window = new MainWindow { ViewModel = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), new UserData(game.Tree.Path("modlists.xml"), game.Tree.Path("settings.xml"), game.Tree.Path("gui.xml"), () => [])) };
        window.Show();

        Top(window, Strings.MenuHelp).Items.OfType<MenuItem>().Select(m => m.Header).ShouldBe([Strings.MenuManual, Strings.MenuAbout]);
        Stepping.ShouldAllBe(s => !Item(window, s.Header).IsEnabled);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheEditMenuStepsThroughTheRecordsAndListsThePresetsAsTheirShortcutsDo() => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), MainWindowViewModelTests.Data(game.Write()));
        var window = new MainWindow { ViewModel = main, Width = 1600, Height = 1000 };
        window.Show();
        await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
        // registered after the window's own, so these answer instead of its dialogs
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path("Stepped")));
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        var project = main.Project!;
        ProjectSetup.PickKind(project);
        await Ui.Until(() => project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);

        foreach (var (header, gesture) in Stepping)
        {
            var bound = window.KeyBindings.Single(b => b.Gesture == gesture).Command.ShouldNotBeNull();
            var item = Item(window, header);
            (item.InputGesture, item.IsEnabled).ShouldBe((gesture, true));
            item.Command.ShouldBeSameAs(bound);
        }

        ProjectSetup.Select(project, project.Records!.Rows[0]);
        await Ui.Until(() => Presets(window) is not null, "the presets in sight").ConfigureAwait(true);
        Click(window, Strings.MenuSelectNext);
        await Ui.Until(() => project.Records.Selected == project.Records.Rows[1], "the next record").ConfigureAwait(true);

        await Ui.Until(() => Presets(window) is not null, "the next record's presets").ConfigureAwait(true);
        Click(window, Strings.MenuApplyPreset);
        await Ui.Until(() => !Top(window, Strings.MenuEdit).IsSubMenuOpen, "the menu to close").ConfigureAwait(true);
        Presets(window).ShouldNotBeNull().IsDropDownOpen.ShouldBeTrue();

        window.Close();
        await Ui.Until(() => !window.IsVisible, "the window to close").ConfigureAwait(true);
        project.Dispose();
    });

    private static readonly (string Header, KeyGesture Gesture)[] Stepping =
    [
        (Strings.MenuSelectNext, new(Key.E, KeyModifiers.Control)),
        (Strings.MenuSelectPrevious, new(Key.Q, KeyModifiers.Control)),
        (Strings.MenuDoneAndNext, new(Key.E, KeyModifiers.Control | KeyModifiers.Shift)),
        (Strings.MenuDoneAndPrevious, new(Key.Q, KeyModifiers.Control | KeyModifiers.Shift)),
        (Strings.MenuApplyPreset, new(Key.K, KeyModifiers.Control)),
    ];

    private static Menu Bar(MainWindow window) => window.GetVisualDescendants().OfType<Menu>().First();

    private static MenuItem Top(MainWindow window, string header) => Bar(window).Items.OfType<MenuItem>().Single(m => (string?)m.Header == header);

    private static MenuItem Item(MainWindow window, string header) => Top(window, Strings.MenuEdit).Items.OfType<MenuItem>().Single(m => (string?)m.Header == header);

    private static SearchComboBox? Presets(MainWindow window) =>
        window.GetVisualDescendants().OfType<SearchComboBox>().FirstOrDefault(c => c.Name == "Presets" && c.IsEffectivelyVisible);

    // as the menu does on a click: the item's command runs, then the menu closes
    private static void Click(MainWindow window, string header)
    {
        Bar(window).Open();
        Top(window, Strings.MenuEdit).Open();
        Item(window, header).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Bar(window).Close();
    }
}
