// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>The same Edit on several records is one row of the Edits list, which acts on all of them and opens to act on one.</summary>
public sealed class EditGroupsTests
{
    [Fact]
    public Task EqualEditsAreOneRowThatChangesEveryRecordAndOpensToChangeOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        var edits = project.Document!.Edits;
        Texts(edits).ShouldBe(["3 records: 40", "Plate: 9"]);
        var group = edits.Rows[0];
        (group.IsGroup, group.IsOpen, group.IsTyped).ShouldBe((true, false, true));

        edits.SelectedRows = [group];
        await edits.TypeAsync(group, "35").ConfigureAwait(true);
        await Shows(edits, "3 records: 35", "Plate: 9").ConfigureAwait(true);
        edits.SelectedRows.ShouldBe([edits.Rows[0]]);
        Weights(project).ShouldBe([35, 35, 35]);

        await edits.Toggle.Execute(edits.Rows[0]).ToTask().ConfigureAwait(true);
        Texts(edits).ShouldBe(["3 records: 35", "> Boots: 35", "> Gloves: 35", "> Plate: 35", "Plate: 9"]);
        edits.SelectedRows.ShouldBe([edits.Rows[0]]);

        // the one changed leaves its group, still selected, and the others stay open
        edits.SelectedRows = [edits.Rows[2]];
        await edits.TypeAsync(edits.Rows[2], "7").ConfigureAwait(true);
        await Shows(edits, "2 records: 35", "> Boots: 35", "> Plate: 35", "Gloves: 7", "Plate: 9").ConfigureAwait(true);
        edits.SelectedRows.ShouldHaveSingleItem().Record.ShouldBe("Gloves");

