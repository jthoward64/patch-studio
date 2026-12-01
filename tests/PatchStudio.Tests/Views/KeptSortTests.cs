// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Threading;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class KeptSortTests
{
    private sealed record Row(string Name);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task AGridKeepingItsSortSortsRowsThatReplaceItsOwnAsBefore(bool kept) => Headless.Run(async () =>
    {
        var column = new DataGridTextColumn { Header = "Name", Binding = new Binding(nameof(Row.Name)), SortMemberPath = nameof(Row.Name) };
        var grid = new DataGrid { CanUserSortColumns = true, ItemsSource = new List<Row> { new("b"), new("a"), new("c") } };
        grid.Columns.Add(column);
        KeptSort.SetIsKept(grid, kept);
        var window = new Window { Width = 400, Height = 300, Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        column.Sort(ListSortDirection.Descending);
        await Ui.Until(() => Shown(grid).SequenceEqual(["c", "b", "a"]), "sorted descending", () => string.Join(",", Shown(grid))).ConfigureAwait(true);

        // as a list read again after deleting one of its rows
        grid.ItemsSource = new List<Row> { new("b"), new("d"), new("a") };
        string[] expected = kept ? ["d", "b", "a"] : ["b", "d", "a"];
        await Ui.Until(() => Shown(grid).SequenceEqual(expected), "the new rows in order", () => string.Join(",", Shown(grid))).ConfigureAwait(true);
        for (var i = 0; i < 10; i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
        Shown(grid).ShouldBe(expected);
        window.Close();
    });

    private static string[] Shown(DataGrid grid) => grid.CollectionView is { } view ? [.. view.Cast<Row>().Select(r => r.Name)] : [];
}
