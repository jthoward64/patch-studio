// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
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

    [Fact]
    public Task DoneAndNextFlagsTheSelectionDoneThenSelectsTheNextRecord() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Bracers").Name = "Bracers";
        armory.Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var window = new Window { Width = 1000, Height = 600, Content = new RecordListView { DataContext = list } };
        window.Show();
        var first = list.Rows[0];
        ProjectSetup.Select(project, first);

        await list.DoneAndNext.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => first.Flag == Core.Projects.FlagKind.Done, "the first flagged done").ConfigureAwait(true);
        await Ui.Until(() => list.Selected == list.Rows[1], "the next selected").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task MouseForwardStepsAsCtrlEAndBackAsCtrlQAndWithShiftFlagsDoneFirst() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Amulet").Name = "Amulet";
        armory.Armors.AddNew("Bracers").Name = "Bracers";
        armory.Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var view = new RecordListView { DataContext = list };
        var window = new Window { Width = 1000, Height = 600, Content = view };
        MouseSteps.Attach(window, () => list);
        window.Show();
        var grid = view.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        grid.Columns.Single(c => (string?)c.Tag == "EditorId").Sort(ListSortDirection.Ascending);
        ProjectSetup.Select(project, list.Rows.Single(r => r.Name == "Amulet"));
        await Ui.Until(() => grid.SelectedItem == list.Selected, "the amulet selected in the grid").ConfigureAwait(true);
        // over the grid, which would otherwise take the press
        var over = grid.TranslatePoint(new Point(40, 60), window)!.Value;

        window.MouseDown(over, MouseButton.XButton2);
        window.MouseUp(over, MouseButton.XButton2);
        await Ui.Until(() => list.Selected?.Name == "Bracers", "forward to the bracers").ConfigureAwait(true);
        window.MouseDown(over, MouseButton.XButton1);
        window.MouseUp(over, MouseButton.XButton1);
        await Ui.Until(() => list.Selected?.Name == "Amulet", "back to the amulet").ConfigureAwait(true);

        var amulet = list.Selected!;
        window.MouseDown(over, MouseButton.XButton2, RawInputModifiers.Shift);
        window.MouseUp(over, MouseButton.XButton2, RawInputModifiers.Shift);
        await Ui.Until(() => amulet.Flag == Core.Projects.FlagKind.Done && list.Selected?.Name == "Bracers", "the amulet done and the bracers next").ConfigureAwait(true);
        var bracers = list.Selected!;
        window.MouseDown(over, MouseButton.XButton1, RawInputModifiers.Shift);
        window.MouseUp(over, MouseButton.XButton1, RawInputModifiers.Shift);
        await Ui.Until(() => bracers.Flag == Core.Projects.FlagKind.Done && list.Selected?.Name == "Amulet", "the bracers done and back to the amulet").ConfigureAwait(true);
        window.Close();
    });
}
