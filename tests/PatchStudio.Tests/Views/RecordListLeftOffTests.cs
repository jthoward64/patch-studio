// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Globalization;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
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

    private static string? TopRow(DataGrid grid) =>
        grid.GetVisualDescendants().OfType<DataGridRow>().Where(r => r.IsVisible && r.Bounds.Bottom > r.Bounds.Height / 2).OrderBy(r => r.Bounds.Top)
            .Select(r => (r.DataContext as RecordRowViewModel)?.Name).FirstOrDefault();

    private static (string?, ListSortDirection)? Sorted(DataGrid grid) =>
        grid.CollectionView?.SortDescriptions.OfType<DataGridComparerSortDescription>().FirstOrDefault() is { } sort
            ? ((string?)grid.Columns.Single(c => ReferenceEquals(c.CustomSortComparer, sort.SourceComparer)).Tag, sort.Direction)
            : null;
}
