// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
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
        // the record type column is only for the list of every type
        var shown = columns.Select(c => c.Header).Where(h => !Equals(h, Strings.ColumnRecordType)).ToList();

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
    public Task TheMenuKeyOpensTheRowMenuOnTheSelectionEnterKeepsItsTraitsAndARightClickActsOnItsRowButNotOffTheRows() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Cuirass").Name = "Cuirass";
        armory.Armors.AddNew("Helmet").Name = "Helmet";
        armory.Armors.AddNew("Boots").Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var kept = new List<IReadOnlyList<RecordRowViewModel>>();
        using var keeping = records.KeepTraits.Subscribe(kept.Add);
        var window = new Window { Width = 1400, Height = 600, Content = new RecordListView { DataContext = records } };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Count() == 3, "the rows").ConfigureAwait(true);
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        var menu = grid.ContextFlyout.ShouldBeOfType<MenuFlyout>();
        var keep = menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, Strings.RecordsKeepTraits));
        var (cuirass, helmet) = (records.Rows.Single(r => r.Name == "Cuirass"), records.Rows.Single(r => r.Name == "Helmet"));
        IReadOnlyList<RecordRowViewModel> Keep()
        {
            kept.Clear();
            keep.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            menu.Hide();
            Dispatcher.UIThread.RunJobs();
            return kept.ShouldHaveSingleItem();
        }
        void RightClick(Point at)
        {
            window.MouseDown(at, MouseButton.Right);
            window.MouseUp(at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
        }

        grid.SelectedItem = cuirass;
        grid.Focus();
        window.KeyPress(Key.Apps, RawInputModifiers.None, PhysicalKey.ContextMenu, null);
        window.KeyRelease(Key.Apps, RawInputModifiers.None, PhysicalKey.ContextMenu, null);
        await Ui.Until(() => menu.IsOpen, "the row menu from the Menu key").ConfigureAwait(true);
        Keep().ShouldBe([cuirass]);

        grid.Focus();
        kept.Clear();
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Dispatcher.UIThread.RunJobs();
        kept.ShouldHaveSingleItem().ShouldBe([cuirass]);
        grid.SelectedItem.ShouldBe(cuirass);

        var row = window.GetVisualDescendants().OfType<DataGridRow>().Single(r => ReferenceEquals(r.DataContext, helmet));
        RightClick(row.TranslatePoint(new Point(row.Bounds.Width / 4, row.Bounds.Height / 2), window)!.Value);
        await Ui.Until(() => menu.IsOpen, "the row menu from a right-click").ConfigureAwait(true);
        Keep().ShouldBe([helmet]);
        grid.SelectedItem.ShouldBe(cuirass);

        RightClick(new Point(700, window.Bounds.Height - 10));
        menu.IsOpen.ShouldBeFalse();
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
