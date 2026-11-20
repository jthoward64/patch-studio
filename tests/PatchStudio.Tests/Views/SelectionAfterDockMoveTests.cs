// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using Dock.Avalonia.Controls;
using Dock.Model.Controls;
using Dock.Model.Core;
using Mutagen.Bethesda;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>The record picked in the list after panels are moved between docks.</summary>
public sealed class SelectionAfterDockMoveTests
{
    public static TheoryData<string> Moves => ["Stay", nameof(DockOperation.Fill), nameof(DockOperation.Bottom)];

    [Theory]
    [MemberData(nameof(Moves))]
    public Task ARecordPickedAfterAPanelMovesIsTheOneSelected(string move) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Cuirass").Name = "Cuirass";
        armory.Armors.AddNew("Gauntlets").Name = "Gauntlets";
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"), pluginsOnly: true);
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2, "the armors to be listed", () => $"{records.Rows.Count} rows: {string.Join(", ", records.Rows.Select(r => r.Name))}").ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        DataGrid[] Grids() => [.. view.GetVisualDescendants().OfType<DataGrid>().Where(g => g.Name == "Records")];
        await Ui.Until(() => Grids().Length == 1, "the record list").ConfigureAwait(true);
        var cuirass = records.Rows.Single(r => r.Name == "Cuirass");
        var gauntlets = records.Rows.Single(r => r.Name == "Gauntlets");
        Grids()[0].SelectedItem = cuirass;
        await Ui.Until(() => records.Selected == cuirass, "the cuirass to be selected").ConfigureAwait(true);

        var dock = view.GetVisualDescendants().OfType<DockControl>().Single();
        var root = (IRootDock)dock.Layout!;
        var previews = ProjectDockFactory.Dockables(root).OfType<ITool>().Single(t => t.Id == "Previews");
        var target = ProjectDockFactory.Dockables(root).OfType<IToolDock>().Single(d => d.VisibleDockables!.Any(p => p.Id == "Records"));
        if (Enum.TryParse<DockOperation>(move, out var operation))
        {
            dock.DockManager.ValidateTool(previews, target, DragAction.Move, operation, bExecute: true).ShouldBeTrue();
            var recordsPanel = ProjectDockFactory.Dockables(root).Single(d => d.Id == "Records");
            dock.Factory!.SetActiveDockable(recordsPanel);
        }
        DataGrid? grid = null;
        await Ui.Until(() => (grid = Grids().SingleOrDefault(g => g.IsEffectivelyVisible)) is not null, "the record list in view").ConfigureAwait(true);

        grid!.SelectedItem.ShouldBe(cuirass);

        grid.SelectedItem = gauntlets;

        string State() => $"{Grids().Length} grids, grid picked {(grid.SelectedItem as RecordRowViewModel)?.Name}, Selected {records.Selected?.Name}, SelectedRows {string.Join(", ", records.SelectedRows.Select(r => r.Name))}";
        await Ui.Until(() => records.Selected == gauntlets, "the gauntlets to be selected", State, TimeSpan.FromSeconds(3)).ConfigureAwait(true);
        window.Close();
    });
}
