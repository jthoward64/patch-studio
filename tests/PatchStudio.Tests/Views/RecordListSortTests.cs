// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class RecordListSortTests
{
    [Fact]
    public Task TheNameColumnSortsByNameEitherWayWithUnnamedRecordsLastAndTheListKeepsTheSort() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        string[] names = ["Charlie", "Alpha", "", "Bravo"];
        for (var i = 0; i < names.Length; i++)
        {
            armory.Armors.AddNew("A" + i).Name = names[i];
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == names.Length, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var window = new Window { Width = 1000, Height = 400, Content = new RecordListView { DataContext = list } };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        Dispatcher.UIThread.RunJobs();
        var name = grid.Columns.Single(c => (string?)c.Tag == "Name");

        name.CanUserSort.ShouldBeTrue();
        name.Sort(ListSortDirection.Ascending);
        await Ui.Until(() => Shown(grid).SequenceEqual(["Alpha", "Bravo", "Charlie", ""]), "sorted by name", () => string.Join(",", Shown(grid))).ConfigureAwait(true);
        await Ui.Until(() => list.Sort == new ColumnSort("Name", false), "the sort kept", () => $"{list.Sort}").ConfigureAwait(true);
        name.Sort(ListSortDirection.Descending);
        await Ui.Until(() => Shown(grid).SequenceEqual(["Charlie", "Bravo", "Alpha", ""]), "sorted by name descending", () => string.Join(",", Shown(grid))).ConfigureAwait(true);
        window.Close();
    });

    private static string[] Shown(DataGrid grid) => grid.CollectionView is { } view ? [.. view.Cast<RecordRowViewModel>().Select(r => r.Name)] : [];
}
