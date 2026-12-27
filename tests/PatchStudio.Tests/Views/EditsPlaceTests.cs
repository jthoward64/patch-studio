// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>The Edits list stays where the user left it while the project changes, and lists records of every type picked.</summary>
public sealed class EditsPlaceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ChangingAValueKeepsTheRowsSelectedTheScrollAndTheSort(bool sorted) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        List<FormKey> armors = [.. Enumerable.Range(10, 60).Select(i => armory.Armors.AddNew($"Armor{i}").FormKey)];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 60, "the armors listed").ConfigureAwait(true);
        await project.Act.Execute([.. armors.Select((a, i) => new AddRule(new Edit(a, new SetField(RecordField.Weight, 100 + i))))]).ToTask().ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);
        project.Document!.ShowsEdits = true;
        var edits = project.Document.Edits;
        var window = new Window { Width = 700, Height = 300, Content = new EditsView { DataContext = edits } };
        window.Show();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single();
        await Ui.Until(() => edits.Rows.Count == 60 && GridTop.Row(grid) is not null, "the weights listed").ConfigureAwait(true);
        if (sorted)
        {
            grid.Columns[0].Sort(ListSortDirection.Descending);
        }
        await Ui.Until(() => (GridTop.Row(grid) as EditRowViewModel)?.Record == (sorted ? "Armor69" : "Armor10"), "the first row at the top", () => Top(grid) ?? "none").ConfigureAwait(true);
        GridTop.To(grid, Row(edits, "Armor40"));
        await Ui.Until(() => Top(grid) == "Armor40", "the list scrolled", () => Top(grid) ?? "none").ConfigureAwait(true);
        grid.SelectedItems.Clear();
        grid.SelectedItems.Add(Row(edits, "Armor41"));
        grid.SelectedItems.Add(Row(edits, "Armor39"));
        edits.SelectedRows.Select(r => r.Record).ShouldBe(["Armor41", "Armor39"], ignoreOrder: true);

        await edits.TypeAsync(Row(edits, "Armor41"), "5").ConfigureAwait(true);

        await Ui.Until(() => Row(edits, "Armor41").Value == "5" && Top(grid) == "Armor40", "the list back where it was", () => Top(grid) ?? "none").ConfigureAwait(true);
        await Ui.Until(() => grid.SelectedItems.Count == 2, "both rows selected in the grid").ConfigureAwait(true);
        grid.SelectedItems.OfType<EditRowViewModel>().ShouldBe([Row(edits, "Armor41"), Row(edits, "Armor39")], ignoreOrder: true);
        edits.SelectedRows.ShouldBe([Row(edits, "Armor41"), Row(edits, "Armor39")], ignoreOrder: true);

        await edits.Remove.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => edits.Rows.Count == 58 && Top(grid) == "Armor40", "the other rows still there", () => Top(grid) ?? "none").ConfigureAwait(true);
        edits.SelectedRows.ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task RecordsOfSeveralTypesListTheirEditsTogetherAndOneIsTakenBackThere() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var (plate, sword) = (armory.Armors.AddNew("Plate").FormKey, armory.Weapons.AddNew("Sword").FormKey);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count > 0, "the records listed").ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Edit(plate, new SetField(RecordField.Weight, 40))), new AddRule(new Edit(sword, new SetName("Blade")))]).ToTask().ConfigureAwait(true);
        var session = project.Session!;
        var records = project.Records!;
        RecordRowViewModel Of(string kind, FormKey form) => new(session.Records.Kind(kind), session.Catalog(session.Records.Kind(kind)).Find(form)!, new Dictionary<int, string>());
        project.Document!.ShowsEdits = true;
        var edits = project.Document.Edits;

        records.SelectedRows = [Of("Armor", plate), Of("Weapon", sword)];

        await Ui.Until(() => edits.Rows.Count == 2, "both records' Edits", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        edits.Status.ShouldBeNull();
        edits.Rows.Select(r => (r.Record, r.Change, r.Value)).ShouldBe([("Plate", Strings.EditWeight, "40"), ("Sword", Strings.EditName, "Blade")]);
        edits.SelectedRows = [edits.Rows[1]];
        await edits.Remove.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => edits.Rows is [{ Value: "40" }], "the sword's name taken back").ConfigureAwait(true);
        project.Session!.Replay.Edits.Select(e => e.Edit.Target).ShouldBe([plate]);
    });

    private static EditRowViewModel Row(EditsViewModel edits, string record) => edits.Rows.Single(r => r.Record == record);

    private static string? Top(DataGrid grid) => (GridTop.Row(grid) as EditRowViewModel)?.Record;
}