        // one undo step for the whole group
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Shows(edits, "3 records: 40", "> Boots: 40", "> Gloves: 40", "> Plate: 40", "Plate: 9").ConfigureAwait(true);
        await edits.Toggle.Execute(edits.Rows[0]).ToTask().ConfigureAwait(true);
        Texts(edits).ShouldBe(["3 records: 40", "Plate: 9"]);
    });

    [Fact]
    public Task RemovingTakesBackAGroupOnEveryRecordOrOneRecordOfIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        var edits = project.Document!.Edits;
        await edits.Toggle.Execute(edits.Rows[0]).ToTask().ConfigureAwait(true);

        edits.SelectedRows = [edits.Rows[1]];
        await edits.Remove.Execute().ToTask().ConfigureAwait(true);
        await Shows(edits, "2 records: 40", "> Gloves: 40", "> Plate: 40", "Plate: 9").ConfigureAwait(true);
        edits.SelectedRows.ShouldBeEmpty();

        // a group with a record under it, which counts once
        edits.SelectedRows = [edits.Rows[0], edits.Rows[1]];
        await edits.Remove.Execute().ToTask().ConfigureAwait(true);
        await Shows(edits, "Plate: 9").ConfigureAwait(true);
        project.Session!.Replay.Edits.ShouldHaveSingleItem();
    });

    [Fact]
    public Task AGroupThatJoinsOthersIsNoLongerSelectedSoWhatIsDoneNextIsNotDoneToThem() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        var edits = project.Document!.Edits;
        await edits.Toggle.Execute(edits.Rows[0]).ToTask().ConfigureAwait(true);
        await edits.TypeAsync(edits.Rows[1], "7").ConfigureAwait(true);
        await Shows(edits, "Boots: 7", "2 records: 40", "> Gloves: 40", "> Plate: 40", "Plate: 9").ConfigureAwait(true);
        await edits.Toggle.Execute(edits.Rows[1]).ToTask().ConfigureAwait(true);
        await edits.TypeAsync(edits.Rows[0], "40").ConfigureAwait(true);
        await Ui.Until(() => edits.Rows[0].Members.Count == 3, "the boots back in the group").ConfigureAwait(true);
        if (edits.Rows[0].IsOpen)
        {
            await edits.Toggle.Execute(edits.Rows[0]).ToTask().ConfigureAwait(true);
        }
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Shows(edits, "Boots: 7", "2 records: 40", "Plate: 9").ConfigureAwait(true);

        edits.SelectedRows = [edits.Rows[1]];
        await edits.TypeAsync(edits.Rows[1], "7").ConfigureAwait(true);

        await Shows(edits, "3 records: 7", "Plate: 9").ConfigureAwait(true);
        edits.SelectedRows.ShouldBeEmpty();
    });

    [Fact]
    public Task InTheGridAGroupOpensByItsArrowAndTheArrowKeysAndItsRecordsStayUnderItHoweverSorted() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        var edits = project.Document!.Edits;
        var window = new Window { Width = 800, Height = 400, Content = new EditsView { DataContext = edits } };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single();
        Button? Arrow() => grid.GetVisualDescendants().OfType<Button>().SingleOrDefault(b => b.IsEffectivelyVisible && b.DataContext is EditRowViewModel { IsGroup: true });
        await Ui.Until(() => Arrow() is not null, "the group's arrow").ConfigureAwait(true);

        Arrow()!.Command!.Execute(Arrow()!.CommandParameter);
        await Ui.Until(() => Shown(grid).Length == 5, "its records under it", () => string.Join(" / ", Shown(grid))).ConfigureAwait(true);
        foreach (var direction in new[] { ListSortDirection.Descending, ListSortDirection.Ascending })
        {
            foreach (var column in grid.Columns.Where(c => c.SortMemberPath is { Length: > 0 }))
            {
                column.Sort(direction);
                var shown = Shown(grid);
                var at = Array.IndexOf(shown, "3 records: 40");
                shown[(at + 1)..(at + 4)].ShouldBe(["> Boots: 40", "> Gloves: 40", "> Plate: 40"], $"{column.Header} {direction}");
            }
        }

        Dispatcher.UIThread.RunJobs();
        grid.SelectedItem = edits.Rows.Single(r => r.IsGroup);
        grid.Focus();
        window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
        await Ui.Until(() => Shown(grid).Length == 2, "the group closed", () => string.Join(" / ", Shown(grid))).ConfigureAwait(true);
        await Ui.Until(() => grid.SelectedItem is EditRowViewModel { IsGroup: true, IsOpen: false }, "the group still selected").ConfigureAwait(true);
        window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        await Ui.Until(() => Shown(grid).Length == 5, "the group open again").ConfigureAwait(true);

        // a key right after the rows change, before the grid has them selected again
        Dispatcher.UIThread.RunJobs();
        edits.Toggle.Run(edits.Rows.Single(r => r.IsGroup));
        grid.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Right, Source = grid });
        edits.Rows.Single(r => r.IsGroup).IsOpen.ShouldBeTrue();
        window.Close();
    });

    private static string Text(EditRowViewModel row) => $"{(row.IsMember ? "> " : "")}{row.Record}: {row.Value}";

    private static string[] Texts(EditsViewModel edits) => [.. edits.Rows.Select(Text)];

    private static string[] Shown(DataGrid grid) => [.. grid.CollectionView.OfType<EditRowViewModel>().Select(Text)];

    private static Task Shows(EditsViewModel edits, params string[] rows) =>
        Ui.Until(() => Texts(edits).SequenceEqual(rows), string.Join(" / ", rows), () => string.Join(" / ", Texts(edits)));

    private static float[] Weights(ProjectViewModel project) =>
        [.. project.Session!.Replay.Edits.Select(e => e.Edit.Change).OfType<SetField>().Where(s => s.Field == RecordField.Weight).Select(s => (float)s.Value)];

    // boots, gloves and a plate all weigh 40, and the plate alone is worth 9
    private static async Task<ProjectViewModel> Open(SkyrimMo2 game)
    {
        var armory = game.Mod("Armory");
        List<FormKey> armors = [armory.Armors.AddNew("Boots").FormKey, armory.Armors.AddNew("Gloves").FormKey, armory.Armors.AddNew("Plate").FormKey];
        var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors listed").ConfigureAwait(true);
        await project.Act.Execute([.. armors.Select(a => new AddRule(new Edit(a, new SetField(RecordField.Weight, 40)))), new AddRule(new Edit(armors[2], new SetField(RecordField.Value, 9)))])
            .ToTask().ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows.OrderBy(r => r.Record.EditorId, StringComparer.Ordinal)]);
        project.Document!.ShowsEdits = true;
        await Ui.Until(() => project.Document.Edits.Rows.Count > 0, "their Edits").ConfigureAwait(true);
        return project;
    }
}
