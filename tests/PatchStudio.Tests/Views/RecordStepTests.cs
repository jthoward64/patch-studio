// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Tests.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Next and previous record step the selection through the list in the order it shows.</summary>
public sealed class RecordStepTests
{
    [Fact]
    public Task NextAndPreviousFollowTheListsSortAndStopAtItsEnds() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Bracers").Name = "Bracers";
        armory.Armors.AddNew("Cuirass").Name = "Cuirass";
        armory.Armors.AddNew("Amulet").Name = "Amulet";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var view = new RecordListView { DataContext = list };
        var window = new Window { Width = 1000, Height = 600, Content = view };
        window.Show();
        var grid = view.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        grid.Columns.Single(c => (string?)c.Tag == "EditorId").Sort(ListSortDirection.Descending);
        async Task Step(bool next, string expected)
        {
            await (next ? list.SelectNext : list.SelectPrevious).Execute().ToTask().ConfigureAwait(true);
            await Ui.Until(() => list.Selected?.Name == expected, expected).ConfigureAwait(true);
        }

        ProjectSetup.Select(project, list.Rows.Single(r => r.Name == "Cuirass"));
        await Ui.Until(() => grid.SelectedItem == list.Selected, "the top row selected in the grid").ConfigureAwait(true);

        await Step(next: true, "Bracers").ConfigureAwait(true);
        await Step(next: true, "Amulet").ConfigureAwait(true);
        await Step(next: true, "Amulet").ConfigureAwait(true);
        await Step(next: false, "Bracers").ConfigureAwait(true);
        await Step(next: false, "Cuirass").ConfigureAwait(true);
        await Step(next: false, "Cuirass").ConfigureAwait(true);
        await Step(next: true, "Bracers").ConfigureAwait(true);
        list.SelectedRows.Select(r => r.Name).ShouldBe(["Bracers"]);
        window.Close();
    });
}
