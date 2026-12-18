// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.Views;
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
}
