// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Globalization;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>The record grid keeps its sort and the row at its top in the list, and shows a sort, a top row and a selection the list is given back.</summary>
public sealed class RecordListLeftOffTests
{
    [Fact]
    public Task TheGridKeepsItsSortAndTopRowAndShowsThemAndTheSelectionWhenGivenBack() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        for (var i = 0; i < 40; i++)
        {
            armory.Armors.AddNew("Armor" + i.ToString("00", CultureInfo.InvariantCulture)).Name = "Armor " + i.ToString("00", CultureInfo.InvariantCulture);
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 40, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var window = new Window { Width = 1000, Height = 400, Content = new RecordListView { DataContext = list } };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        Dispatcher.UIThread.RunJobs();

        grid.Columns.Single(c => (string?)c.Tag == "EditorId").Sort(ListSortDirection.Descending);
        await Ui.Until(() => list.Sort == new ColumnSort("EditorId", true), "the sort kept", () => $"{list.Sort}").ConfigureAwait(true);
        var row = list.Rows.Single(r => r.Name == "Armor 20");
        list.ScrollTo(row.Record.FormKey);
        await Ui.Until(() => TopRow(grid) == "Armor 20", "Armor 20 scrolled to the top", () => TopRow(grid) ?? "none").ConfigureAwait(true);
        grid.ScrollIntoView(list.Rows.Single(r => r.Name == "Armor 05"), null);
        await Ui.Until(() => list.Top is { } top && top != row.Record.FormKey, "the new top kept").ConfigureAwait(true);
        list.Rows.Single(r => r.Record.FormKey == list.Top).Name.ShouldBe(TopRow(grid));

        list.Sort = new ColumnSort("FormId", false);
        await Ui.Until(() => Sorted(grid) == ("FormId", ListSortDirection.Ascending), "sorted by FormID", () => $"{Sorted(grid)}").ConfigureAwait(true);
        var picked = list.Rows.Where(r => r.Name is "Armor 01" or "Armor 02" or "Armor 03").ToList();
        list.Selected = picked[1];
        list.SelectedRows = picked;
        await Ui.Until(() => grid.SelectedItems.Count == 3, "the three selected in the grid", () => $"{grid.SelectedItems.Count}").ConfigureAwait(true);
        list.SelectedRows.ShouldBe(picked);
        list.Selected.ShouldBe(picked[1]);
        window.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ARowScrolledToAsAFilterIsPutBackLandsAtTheTopOfTheFilteredListNotPastItsEnd(bool shownFirst) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        // the plugin filtered out loads first, so the row wanted sits far lower in the whole list than in the filtered one
        var (smithy, armory) = (game.Mod("Smithy"), game.Mod("Armory"));
        for (var i = 0; i < 300; i++)
        {
            (i % 2 == 0 ? armory : smithy).Armors.AddNew("Armor" + i.ToString("000", CultureInfo.InvariantCulture)).Name = "Armor " + i.ToString("000", CultureInfo.InvariantCulture);
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 300, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var window = new Window { Width = 1000, Height = 400, Content = shownFirst ? new RecordListView { DataContext = list } : null };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var wanted = list.Rows.Single(r => r.Name == "Armor 240").Record.FormKey;

        // as reopening a project puts its filter back, then asks for the row left at the top
        list.Filters.Apply(new SavedFilter("", [new SavedChip("plugin", false, [new SavedValue("Armory.esp", "Armory.esp")])]));
        var picked = list.Rows.Where(r => r.Name is "Armor 244" or "Armor 246").ToList();
        list.Selected = picked[0];
        list.SelectedRows = picked;
        list.ScrollTo(wanted);
        if (!shownFirst)
        {
            await Ui.Until(() => list.Rows.Count == 150, "the list filtered").ConfigureAwait(true);
            window.Content = new RecordListView { DataContext = list };
        }

        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGrid>().Any(g => g.Name == "Records"), "the grid laid out").ConfigureAwait(true);
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        await Ui.Until(() => list.Rows.Count == 150 && TopRow(grid) == "Armor 240", "Armor 240 at the top of the filtered list", () => $"{list.Rows.Count} rows, top {TopRow(grid)}").ConfigureAwait(true);
        list.Top.ShouldBe(wanted);
        await Ui.Until(() => grid.SelectedItems.Count == 2, "the two still selected in the grid", () => $"{grid.SelectedItems.Count} selected").ConfigureAwait(true);
        list.Selected.ShouldBe(picked[0]);
        list.SelectedRows.ShouldBe(picked, ignoreOrder: true);
        window.Close();
    });

    [Fact]
    public Task ASelectionGivenWhileItsRowsAreNotListedShowsInTheGridOnceTheyAre() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        for (var i = 0; i < 20; i++)
        {
            armory.Armors.AddNew("Armor" + i.ToString("00", CultureInfo.InvariantCulture)).Name = "Armor " + i.ToString("00", CultureInfo.InvariantCulture);
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 20, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var picked = list.Rows.Where(r => r.Name is "Armor 03" or "Armor 05").ToList();
        var window = new Window { Width = 1000, Height = 400, Content = new RecordListView { DataContext = list } };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        list.Search = "nothing matches this";
        await Ui.Until(() => list.Rows.Count == 0, "nothing listed").ConfigureAwait(true);

        list.Selected = picked[0];
        list.SelectedRows = picked;
        list.Search = "";

        await Ui.Until(() => list.Rows.Count == 20 && grid.SelectedItems.Count == 2, "the two shown selected once listed", () => $"{list.Rows.Count} rows, {grid.SelectedItems.Count} selected: {string.Join(",", grid.SelectedItems.OfType<RecordRowViewModel>().Select(r => r.Name))}; grid focus {(grid.SelectedItem as RecordRowViewModel)?.Name}, list focus {list.Selected?.Name}, list rows {string.Join(",", list.SelectedRows.Select(r => r.Name))}").ConfigureAwait(true);
        grid.SelectedItem.ShouldBe(picked[0]);
        list.SelectedRows.ShouldBe(picked, ignoreOrder: true);
        window.Close();
    });

    [Theory]
    [InlineData("plugin", "Armory.esp")]
    [InlineData("keyword", "ArmorHeavy")]
    public Task RecordsReadAgainKeepTheSelectionTheFilterLeavesListed(string kind, string value) => Headless.Run(async () =>
    {
        using var game = Filtered();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 40, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var window = new Window { Width = 1000, Height = 400, Content = new RecordListView { DataContext = list } };
        window.Show();
        list.Filters.Apply(new SavedFilter("", [new SavedChip(kind, false, [new SavedValue(value, value)])]));
        await Ui.Until(() => list.Rows.Count == 20, "the list filtered", () => $"{list.Rows.Count} rows").ConfigureAwait(true);
        var picked = list.Rows.Where(r => r.Name is "Armor 04" or "Armor 06").ToList();
        (list.Selected, list.SelectedRows) = (picked[0], picked);
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        await Ui.Until(() => grid.SelectedItems.Count == 2, "the two selected").ConfigureAwait(true);

        // as a modlist changed on disk reads them
        await list.MoveAsync().ConfigureAwait(true);

        await Ui.Until(() => list.Rows.Count == 20 && !list.Rows.Contains(picked[0]) && !list.Working && grid.SelectedItems.Count == 2, "the two selected still",
            () => $"{list.Rows.Count} rows, {grid.SelectedItems.Count} in the grid, {list.SelectedRows.Count} in the list").ConfigureAwait(true);
        list.SelectedRows.Select(r => r.Name).Order().ShouldBe(["Armor 04", "Armor 06"]);
        window.Close();
    });

    [Theory]
    [InlineData("plugin", "Armory.esp")]
    [InlineData("keyword", "ArmorHeavy")]
    public Task AReopenedProjectKeepsTheSelectionItsFilterLeavesListed(string kind, string value) => Headless.Run(async () =>
    {
        using var game = Filtered();
        var modlist = game.Write();
        var files = new LeftOffFiles(TestTemp.Path("leftoff"));
        var path = game.Tree.Path("Filtered.patchstudio");
        List<FormKey> picked;
        using (var first = ProjectSetup.Open(modlist, path: path, leftOff: files))
        {
            await Ui.Until(() => first.Session is not null && first.Records!.Rows.Count == 40, "the armors listed").ConfigureAwait(true);
            picked = [.. first.Records!.Rows.Where(r => r.Name is "Armor 04" or "Armor 06").Select(r => r.Record.FormKey)];
        }
        var none = new TabLeftOff(PatchStudio.ViewModels.Projects.TraitsDocumentView.Traits, false, false);
        files.Save(path, new LeftOff(new RecordsLeftOff("Armor", new SavedFilter("", [new SavedChip(kind, false, [new SavedValue(value, value)])]), "", picked, picked[0], null, null), none, [], null, null));

        using var project = ProjectSetup.Open(modlist, kind: null, path: path, leftOff: files);
        await Ui.Until(() => project.Records is not null, "the list").ConfigureAwait(true);
        var list = project.Records!;
        var window = new Window { Width = 1000, Height = 400, Content = new RecordListView { DataContext = list } };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");

        await Ui.Until(() => list.Filters.Chips.Count == 1 && list.Rows.Count == 20 && !list.Working && grid.SelectedItems.Count == 2, "the two selected as left",
            () => $"{list.Rows.Count} rows, {grid.SelectedItems.Count} in the grid, {list.SelectedRows.Count} in the list").ConfigureAwait(true);
        list.SelectedRows.Select(r => r.Record.FormKey).ShouldBe(picked, ignoreOrder: true);
        window.Close();
    });

    [Theory]
    [InlineData(20)]
    [InlineData(150)]
    public Task ASearchThatLeavesTheSelectedRowsListedKeepsThemSelected(int others) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        for (var i = 0; i < others; i++)
        {
            armory.Armors.AddNew("Boots" + i.ToString("000", CultureInfo.InvariantCulture)).Name = "Boots " + i.ToString("000", CultureInfo.InvariantCulture);
            armory.Armors.AddNew("Helmet" + i.ToString("000", CultureInfo.InvariantCulture)).Name = "Helmet " + i.ToString("000", CultureInfo.InvariantCulture);
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2 * others, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var window = new Window { Width = 1000, Height = 400, Content = new RecordListView { DataContext = list } };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        Dispatcher.UIThread.RunJobs();
        // as clicked in the grid
        var picked = list.Rows.Where(r => r.Name is "Helmet 004" or "Helmet 006").ToList();
        grid.SelectedItem = picked[0];
        grid.SelectedItems.Add(picked[1]);
        await Ui.Until(() => list.SelectedRows.Count == 2, "the two picked").ConfigureAwait(true);

        list.Search = "Helmet";
        await Ui.Until(() => list.Rows.Count == others, "narrowed").ConfigureAwait(true);
        Dispatcher.UIThread.RunJobs();

        (grid.SelectedItems.Count, list.SelectedRows.Count).ShouldBe((2, 2));
        window.Close();
    });

    [Fact]
    public Task ARowScrolledToBeforeTheGridIsLaidOutLandsAtTheTopOnceItIs() => Headless.Run(async () =>
    {
        using var game = Filtered();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 40, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var view = new RecordListView { DataContext = list };
        // hidden, it is in the window but not laid out
        var host = new Border { IsVisible = false, Child = view };
        var window = new Window { Width = 1000, Height = 400, Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var wanted = list.Rows[20];
        list.ScrollTo(wanted.Record.FormKey);
        Dispatcher.UIThread.RunJobs();

        host.IsVisible = true;

        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGrid>().Any(g => TopRow(g) == wanted.Name), "the row at the top once shown",
            () => $"top {window.GetVisualDescendants().OfType<DataGrid>().Select(TopRow).FirstOrDefault()}, waiting {list.ScrollWaiting}").ConfigureAwait(true);
        window.Close();
    });

    // the even armors in one plugin with a keyword, the odd in another without
    private static SkyrimMo2 Filtered()
    {
        var game = new SkyrimMo2();
        var (smithy, armory) = (game.Mod("Smithy"), game.Mod("Armory"));
        var heavy = armory.Keywords.AddNew("ArmorHeavy");
        for (var i = 0; i < 40; i++)
        {
            var armor = (i % 2 == 0 ? armory : smithy).Armors.AddNew("Armor" + i.ToString("00", CultureInfo.InvariantCulture));
            armor.Name = "Armor " + i.ToString("00", CultureInfo.InvariantCulture);
            if (i % 2 == 0)
            {
                (armor.Keywords ??= []).Add(heavy);
            }
        }
        return game;
    }

    private static string? TopRow(DataGrid grid) =>
        grid.GetVisualDescendants().OfType<DataGridRow>().Where(r => r.IsVisible && r.Bounds.Bottom > r.Bounds.Height / 2).OrderBy(r => r.Bounds.Top)
            .Select(r => (r.DataContext as RecordRowViewModel)?.Name).FirstOrDefault();

    private static (string?, ListSortDirection)? Sorted(DataGrid grid) =>
        grid.CollectionView?.SortDescriptions.OfType<DataGridComparerSortDescription>().FirstOrDefault() is { } sort
            ? ((string?)grid.Columns.Single(c => ReferenceEquals(c.CustomSortComparer, sort.SourceComparer)).Tag, sort.Direction)
            : null;
}
