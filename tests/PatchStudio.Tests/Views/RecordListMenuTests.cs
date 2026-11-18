// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Tests.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class RecordListMenuTests
{
    [Fact]
    public Task AColumnHeadersMenuOffersEachColumnOfTheKindAndHidesOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new RecordListView { DataContext = project.Records };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridColumnHeader>().Any(h => h.Content is "Editor ID" && h.Bounds.Width > 0), "the headers").ConfigureAwait(true);
        var header = window.GetVisualDescendants().OfType<DataGridColumnHeader>().First(h => h.Content is "Editor ID");
        var columns = view.FindControl<DataGrid>("Records")!.Columns;
        var shown = columns.Select(c => c.Header).ToList();

        var menu = (MenuFlyout)header.ContextFlyout!;
        menu.ShowAt(header);
        var presenter = (MenuFlyoutPresenter)menu.Popup.Child!;
        await Ui.Until(() => presenter.GetRealizedContainers().Count() == shown.Count, "a menu item for each column", () => $"{presenter.GetRealizedContainers().Count()} of {shown.Count}").ConfigureAwait(true);
        presenter.GetRealizedContainers().OfType<MenuItem>().Select(i => i.Header).ShouldBe(shown);
        presenter.Bounds.Height.ShouldBeGreaterThan(shown.Count * 10);

        presenter.GetRealizedContainers().OfType<MenuItem>().Single(i => i.Header is "Editor ID").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        await Ui.Until(() => !columns.Single(c => c.Header is "Editor ID").IsVisible, "the Editor ID column hidden").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task ANarrowListDropsTheLeastWantedColumnsAndBringsThemBackWhenWidened() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new RecordListView { DataContext = project.Records };
        var window = new Window { Width = 480, Height = 600, Content = view };
        var columns = view.FindControl<DataGrid>("Records")!.Columns;
        string[] Shown() => [.. columns.Where(c => c.IsVisible).Select(c => (string)c.Tag!)];
        window.Show();

        await Ui.Until(() => !Shown().Contains("EditorId"), "the narrow list's columns", () => string.Join(", ", Shown())).ConfigureAwait(true);
        Shown().ShouldBe(["Flag", "Name", "Slots", "Type"], ignoreOrder: true);
        window.Width = 1400;
        await Ui.Until(() => Shown().Contains("Origin"), "the wide list's columns", () => string.Join(", ", Shown())).ConfigureAwait(true);
        Shown().ShouldBe(["Flag", "Name", "EditorId", "FormId", "Origin", "Type", "Slots"], ignoreOrder: true);
        window.Close();
    });
}
