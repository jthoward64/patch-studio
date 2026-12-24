// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Reactive;
using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.ViewModels.Workspaces;
using PatchStudio.Views;
using PatchStudio.Views.Projects;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Next and previous record step the selection through the list in the order it shows.</summary>
public sealed class RecordStepTests
{
    [Fact]
    public Task AMouseButtonWhoseStepFailsTellsTheCommandAloneAndStillWorksAfter() => Headless.Run(async () =>
    {
        var failing = new FailingList();
        List<Exception> failures = [];
        using var failed = failing.SelectNext.ThrownExceptions.Subscribe(failures.Add);
        var window = new Window { Width = 200, Height = 200, Content = new Border { Background = Brushes.White } };
        MouseSteps.Attach(window, () => failing);
        window.Show();

        window.MouseDown(new Point(50, 50), MouseButton.XButton2);
        window.MouseUp(new Point(50, 50), MouseButton.XButton2);
        await Ui.Until(() => failures.Count == 1, "the first failure").ConfigureAwait(true);
        window.MouseDown(new Point(50, 50), MouseButton.XButton2);
        window.MouseUp(new Point(50, 50), MouseButton.XButton2);
        await Ui.Until(() => failures.Count == 2, "the second failure").ConfigureAwait(true);

        failures.ShouldAllBe(e => e.Message == "no step");
        window.Close();
    });

    [Fact]
    public Task TheMouseButtonsDoNothingWhileAChangeIsBeingMade() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var amulet = armory.Armors.AddNew("Amulet");
        armory.Armors.AddNew("Bracers");
        using var gated = new GatedTraitPatcher();
        var main = await ClosingProjectTests.OpenAsync(game, gated).ConfigureAwait(true);
        using var project = main.Project!;
        ProjectSetup.PickKind(project);
        await Ui.Until(() => project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var window = new MainWindow { ViewModel = main, Width = 1200, Height = 800 };
        window.Show();
        await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
        // registered after the window's own, so it answers instead of its dialog
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));
        ProjectSetup.Select(project, list.Rows.Single(r => r.Record.EditorId == "Amulet"));
        gated.Arm();
        var changing = project.Act.Execute([new ApplyTrait(GatedTraitPatcher.Trait, [amulet.FormKey])]).ToTask();
        await Ui.Until(() => project.Busy!.Working, "the change on its way").ConfigureAwait(true);
        void Forward()
        {
            window.MouseDown(new Point(300, 400), MouseButton.XButton2);
            window.MouseUp(new Point(300, 400), MouseButton.XButton2);
        }

        Forward();
        await Task.Delay(200, TestContext.Current.CancellationToken).ConfigureAwait(true);
        list.Selected!.Record.EditorId.ShouldBe("Amulet");

        gated.Release();
        await changing.ConfigureAwait(true);
        await Ui.Until(() => !project.Busy!.Working, "the change made").ConfigureAwait(true);
        Forward();
        await Ui.Until(() => list.Selected?.Record.EditorId == "Bracers", "forward to the bracers").ConfigureAwait(true);
        window.Close();
        await Ui.Until(() => !window.IsVisible, "the window to close").ConfigureAwait(true);
    });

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

        await Ui.Until(() => first.Flag == FlagKind.Done, "the first flagged done").ConfigureAwait(true);
        await Ui.Until(() => list.Selected == list.Rows[1], "the next selected").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task ARowThatTookThePlaceOfOneThatLeftTheListIsNotSteppedOver() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        foreach (var letter in "ABCDEFG")
        {
            var name = letter.ToString();
            armory.Armors.AddNew(name).Name = name;
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 7, "the armors listed").ConfigureAwait(true);
        var list = project.Records!;
        var view = new RecordListView { DataContext = list };
        var window = new Window { Width = 1000, Height = 600, Content = view };
        window.Show();
        var grid = view.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        // shown from G to A
        grid.Columns.Single(c => (string?)c.Tag == "EditorId").Sort(ListSortDirection.Descending);
        await Chips.Add(list, FilterKinds.Flag, Strings.FlagUnflagged).ConfigureAwait(true);
        async Task Pick(string name)
        {
            ProjectSetup.Select(project, list.Rows.Single(r => r.Name == name));
            await Ui.Until(() => grid.SelectedItem == list.Selected, name).ConfigureAwait(true);
        }
        async Task Leaves(string expected)
        {
            var gone = list.Selected!;
            list.Flag(FlagKind.Done, [gone]);
            await Ui.Until(() => !list.Rows.Contains(gone) && list.Selected?.Name == expected, expected, () => list.Selected?.Name ?? "none").ConfigureAwait(true);
        }
        async Task Step(ReactiveCommand<Unit, int> step, string expected)
        {
            await step.Execute().ToTask().ConfigureAwait(true);
            Dispatcher.UIThread.RunJobs();
            list.Selected?.Name.ShouldBe(expected);
        }

        await Pick("F").ConfigureAwait(true);
        await Leaves("E").ConfigureAwait(true);
        await Step(list.SelectNext, "E").ConfigureAwait(true);
        await Step(list.SelectNext, "D").ConfigureAwait(true);

        // back goes to the row before the one that left
        await Leaves("C").ConfigureAwait(true);
        await Step(list.SelectPrevious, "E").ConfigureAwait(true);

        // at the end the row before takes the place
        await Pick("A").ConfigureAwait(true);
        await Leaves("B").ConfigureAwait(true);
        await Step(list.SelectPrevious, "B").ConfigureAwait(true);
        await Step(list.SelectPrevious, "C").ConfigureAwait(true);

        // one changed since is done with
        await Pick("E").ConfigureAwait(true);
        await Leaves("C").ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Edit(list.Selected!.Record.FormKey, new SetName("Changed")))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Selected?.Name == "Changed", "the change shown").ConfigureAwait(true);
        await Step(list.SelectNext, "B").ConfigureAwait(true);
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
        await Ui.Until(() => amulet.Flag == FlagKind.Done && list.Selected?.Name == "Bracers", "the amulet done and the bracers next").ConfigureAwait(true);
        var bracers = list.Selected!;
        window.MouseDown(over, MouseButton.XButton1, RawInputModifiers.Shift);
        window.MouseUp(over, MouseButton.XButton1, RawInputModifiers.Shift);
        await Ui.Until(() => bracers.Flag == FlagKind.Done && list.Selected?.Name == "Amulet", "the bracers done and back to the amulet").ConfigureAwait(true);
        window.Close();
    });

    private sealed class FailingList : IWorkspaceList
    {
        public ReactiveCommand<Unit, int> SelectNext { get; } = ReactiveCommand.Create<int>(() => throw new InvalidOperationException("no step"));

        public ReactiveCommand<Unit, int> SelectPrevious => SelectNext;

        public ReactiveCommand<Unit, int>? DoneAndNext => null;

        public ReactiveCommand<Unit, int>? DoneAndPrevious => null;
    }
}
