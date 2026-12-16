// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>A selection the list is given shows in the record grid whole, the focused row kept.</summary>
public sealed class RecordGridSelectionTests
{
    [Fact]
    public void TheGridHasTheSelectionCountItsChangesAreHeldBy() => GridSelectionHold.Available.ShouldBeTrue();

    [Fact]
    public Task EveryRowMostRowsAndThenOneShowSelectedInTheGridWithTheFocusedRowKept() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        for (var i = 0; i < 300; i++)
        {
            armory.Armors.AddNew("Armor" + i.ToString("000", CultureInfo.InvariantCulture));
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 300, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var window = new Window { Width = 1000, Height = 400, Content = new RecordListView { DataContext = list } };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        Dispatcher.UIThread.RunJobs();
        var rows = list.Rows.ToList();

        async Task Shows(IReadOnlyList<ViewModels.Projects.RecordRowViewModel> picked, ViewModels.Projects.RecordRowViewModel focused, string what)
        {
            list.Selected = focused;
            list.SelectedRows = picked;
            await Ui.Until(() => grid.SelectedItems.Count == picked.Count, what, () => $"{grid.SelectedItems.Count} selected").ConfigureAwait(true);
            Dispatcher.UIThread.RunJobs();
            grid.SelectedItems.OfType<ViewModels.Projects.RecordRowViewModel>().ShouldBe(picked, ignoreOrder: true);
            (grid.SelectedItem, list.Selected, list.SelectedRows.Count).ShouldBe((focused, focused, picked.Count));
        }

        await Shows(rows, rows[5], "every row selected").ConfigureAwait(true);
        await Shows([.. rows.Where((_, i) => i is not (10 or 20 or 30))], rows[40], "all but three selected").ConfigureAwait(true);
        await Shows([rows[7]], rows[7], "one selected").ConfigureAwait(true);
        await Shows([rows[1], rows[2]], rows[2], "two selected").ConfigureAwait(true);

        // a scattered half is neither most nor few, so its rows go in one by one with the grid's selection change raised once
        await Shows([rows[40]], rows[40], "the focused row alone").ConfigureAwait(true);
        var raised = 0;
        grid.SelectionChanged += (_, _) => raised++;
        await Shows([.. rows.Where((_, i) => i % 2 == 0)], rows[40], "every other row selected").ConfigureAwait(true);
        raised.ShouldBe(1);
        window.Close();
    });

    [Fact]
    public Task InvertSelectionSelectsEveryOtherListedRowWithTheGridsSelectionChangeRaisedOnce() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        for (var i = 0; i < 300; i++)
        {
            armory.Armors.AddNew("Armor" + i.ToString("000", CultureInfo.InvariantCulture));
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 300, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var view = new RecordListView { DataContext = list };
        var window = new Window { Width = 1000, Height = 400, Content = view };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        Dispatcher.UIThread.RunJobs();
        var rows = list.Rows.ToList();
        list.Selected = rows[0];
        list.SelectedRows = [.. rows.Where((_, i) => i % 3 == 0)];
        await Ui.Until(() => grid.SelectedItems.Count == 100, "every third row selected").ConfigureAwait(true);
        var raised = 0;
        grid.SelectionChanged += (_, _) => raised++;

        ((MenuFlyout)view.Resources["RowMenu"]!).Items.OfType<MenuItem>().Single(m => Equals(m.Header, Strings.RecordsInvertSelection))
            .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        List<ViewModels.Projects.RecordRowViewModel> others = [.. rows.Where((_, i) => i % 3 != 0)];
        grid.SelectedItems.OfType<ViewModels.Projects.RecordRowViewModel>().ShouldBe(others, ignoreOrder: true);
        list.SelectedRows.ShouldBe(others, ignoreOrder: true);
        raised.ShouldBe(1);
        window.Close();
    });
}
